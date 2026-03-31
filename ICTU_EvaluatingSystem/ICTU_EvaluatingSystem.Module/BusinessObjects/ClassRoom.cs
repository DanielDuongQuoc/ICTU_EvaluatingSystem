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
    /// Represents a class within a cohort (e.g., Class A, Class B).
    /// Named "ClassRoom" to avoid conflict with C# keyword "class".
    /// </summary>
    [DefaultClassOptions]
    [DefaultProperty(nameof(Name))]
    [ImageName("BO_Department")]
    [NavigationItem("Student Management")]
    [System.ComponentModel.DisplayName("Class")]
    public class ClassRoom : IXafEntityObject
    {
        [Key]
        [Browsable(false)]
        public virtual Guid Id { get; set; }

        /// <summary>
        /// Class name, e.g., "CNTT1", "CNTT2", "KTPM-01".
        /// </summary>
        [MaxLength(100)]
        [RuleRequiredField("ClassRoom.Name.Required", DefaultContexts.Save, "Class name is required")]
        public virtual string Name { get; set; } = string.Empty;

        /// <summary>
        /// Class code for identification.
        /// </summary>
        [MaxLength(20)]
        public virtual string ClassCode { get; set; } = string.Empty;

        /// <summary>
        /// The cohort this class belongs to.
        /// </summary>
        [RuleRequiredField("ClassRoom.Cohort.Required", DefaultContexts.Save, "Cohort is required")]
        public virtual Cohort Cohort { get; set; }

        [FieldSize(FieldSizeAttribute.Unlimited)]
        public virtual string Description { get; set; } = string.Empty;

        public virtual DateTime CreatedAt { get; set; }

        /// <summary>
        /// Students within this class.
        /// </summary>
        [Aggregated]
        public virtual IList<Student> Students { get; set; } = new ObservableCollection<Student>();

        public void OnCreated()
        {
            Id = Guid.NewGuid();
            CreatedAt = DateTime.UtcNow;
        }

        public void OnLoaded() { }
        public void OnSaving() { }
    }
}
