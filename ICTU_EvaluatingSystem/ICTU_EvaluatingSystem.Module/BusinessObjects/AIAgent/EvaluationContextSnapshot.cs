using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.DC;
using DevExpress.ExpressApp.Editors;
using DevExpress.Persistent.Base;

namespace ICTU_EvaluatingSystem.Module.BusinessObjects.AIAgent
{
    /// <summary>
    /// Immutable snapshot of the RAG context (rubric, answer key, CLOs, learning material reference)
    /// used for a specific EvaluationJob. Provides full audit trail of what context the AI saw.
    /// </summary>
    [DefaultProperty(nameof(ContextType))]
    public class EvaluationContextSnapshot : IXafEntityObject
    {
        [Key]
        [Browsable(false)]
        public virtual Guid Id { get; set; }

        public virtual EvaluationJob Job { get; set; }

        /// <summary>Type of context: Rubric | AnswerKey | LearningMaterial | CLOMapping | PreviousSummary</summary>
        [MaxLength(50)]
        public virtual string ContextType { get; set; } = string.Empty;

        /// <summary>Source URL or identifier (e.g., /api/teacher/assessments/{id}/context)</summary>
        [MaxLength(500)]
        public virtual string SourceReference { get; set; } = string.Empty;

        /// <summary>Text content of the context (rubric text, answer key text, CLO list)</summary>
        [FieldSize(FieldSizeAttribute.Unlimited)]
        public virtual string ContentText { get; set; } = string.Empty;

        /// <summary>
        /// Binary RAG material (PDF/Word bytes). Stored here so the AI engine can
        /// pass it directly to Groq as an inline document without re-fetching.
        /// </summary>
        public virtual byte[] ContentBytes { get; set; }

        /// <summary>MIME type for binary content (application/pdf, application/msword, etc.)</summary>
        [MaxLength(100)]
        public virtual string MimeType { get; set; } = string.Empty;

        public virtual DateTime SnapshotAt { get; set; }

        public void OnCreated()
        {
            Id = Guid.NewGuid();
            SnapshotAt = DateTime.UtcNow;
        }

        public void OnLoaded() { }
        public void OnSaving() { }
    }
}
