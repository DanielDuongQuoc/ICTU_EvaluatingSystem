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
    /// <summary>
    /// Represents a student with personal info, linked to a class and cohort.
    /// </summary>
    [DefaultClassOptions]
    [DefaultProperty(nameof(FullName))]
    [ImageName("BO_Person")]
    [NavigationItem("Student Management")]
    public class Student : IXafEntityObject
    {
        [Key]
        [Browsable(false)]
        public virtual Guid Id { get; set; }

        /// <summary>
        /// Student ID / code (e.g., "SV20001").
        /// </summary>
        [MaxLength(20)]
        [RuleRequiredField("Student.StudentCode.Required", DefaultContexts.Save, "Student code is required")]
        [RuleUniqueValue("Student.StudentCode.Unique", DefaultContexts.Save, "This student code already exists")]
        public virtual string StudentCode { get; set; } = string.Empty;

        /// <summary>
        /// Student's full name.
        /// </summary>
        [MaxLength(255)]
        [RuleRequiredField("Student.FullName.Required", DefaultContexts.Save, "Full name is required")]
        public virtual string FullName { get; set; } = string.Empty;

        /// <summary>
        /// Student's email address.
        /// </summary>
        [MaxLength(255)]
        [RuleRegularExpression("Student.Email.Valid", DefaultContexts.Save,
            @"^[^@\s]+@[^@\s]+\.[^@\s]+$", "Please enter a valid email address")]
        public virtual string Email { get; set; } = string.Empty;

        /// <summary>
        /// Student's phone number.
        /// </summary>
        [MaxLength(20)]
        public virtual string PhoneNumber { get; set; } = string.Empty;

        /// <summary>
        /// Date of birth.
        /// </summary>
        public virtual DateTime? DateOfBirth { get; set; }

        /// <summary>
        /// The class this student belongs to.
        /// </summary>
        [RuleRequiredField("Student.ClassRoom.Required", DefaultContexts.Save, "Class is required")]
        public virtual ClassRoom ClassRoom { get; set; }

        /// <summary>
        /// Submissions made by this student.
        /// </summary>
        public virtual IList<Submission> Submissions { get; set; } = new ObservableCollection<Submission>();

        public virtual DateTime CreatedAt { get; set; }

        /// <summary>
        /// Convenience read-only property showing cohort name via ClassRoom.
        /// </summary>
        [VisibleInListView(true)]
        [VisibleInDetailView(false)]
        public string CohortName => ClassRoom?.Cohort?.Name ?? string.Empty;

        /// <summary>
        /// Convenience read-only property showing class name.
        /// </summary>
        [VisibleInListView(true)]
        [VisibleInDetailView(false)]
        public string ClassName => ClassRoom?.Name ?? string.Empty;

        public void OnCreated()
        {
            Id = Guid.NewGuid();
            CreatedAt = DateTime.UtcNow;
        }

        public void OnLoaded() { }
        public void OnSaving() { }
    }
}
