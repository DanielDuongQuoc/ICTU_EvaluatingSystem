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
    /// Represents a student cohort (e.g., Cohort 20, Cohort 21).
    /// Top-level grouping for student management.
    /// </summary>
    [DefaultClassOptions]
    [DefaultProperty(nameof(Name))]
    [ImageName("BO_Organization")]
    [NavigationItem("Student Management")]
    public class Cohort : IXafEntityObject
    {
        [Key]
        [Browsable(false)]
        public virtual Guid Id { get; set; }

        /// <summary>
        /// Cohort name, e.g., "Cohort 20", "Cohort 21".
        /// </summary>
        [MaxLength(100)]
        [RuleRequiredField("Cohort.Name.Required", DefaultContexts.Save, "Cohort name is required")]
        [RuleUniqueValue("Cohort.Name.Unique", DefaultContexts.Save, "A cohort with this name already exists")]
        public virtual string Name { get; set; } = string.Empty;

        /// <summary>
        /// Academic year or intake year for this cohort.
        /// </summary>
        [MaxLength(20)]
        public virtual string AcademicYear { get; set; } = string.Empty;

        [FieldSize(FieldSizeAttribute.Unlimited)]
        public virtual string Description { get; set; } = string.Empty;

        public virtual DateTime CreatedAt { get; set; }

        /// <summary>
        /// Classes within this cohort.
        /// </summary>
        [Aggregated]
        public virtual IList<ClassRoom> ClassRooms { get; set; } = new ObservableCollection<ClassRoom>();

        public void OnCreated()
        {
            Id = Guid.NewGuid();
            CreatedAt = DateTime.UtcNow;
        }

        public void OnLoaded() { }
        public void OnSaving() { }
    }
}
