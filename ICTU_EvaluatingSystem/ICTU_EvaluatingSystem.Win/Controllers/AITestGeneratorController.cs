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
    /// AI Test Generation Controller using Groq LLM.
    /// Targets Assessment DetailView. Generates questions via Groq based on TopicCriteria.
    /// </summary>
    public class AITestGeneratorController : ViewController<DetailView>
    {
        private SimpleAction generateTestAction;

        public AITestGeneratorController()
        {
            TargetObjectType = typeof(Assessment);

            generateTestAction = new SimpleAction(this, "AIGenerateTest", PredefinedCategory.Edit)
            {
                Caption = "Tạo đề bằng AI",
                ConfirmationMessage = "AI sẽ tạo 5 câu hỏi dựa trên chủ đề. Bạn có muốn tiếp tục?",
                ImageName = "Action_ResetPassword",
                ToolTip = "Sử dụng Groq AI để tự động tạo câu hỏi dựa trên chủ đề đã nhập."
            };

            generateTestAction.Execute += GenerateTestAction_Execute;
        }

        private async void GenerateTestAction_Execute(object sender, SimpleActionExecuteEventArgs e)
        {
            var assessment = (Assessment)View.CurrentObject;

            if (string.IsNullOrWhiteSpace(assessment.TopicCriteria))
            {
                Application.ShowViewStrategy.ShowMessage("Vui lòng nhập chủ đề (Topic Criteria) trước khi tạo đề.", InformationType.Warning);
                return;
            }

            string apiKey = ConfigurationManager.AppSettings["GroqApiKey"] ?? string.Empty;
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                Application.ShowViewStrategy.ShowMessage("Groq API Key chưa được cấu hình trong App.config (key: 'GroqApiKey').", InformationType.Error);
                return;
            }

            View.ObjectSpace.CommitChanges();

            Application.ShowViewStrategy.ShowMessage("🤖 Đang tạo đề thi... Vui lòng chờ AI phân tích chủ đề.", InformationType.Info);

            try
            {
                generateTestAction.Enabled.SetItemValue("Processing", false);

                string prompt = $@"You are an experienced IT university professor creating an exam.

## Topic / Criteria:
{assessment.TopicCriteria}

## Instructions:
1. Generate exactly 5 exam questions based on the topic above.
2. Each question should test a different aspect of the topic.
3. Include a mix of difficulty levels (easy, medium, hard).
4. For each question, provide a detailed rubric/standard answer.
5. Each question should be worth 2 points (total = 10 points).

## Return Format:
Return a valid JSON array with exactly 5 objects, each with these fields:
- ""topic"": the specific sub-topic (string)
- ""content"": the full question text (string)
- ""rubric"": the standard answer and grading criteria (string)
- ""difficulty"": difficulty level 1=Easy, 2=Medium, 3=Hard (number)

Return ONLY the JSON array, no additional text or markdown code fences.";

                var client = GroqHelper.CreateClientWithKey(apiKey);
                var messages = new List<ChatMessage> { ChatMessage.CreateUserMessage(prompt) };
                var completion = await client.CompleteChatAsync(messages);
                string aiText = completion.Value.Content[0].Text ?? string.Empty;

                if (string.IsNullOrWhiteSpace(aiText))
                {
                    Application.ShowViewStrategy.ShowMessage("AI trả về kết quả trống. Vui lòng thử lại.", InformationType.Error);
                    return;
                }

                var questions = ParseQuestionsJson(aiText);
                if (questions.Count == 0)
                {
                    Application.ShowViewStrategy.ShowMessage("Không thể phân tích kết quả từ AI. Vui lòng thử lại.", InformationType.Error);
                    return;
                }

                int order = 1;
                foreach (var q in questions)
                {
                    var questionBank = View.ObjectSpace.CreateObject<QuestionBank>();
                    questionBank.Topic = q.Topic;
                    questionBank.Content = q.Content;
                    questionBank.Rubric = q.Rubric;
                    questionBank.DifficultyLevel = q.Difficulty;
                    questionBank.MaxScore = 2.0f;

                    var assessmentQuestion = View.ObjectSpace.CreateObject<AssessmentQuestion>();
                    assessmentQuestion.Assessment = assessment;
                    assessmentQuestion.Question = questionBank;
                    assessmentQuestion.QuestionOrder = order;
                    assessmentQuestion.ScoreWeight = 2.0f;
                    order++;
                }

                View.ObjectSpace.CommitChanges();
                View.ObjectSpace.Refresh();

                Application.ShowViewStrategy.ShowMessage($"✅ Đã tạo thành công {questions.Count} câu hỏi cho đề thi!", InformationType.Success);
            }
            catch (Exception ex)
            {
                Application.ShowViewStrategy.ShowMessage($"Lỗi tạo đề: {ex.Message}", InformationType.Error);
                Tracing.Tracer.LogError(ex);
            }
            finally
            {
                generateTestAction.Enabled.RemoveItem("Processing");
            }
        }

        private static List<QuestionDto> ParseQuestionsJson(string aiResponse)
        {
            string cleaned = GroqHelper.CleanJson(aiResponse);
            var result = new List<QuestionDto>();
            try
            {
                using JsonDocument doc = JsonDocument.Parse(cleaned);
                if (doc.RootElement.ValueKind == JsonValueKind.Array)
                {
                    foreach (var element in doc.RootElement.EnumerateArray())
                    {
                        var dto = new QuestionDto
                        {
                            Topic = element.TryGetProperty("topic", out var t) ? t.GetString() ?? "" : "",
                            Content = element.TryGetProperty("content", out var c) ? c.GetString() ?? "" : "",
                            Rubric = element.TryGetProperty("rubric", out var r) ? r.GetString() ?? "" : "",
                            Difficulty = element.TryGetProperty("difficulty", out var d) && d.ValueKind == JsonValueKind.Number ? d.GetInt32() : 2
                        };
                        if (!string.IsNullOrWhiteSpace(dto.Content))
                            result.Add(dto);
                    }
                }
            }
            catch (JsonException) { }
            return result;
        }

        private class QuestionDto
        {
            public string Topic { get; set; } = "";
            public string Content { get; set; } = "";
            public string Rubric { get; set; } = "";
            public int Difficulty { get; set; } = 2;
        }
    }
}
