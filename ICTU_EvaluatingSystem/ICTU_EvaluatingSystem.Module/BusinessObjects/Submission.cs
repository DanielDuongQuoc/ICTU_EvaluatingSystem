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
    [DefaultProperty(nameof(StudentName))]
    [ImageName("BO_Contact")]
    public class Submission : IXafEntityObject
    {
        [Key]
        [Browsable(false)]
        public virtual Guid Id { get; set; }

        /// <summary>
        /// The student who made this submission. Links to the Student entity.
        /// </summary>
        [RuleRequiredField("Submission.Student.Required", DefaultContexts.Save, "Student is required")]
        public virtual Student Student { get; set; }

        /// <summary>
        /// Read-only display property for student name.
        /// </summary>
        [VisibleInListView(true)]
        [VisibleInDetailView(false)]
        public string StudentName => Student?.FullName ?? string.Empty;

        /// <summary>
        /// The student's answer / assignment content.
        /// </summary>
        [FieldSize(FieldSizeAttribute.Unlimited)]
        [EditorAlias(EditorAliases.HtmlPropertyEditor)]
        public virtual string Content { get; set; } = string.Empty;

        /// <summary>
        /// AI-generated score (0 - 100).
        /// </summary>
        public virtual float Score { get; set; }

        /// <summary>
        /// AI-generated feedback in Markdown format.
        /// </summary>
        [FieldSize(FieldSizeAttribute.Unlimited)]
        [EditorAlias(EditorAliases.HtmlPropertyEditor)]
        public virtual string Feedback { get; set; } = string.Empty;

        /// <summary>
        /// The assignment this submission belongs to.
        /// </summary>
        [RuleRequiredField("Submission.Assignment.Required", DefaultContexts.Save, "Assignment is required")]
        public virtual Assignment Assignment { get; set; }

        public virtual DateTime SubmittedAt { get; set; }

        public virtual DateTime? GradedAt { get; set; }

        // IXafEntityObject implementation
        public void OnCreated()
        {
            Id = Guid.NewGuid();
            SubmittedAt = DateTime.UtcNow;
        }

        public void OnLoaded() { }
        public void OnSaving() { }
    }
}
