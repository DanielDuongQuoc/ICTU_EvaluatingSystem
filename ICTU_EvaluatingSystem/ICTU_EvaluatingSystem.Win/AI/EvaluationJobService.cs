using System.Text.Json;
using DevExpress.ExpressApp;
using ICTU_EvaluatingSystem.Module.AIAgent.Contracts;
using ICTU_EvaluatingSystem.Module.AIAgent.Services;
using ICTU_EvaluatingSystem.Module.BusinessObjects.AIAgent;

namespace ICTU_EvaluatingSystem.Win.AI
{
    /// <summary>
    /// Orchestrates the full async evaluation workflow (Workflow 8):
    ///
    /// TriggerEvaluation() [non-blocking]:
    ///   → Create EvaluationJob (Pending)
    ///   → Task.Run background evaluation
    ///     → Fetch context (TeacherApiClient)
    ///     → Fetch submission (StudentApiClient)
    ///     → Snapshot context (EvaluationContextSnapshot)
    ///     → Run AI Scorer (GroqEvaluationEngine)
    ///     → Log execution (ModelExecutionLog)
    ///     → Push results via StudentApiClient.ApplyEvaluationAsync()
    ///     → Update job Status → Completed | Failed
    ///
    /// AI NEVER modifies Student/Teacher entities directly.
    /// </summary>
    public class EvaluationJobService
    {
        private readonly IObjectSpaceProvider _osprovider;
        private readonly TeacherApiClient _teacherClient;
        private readonly StudentApiClient _studentClient;
        private readonly GroqEvaluationEngine _aiEngine;

        public EvaluationJobService(
            IObjectSpaceProvider osprovider,
            TeacherApiClient teacherClient,
            StudentApiClient studentClient,
            GroqEvaluationEngine aiEngine)
        {
            _osprovider    = osprovider;
            _teacherClient = teacherClient;
            _studentClient = studentClient;
            _aiEngine      = aiEngine;
        }

        /// <summary>
        /// Equivalent of POST /api/ai/evaluations/run.
        /// Creates the job (Pending) synchronously, then fires background Task.
        /// Returns the new EvaluationJob ID immediately.
        /// </summary>
        public Guid TriggerEvaluation(Guid assessmentId, Guid submissionId, Guid studentId)
        {
            using var os = _osprovider.CreateObjectSpace();
            var job = os.CreateObject<EvaluationJob>();
            job.AssessmentId        = assessmentId;
            job.StudentSubmissionId = submissionId;
            job.StudentId           = studentId;
            job.Status              = EvaluationJobStatus.Pending;
            os.CommitChanges();

            var jobId = job.Id;
            _ = Task.Run(async () => await ExecuteJobAsync(jobId));
            return jobId;
        }

        private async Task ExecuteJobAsync(Guid jobId)
        {
            // Each phase uses its own ObjectSpace for EF thread safety
            using var os = _osprovider.CreateObjectSpace();
            var job = os.GetObjectByKey<EvaluationJob>(jobId);
            if (job == null) return;

            try
            {
                // ── Mark Running ──────────────────────────────────────────
                job.Status    = EvaluationJobStatus.Running;
                job.StartedAt = DateTime.UtcNow;
                os.CommitChanges();

                // ── 1. GET /api/teacher/assessments/{id}/context ──────────
                var context = await _teacherClient.GetAssessmentContextAsync(job.AssessmentId);

                // ── 2. GET /api/student/submissions/{id} ──────────────────
                var submission = await _studentClient.GetSubmissionAsync(job.StudentSubmissionId);

                // ── 3. Snapshot context for audit trail ───────────────────
                SnapshotContext(os, job, context);

                // ── 4. Run Groq AI Evaluation ─────────────────────────────
                var (result, executionLog) = await _aiEngine.EvaluateAsync(context, submission, job);
                executionLog.Job = job;
                job.ExecutionLogs.Add(executionLog);

                // ── 5. Write results to EvaluationJob ────────────────────
                job.Score          = result.Score;
                job.ProgressDelta  = result.ProgressDelta;
                job.RiskFlag       = result.RiskFlag;
                job.Feedback       = result.Feedback;
                job.Strengths      = result.Strengths;
                job.Weaknesses     = result.Weaknesses;
                job.Recommendation = result.Recommendation;
                job.RawResultJson  = JsonSerializer.Serialize(result);
                job.Status         = EvaluationJobStatus.Completed;
                job.CompletedAt    = DateTime.UtcNow;
                os.CommitChanges();

                // ── 6. POST /api/student/progress/apply-evaluation ────────
                // AI does NOT modify Student entities directly — goes through client
                var payload = new ApplyEvaluationPayload
                {
                    EvaluationJobId      = jobId,
                    StudentSubmissionId  = job.StudentSubmissionId,
                    StudentId            = job.StudentId,
                    Result               = result,
                    EvaluatedAt          = DateTime.UtcNow
                };
                bool pushed = await _studentClient.ApplyEvaluationAsync(payload);
                if (!pushed)
                    System.Diagnostics.Debug.WriteLine($"[EvaluationJob {jobId}] apply-evaluation push-back returned false.");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[EvaluationJob {jobId}] failed: {ex.Message}");

                using var errOs = _osprovider.CreateObjectSpace();
                var failedJob = errOs.GetObjectByKey<EvaluationJob>(jobId);
                if (failedJob != null)
                {
                    failedJob.Status       = EvaluationJobStatus.Failed;
                    failedJob.ErrorMessage = ex.Message;
                    failedJob.CompletedAt  = DateTime.UtcNow;
                    errOs.CommitChanges();
                }
            }
        }

        private static void SnapshotContext(IObjectSpace os, EvaluationJob job, AssessmentContextDto ctx)
        {
            void AddSnap(string type, string source, string text, byte[] bytes = null, string mime = "")
            {
                var s = os.CreateObject<EvaluationContextSnapshot>();
                s.Job = job; s.ContextType = type; s.SourceReference = source;
                s.ContentText = text; s.ContentBytes = bytes; s.MimeType = mime;
                job.ContextSnapshots.Add(s);
            }

            AddSnap("Rubric",    $"/api/teacher/assessments/{ctx.AssessmentId}/context#rubric",    ctx.CombinedRubric);
            AddSnap("AnswerKey", $"/api/teacher/assessments/{ctx.AssessmentId}/context#answerkey", ctx.CombinedAnswerKey);
            AddSnap("CLOMapping",$"/api/teacher/assessments/{ctx.AssessmentId}/context#clo",       string.Join(", ", ctx.CLOs));

            if (ctx.LearningMaterial?.Length > 0)
                AddSnap("LearningMaterial",
                    $"/api/teacher/assessments/{ctx.AssessmentId}/context#material",
                    $"[Binary: {ctx.LearningMaterial.Length} bytes, {ctx.LearningMaterialMimeType}]",
                    ctx.LearningMaterial, ctx.LearningMaterialMimeType);
        }
    }
}
