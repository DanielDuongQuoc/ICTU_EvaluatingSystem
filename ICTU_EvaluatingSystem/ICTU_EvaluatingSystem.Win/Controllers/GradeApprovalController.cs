using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Actions;
using DevExpress.Persistent.Base;
using ICTU_EvaluatingSystem.Module.BusinessObjects;

namespace ICTU_EvaluatingSystem.Win.Controllers
{
    /// <summary>
    /// Màn 5: Chấm bài và Duyệt điểm
    /// Giảng viên xem lại điểm AI và ghi đè điểm thủ công nếu cần.
    /// </summary>
    public class GradeApprovalController : ViewController<DetailView>
    {
        private SimpleAction approveGradeAction;
        private SimpleAction overrideGradeAction;

        public GradeApprovalController()
        {
            TargetObjectType = typeof(StudentSubmission);

            approveGradeAction = new SimpleAction(this, "ApproveAIGrade", PredefinedCategory.Edit)
            {
                Caption = "✔ Xác nhận điểm AI",
                ImageName = "Action_Grant",
                ConfirmationMessage = "Xác nhận điểm AI là điểm cuối cùng?",
                ToolTip = "Xác nhận điểm AI là điểm cuối cùng (không thay đổi TeacherScore)"
            };

            overrideGradeAction = new SimpleAction(this, "OverrideGrade", PredefinedCategory.Edit)
            {
                Caption = "✏ Ghi đè điểm",
                ImageName = "Action_Edit",
                ToolTip = "Giảng viên nhập điểm thủ công để ghi đè điểm AI"
            };

            approveGradeAction.Execute += ApproveGradeAction_Execute;
            overrideGradeAction.Execute += OverrideGradeAction_Execute;
        }

        protected override void OnActivated()
        {
            base.OnActivated();
            UpdateVisibility();
            View.CurrentObjectChanged += (s, e) => UpdateVisibility();
        }

        private void UpdateVisibility()
        {
            bool isGraded = View.CurrentObject is StudentSubmission s && s.Status == SubmissionStatus.Graded;
            approveGradeAction.Active.SetItemValue("GradedOnly", isGraded);
            overrideGradeAction.Active.SetItemValue("GradedOnly", isGraded);
        }

        private void ApproveGradeAction_Execute(object sender, SimpleActionExecuteEventArgs e)
        {
            var sub = (StudentSubmission)View.CurrentObject;
            // TeacherScore remains null → FinalScore = TotalScore (AI score)
            sub.TeacherComment = sub.TeacherComment.Length > 0
                ? sub.TeacherComment + "\n[Giảng viên xác nhận điểm AI]"
                : "[Giảng viên xác nhận điểm AI]";
            View.ObjectSpace.CommitChanges();
            Application.ShowViewStrategy.ShowMessage($"✔ Điểm cuối: {sub.FinalScore:F1}/10", InformationType.Success);
        }

        private void OverrideGradeAction_Execute(object sender, SimpleActionExecuteEventArgs e)
        {
            var sub = (StudentSubmission)View.CurrentObject;

            using var form = new System.Windows.Forms.Form
            {
                Text = "✏ Ghi đè điểm",
                Size = new System.Drawing.Size(380, 220),
                StartPosition = System.Windows.Forms.FormStartPosition.CenterParent,
                FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog,
                MaximizeBox = false, MinimizeBox = false,
                Font = new System.Drawing.Font("Segoe UI", 9.5f)
            };

            var lblScore = new DevExpress.XtraEditors.LabelControl { Text = $"Điểm AI: {sub.TotalScore:F1}/10   →   Điểm GV (0-10):", Location = new System.Drawing.Point(20, 24), AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None, Size = new System.Drawing.Size(330, 22) };
            var spinScore = new DevExpress.XtraEditors.SpinEdit { Location = new System.Drawing.Point(20, 52), Size = new System.Drawing.Size(130, 28), EditValue = (decimal)(sub.TeacherScore ?? sub.TotalScore) };
            spinScore.Properties.MinValue = 0; spinScore.Properties.MaxValue = 10;
            spinScore.Properties.Increment = 0.5m;

            var lblComment = new DevExpress.XtraEditors.LabelControl { Text = "Nhận xét:", Location = new System.Drawing.Point(20, 90), AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None, Size = new System.Drawing.Size(100, 22) };
            var txtComment = new DevExpress.XtraEditors.MemoEdit { Location = new System.Drawing.Point(20, 114), Size = new System.Drawing.Size(330, 52), EditValue = sub.TeacherComment };

            var btnOk = new DevExpress.XtraEditors.SimpleButton { Text = "Lưu điểm", Location = new System.Drawing.Point(200, 174), Size = new System.Drawing.Size(90, 28), DialogResult = System.Windows.Forms.DialogResult.OK };
            var btnCancel = new DevExpress.XtraEditors.SimpleButton { Text = "Hủy", Location = new System.Drawing.Point(300, 174), Size = new System.Drawing.Size(60, 28), DialogResult = System.Windows.Forms.DialogResult.Cancel };

            form.Controls.AddRange(new System.Windows.Forms.Control[] { lblScore, spinScore, lblComment, txtComment, btnOk, btnCancel });
            form.AcceptButton = btnOk; form.CancelButton = btnCancel;

            if (form.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;

            sub.TeacherScore = (float)(decimal)spinScore.EditValue;
            sub.TeacherComment = txtComment.EditValue?.ToString() ?? "";
            View.ObjectSpace.CommitChanges();
            View.ObjectSpace.Refresh();

            Application.ShowViewStrategy.ShowMessage($"✏ Điểm giảng viên: {sub.TeacherScore:F1}/10. Điểm cuối: {sub.FinalScore:F1}/10.", InformationType.Success);
        }
    }
}
