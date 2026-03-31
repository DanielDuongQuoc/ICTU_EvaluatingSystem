using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Actions;
using DevExpress.Persistent.Base;
using ICTU_EvaluatingSystem.Module.BusinessObjects;

namespace ICTU_EvaluatingSystem.Win.Controllers
{
    /// <summary>
    /// Part 3: Test Assignment Controller.
    /// Targets Assessment DetailView. Assigns this assessment to all students in a selected ClassRoom.
    /// </summary>
    public class TestAssignmentController : ViewController<DetailView>
    {
        private SingleChoiceAction assignToClassAction;

        public TestAssignmentController()
        {
            TargetObjectType = typeof(Assessment);

            assignToClassAction = new SingleChoiceAction(this, "AssignToClass", PredefinedCategory.Edit)
            {
                Caption = "Giao bài cho lớp",
                ImageName = "Action_Grant",
                ToolTip = "Giao bài kiểm tra này cho tất cả sinh viên trong lớp đã chọn.",
                ItemType = SingleChoiceActionItemType.ItemIsOperation
            };

            assignToClassAction.Execute += AssignToClassAction_Execute;
        }

        /// <summary>
        /// Populate the class list when the view activates.
        /// </summary>
        protected override void OnActivated()
        {
            base.OnActivated();
            LoadClassRoomChoices();
        }

        private void LoadClassRoomChoices()
        {
            assignToClassAction.Items.Clear();

            // Load all ClassRooms from the database
            var classRooms = View.ObjectSpace.GetObjectsQuery<ClassRoom>(true).ToList();
            foreach (var classRoom in classRooms)
            {
                var cohortName = classRoom.Cohort?.Name ?? "";
                var displayName = string.IsNullOrEmpty(cohortName)
                    ? classRoom.Name
                    : $"{classRoom.Name} ({cohortName})";

                assignToClassAction.Items.Add(new ChoiceActionItem(displayName, classRoom.Id));
            }
        }

        private void AssignToClassAction_Execute(object sender, SingleChoiceActionExecuteEventArgs e)
        {
            var assessment = (Assessment)View.CurrentObject;

            if (assessment.AssessmentQuestions == null || assessment.AssessmentQuestions.Count == 0)
            {
                Application.ShowViewStrategy.ShowMessage(
                    "Đề thi chưa có câu hỏi. Vui lòng tạo đề trước khi giao bài.",
                    InformationType.Warning);
                return;
            }

            // Save the Assessment first
            View.ObjectSpace.CommitChanges();

            // Get selected ClassRoom ID
            var classRoomId = (Guid)e.SelectedChoiceActionItem.Data;
            var classRoom = View.ObjectSpace.GetObjectByKey<ClassRoom>(classRoomId);

            if (classRoom == null)
            {
                Application.ShowViewStrategy.ShowMessage(
                    "Không tìm thấy lớp học đã chọn.",
                    InformationType.Error);
                return;
            }

            if (classRoom.Students == null || classRoom.Students.Count == 0)
            {
                Application.ShowViewStrategy.ShowMessage(
                    $"Lớp {classRoom.Name} chưa có sinh viên nào.",
                    InformationType.Warning);
                return;
            }

            try
            {
                int assignedCount = 0;
                int skippedCount = 0;

                foreach (var student in classRoom.Students)
                {
                    // Check if this student already has a submission for this assessment
                    bool alreadyAssigned = View.ObjectSpace.GetObjectsQuery<StudentSubmission>(true)
                        .Any(ss => ss.Student.Id == student.Id && ss.Assessment.Id == assessment.Id);

                    if (alreadyAssigned)
                    {
                        skippedCount++;
                        continue;
                    }

                    var submission = View.ObjectSpace.CreateObject<StudentSubmission>();
                    submission.Student = student;
                    submission.Assessment = assessment;
                    submission.Status = SubmissionStatus.Pending;
                    assignedCount++;
                }

                View.ObjectSpace.CommitChanges();
                View.ObjectSpace.Refresh();

                string message = $"✅ Đã giao bài cho {assignedCount} sinh viên lớp {classRoom.Name}.";
                if (skippedCount > 0)
                    message += $" ({skippedCount} sinh viên đã được giao trước đó.)";

                Application.ShowViewStrategy.ShowMessage(message, InformationType.Success);
            }
            catch (Exception ex)
            {
                Application.ShowViewStrategy.ShowMessage(
                    $"Lỗi giao bài: {ex.Message}",
                    InformationType.Error);
                Tracing.Tracer.LogError(ex);
            }
        }
    }
}
