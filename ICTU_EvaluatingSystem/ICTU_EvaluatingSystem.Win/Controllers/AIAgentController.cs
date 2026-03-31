using System.Configuration;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Actions;
using DevExpress.Persistent.Base;
using ICTU_EvaluatingSystem.Module.AIAgent.Services;
using ICTU_EvaluatingSystem.Module.BusinessObjects;
using ICTU_EvaluatingSystem.Module.BusinessObjects.AIAgent;
using ICTU_EvaluatingSystem.Win.AI;

namespace ICTU_EvaluatingSystem.Win.Controllers
{
    /// <summary>
    /// AI Agent Controller — exposes async evaluation workflow as XAF actions.
    ///
    /// Workflow 8 (Async):
    ///   "Run AI Evaluation" → Create EvaluationJob (Pending) → Task.Run → Completed
    ///   The AI NEVER modifies Student/Teacher data directly.
    ///
    /// Targets: StudentSubmission DetailView
    /// </summary>
    public class AIAgentController : ViewController
    {
        private SimpleAction runEvaluationAction;

        public AIAgentController()
        {
            TargetObjectType = typeof(StudentSubmission);

            runEvaluationAction = new SimpleAction(this, "RunAIAgentEvaluation", PredefinedCategory.Edit)
            {
                Caption    = "🤖 AI Agent Đánh giá",
                ImageName  = "Action_Search",
                ToolTip    = "Khởi chạy AI Agent đánh giá bài nộp này (bất đồng bộ). Kết quả ghi vào EvaluationJob.",
                ConfirmationMessage = "Khởi chạy AI Agent? Quá trình chạy nền — bạn có thể tiếp tục làm việc."
            };

            runEvaluationAction.Execute += RunEvaluationAction_Execute;
        }

        protected override void OnActivated()
        {
            base.OnActivated();
            UpdateActionState();
            View.CurrentObjectChanged += (s, e) => UpdateActionState();
        }

        private void UpdateActionState()
        {
            if (View.CurrentObject is StudentSubmission sub)
                runEvaluationAction.Active.SetItemValue("HasContent",
                    sub.Status == SubmissionStatus.Submitted || sub.Status == SubmissionStatus.Graded);
            else
                runEvaluationAction.Active.SetItemValue("HasContent", false);
        }

        private void RunEvaluationAction_Execute(object sender, SimpleActionExecuteEventArgs e)
        {
            var submission = View.CurrentObject as StudentSubmission;
            if (submission == null) return;

            string apiKey = ConfigurationManager.AppSettings["GroqApiKey"] ?? string.Empty;
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                Application.ShowViewStrategy.ShowMessage("Groq API Key chưa được cấu hình trong App.config.", InformationType.Error);
                return;
            }

            if (submission.Assessment == null)
            {
                Application.ShowViewStrategy.ShowMessage("Bài nộp chưa liên kết với đề kiểm tra.", InformationType.Warning);
                return;
            }

            try
            {
                string teacherApiUrl = ConfigurationManager.AppSettings["TeacherApiBaseUrl"] ?? "";
                string studentApiUrl = ConfigurationManager.AppSettings["StudentApiBaseUrl"] ?? "";

                var provider       = Application.ObjectSpaceProvider;
                var teacherClient  = new TeacherApiClient(provider, teacherApiUrl);
                var studentClient  = new StudentApiClient(provider, studentApiUrl);
                var aiEngine       = new GroqEvaluationEngine(apiKey);
                var jobService     = new EvaluationJobService(provider, teacherClient, studentClient, aiEngine);

                Guid jobId = jobService.TriggerEvaluation(
                    submission.Assessment.Id,
                    submission.Id,
                    submission.Student?.Id ?? Guid.Empty);

                Application.ShowViewStrategy.ShowMessage(
                    $"✅ EvaluationJob khởi tạo!\n" +
                    $"Job ID: {jobId.ToString()[..8]}...\n" +
                    $"→ Vào [🤖 AI Agent] để theo dõi kết quả.",
                    InformationType.Success);
            }
            catch (Exception ex)
            {
                Tracing.Tracer.LogError(ex);
                Application.ShowViewStrategy.ShowMessage($"Lỗi khởi tạo AI Agent: {ex.Message}", InformationType.Error);
            }
        }
    }

    /// <summary>
    /// Monitoring controller for EvaluationJob ListView — re-run failed jobs, view context snapshots.
    /// </summary>
    public class EvaluationJobController : ViewController
    {
        private SimpleAction rerunJobAction;
        private SimpleAction viewContextAction;

        public EvaluationJobController()
        {
            TargetObjectType = typeof(EvaluationJob);

            rerunJobAction = new SimpleAction(this, "RerunFailedJob", PredefinedCategory.Edit)
            {
                Caption   = "🔁 Chạy lại",
                ImageName = "Action_Refresh",
                ToolTip   = "Chạy lại job bị lỗi",
                ConfirmationMessage = "Chạy lại evaluation này?",
                SelectionDependencyType = SelectionDependencyType.RequireSingleObject
            };

            viewContextAction = new SimpleAction(this, "ViewJobContext", PredefinedCategory.View)
            {
                Caption   = "🔍 Xem Context",
                ImageName = "Action_SimpleAction",
                ToolTip   = "Xem dữ liệu context AI đã sử dụng khi đánh giá",
                SelectionDependencyType = SelectionDependencyType.RequireSingleObject
            };

            rerunJobAction.Execute    += RerunJobAction_Execute;
            viewContextAction.Execute += ViewContextAction_Execute;
        }

        protected override void OnActivated()
        {
            base.OnActivated();
            UpdateVisibility();
            View.SelectionChanged += (s, e) => UpdateVisibility();
        }

        private void UpdateVisibility()
        {
            bool isFailed = View.CurrentObject is EvaluationJob j && j.Status == EvaluationJobStatus.Failed;
            rerunJobAction.Active.SetItemValue("FailedOnly", isFailed);
        }

        private void RerunJobAction_Execute(object sender, SimpleActionExecuteEventArgs e)
        {
            var job = View.CurrentObject as EvaluationJob;
            if (job == null) return;

            string apiKey = ConfigurationManager.AppSettings["GroqApiKey"] ?? string.Empty;
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                Application.ShowViewStrategy.ShowMessage("GroqApiKey chưa được cấu hình.", InformationType.Error);
                return;
            }

            try
            {
                var provider      = Application.ObjectSpaceProvider;
                var jobService    = new EvaluationJobService(
                    provider,
                    new TeacherApiClient(provider, ConfigurationManager.AppSettings["TeacherApiBaseUrl"] ?? ""),
                    new StudentApiClient(provider, ConfigurationManager.AppSettings["StudentApiBaseUrl"] ?? ""),
                    new GroqEvaluationEngine(apiKey));

                Guid newId = jobService.TriggerEvaluation(job.AssessmentId, job.StudentSubmissionId, job.StudentId);

                Application.ShowViewStrategy.ShowMessage($"🔁 Job mới: {newId.ToString()[..8]}...", InformationType.Info);
                View.ObjectSpace.Refresh();
            }
            catch (Exception ex)
            {
                Tracing.Tracer.LogError(ex);
                Application.ShowViewStrategy.ShowMessage($"Lỗi: {ex.Message}", InformationType.Error);
            }
        }

        private void ViewContextAction_Execute(object sender, SimpleActionExecuteEventArgs e)
        {
            var job = View.CurrentObject as EvaluationJob;
            if (job == null) return;

            var info = string.Join("\n\n─────────────────\n\n", job.ContextSnapshots.Select(s =>
                $"[{s.ContextType}]\nSource: {s.SourceReference}\nAt: {s.SnapshotAt:yyyy-MM-dd HH:mm} UTC\n" +
                $"Preview: {(s.ContentText?.Length > 200 ? s.ContentText[..200] + "..." : s.ContentText)}"));

            System.Windows.Forms.MessageBox.Show(
                string.IsNullOrWhiteSpace(info) ? "Không có context snapshot nào." : info,
                $"Context Snapshot — Job {job.Id.ToString()[..8]}",
                System.Windows.Forms.MessageBoxButtons.OK,
                System.Windows.Forms.MessageBoxIcon.Information);
        }
    }
}
