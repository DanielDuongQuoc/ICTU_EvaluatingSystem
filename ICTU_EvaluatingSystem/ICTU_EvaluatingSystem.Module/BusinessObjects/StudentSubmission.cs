using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.DC;
using DevExpress.ExpressApp.Editors;
using DevExpress.Persistent.Base;
using DevExpress.Persistent.Validation;

namespace ICTU_EvaluatingSystem.Module.BusinessObjects
{
    [DefaultClassOptions]
    [DefaultProperty(nameof(DisplayName))]
    [ImageName("BO_Resume")]
    [NavigationItem("Chấm bài & Duyệt")]
    [System.ComponentModel.DisplayName("Bài nộp sinh viên")]
    public class StudentSubmission : IXafEntityObject
    {
        [Key]
        [Browsable(false)]
        public virtual Guid Id { get; set; }

        [RuleRequiredField("SS.Student.Required", DefaultContexts.Save, "Sinh viên là bắt buộc")]
        public virtual Student Student { get; set; }

        [RuleRequiredField("SS.Assessment.Required", DefaultContexts.Save, "Đề kiểm tra là bắt buộc")]
        public virtual Assessment Assessment { get; set; }

        /// <summary>Lần phát bài (để biết bài nộp thuộc lần phát nào)</summary>
        public virtual AssessmentAssignment AssessmentAssignment { get; set; }

        /// <summary>Câu trả lời (tự luận)</summary>
        [FieldSize(FieldSizeAttribute.Unlimited)]
        [EditorAlias(EditorAliases.HtmlPropertyEditor)]
        public virtual string AnswerContent { get; set; } = string.Empty;

        /// <summary>Câu trả lời trắc nghiệm dạng JSON: {"Q1":"A","Q2":"C",...}</summary>
        [FieldSize(FieldSizeAttribute.Unlimited)]
        public virtual string AnswersJson { get; set; } = string.Empty;

        public virtual SubmissionStatus Status { get; set; } = SubmissionStatus.Pending;

        // ── Điểm AI ─────────────────────────────────────────────────────
        public virtual float TotalScore { get; set; }

        [FieldSize(FieldSizeAttribute.Unlimited)]
        [EditorAlias(EditorAliases.HtmlPropertyEditor)]
        public virtual string AiFeedback { get; set; } = string.Empty;

        [FieldSize(FieldSizeAttribute.Unlimited)]
        [EditorAlias(EditorAliases.HtmlPropertyEditor)]
        public virtual string CompetencyAnalysis { get; set; } = string.Empty;

        // ── Điểm giảng viên duyệt ───────────────────────────────────────
        /// <summary>Điểm giảng viên ghi đè (null = dùng điểm AI)</summary>
        public virtual float? TeacherScore { get; set; }

        [FieldSize(FieldSizeAttribute.Unlimited)]
        public virtual string TeacherComment { get; set; } = string.Empty;

        /// <summary>Điểm cuối: ưu tiên TeacherScore nếu có, else TotalScore</summary>
        [VisibleInListView(true)]
        public float FinalScore => TeacherScore.HasValue ? TeacherScore.Value : TotalScore;

        public virtual DateTime CreatedAt { get; set; }
        public virtual DateTime? SubmittedAt { get; set; }
        public virtual DateTime? GradedAt { get; set; }

        [VisibleInListView(true)]
        public string DisplayName => $"{Student?.FullName ?? "N/A"} — {Assessment?.Title ?? "N/A"}";

        [VisibleInListView(true)]
        public string StatusLabel => Status switch
        {
            SubmissionStatus.Submitted => "📩 Đã nộp",
            SubmissionStatus.Graded => "✅ Đã chấm",
            _ => "⏳ Chờ nộp"
        };

        public void OnCreated()
        {
            Id = Guid.NewGuid();
            CreatedAt = DateTime.UtcNow;
            Status = SubmissionStatus.Pending;
        }

        public void OnLoaded() { }
        public void OnSaving() { }
    }

    public enum SubmissionStatus
    {
        Pending = 0,
        Submitted = 1,
        Graded = 2
    }
}
