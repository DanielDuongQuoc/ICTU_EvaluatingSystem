using System.Collections.ObjectModel;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.DC;
using DevExpress.ExpressApp.Editors;
using DevExpress.Persistent.Base;

namespace ICTU_EvaluatingSystem.Module.BusinessObjects.AIAgent
{
    /// <summary>
    /// Tracks a single AI evaluation request lifecycle: Pending → Running → Completed | Failed.
    /// The AI never modifies Student/Teacher data directly — it writes results here,
    /// then an out-of-band call pushes results to the Student module.
    /// </summary>
    [DefaultClassOptions]
    [DefaultProperty(nameof(DisplayName))]
    [ImageName("BO_Audit_ChangeHistory")]
    [NavigationItem("AI Agent")]
    [System.ComponentModel.DisplayName("Evaluation Job")]
    public class EvaluationJob : IXafEntityObject
    {
        [Key]
        [Browsable(false)]
        public virtual Guid Id { get; set; }

        // ── Source References (read-only snapshot; AI does not traverse live entities) ──
        /// <summary>Snapshot of the AssessmentId at job creation time</summary>
        public virtual Guid AssessmentId { get; set; }

        /// <summary>Snapshot of the StudentSubmissionId at job creation time</summary>
        public virtual Guid StudentSubmissionId { get; set; }

        /// <summary>Student identifier for result routing</summary>
        public virtual Guid StudentId { get; set; }

        // ── Lifecycle ─────────────────────────────────────────────────────
        public virtual EvaluationJobStatus Status { get; set; } = EvaluationJobStatus.Pending;

        public virtual DateTime CreatedAt { get; set; }
        public virtual DateTime? StartedAt { get; set; }
        public virtual DateTime? CompletedAt { get; set; }

        /// <summary>Error message if Status == Failed</summary>
        [FieldSize(FieldSizeAttribute.Unlimited)]
        public virtual string ErrorMessage { get; set; } = string.Empty;

        // ── Result (populated by AI Engine upon completion) ───────────────
        public virtual float Score { get; set; }
        public virtual float ProgressDelta { get; set; }
        public virtual bool RiskFlag { get; set; }

        [FieldSize(FieldSizeAttribute.Unlimited)]
        public virtual string Feedback { get; set; } = string.Empty;

        [FieldSize(FieldSizeAttribute.Unlimited)]
        public virtual string Strengths { get; set; } = string.Empty;

        [FieldSize(FieldSizeAttribute.Unlimited)]
        public virtual string Weaknesses { get; set; } = string.Empty;

        [FieldSize(FieldSizeAttribute.Unlimited)]
        public virtual string Recommendation { get; set; } = string.Empty;

        /// <summary>Full AI response JSON for audit trail</summary>
        [FieldSize(FieldSizeAttribute.Unlimited)]
        public virtual string RawResultJson { get; set; } = string.Empty;

        // ── Navigation ────────────────────────────────────────────────────
        [Aggregated]
        public virtual IList<EvaluationContextSnapshot> ContextSnapshots { get; set; }
            = new ObservableCollection<EvaluationContextSnapshot>();

        [Aggregated]
        public virtual IList<ModelExecutionLog> ExecutionLogs { get; set; }
            = new ObservableCollection<ModelExecutionLog>();

        // ── Display ───────────────────────────────────────────────────────
        [VisibleInListView(true)]
        public string DisplayName => $"Job {Id.ToString()[..8]} | Sub:{StudentSubmissionId.ToString()[..8]}";

        [VisibleInListView(true)]
        public string StatusLabel => Status switch
        {
            EvaluationJobStatus.Running    => "⚙️ Đang chạy",
            EvaluationJobStatus.Completed  => $"✅ Hoàn thành ({Score:F1}đ)",
            EvaluationJobStatus.Failed     => "❌ Lỗi",
            _                              => "⏳ Chờ"
        };

        [VisibleInListView(true)]
        public string RiskLabel => RiskFlag ? "⚠️ Rủi ro" : "✔ Bình thường";

        public void OnCreated()
        {
            Id = Guid.NewGuid();
            CreatedAt = DateTime.UtcNow;
            Status = EvaluationJobStatus.Pending;
        }

        public void OnLoaded() { }
        public void OnSaving() { }
    }

    public enum EvaluationJobStatus
    {
        Pending   = 0,
        Running   = 1,
        Completed = 2,
        Failed    = 3
    }
}
