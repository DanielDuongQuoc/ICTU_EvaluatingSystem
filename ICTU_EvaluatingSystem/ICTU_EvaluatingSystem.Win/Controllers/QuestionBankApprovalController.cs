using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Actions;
using DevExpress.Persistent.Base;
using ICTU_EvaluatingSystem.Module.BusinessObjects;

namespace ICTU_EvaluatingSystem.Win.Controllers
{
    /// <summary>
    /// Màn 2: Ngân hàng câu hỏi
    /// Actions: Duyệt câu hỏi / Trả về Nháp
    /// </summary>
    public class QuestionBankApprovalController : ViewController
    {
        private SimpleAction approveAction;
        private SimpleAction draftAction;

        public QuestionBankApprovalController()
        {
            TargetObjectType = typeof(QuestionBank);

            approveAction = new SimpleAction(this, "ApproveQuestion", PredefinedCategory.Edit)
            {
                Caption = "✅ Duyệt câu hỏi",
                ImageName = "Action_Grant",
                ConfirmationMessage = "Duyệt các câu hỏi đã chọn?",
                SelectionDependencyType = SelectionDependencyType.RequireMultipleObjects
            };

            draftAction = new SimpleAction(this, "SetQuestionDraft", PredefinedCategory.Edit)
            {
                Caption = "↩️ Trả về Nháp",
                ImageName = "Action_Reject",
                ConfirmationMessage = "Trả các câu hỏi về trạng thái Nháp?",
                SelectionDependencyType = SelectionDependencyType.RequireMultipleObjects
            };

            approveAction.Execute += ApproveAction_Execute;
            draftAction.Execute += DraftAction_Execute;
        }

        private void ApproveAction_Execute(object sender, SimpleActionExecuteEventArgs e)
        {
            foreach (var obj in e.SelectedObjects.OfType<QuestionBank>())
            {
                obj.Status = QuestionStatus.Approved;
                obj.ApprovedAt = DateTime.UtcNow;
                obj.ApprovedBy = Application.Security?.UserName ?? "System";
            }
            View.ObjectSpace.CommitChanges();
            View.ObjectSpace.Refresh();
            Application.ShowViewStrategy.ShowMessage($"✅ Đã duyệt {e.SelectedObjects.Count} câu hỏi.", InformationType.Success);
        }

        private void DraftAction_Execute(object sender, SimpleActionExecuteEventArgs e)
        {
            foreach (var obj in e.SelectedObjects.OfType<QuestionBank>())
            {
                obj.Status = QuestionStatus.Draft;
                obj.ApprovedAt = null;
                obj.ApprovedBy = string.Empty;
            }
            View.ObjectSpace.CommitChanges();
            View.ObjectSpace.Refresh();
            Application.ShowViewStrategy.ShowMessage($"↩️ Đã trả {e.SelectedObjects.Count} câu hỏi về Nháp.", InformationType.Info);
        }
    }
}
