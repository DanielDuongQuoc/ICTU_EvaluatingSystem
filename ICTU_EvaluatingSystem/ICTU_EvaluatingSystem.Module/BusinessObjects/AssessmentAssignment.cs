using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Collections.ObjectModel;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.DC;
using DevExpress.ExpressApp.Editors;
using DevExpress.Persistent.Base;
using DevExpress.Persistent.Validation;

namespace ICTU_EvaluatingSystem.Module.BusinessObjects
{
    /// <summary>
    /// Bảng phát bài: Một đề kiểm tra được phát cho một lớp học cụ thể.
    /// </summary>
    [DefaultClassOptions]
    [DefaultProperty(nameof(DisplayName))]
    [ImageName("BO_Scheduler")]
    [NavigationItem("Phát bài")]
    [System.ComponentModel.DisplayName("Phát bài kiểm tra")]
    public class AssessmentAssignment : IXafEntityObject
    {
        [Key]
        [Browsable(false)]
        public virtual Guid Id { get; set; }

        [RuleRequiredField("AA.Assessment.Required", DefaultContexts.Save, "Đề kiểm tra là bắt buộc")]
        public virtual Assessment Assessment { get; set; }

        [RuleRequiredField("AA.ClassRoom.Required", DefaultContexts.Save, "Lớp học là bắt buộc")]
        public virtual ClassRoom ClassRoom { get; set; }

        public virtual DateTime AssignedAt { get; set; }

        /// <summary>Hạn nộp bài</summary>
        public virtual DateTime? DueDate { get; set; }

        [FieldSize(FieldSizeAttribute.Unlimited)]
        public virtual string Instructions { get; set; } = string.Empty;

        /// <summary>Submissions của sinh viên trong lần phát bài này</summary>
        public virtual IList<StudentSubmission> StudentSubmissions { get; set; } = new ObservableCollection<StudentSubmission>();

        [VisibleInListView(true)]
        public string DisplayName => $"{Assessment?.Title ?? "N/A"} → {ClassRoom?.Name ?? "N/A"}";

        [VisibleInListView(true)]
        public string DueDateLabel => DueDate.HasValue ? DueDate.Value.ToString("dd/MM/yyyy HH:mm") + " (UTC)" : "Không giới hạn";

        public void OnCreated()
        {
            Id = Guid.NewGuid();
            AssignedAt = DateTime.UtcNow;
        }

        public void OnLoaded() { }
        public void OnSaving() { }
    }
}
