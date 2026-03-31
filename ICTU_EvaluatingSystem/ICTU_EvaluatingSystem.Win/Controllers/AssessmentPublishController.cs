using System.Text.Json;
using System.Windows.Forms;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Actions;
using DevExpress.Persistent.Base;
using DevExpress.XtraEditors;
using ICTU_EvaluatingSystem.Module.BusinessObjects;

namespace ICTU_EvaluatingSystem.Win.Controllers
{
    /// <summary>
    /// Màn 4: Phát bài kiểm tra
    /// Action "Phát bài cho lớp": chọn lớp học, ngày hạn → tạo AssessmentAssignment
    /// và tự động tạo StudentSubmission (Status=Pending) cho từng sinh viên trong lớp.
    /// </summary>
    public class AssessmentPublishController : ViewController<DetailView>
    {
        private SimpleAction publishAction;
        private SimpleAction closeAssessmentAction;

        public AssessmentPublishController()
        {
            TargetObjectType = typeof(Assessment);

            publishAction = new SimpleAction(this, "PublishAssessment", PredefinedCategory.Edit)
            {
                Caption = "📤 Phát bài cho lớp",
                ImageName = "BO_Scheduler",
                ToolTip = "Phát đề kiểm tra cho một hoặc nhiều lớp học. Tự động tạo bài nộp cho từng sinh viên."
            };

            closeAssessmentAction = new SimpleAction(this, "CloseAssessment", PredefinedCategory.Edit)
            {
                Caption = "🔒 Đóng đề thi",
                ImageName = "Action_Reject",
                ConfirmationMessage = "Đóng đề thi này? Sinh viên sẽ không thể nộp thêm bài."
            };

            publishAction.Execute += PublishAction_Execute;
            closeAssessmentAction.Execute += CloseAssessmentAction_Execute;
        }

        protected override void OnActivated()
        {
            base.OnActivated();
            UpdateActionStates();
            View.CurrentObjectChanged += (s, e) => UpdateActionStates();
        }

        private void UpdateActionStates()
        {
            if (View.CurrentObject is Assessment assessment)
            {
                publishAction.Active.SetItemValue("NotClosed", assessment.Status != AssessmentStatus.Closed);
                closeAssessmentAction.Active.SetItemValue("Published", assessment.Status == AssessmentStatus.Published);
            }
        }

        private void PublishAction_Execute(object sender, SimpleActionExecuteEventArgs e)
        {
            var assessment = (Assessment)View.CurrentObject;

            if (assessment.AssessmentQuestions == null || assessment.AssessmentQuestions.Count == 0)
            {
                Application.ShowViewStrategy.ShowMessage("Đề thi chưa có câu hỏi! Vui lòng thêm câu hỏi trước.", InformationType.Warning);
                return;
            }

            // ── Bước 1: Chọn lớp học ─────────────────────────────────────
            var allClasses = View.ObjectSpace.GetObjectsQuery<ClassRoom>()
                .OrderBy(c => c.Name).ToList();

            if (!allClasses.Any())
            {
                Application.ShowViewStrategy.ShowMessage("Không tìm thấy lớp học nào trong hệ thống.", InformationType.Warning);
                return;
            }

            // ── Bước 2: Hiện popup chọn lớp + ngày hạn ──────────────────
            using var form = new XtraForm
            {
                Text = "📤 Phát bài cho lớp",
                Size = new System.Drawing.Size(480, 380),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false, MinimizeBox = false,
                Font = new System.Drawing.Font("Segoe UI", 9.5f)
            };

            var lblClass = new LabelControl { Text = "Chọn lớp học:", Location = new System.Drawing.Point(20, 20), AutoSizeMode = LabelAutoSizeMode.None, Size = new System.Drawing.Size(140, 22) };
            var clbClasses = new CheckedListBoxControl
            {
                Location = new System.Drawing.Point(20, 48),
                Size = new System.Drawing.Size(430, 160),
                CheckOnClick = true
            };
            foreach (var cls in allClasses)
                clbClasses.Items.Add(cls, cls.Name, System.Windows.Forms.CheckState.Unchecked, true);

            var lblDue = new LabelControl { Text = "Hạn nộp bài:", Location = new System.Drawing.Point(20, 225), AutoSizeMode = LabelAutoSizeMode.None, Size = new System.Drawing.Size(140, 22) };
            var dteDue = new DevExpress.XtraEditors.DateEdit
            {
                Location = new System.Drawing.Point(170, 222),
                Size = new System.Drawing.Size(280, 28),
                EditValue = DateTime.UtcNow.AddDays(7)
            };

            var lblInstr = new LabelControl { Text = "Hướng dẫn:", Location = new System.Drawing.Point(20, 265), AutoSizeMode = LabelAutoSizeMode.None, Size = new System.Drawing.Size(140, 22) };
            var txtInstr = new MemoEdit { Location = new System.Drawing.Point(20, 290), Size = new System.Drawing.Size(430, 40) };

            var btnOk = new SimpleButton { Text = "📤 Phát bài", Location = new System.Drawing.Point(270, 340), Size = new System.Drawing.Size(120, 32), DialogResult = DialogResult.OK };
            var btnCancel = new SimpleButton { Text = "Hủy", Location = new System.Drawing.Point(400, 340), Size = new System.Drawing.Size(60, 32), DialogResult = DialogResult.Cancel };

            form.Controls.AddRange(new Control[] { lblClass, clbClasses, lblDue, dteDue, lblInstr, txtInstr, btnOk, btnCancel });
            form.AcceptButton = btnOk; form.CancelButton = btnCancel;
            form.Height = 395;

            if (form.ShowDialog() != DialogResult.OK) return;

            // ── Bước 3: Tạo AssessmentAssignment + StudentSubmissions ─────
            var selectedClasses = clbClasses.Items
                .Where(i => i.CheckState == System.Windows.Forms.CheckState.Checked)
                .Select(i => i.Value as ClassRoom)
                .Where(c => c != null)
                .ToList();

            if (!selectedClasses.Any())
            {
                Application.ShowViewStrategy.ShowMessage("Vui lòng chọn ít nhất một lớp học.", InformationType.Warning);
                return;
            }

            DateTime? dueDate = dteDue.EditValue is DateTime dt ? dt : null;
            string instructions = txtInstr.EditValue?.ToString() ?? "";

            int totalSubmissions = 0;
            foreach (var cls in selectedClasses)
            {
                // Tạo AssessmentAssignment
                var assignment = View.ObjectSpace.CreateObject<AssessmentAssignment>();
                assignment.Assessment = assessment;
                assignment.ClassRoom = cls;
                assignment.DueDate = dueDate;
                assignment.Instructions = instructions;

                // Tạo StudentSubmission cho từng sinh viên trong lớp
                var students = View.ObjectSpace.GetObjectsQuery<Student>()
                    .Where(s => s.ClassRoom != null && s.ClassRoom.Id == cls.Id)
                    .ToList();

                foreach (var student in students)
                {
                    var submission = View.ObjectSpace.CreateObject<StudentSubmission>();
                    submission.Student = student;
                    submission.Assessment = assessment;
                    submission.AssessmentAssignment = assignment;
                    submission.Status = SubmissionStatus.Pending;
                    totalSubmissions++;
                }
            }

            assessment.Status = AssessmentStatus.Published;
            assessment.PublishedAt = DateTime.UtcNow;

            View.ObjectSpace.CommitChanges();
            View.ObjectSpace.Refresh();
            UpdateActionStates();

            Application.ShowViewStrategy.ShowMessage(
                $"✅ Đã phát bài cho {selectedClasses.Count} lớp, tạo {totalSubmissions} bài nộp!",
                InformationType.Success);
        }

        private void CloseAssessmentAction_Execute(object sender, SimpleActionExecuteEventArgs e)
        {
            var assessment = (Assessment)View.CurrentObject;
            assessment.Status = AssessmentStatus.Closed;
            View.ObjectSpace.CommitChanges();
            UpdateActionStates();
            Application.ShowViewStrategy.ShowMessage("🔒 Đề thi đã được đóng.", InformationType.Info);
        }
    }
}
