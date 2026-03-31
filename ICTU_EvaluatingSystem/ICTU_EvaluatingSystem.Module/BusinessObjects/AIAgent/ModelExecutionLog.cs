using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.DC;
using DevExpress.ExpressApp.Editors;
using DevExpress.Persistent.Base;

namespace ICTU_EvaluatingSystem.Module.BusinessObjects.AIAgent
{
    /// <summary>
    /// Logs every call made to the Groq model: latency, token usage, model name,
    /// and the raw prompt/response for debugging and cost tracking.
    /// </summary>
    [DefaultProperty(nameof(ModelName))]
    public class ModelExecutionLog : IXafEntityObject
    {
        [Key]
        [Browsable(false)]
        public virtual Guid Id { get; set; }

        public virtual EvaluationJob Job { get; set; }

        [MaxLength(100)]
        public virtual string ModelName { get; set; } = string.Empty;

        public virtual DateTime CalledAt { get; set; }

        /// <summary>Round-trip latency in milliseconds</summary>
        public virtual long LatencyMs { get; set; }

        public virtual int PromptTokens { get; set; }
        public virtual int CompletionTokens { get; set; }
        public virtual int TotalTokens { get; set; }

        /// <summary>Whether the call succeeded</summary>
        public virtual bool Success { get; set; }

        [MaxLength(500)]
        public virtual string ErrorSummary { get; set; } = string.Empty;

        /// <summary>Full prompt sent to model (truncated if very large)</summary>
        [FieldSize(FieldSizeAttribute.Unlimited)]
        public virtual string PromptSnapshot { get; set; } = string.Empty;

        /// <summary>Raw model response text</summary>
        [FieldSize(FieldSizeAttribute.Unlimited)]
        public virtual string ResponseSnapshot { get; set; } = string.Empty;

        public void OnCreated()
        {
            Id = Guid.NewGuid();
            CalledAt = DateTime.UtcNow;
        }

        public void OnLoaded() { }
        public void OnSaving() { }
    }
}
