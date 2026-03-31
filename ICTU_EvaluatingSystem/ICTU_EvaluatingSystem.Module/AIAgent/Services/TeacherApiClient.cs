using System.Text;
using System.Text.Json;
using DevExpress.ExpressApp;
using ICTU_EvaluatingSystem.Module.AIAgent.Contracts;
using ICTU_EvaluatingSystem.Module.BusinessObjects;

namespace ICTU_EvaluatingSystem.Module.AIAgent.Services
{
    /// <summary>
    /// Retrieves assessment context (rubrics, answer keys, CLOs, learning materials)
    /// from the Teacher module.
    ///
    /// Strategy: Attempts HTTP first; falls back to in-process XAF IObjectSpace query
    /// when running within the same application process (WinForms mode).
    /// </summary>
    public class TeacherApiClient
    {
        private readonly HttpClient _http;
        private readonly IObjectSpaceProvider _osProvider;
        private readonly string _baseUrl;

        public TeacherApiClient(IObjectSpaceProvider osProvider, string teacherApiBaseUrl = "")
        {
            _osProvider = osProvider;
            _baseUrl = teacherApiBaseUrl;
            _http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        }

        /// <summary>
        /// GET /api/teacher/assessments/{id}/context
        /// Returns the full evaluation context: rubrics, CLOs, learning material bytes.
        /// </summary>
        public async Task<AssessmentContextDto> GetAssessmentContextAsync(Guid assessmentId)
        {
            // ── Attempt HTTP call if base URL configured ──────────────────
            if (!string.IsNullOrWhiteSpace(_baseUrl))
            {
                try
                {
                    var url = $"{_baseUrl.TrimEnd('/')}/api/teacher/assessments/{assessmentId}/context";
                    var response = await _http.GetAsync(url);
                    response.EnsureSuccessStatusCode();
                    var json = await response.Content.ReadAsStringAsync();
                    return JsonSerializer.Deserialize<AssessmentContextDto>(json,
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                        ?? throw new InvalidOperationException("Null context from Teacher API.");
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[TeacherApiClient] HTTP failed, falling back to in-process: {ex.Message}");
                }
            }

            // ── In-process fallback (WinForms / same-process operation) ──
            return BuildContextFromObjectSpace(assessmentId);
        }

        private AssessmentContextDto BuildContextFromObjectSpace(Guid assessmentId)
        {
            using var os = _osProvider.CreateObjectSpace();
            var assessment = os.GetObjectByKey<Assessment>(assessmentId)
                ?? throw new KeyNotFoundException($"Assessment {assessmentId} not found.");

            var ctx = new AssessmentContextDto
            {
                AssessmentId = assessment.Id,
                Title = assessment.Title,
                TopicCriteria = assessment.TopicCriteria,
                ExamType = assessment.ExamType.ToString(),
                DurationMinutes = assessment.DurationMinutes,
            };

            // Build rubric, answer key, CLO list from questions
            var sbRubric = new StringBuilder();
            var sbAnswer = new StringBuilder();
            var clos = new HashSet<string>();

            foreach (var aq in (assessment.AssessmentQuestions ?? []).OrderBy(q => q.QuestionOrder))
            {
                var q = aq.Question;
                if (q == null) continue;

                string qLabel = $"Q{aq.QuestionOrder} ({aq.ScoreWeight}đ, {q.QuestionType})";
                sbRubric.AppendLine($"### {qLabel}: {q.Content}");
                sbRubric.AppendLine($"Rubric: {q.Rubric}");
                sbAnswer.AppendLine($"### {qLabel}");
                sbAnswer.AppendLine(q.QuestionType == QuestionType.MultipleChoice
                    ? $"Correct: {q.CorrectAnswer}"
                    : $"Answer Key: {q.Rubric}");

                if (!string.IsNullOrWhiteSpace(q.CLO))
                    foreach (var clo in q.CLO.Split(',', StringSplitOptions.TrimEntries))
                        if (!string.IsNullOrEmpty(clo)) clos.Add(clo);

                ctx.Questions.Add(new QuestionContextDto
                {
                    Order = aq.QuestionOrder,
                    Content = q.Content,
                    Rubric = q.Rubric,
                    AnswerKey = q.QuestionType == QuestionType.MultipleChoice ? q.CorrectAnswer : q.Rubric,
                    CLO = q.CLO,
                    QuestionType = q.QuestionType.ToString(),
                    MaxScore = aq.ScoreWeight,
                    CorrectAnswer = q.CorrectAnswer
                });
            }

            ctx.CombinedRubric = sbRubric.ToString();
            ctx.CombinedAnswerKey = sbAnswer.ToString();
            ctx.CLOs = clos.ToList();

            // Attach learning material bytes from Subject.ReferenceDocument
            if (assessment.Subject?.ReferenceDocument?.Content != null)
            {
                ctx.LearningMaterial = assessment.Subject.ReferenceDocument.Content;
                ctx.LearningMaterialMimeType = "application/pdf";
            }

            return ctx;
        }
    }
}
