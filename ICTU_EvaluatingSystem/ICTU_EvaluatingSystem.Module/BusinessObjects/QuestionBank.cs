using System.Collections.ObjectModel;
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
    [ImageName("BO_Audit_ChangeHistory")]
    [NavigationItem("Ngân hàng câu hỏi")]
    [System.ComponentModel.DisplayName("Ngân hàng câu hỏi")]
    public class QuestionBank : IXafEntityObject
    {
        [Key]
        [Browsable(false)]
        public virtual Guid Id { get; set; }

        /// <summary>Học phần chủ quản câu hỏi này</summary>
        public virtual Subject Subject { get; set; }

        /// <summary>Chủ đề/topic câu hỏi (VD: OOP, Data Structures)</summary>
        [MaxLength(255)]
        [RuleRequiredField("QB.Topic.Required", DefaultContexts.Save, "Chủ đề là bắt buộc")]
        public virtual string Topic { get; set; } = string.Empty;

        /// <summary>Chuẩn đầu ra (VD: CLO1, CLO2)</summary>
        [MaxLength(100)]
        public virtual string CLO { get; set; } = string.Empty;

        /// <summary>Dạng câu hỏi: Tự luận hay Trắc nghiệm</summary>
        public virtual QuestionType QuestionType { get; set; } = QuestionType.Essay;

        /// <summary>Trạng thái: Nháp hay Đã duyệt</summary>
        public virtual QuestionStatus Status { get; set; } = QuestionStatus.Draft;

        /// <summary>Nội dung câu hỏi</summary>
        [FieldSize(FieldSizeAttribute.Unlimited)]
        [RuleRequiredField("QB.Content.Required", DefaultContexts.Save, "Nội dung câu hỏi là bắt buộc")]
        public virtual string Content { get; set; } = string.Empty;

        /// <summary>Đáp án/Rubric chấm điểm (cho tự luận)</summary>
        [FieldSize(FieldSizeAttribute.Unlimited)]
        public virtual string Rubric { get; set; } = string.Empty;

        // ── Trắc nghiệm: 4 lựa chọn ────────────────────────────────────
        [MaxLength(500)]
        public virtual string ChoiceA { get; set; } = string.Empty;
        [MaxLength(500)]
        public virtual string ChoiceB { get; set; } = string.Empty;
        [MaxLength(500)]
        public virtual string ChoiceC { get; set; } = string.Empty;
        [MaxLength(500)]
        public virtual string ChoiceD { get; set; } = string.Empty;

        /// <summary>Đáp án đúng: A, B, C, hoặc D (cho trắc nghiệm)</summary>
        [MaxLength(1)]
        public virtual string CorrectAnswer { get; set; } = string.Empty;

        /// <summary>Độ khó: 1=Dễ, 2=Trung bình, 3=Khó</summary>
        public virtual int DifficultyLevel { get; set; } = 2;

        /// <summary>Điểm tối đa câu hỏi này</summary>
        public virtual float MaxScore { get; set; } = 2.0f;

        public virtual DateTime CreatedAt { get; set; }
        public virtual DateTime? ApprovedAt { get; set; }
        public virtual string ApprovedBy { get; set; } = string.Empty;

        public virtual IList<AssessmentQuestion> AssessmentQuestions { get; set; } = new ObservableCollection<AssessmentQuestion>();

        [VisibleInListView(true)]
        public string DisplayName => $"[{Subject?.SubjectCode ?? "N/A"}] {Content?.Substring(0, Math.Min(Content?.Length ?? 0, 60))}...";

        [VisibleInListView(true)]
        public string DifficultyLabel => DifficultyLevel switch { 1 => "Dễ", 3 => "Khó", _ => "Trung bình" };

        [VisibleInListView(true)]
        public string TypeLabel => QuestionType == QuestionType.MultipleChoice ? "Trắc nghiệm" : "Tự luận";

        [VisibleInListView(true)]
        public string StatusLabel => Status == QuestionStatus.Approved ? "✅ Đã duyệt" : "📝 Nháp";

        public void OnCreated()
        {
            Id = Guid.NewGuid();
            CreatedAt = DateTime.UtcNow;
            DifficultyLevel = 2;
            MaxScore = 2.0f;
            Status = QuestionStatus.Draft;
        }

        public void OnLoaded() { }
        public void OnSaving() { }
    }

    public enum QuestionType
    {
        Essay = 0,
        MultipleChoice = 1
    }

    public enum QuestionStatus
    {
        Draft = 0,
        Approved = 1
    }
}
