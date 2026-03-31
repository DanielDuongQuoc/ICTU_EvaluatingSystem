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
    [DefaultProperty(nameof(Title))]
    [ImageName("BO_Task")]
    [NavigationItem("Tạo & Quản lý đề")]
    [System.ComponentModel.DisplayName("Đề kiểm tra")]
    public class Assessment : IXafEntityObject
    {
        [Key]
        [Browsable(false)]
        public virtual Guid Id { get; set; }

        /// <summary>Học phần mà đề thuộc về</summary>
        public virtual Subject Subject { get; set; }

        [MaxLength(500)]
        [RuleRequiredField("Assessment.Title.Required", DefaultContexts.Save, "Tiêu đề đề thi là bắt buộc")]
        public virtual string Title { get; set; } = string.Empty;

        /// <summary>Dạng đề: Tự luận / Trắc nghiệm / Hỗn hợp</summary>
        public virtual ExamType ExamType { get; set; } = ExamType.Essay;

        /// <summary>Thời gian làm bài (phút)</summary>
        public virtual int DurationMinutes { get; set; } = 60;

        /// <summary>Tiêu chí AI dùng để sinh câu hỏi</summary>
        [FieldSize(FieldSizeAttribute.Unlimited)]
        public virtual string TopicCriteria { get; set; } = string.Empty;

        [FieldSize(FieldSizeAttribute.Unlimited)]
        public virtual string Description { get; set; } = string.Empty;

        /// <summary>Trạng thái đề: Nháp / Đã phát / Đã đóng</summary>
        public virtual AssessmentStatus Status { get; set; } = AssessmentStatus.Draft;

        public virtual DateTime? PublishedAt { get; set; }

        [VisibleInListView(true)]
        public int QuestionCount => AssessmentQuestions?.Count ?? 0;

        [VisibleInListView(true)]
        public string StatusLabel => Status switch
        {
            AssessmentStatus.Published => "📤 Đã phát",
            AssessmentStatus.Closed => "🔒 Đã đóng",
            _ => "📝 Nháp"
        };

        public virtual DateTime CreatedAt { get; set; }

        [Aggregated]
        public virtual IList<AssessmentQuestion> AssessmentQuestions { get; set; } = new ObservableCollection<AssessmentQuestion>();

        public virtual IList<StudentSubmission> StudentSubmissions { get; set; } = new ObservableCollection<StudentSubmission>();

        [Aggregated]
        public virtual IList<AssessmentAssignment> Assignments { get; set; } = new ObservableCollection<AssessmentAssignment>();

        public void OnCreated()
        {
            Id = Guid.NewGuid();
            CreatedAt = DateTime.UtcNow;
            Status = AssessmentStatus.Draft;
            DurationMinutes = 60;
        }

        public void OnLoaded() { }
        public void OnSaving() { }
    }

    public enum ExamType
    {
        Essay = 0,
        MultipleChoice = 1,
        Mixed = 2
    }

    public enum AssessmentStatus
    {
        Draft = 0,
        Published = 1,
        Closed = 2
    }
}
