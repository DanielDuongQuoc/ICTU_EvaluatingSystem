using System.Text;
using System.Text.Json;
using DevExpress.ExpressApp;
using ICTU_EvaluatingSystem.Module.AIAgent.Contracts;
using ICTU_EvaluatingSystem.Module.BusinessObjects;

namespace ICTU_EvaluatingSystem.Module.AIAgent.Services
{
    /// <summary>
    /// Retrieves student submission data and attempt metadata.
    /// Also handles pushing the AI evaluation result back to the Student module
    /// via POST /api/student/progress/apply-evaluation.
    ///
    /// The AI NEVER modifies Student/Teacher data directly — all writes go through this client.
    /// </summary>
    public class StudentApiClient
    {
        private readonly HttpClient _http;
        private readonly IObjectSpaceProvider _osProvider;
        private readonly string _baseUrl;

        public StudentApiClient(IObjectSpaceProvider osProvider, string studentApiBaseUrl = "")
        {
            _osProvider = osProvider;
            _baseUrl = studentApiBaseUrl;
            _http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        }

        /// <summary>
        /// GET /api/student/submissions/{id}
        /// Returns student answer content, MC answers JSON, and previous score metadata.
        /// </summary>
        public async Task<StudentSubmissionDto> GetSubmissionAsync(Guid submissionId)
        {
            if (!string.IsNullOrWhiteSpace(_baseUrl))
            {
                try
                {
                    var url = $"{_baseUrl.TrimEnd('/')}/api/student/submissions/{submissionId}";
                    var response = await _http.GetAsync(url);
                    response.EnsureSuccessStatusCode();
                    var json = await response.Content.ReadAsStringAsync();
                    return JsonSerializer.Deserialize<StudentSubmissionDto>(json,
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                        ?? throw new InvalidOperationException("Null submission from Student API.");
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[StudentApiClient] HTTP failed, falling back: {ex.Message}");
                }
            }

            return BuildFromObjectSpace(submissionId);
        }

        private StudentSubmissionDto BuildFromObjectSpace(Guid submissionId)
        {
            using var os = _osProvider.CreateObjectSpace();
            var sub = os.GetObjectByKey<StudentSubmission>(submissionId)
                ?? throw new KeyNotFoundException($"StudentSubmission {submissionId} not found.");

            // Find previous evaluation score for ProgressDelta
            float? prevScore = null;
            string prevSummary = string.Empty;
            if (sub.Student != null && sub.Assessment != null)
            {
                var prevGraded = os.GetObjectsQuery<StudentSubmission>()
                    .Where(s =>
                        s.Student.Id == sub.Student.Id &&
                        s.Assessment.Id == sub.Assessment.Id &&
                        s.Status == SubmissionStatus.Graded &&
                        s.Id != sub.Id)
                    .OrderByDescending(s => s.GradedAt)
                    .FirstOrDefault();

                if (prevGraded != null)
                {
                    prevScore = prevGraded.FinalScore;
                    prevSummary = prevGraded.CompetencyAnalysis;
                }
            }

            return new StudentSubmissionDto
            {
                SubmissionId = sub.Id,
                StudentId = sub.Student?.Id ?? Guid.Empty,
                StudentName = sub.Student?.FullName ?? "N/A",
                StudentCode = sub.Student?.StudentCode ?? "N/A",
                AssessmentId = sub.Assessment?.Id ?? Guid.Empty,
                AnswerContent = sub.AnswerContent,
                AnswersJson = sub.AnswersJson,
                SubmittedAt = sub.SubmittedAt ?? DateTime.UtcNow,
                PreviousScore = prevScore,
                PreviousEvaluationSummary = prevSummary
            };
        }

        /// <summary>
        /// POST /api/student/progress/apply-evaluation
        /// Delivers AI evaluation results. Does NOT modify Student entities directly.
        /// In-process fallback: updates StudentSubmission fields via a fresh ObjectSpace.
        /// </summary>
        public async Task<bool> ApplyEvaluationAsync(ApplyEvaluationPayload payload)
        {
            if (!string.IsNullOrWhiteSpace(_baseUrl))
            {
                try
                {
                    var url = $"{_baseUrl.TrimEnd('/')}/api/student/progress/apply-evaluation";
                    var body = new StringContent(
                        JsonSerializer.Serialize(payload),
                        Encoding.UTF8, "application/json");
                    var response = await _http.PostAsync(url, body);
                    return response.IsSuccessStatusCode;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[StudentApiClient] push-back HTTP failed, falling back: {ex.Message}");
                }
            }

            // In-process fallback: write results to StudentSubmission
            return ApplyInProcess(payload);
        }

        private bool ApplyInProcess(ApplyEvaluationPayload payload)
        {
            try
            {
                using var os = _osProvider.CreateObjectSpace();
                var sub = os.GetObjectByKey<StudentSubmission>(payload.StudentSubmissionId);
                if (sub == null) return false;

                var r = payload.Result;
                sub.TotalScore = r.Score;
                sub.AiFeedback = FormatFeedback(r);
                sub.CompetencyAnalysis = FormatCompetency(r);
                sub.Status = SubmissionStatus.Graded;
                sub.GradedAt = payload.EvaluatedAt;

                os.CommitChanges();
                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[StudentApiClient] ApplyInProcess error: {ex.Message}");
                return false;
            }
        }

        private static string FormatFeedback(EvaluationResultDto r)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"## Điểm: {r.Score:F1}/10\n");
            sb.AppendLine($"### 💬 Nhận xét\n{r.Feedback}\n");
            sb.AppendLine($"### ✅ Điểm mạnh\n{r.Strengths}\n");
            sb.AppendLine($"### ⚠️ Điểm yếu\n{r.Weaknesses}\n");
            sb.AppendLine($"### 💡 Khuyến nghị\n{r.Recommendation}");
            if (r.CriterionScores?.Count > 0)
            {
                sb.AppendLine("\n### 📊 Điểm từng tiêu chí");
                foreach (var c in r.CriterionScores)
                    sb.AppendLine($"- **{c.Name}**: {c.Score:F1}");
            }
            return sb.ToString();
        }

        private static string FormatCompetency(EvaluationResultDto r)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"### ProgressDelta: {(r.ProgressDelta >= 0 ? "+" : "")}{r.ProgressDelta:F1}");
            sb.AppendLine(r.RiskFlag ? "⚠️ **Cờ rủi ro: CÓ** — sinh viên có thể cần hỗ trợ thêm." : "✔ Không có cờ rủi ro.");
            if (r.CLOAchievement?.Count > 0)
            {
                sb.AppendLine("\n### Kết quả CLO");
                foreach (var clo in r.CLOAchievement)
                    sb.AppendLine($"- {clo.CLO}: {(clo.Achieved ? "✅ Đạt" : "❌ Chưa đạt")}");
            }
            return sb.ToString();
        }
    }
}
