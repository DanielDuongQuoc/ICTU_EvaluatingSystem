namespace ICTU_EvaluatingSystem.Module.AIAgent.Contracts
{
    // ── Teacher API response DTOs ─────────────────────────────────────────

    /// <summary>
    /// Response from GET /api/teacher/assessments/{id}/context
    /// Contains everything the AI needs to evaluate: rubrics, answer keys, CLOs, materials.
    /// </summary>
    public class AssessmentContextDto
    {
        public Guid AssessmentId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string TopicCriteria { get; set; } = string.Empty;
        public string ExamType { get; set; } = "Essay";
        public int DurationMinutes { get; set; }

        /// <summary>Combined rubric text from all questions</summary>
        public string CombinedRubric { get; set; } = string.Empty;

        /// <summary>Combined answer key text from all questions</summary>
        public string CombinedAnswerKey { get; set; } = string.Empty;

        /// <summary>CLO list the assessment maps to (e.g. ["CLO1","CLO2"])</summary>
        public List<string> CLOs { get; set; } = new();

        /// <summary>Questions with their individual rubrics</summary>
        public List<QuestionContextDto> Questions { get; set; } = new();

        /// <summary>Binary learning material (PDF/Word) referenced by the Subject</summary>
        public byte[] LearningMaterial { get; set; }

        /// <summary>MIME type of the learning material</summary>
        public string LearningMaterialMimeType { get; set; } = "application/pdf";
    }

    public class QuestionContextDto
    {
        public int Order { get; set; }
        public string Content { get; set; } = string.Empty;
        public string Rubric { get; set; } = string.Empty;
        public string AnswerKey { get; set; } = string.Empty;
        public string CLO { get; set; } = string.Empty;
        public string QuestionType { get; set; } = "Essay";
        public float MaxScore { get; set; }
        public string CorrectAnswer { get; set; } = string.Empty; // For MC
    }

    // ── Student API response DTOs ─────────────────────────────────────────

    /// <summary>
    /// Response from GET /api/student/submissions/{id}
    /// Contains student's answers and attempt metadata.
    /// </summary>
    public class StudentSubmissionDto
    {
        public Guid SubmissionId { get; set; }
        public Guid StudentId { get; set; }
        public string StudentName { get; set; } = string.Empty;
        public string StudentCode { get; set; } = string.Empty;
        public Guid AssessmentId { get; set; }

        /// <summary>Essay answer content</summary>
        public string AnswerContent { get; set; } = string.Empty;

        /// <summary>MC answers as JSON: {"questionOrder": "A", ...}</summary>
        public string AnswersJson { get; set; } = string.Empty;

        public DateTime SubmittedAt { get; set; }

        /// <summary>Previous evaluation score for ProgressDelta calculation</summary>
        public float? PreviousScore { get; set; }

        /// <summary>Previous competency summary for comparison</summary>
        public string PreviousEvaluationSummary { get; set; } = string.Empty;
    }

    // ── AI Result DTOs ────────────────────────────────────────────────────

    /// <summary>
    /// Structured output from the AI Scorer — enforces the required JSON schema.
    /// </summary>
    public class EvaluationResultDto
    {
        public float Score { get; set; }
        public List<CriterionScore> CriterionScores { get; set; } = new();
        public List<CloAchievement> CLOAchievement { get; set; } = new();
        public string Feedback { get; set; } = string.Empty;
        public string Strengths { get; set; } = string.Empty;
        public string Weaknesses { get; set; } = string.Empty;
        public string Recommendation { get; set; } = string.Empty;
        public bool RiskFlag { get; set; }
        public float ProgressDelta { get; set; }
    }

    public class CriterionScore
    {
        public string Name { get; set; } = string.Empty;
        public float Score { get; set; }
    }

    public class CloAchievement
    {
        public string CLO { get; set; } = string.Empty;
        public bool Achieved { get; set; }
    }

    // ── Push-back DTOs ────────────────────────────────────────────────────

    /// <summary>
    /// Payload sent back to POST /api/student/progress/apply-evaluation
    /// AI writes here; the Student module interprets and applies.
    /// </summary>
    public class ApplyEvaluationPayload
    {
        public Guid EvaluationJobId { get; set; }
        public Guid StudentSubmissionId { get; set; }
        public Guid StudentId { get; set; }
        public EvaluationResultDto Result { get; set; } = new();
        public DateTime EvaluatedAt { get; set; }
    }
}
