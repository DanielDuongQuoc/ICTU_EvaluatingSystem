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
    [ImageName("BO_List")]
    public class Assignment : IXafEntityObject
    {
        [Key]
        [Browsable(false)]
        public virtual Guid Id { get; set; }

        [MaxLength(255)]
        [RuleRequiredField("Assignment.Title.Required", DefaultContexts.Save, "Title is required")]
        public virtual string Title { get; set; } = string.Empty;

        [FieldSize(FieldSizeAttribute.Unlimited)]
        [EditorAlias(EditorAliases.HtmlPropertyEditor)]
        public virtual string Description { get; set; } = string.Empty;

        /// <summary>
        /// The rubric / answer key used by the AI to grade student submissions.
        /// </summary>
        [FieldSize(FieldSizeAttribute.Unlimited)]
        [EditorAlias(EditorAliases.HtmlPropertyEditor)]
        public virtual string Rubric { get; set; } = string.Empty;

        public virtual DateTime CreatedAt { get; set; }

        [Aggregated]
        public virtual IList<Submission> Submissions { get; set; } = new ObservableCollection<Submission>();

        // IXafEntityObject implementation
        public void OnCreated()
        {
            Id = Guid.NewGuid();
            CreatedAt = DateTime.UtcNow;
        }

        public void OnLoaded() { }
        public void OnSaving() { }
    }
}
