using System.Collections.ObjectModel;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using DevExpress.ExpressApp;
using DevExpress.Persistent.Base;
using DevExpress.Persistent.BaseImpl.EF;
using DevExpress.Persistent.Validation;

namespace ICTU_EvaluatingSystem.Module.BusinessObjects
{
    [DefaultClassOptions]
    [NavigationItem("Tài liệu học phần")]
    [DefaultProperty(nameof(Name))]
    [ImageName("BO_List")]
    [System.ComponentModel.DisplayName("Học phần")]
    public class Subject : IXafEntityObject
    {
        [Key]
        [Browsable(false)]
        public virtual Guid Id { get; set; }

        [MaxLength(50)]
        [RuleRequiredField("Subject.Code.Required", DefaultContexts.Save, "Mã học phần là bắt buộc")]
        public virtual string SubjectCode { get; set; } = string.Empty;

        [MaxLength(255)]
        [RuleRequiredField("Subject.Name.Required", DefaultContexts.Save, "Tên học phần là bắt buộc")]
        public virtual string Name { get; set; } = string.Empty;

        public virtual string Description { get; set; } = string.Empty;

        /// <summary>Số tín chỉ</summary>
        public virtual int Credits { get; set; } = 3;

        /// <summary>Trạng thái học phần</summary>
        public virtual SubjectStatus Status { get; set; } = SubjectStatus.Active;

        /// <summary>
        /// Tài liệu tham khảo PDF (tùy chọn - dùng để sinh câu hỏi bằng AI)
        /// </summary>
        [ExpandObjectMembers(ExpandObjectMembers.Never)]
        [FileTypeFilter("PDF Files", 1, "*.pdf")]
        public virtual FileData ReferenceDocument { get; set; }

        public virtual DateTime CreatedAt { get; set; }

        /// <summary>Ngân hàng câu hỏi của học phần này</summary>
        public virtual IList<QuestionBank> Questions { get; set; } = new ObservableCollection<QuestionBank>();

        /// <summary>Các đề kiểm tra của học phần này</summary>
        public virtual IList<Assessment> Assessments { get; set; } = new ObservableCollection<Assessment>();

        public void OnCreated()
        {
            Id = Guid.NewGuid();
            CreatedAt = DateTime.UtcNow;
            Status = SubjectStatus.Active;
        }

        public void OnLoaded() { }
        public void OnSaving() { }
    }

    public enum SubjectStatus
    {
        Active = 0,
        Inactive = 1
    }
}
