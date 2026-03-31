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
    /// Màn 5: Chấm bài AI
    /// - Trắc nghiệm: tự động chấm từ AnswersJson so với CorrectAnswer (không cần AI)
    /// - Tự luận: dùng Groq AI
    /// </summary>
    public class AIGradingController : ViewController<DetailView>
    {
        private SimpleAction aiGradeAction;

        public AIGradingController()
        {
            TargetObjectType = typeof(StudentSubmission);

            aiGradeAction = new SimpleAction(this, "AIGradeAndAnalyze", PredefinedCategory.Edit)
            {
                Caption = "🤖 AI Chấm & Đánh giá",
                ConfirmationMessage = "AI sẽ chấm điểm và phân tích năng lực. Bạn có muốn tiếp tục?",
                ImageName = "Action_Grant",
                ToolTip = "Tự động chấm điểm. Trắc nghiệm: chấm chính xác. Tự luận: dùng Groq AI."
            };

            aiGradeAction.Execute += AiGradeAction_Execute;
        }

        protected override void OnActivated()
        {
            base.OnActivated();
            UpdateActionVisibility();
            View.CurrentObjectChanged += (s, e) => UpdateActionVisibility();
        }

        private void UpdateActionVisibility()
        {
            if (View.CurrentObject is StudentSubmission s)
                aiGradeAction.Active.SetItemValue("SubmittedOnly", s.Status == SubmissionStatus.Submitted);
            else
                aiGradeAction.Active.SetItemValue("SubmittedOnly", false);
        }

        private async void AiGradeAction_Execute(object sender, SimpleActionExecuteEventArgs e)
        {
            var submission = (StudentSubmission)View.CurrentObject;
            var assessment = submission.Assessment;

            if (assessment == null)
            {
                Application.ShowViewStrategy.ShowMessage("Bài nộp chưa được liên kết với đề thi.", InformationType.Warning);
                return;
            }

            try
            {
                aiGradeAction.Enabled.SetItemValue("Processing", false);

                bool hasMultipleChoice = assessment.AssessmentQuestions?
                    .Any(q => q.Question?.QuestionType == QuestionType.MultipleChoice) ?? false;
                bool hasEssay = assessment.AssessmentQuestions?
                    .Any(q => q.Question?.QuestionType == QuestionType.Essay) ?? false;

                float totalScore = 0f;
                string feedback = "";
                string competency = "";

                // ── AUTO GRADE: Multiple Choice ───────────────────────────
                if (hasMultipleChoice && !string.IsNullOrWhiteSpace(submission.AnswersJson))
                {
                    var gradeResult = GradeMultipleChoice(submission, assessment);
                    totalScore += gradeResult.score;
                    feedback += gradeResult.feedback;
                }

                // ── AI GRADE: Essay ───────────────────────────────────────
                if (hasEssay && !string.IsNullOrWhiteSpace(submission.AnswerContent))
                {
                    string apiKey = ConfigurationManager.AppSettings["GroqApiKey"] ?? string.Empty;
                    if (string.IsNullOrWhiteSpace(apiKey))
                    {
                        Application.ShowViewStrategy.ShowMessage("Groq API Key chưa được cấu hình.", InformationType.Error);
                        return;
                    }

                    Application.ShowViewStrategy.ShowMessage("🤖 Đang chấm tự luận bằng AI...", InformationType.Info);
                    var aiResult = await GradeEssayWithAI(submission, assessment, apiKey);
                    totalScore += aiResult.score;
                    feedback += (feedback.Length > 0 ? "\n\n---\n\n" : "") + aiResult.feedback;
                    competency = aiResult.competency;
                }
                else if (!hasEssay)
                {
                    competency = "Bài thi trắc nghiệm được chấm tự động.";
                }

                // ── Save results ──────────────────────────────────────────
                submission.TotalScore = Math.Max(0, Math.Min(10, totalScore));
                submission.AiFeedback = feedback;
                submission.CompetencyAnalysis = competency;
                submission.Status = SubmissionStatus.Graded;
                submission.GradedAt = DateTime.UtcNow;

                View.ObjectSpace.CommitChanges();
                View.ObjectSpace.Refresh();
                UpdateActionVisibility();

                Application.ShowViewStrategy.ShowMessage(
                    $"✅ Chấm điểm hoàn tất! Điểm: {submission.TotalScore:F1}/10",
                    InformationType.Success);
            }
            catch (Exception ex)
            {
                Application.ShowViewStrategy.ShowMessage($"Lỗi chấm điểm: {ex.Message}", InformationType.Error);
                Tracing.Tracer.LogError(ex);
            }
            finally
            {
                aiGradeAction.Enabled.RemoveItem("Processing");
                UpdateActionVisibility();
            }
        }

        /// <summary>
        /// Tự động chấm trắc nghiệm từ AnswersJson so với CorrectAnswer.
        /// AnswersJson format: {"questionId":"A", "questionId2":"B", ...}
        /// </summary>
        private static (float score, string feedback) GradeMultipleChoice(StudentSubmission submission, Assessment assessment)
        {
            float scored = 0f;
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("## 📊 Kết quả Trắc nghiệm\n");

            Dictionary<string, string> answers = new();
            try
            {
                answers = JsonSerializer.Deserialize<Dictionary<string, string>>(submission.AnswersJson ?? "{}")
                    ?? new Dictionary<string, string>();
            }
            catch { }

            var mcQuestions = assessment.AssessmentQuestions?
                .Where(q => q.Question?.QuestionType == QuestionType.MultipleChoice)
                .OrderBy(q => q.QuestionOrder).ToList() ?? new List<AssessmentQuestion>();

            int correct = 0;
            foreach (var aq in mcQuestions)
            {
                string qKey = aq.Id.ToString();
                string studentAnswer = answers.TryGetValue(qKey, out var ans) ? ans.ToUpper() : "-";
                string correctAnswer = aq.Question?.CorrectAnswer?.ToUpper() ?? "?";
                bool isCorrect = studentAnswer == correctAnswer;
                if (isCorrect) { scored += aq.ScoreWeight; correct++; }
                sb.AppendLine($"- Câu {aq.QuestionOrder}: {(isCorrect ? "✅" : "❌")} (Sinh viên: {studentAnswer}, Đáp án: {correctAnswer})");
            }

            sb.AppendLine($"\n**Trắc nghiệm: {correct}/{mcQuestions.Count} câu đúng. Điểm: {scored:F1}**");
            return (scored, sb.ToString());
        }

        private async Task<(float score, string feedback, string competency)> GradeEssayWithAI(
            StudentSubmission submission, Assessment assessment, string apiKey)
        {
            var sbRubric = new System.Text.StringBuilder();
            var essayQuestions = assessment.AssessmentQuestions?
                .Where(q => q.Question?.QuestionType == QuestionType.Essay)
                .OrderBy(q => q.QuestionOrder).ToList() ?? new List<AssessmentQuestion>();

            foreach (var aq in essayQuestions)
            {
                sbRubric.AppendLine($"### Câu {aq.QuestionOrder} ({aq.ScoreWeight} điểm)");
                sbRubric.AppendLine($"**Nội dung:** {aq.Question?.Content}");
                sbRubric.AppendLine($"**Rubric:** {aq.Question?.Rubric}");
                sbRubric.AppendLine();
            }

            string prompt = $@"Act as a strict IT Professor. Grade the essay answers below.

## Assessment: {assessment.Title}
## Rubric:
{sbRubric}

## Student's Essay Answer:
{submission.AnswerContent}

Grade on a 0-10 scale based only on essay questions.
Return ONLY JSON: {{""Score"": number, ""Feedback"": ""markdown"", ""CompetencyAnalysis"": ""markdown""}}";

            var client = GroqHelper.CreateClientWithKey(apiKey);
            var messages = new List<ChatMessage> { ChatMessage.CreateUserMessage(prompt) };
            var completion = await client.CompleteChatAsync(messages);
            string raw = GroqHelper.CleanJson(completion.Value.Content[0].Text ?? "");

            try
            {
                using var doc = JsonDocument.Parse(raw);
                var root = doc.RootElement;
                float score = 0;
                if (root.TryGetProperty("Score", out var s) || root.TryGetProperty("score", out s))
                    score = s.ValueKind == JsonValueKind.Number ? (float)s.GetDouble() : 0;
                string feedback = root.TryGetProperty("Feedback", out var f) || root.TryGetProperty("feedback", out f)
                    ? f.GetString() ?? "" : "";
                string competency = root.TryGetProperty("CompetencyAnalysis", out var c) || root.TryGetProperty("competencyAnalysis", out c)
                    ? c.GetString() ?? "" : "";
                return (Math.Max(0, Math.Min(10, score)), "## 📝 Nhận xét Tự luận\n\n" + feedback, competency);
            }
            catch
            {
                return (0, raw, "");
            }
        }
    }
}
