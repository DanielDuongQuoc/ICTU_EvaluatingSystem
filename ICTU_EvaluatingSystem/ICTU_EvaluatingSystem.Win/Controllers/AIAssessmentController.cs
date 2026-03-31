using System.Configuration;
using System.Text.Json;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Actions;
using DevExpress.Persistent.Base;
using ICTU_EvaluatingSystem.Module.BusinessObjects;
using ICTU_EvaluatingSystem.Win.AI;
using OpenAI.Chat;

namespace ICTU_EvaluatingSystem.Win.Controllers
{
    /// <summary>
    /// AI Grading controller for legacy Submission entity.
    /// Uses Groq AI to grade student submissions based on assignment rubric.
    /// </summary>
    public class AIAssessmentController : ViewController<DetailView>
    {
        private SimpleAction aiAssessmentAction;

        public AIAssessmentController()
        {
            TargetObjectType = typeof(Submission);

            aiAssessmentAction = new SimpleAction(this, "AIAssessment", PredefinedCategory.Edit)
            {
                Caption = "AI Assessment",
                ConfirmationMessage = "Are you sure you want to grade this submission using AI?",
                ImageName = "Action_Grant",
                ToolTip = "Use Groq AI to automatically grade this submission based on the assignment rubric."
            };

            aiAssessmentAction.Execute += AIAssessmentAction_Execute;
        }

        private async void AIAssessmentAction_Execute(object sender, SimpleActionExecuteEventArgs e)
        {
            var submission = (Submission)View.CurrentObject;

            if (submission.Assignment == null)
            {
                Application.ShowViewStrategy.ShowMessage("Please select an Assignment before grading.", InformationType.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(submission.Content))
            {
                Application.ShowViewStrategy.ShowMessage("Student submission content is empty. Nothing to grade.", InformationType.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(submission.Assignment.Rubric))
            {
                Application.ShowViewStrategy.ShowMessage("The assignment rubric/answer key is empty. Please add a rubric first.", InformationType.Warning);
                return;
            }

            string apiKey = ConfigurationManager.AppSettings["GroqApiKey"] ?? string.Empty;
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                Application.ShowViewStrategy.ShowMessage("Groq API Key is not configured. Please add 'GroqApiKey' to App.config appSettings.", InformationType.Error);
                return;
            }

            Application.ShowViewStrategy.ShowMessage("🤖 Grading in progress... Please wait while the AI analyzes the submission.", InformationType.Info);

            try
            {
                aiAssessmentAction.Enabled.SetItemValue("Processing", false);

                string prompt = BuildPrompt(submission.Assignment.Rubric, submission.Content);

                var client = GroqHelper.CreateClientWithKey(apiKey);
                var messages = new List<ChatMessage> { ChatMessage.CreateUserMessage(prompt) };
                var completion = await client.CompleteChatAsync(messages);
                string aiResponseText = completion.Value.Content[0].Text ?? string.Empty;

                if (string.IsNullOrWhiteSpace(aiResponseText))
                {
                    Application.ShowViewStrategy.ShowMessage("AI returned an empty response. Please try again.", InformationType.Error);
                    return;
                }

                var (score, feedback) = ParseAIResponse(aiResponseText);

                submission.Score = score;
                submission.Feedback = feedback;
                submission.GradedAt = DateTime.UtcNow;

                View.ObjectSpace.CommitChanges();
                View.ObjectSpace.Refresh();

                Application.ShowViewStrategy.ShowMessage($"✅ Grading complete! Score: {score}/100", InformationType.Success);
            }
            catch (Exception ex)
            {
                Application.ShowViewStrategy.ShowMessage($"AI Assessment failed: {ex.Message}", InformationType.Error);
                Tracing.Tracer.LogError(ex);
            }
            finally
            {
                aiAssessmentAction.Enabled.RemoveItem("Processing");
            }
        }

        private static string BuildPrompt(string rubric, string studentContent)
        {
            return $@"You are a university professor grading a student submission.

## Assignment Rubric / Answer Key:
{rubric}

## Student Submission:
{studentContent}

## Instructions:
1. Carefully compare the student's work against the rubric / answer key above.
2. Evaluate based on accuracy, completeness, clarity, and quality of the response.
3. Give a score from 0 to 100 based on how well the student's work meets the rubric criteria.
4. Provide detailed, constructive feedback in Markdown format that:
   - Highlights what the student did well
   - Points out areas for improvement
   - Gives specific suggestions for how to improve
   - Is encouraging and educational in tone
5. Return your response in the following exact JSON format:

{{""score"": <number>, ""feedback"": ""<markdown string>""}}

IMPORTANT: Return ONLY the JSON object, no additional text or markdown code fences.";
        }

        private static (float score, string feedback) ParseAIResponse(string aiResponse)
        {
            string cleaned = GroqHelper.CleanJson(aiResponse);
            try
            {
                using JsonDocument doc = JsonDocument.Parse(cleaned);
                JsonElement root = doc.RootElement;

                float score = 0;
                if (root.TryGetProperty("score", out JsonElement scoreElement))
                    score = scoreElement.ValueKind == JsonValueKind.Number
                        ? (float)scoreElement.GetDouble()
                        : float.TryParse(scoreElement.GetString(), out float parsed) ? parsed : 0;

                string feedback = string.Empty;
                if (root.TryGetProperty("feedback", out JsonElement feedbackElement))
                    feedback = feedbackElement.GetString() ?? string.Empty;

                score = Math.Max(0, Math.Min(100, score));
                return (score, feedback);
            }
            catch (JsonException)
            {
                return (0, $"**⚠️ AI response could not be parsed as JSON.**\n\nRaw response:\n\n{aiResponse}");
            }
        }
    }
}
