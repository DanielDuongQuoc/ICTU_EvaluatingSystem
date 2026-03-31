using System.Configuration;
using System.Text.Json;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Actions;
using DevExpress.Persistent.Base;
using DevExpress.XtraSplashScreen;
using ICTU_EvaluatingSystem.Module.BusinessObjects;
using ICTU_EvaluatingSystem.Win.AI;
using ICTU_EvaluatingSystem.Win.Dialogs;
using OpenAI.Chat;

namespace ICTU_EvaluatingSystem.Win.Controllers
{
    /// <summary>
    /// Màn 1: Tài liệu học phần
    /// Sinh câu hỏi từ PDF tài liệu qua Groq AI, hỏi người dùng tham số trước khi sinh.
    /// </summary>
    public class SubjectAI20Controller : ViewController<DetailView>
    {
        private SimpleAction generateFromPdfAction;

        public SubjectAI20Controller()
        {
            TargetObjectType = typeof(Subject);

            generateFromPdfAction = new SimpleAction(this, "AIGenerateFromPdf_Native", PredefinedCategory.Edit)
            {
                Caption = "🤖 Sinh câu hỏi từ PDF",
                ImageName = "Action_Search",
                ToolTip = "Sử dụng Groq AI đọc PDF để sinh câu hỏi vào ngân hàng câu hỏi",
                ConfirmationMessage = null // Popup dialog sẽ hỏi thay thế
            };

            generateFromPdfAction.Execute += GenerateFromPdfAction_Execute;
        }

        private async void GenerateFromPdfAction_Execute(object sender, SimpleActionExecuteEventArgs e)
        {
            var subject = (Subject)View.CurrentObject;

            if (subject.ReferenceDocument == null || subject.ReferenceDocument.Content == null || subject.ReferenceDocument.Content.Length == 0)
            {
                Application.ShowViewStrategy.ShowMessage("Vui lòng đính kèm tài liệu PDF trước khi sinh câu hỏi.", InformationType.Warning);
                return;
            }

            if (!subject.ReferenceDocument.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            {
                Application.ShowViewStrategy.ShowMessage("Tài liệu phải là định dạng PDF.", InformationType.Warning);
                return;
            }

            string apiKey = ConfigurationManager.AppSettings["GroqApiKey"] ?? string.Empty;
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                Application.ShowViewStrategy.ShowMessage("Groq API Key chưa được cấu hình.", InformationType.Error);
                return;
            }

            // ── Hiện popup dialog để giảng viên nhập tham số ─────────────
            using var dialog = new GenerateQuestionsDialog();
            if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK)
                return;

            int questionCount = dialog.QuestionCount;
            int durationMinutes = dialog.DurationMinutes;
            string typeName = dialog.QuestionTypeName;
            string clo = dialog.CLO;
            int difficulty = dialog.DifficultyLevel;

            View.ObjectSpace.CommitChanges();

            IOverlaySplashScreenHandle handle = null;
            System.Windows.Forms.Form mainForm = Application.MainWindow?.Template as System.Windows.Forms.Form;
            try
            {
                generateFromPdfAction.Enabled.SetItemValue("Processing", false);
                if (mainForm != null) handle = SplashScreenManager.ShowOverlayForm(mainForm);

                var os = Application.CreateObjectSpace(typeof(QuestionBank));
                string subjectName = subject.Name;
                string subjectCode = subject.SubjectCode;
                Guid subjectId = subject.Id;
                byte[] pdfBytes = subject.ReferenceDocument.Content;

                bool isMultipleChoice = typeName == "MultipleChoice";
                string diffLabel = difficulty == 1 ? "Easy" : difficulty == 3 ? "Hard" : "Medium";

                await Task.Run(async () =>
                {
                    try
                    {
                        string pdfBase64 = Convert.ToBase64String(pdfBytes);
                        string typeInstruction = isMultipleChoice
                            ? @"For EACH question, include 4 answer choices (choiceA, choiceB, choiceC, choiceD) and the correct answer letter (correctAnswer: ""A"", ""B"", ""C"", or ""D""). Set rubric to empty string."
                            : @"For EACH question, provide a detailed rubric/answer key in the 'rubric' field. Set choiceA/B/C/D and correctAnswer to empty strings.";

                        string prompt = $@"You are an IT Professor for subject ""{subjectName}"" ({subjectCode}).
Based on this course material PDF (base64, first 8000 chars): {pdfBase64.Substring(0, Math.Min(8000, pdfBase64.Length))}

Generate exactly {questionCount} {diffLabel} difficulty questions of type: {typeName}.
{(string.IsNullOrEmpty(clo) ? "" : $"These questions should address learning outcome: {clo}")}

{typeInstruction}

Return ONLY a valid JSON array with exactly {questionCount} objects, each with:
- ""topic"": specific sub-topic (string)
- ""content"": full question text (string)  
- ""rubric"": grading criteria (string, empty for multiple choice)
- ""choiceA"": option A text (string)
- ""choiceB"": option B text (string)
- ""choiceC"": option C text (string)
- ""choiceD"": option D text (string)
- ""correctAnswer"": ""A"", ""B"", ""C"", or ""D"" (empty for essay)

Return ONLY the JSON array, no other text.";

                        var client = GroqHelper.CreateClientWithKey(apiKey);
                        var messages = new List<ChatMessage> { ChatMessage.CreateUserMessage(prompt) };
                        var completion = await client.CompleteChatAsync(messages);
                        string responseStr = GroqHelper.CleanJson(completion.Value.Content[0].Text ?? "");

                        var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                        var questions = JsonSerializer.Deserialize<List<AiQuestionDto>>(responseStr, opts);

                        if (questions == null || questions.Count == 0)
                            throw new Exception("AI không trả về câu hỏi nào.");

                        // Tìm Subject trong ObjectSpace mới
                        var subjectRef = os.GetObjectByKey<Subject>(subjectId);

                        int created = 0;
                        foreach (var q in questions)
                        {
                            if (string.IsNullOrWhiteSpace(q.Content)) continue;
                            var qb = os.CreateObject<QuestionBank>();
                            qb.Topic = q.Topic ?? subjectName;
                            qb.Content = q.Content;
                            qb.Rubric = q.Rubric ?? "";
                            qb.QuestionType = isMultipleChoice ? QuestionType.MultipleChoice : QuestionType.Essay;
                            qb.CLO = clo;
                            qb.DifficultyLevel = difficulty;
                            qb.MaxScore = 2.0f;
                            qb.Status = QuestionStatus.Draft;
                            qb.Subject = subjectRef;
                            if (isMultipleChoice)
                            {
                                qb.ChoiceA = q.ChoiceA ?? "";
                                qb.ChoiceB = q.ChoiceB ?? "";
                                qb.ChoiceC = q.ChoiceC ?? "";
                                qb.ChoiceD = q.ChoiceD ?? "";
                                qb.CorrectAnswer = q.CorrectAnswer ?? "";
                            }
                            created++;
                        }
                        os.CommitChanges();

                        if (mainForm != null && !mainForm.IsDisposed)
                            mainForm.Invoke(new Action(() =>
                            {
                                Application.ShowViewStrategy.ShowMessage(
                                    $"✅ Đã sinh {created} câu hỏi ({typeName}) vào Ngân hàng câu hỏi! Trạng thái: Nháp.",
                                    InformationType.Success);
                                View.ObjectSpace.Refresh();
                            }));
                    }
                    catch (Exception ex)
                    {
                        Tracing.Tracer.LogError(ex);
                        if (mainForm != null && !mainForm.IsDisposed)
                            mainForm.Invoke(new Action(() =>
                                Application.ShowViewStrategy.ShowMessage("Lỗi sinh câu hỏi: " + ex.Message, InformationType.Error)));
                    }
                    finally
                    {
                        if (mainForm != null && !mainForm.IsDisposed)
                            mainForm.Invoke(new Action(() =>
                            {
                                generateFromPdfAction.Enabled.RemoveItem("Processing");
                                if (handle != null) SplashScreenManager.CloseOverlayForm(handle);
                            }));
                    }
                });
            }
            catch (Exception ex)
            {
                Tracing.Tracer.LogError(ex);
                Application.ShowViewStrategy.ShowMessage("Lỗi: " + ex.Message, InformationType.Error);
                generateFromPdfAction.Enabled.RemoveItem("Processing");
                if (handle != null) SplashScreenManager.CloseOverlayForm(handle);
            }
        }

        private class AiQuestionDto
        {
            public string Topic { get; set; }
            public string Content { get; set; }
            public string Rubric { get; set; }
            public string ChoiceA { get; set; }
            public string ChoiceB { get; set; }
            public string ChoiceC { get; set; }
            public string ChoiceD { get; set; }
            public string CorrectAnswer { get; set; }
        }
    }
}
