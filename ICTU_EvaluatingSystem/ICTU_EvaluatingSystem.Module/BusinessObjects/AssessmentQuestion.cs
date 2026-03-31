using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using DevExpress.ExpressApp;
using DevExpress.Persistent.Base;
using DevExpress.Persistent.Validation;

namespace ICTU_EvaluatingSystem.Module.BusinessObjects
{
    /// <summary>
    /// Join table between Assessment and QuestionBank.
    /// Links a specific question to an assessment with an order number.
    /// </summary>
    [DefaultProperty(nameof(DisplayName))]
    [ImageName("BO_Transition")]
    public class AssessmentQuestion : IXafEntityObject
    {
        [Key]
        [Browsable(false)]
        public virtual Guid Id { get; set; }

        /// <summary>
        /// The assessment this question belongs to.
        /// </summary>
        [RuleRequiredField("AQ.Assessment.Required", DefaultContexts.Save, "Assessment is required")]
        public virtual Assessment Assessment { get; set; }

        /// <summary>
        /// The question from the bank.
        /// </summary>
        [RuleRequiredField("AQ.Question.Required", DefaultContexts.Save, "Question is required")]
        public virtual QuestionBank Question { get; set; }

        /// <summary>
        /// Order/sequence of this question in the assessment.
        /// </summary>
        public virtual int QuestionOrder { get; set; }

        /// <summary>
        /// Score weight for this question in the assessment (default from QuestionBank.MaxScore).
        /// </summary>
        public virtual float ScoreWeight { get; set; } = 2.0f;

        /// <summary>
        /// Display name for list views.
        /// </summary>
        [VisibleInListView(true)]
        public string DisplayName => $"Q{QuestionOrder}: {Question?.Topic ?? "N/A"}";

        public void OnCreated()
        {
            Id = Guid.NewGuid();
        }

        public void OnLoaded() { }
        public void OnSaving() { }
    }
}
