using DevExpress.Data.Filtering;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.EF;
using DevExpress.ExpressApp.Security;
using DevExpress.ExpressApp.SystemModule;
using DevExpress.ExpressApp.Updating;
using DevExpress.Persistent.Base;
using DevExpress.Persistent.BaseImpl.EF;
using DevExpress.Persistent.BaseImpl.EF.PermissionPolicy;
using ICTU_EvaluatingSystem.Module.BusinessObjects;
using Microsoft.Extensions.DependencyInjection;

namespace ICTU_EvaluatingSystem.Module.DatabaseUpdate
{
    // For more typical usage scenarios, be sure to check out https://docs.devexpress.com/eXpressAppFramework/DevExpress.ExpressApp.Updating.ModuleUpdater
    public class Updater : ModuleUpdater
    {
        public Updater(IObjectSpace objectSpace, Version currentDBVersion) :
            base(objectSpace, currentDBVersion)
        {
        }
        public override void UpdateDatabaseAfterUpdateSchema()
        {
            base.UpdateDatabaseAfterUpdateSchema();
            //string name = "MyName";
            //EntityObject1 theObject = ObjectSpace.FirstOrDefault<EntityObject1>(u => u.Name == name);
            //if(theObject == null) {
            //    theObject = ObjectSpace.CreateObject<EntityObject1>();
            //    theObject.Name = name;
            //}

            // The code below creates users and roles for testing purposes only.
            // In production code, you can create users and assign roles to them automatically, as described in the following help topic:
            // https://docs.devexpress.com/eXpressAppFramework/119064/data-security-and-safety/security-system/authentication
#if !RELEASE
            // If a role doesn't exist in the database, create this role
            var defaultRole = CreateDefaultRole();
            var adminRole = CreateAdminRole();

            ObjectSpace.CommitChanges(); //This line persists created object(s).

            UserManager userManager = ObjectSpace.ServiceProvider.GetRequiredService<UserManager>();

            // If a user named 'User' doesn't exist in the database, create this user
            if (userManager.FindUserByName<ApplicationUser>(ObjectSpace, "User") == null)
            {
                // Set a password if the standard authentication type is used
                string EmptyPassword = "";
                _ = userManager.CreateUser<ApplicationUser>(ObjectSpace, "User", EmptyPassword, (user) =>
                {
                    // Add the Users role to the user
                    user.Roles.Add(defaultRole);
                });
            }

            // If a user named 'Admin' doesn't exist in the database, create this user
            if (userManager.FindUserByName<ApplicationUser>(ObjectSpace, "Admin") == null)
            {
                // Set a password if the standard authentication type is used
                string EmptyPassword = "";
                _ = userManager.CreateUser<ApplicationUser>(ObjectSpace, "Admin", EmptyPassword, (user) =>
                {
                    // Add the Administrators role to the user
                    user.Roles.Add(adminRole);
                });
            }

            ObjectSpace.CommitChanges(); //This line persists created object(s).

            // ── Seed a sample Assignment ────────────────────────────────
            if (!ObjectSpace.GetObjectsQuery<Assignment>().Any())
            {
                var sampleAssignment = ObjectSpace.CreateObject<Assignment>();
                sampleAssignment.Title = "Introduction to Object-Oriented Programming";
                sampleAssignment.Description = "<p>Write a comprehensive explanation of Object-Oriented Programming concepts including classes, objects, inheritance, polymorphism, encapsulation, and abstraction. Provide code examples in C#.</p>";
                sampleAssignment.Rubric = @"<p><strong>Grading Criteria (100 points total):</strong></p>
<ul>
<li><strong>Classes &amp; Objects (20 pts):</strong> Clear explanation with correct C# examples</li>
<li><strong>Inheritance (20 pts):</strong> Proper demonstration of base/derived classes</li>
<li><strong>Polymorphism (20 pts):</strong> Examples of method overriding and interfaces</li>
<li><strong>Encapsulation (20 pts):</strong> Use of access modifiers and properties</li>
<li><strong>Abstraction (10 pts):</strong> Abstract classes and interfaces explanation</li>
<li><strong>Code Quality (10 pts):</strong> Clean, well-formatted, compilable code</li>
</ul>";
            }

            // ── Seed Cohorts, Classes, and Students ─────────────────────
            if (!ObjectSpace.GetObjectsQuery<Cohort>().Any())
            {
                // Cohort 20
                var cohort20 = ObjectSpace.CreateObject<Cohort>();
                cohort20.Name = "Cohort 20";
                cohort20.AcademicYear = "2020-2024";
                cohort20.Description = "Cohort 20 - Academic year 2020-2024";

                var class20A = ObjectSpace.CreateObject<ClassRoom>();
                class20A.Name = "CNTT1-K20";
                class20A.ClassCode = "CNTT1";
                class20A.Cohort = cohort20;
                class20A.Description = "Information Technology Class 1 - Cohort 20";

                var class20B = ObjectSpace.CreateObject<ClassRoom>();
                class20B.Name = "CNTT2-K20";
                class20B.ClassCode = "CNTT2";
                class20B.Cohort = cohort20;
                class20B.Description = "Information Technology Class 2 - Cohort 20";

                // Students for CNTT1-K20
                var student1 = ObjectSpace.CreateObject<Student>();
                student1.StudentCode = "SV20001";
                student1.FullName = "Nguyen Van A";
                student1.Email = "nguyenvana@ictu.edu.vn";
                student1.PhoneNumber = "0901234561";
                student1.ClassRoom = class20A;

                var student2 = ObjectSpace.CreateObject<Student>();
                student2.StudentCode = "SV20002";
                student2.FullName = "Tran Thi B";
                student2.Email = "tranthib@ictu.edu.vn";
                student2.PhoneNumber = "0901234562";
                student2.ClassRoom = class20A;

                var student3 = ObjectSpace.CreateObject<Student>();
                student3.StudentCode = "SV20003";
                student3.FullName = "Le Van C";
                student3.Email = "levanc@ictu.edu.vn";
                student3.PhoneNumber = "0901234563";
                student3.ClassRoom = class20B;

                // Cohort 21
                var cohort21 = ObjectSpace.CreateObject<Cohort>();
                cohort21.Name = "Cohort 21";
                cohort21.AcademicYear = "2021-2025";
                cohort21.Description = "Cohort 21 - Academic year 2021-2025";

                var class21A = ObjectSpace.CreateObject<ClassRoom>();
                class21A.Name = "CNTT1-K21";
                class21A.ClassCode = "CNTT1";
                class21A.Cohort = cohort21;
                class21A.Description = "Information Technology Class 1 - Cohort 21";

                var student4 = ObjectSpace.CreateObject<Student>();
                student4.StudentCode = "SV21001";
                student4.FullName = "Pham Van D";
                student4.Email = "phamvand@ictu.edu.vn";
                student4.PhoneNumber = "0901234564";
                student4.ClassRoom = class21A;

                var student5 = ObjectSpace.CreateObject<Student>();
                student5.StudentCode = "SV21002";
                student5.FullName = "Hoang Thi E";
                student5.Email = "hoangthie@ictu.edu.vn";
                student5.PhoneNumber = "0901234565";
                student5.ClassRoom = class21A;
            }

            ObjectSpace.CommitChanges();
#endif
        }
        public override void UpdateDatabaseBeforeUpdateSchema()
        {
            base.UpdateDatabaseBeforeUpdateSchema();
        }
        PermissionPolicyRole CreateAdminRole()
        {
            PermissionPolicyRole adminRole = ObjectSpace.FirstOrDefault<PermissionPolicyRole>(r => r.Name == "Administrators");
            if (adminRole == null)
            {
                adminRole = ObjectSpace.CreateObject<PermissionPolicyRole>();
                adminRole.Name = "Administrators";
                adminRole.IsAdministrative = true;
            }
            return adminRole;
        }
        PermissionPolicyRole CreateDefaultRole()
        {
            PermissionPolicyRole defaultRole = ObjectSpace.FirstOrDefault<PermissionPolicyRole>(role => role.Name == "Default");
            if (defaultRole == null)
            {
                defaultRole = ObjectSpace.CreateObject<PermissionPolicyRole>();
                defaultRole.Name = "Default";

                defaultRole.AddObjectPermissionFromLambda<ApplicationUser>(SecurityOperations.Read, cm => cm.ID == (Guid)CurrentUserIdOperator.CurrentUserId(), SecurityPermissionState.Allow);
                defaultRole.AddNavigationPermission(@"Application/NavigationItems/Items/Default/Items/MyDetails", SecurityPermissionState.Allow);
                defaultRole.AddMemberPermissionFromLambda<ApplicationUser>(SecurityOperations.Write, "ChangePasswordOnFirstLogon", cm => cm.ID == (Guid)CurrentUserIdOperator.CurrentUserId(), SecurityPermissionState.Allow);
                defaultRole.AddMemberPermissionFromLambda<ApplicationUser>(SecurityOperations.Write, "StoredPassword", cm => cm.ID == (Guid)CurrentUserIdOperator.CurrentUserId(), SecurityPermissionState.Allow);
                defaultRole.AddTypePermissionsRecursively<PermissionPolicyRole>(SecurityOperations.Read, SecurityPermissionState.Deny);
                defaultRole.AddObjectPermission<ModelDifference>(SecurityOperations.ReadWriteAccess, "UserId = ToStr(CurrentUserId())", SecurityPermissionState.Allow);
                defaultRole.AddObjectPermission<ModelDifferenceAspect>(SecurityOperations.ReadWriteAccess, "Owner.UserId = ToStr(CurrentUserId())", SecurityPermissionState.Allow);
                defaultRole.AddTypePermissionsRecursively<ModelDifference>(SecurityOperations.Create, SecurityPermissionState.Allow);
                defaultRole.AddTypePermissionsRecursively<ModelDifferenceAspect>(SecurityOperations.Create, SecurityPermissionState.Allow);

                // Grant full CRUD access to Assignment and Submission
                defaultRole.AddTypePermissionsRecursively<Assignment>(SecurityOperations.CRUDAccess, SecurityPermissionState.Allow);
                defaultRole.AddNavigationPermission(@"Application/NavigationItems/Items/Default/Items/Assignment_ListView", SecurityPermissionState.Allow);
                defaultRole.AddTypePermissionsRecursively<Submission>(SecurityOperations.CRUDAccess, SecurityPermissionState.Allow);
                defaultRole.AddNavigationPermission(@"Application/NavigationItems/Items/Default/Items/Submission_ListView", SecurityPermissionState.Allow);

                // Grant full CRUD access to Student Management entities
                defaultRole.AddTypePermissionsRecursively<Cohort>(SecurityOperations.CRUDAccess, SecurityPermissionState.Allow);
                defaultRole.AddNavigationPermission(@"Application/NavigationItems/Items/Student Management/Items/Cohort_ListView", SecurityPermissionState.Allow);
                defaultRole.AddTypePermissionsRecursively<ClassRoom>(SecurityOperations.CRUDAccess, SecurityPermissionState.Allow);
                defaultRole.AddNavigationPermission(@"Application/NavigationItems/Items/Student Management/Items/ClassRoom_ListView", SecurityPermissionState.Allow);
                defaultRole.AddTypePermissionsRecursively<Student>(SecurityOperations.CRUDAccess, SecurityPermissionState.Allow);
                defaultRole.AddNavigationPermission(@"Application/NavigationItems/Items/Student Management/Items/Student_ListView", SecurityPermissionState.Allow);

                // Grant full CRUD access to Assessment workflow entities
                defaultRole.AddTypePermissionsRecursively<Subject>(SecurityOperations.CRUDAccess, SecurityPermissionState.Allow);
                defaultRole.AddNavigationPermission(@"Application/NavigationItems/Items/Tài liệu học phần/Items/Subject_ListView", SecurityPermissionState.Allow);
                defaultRole.AddTypePermissionsRecursively<QuestionBank>(SecurityOperations.CRUDAccess, SecurityPermissionState.Allow);
                defaultRole.AddNavigationPermission(@"Application/NavigationItems/Items/Ngân hàng câu hỏi/Items/QuestionBank_ListView", SecurityPermissionState.Allow);
                defaultRole.AddTypePermissionsRecursively<Assessment>(SecurityOperations.CRUDAccess, SecurityPermissionState.Allow);
                defaultRole.AddNavigationPermission(@"Application/NavigationItems/Items/Tạo & Quản lý đề/Items/Assessment_ListView", SecurityPermissionState.Allow);
                defaultRole.AddTypePermissionsRecursively<AssessmentQuestion>(SecurityOperations.CRUDAccess, SecurityPermissionState.Allow);
                defaultRole.AddTypePermissionsRecursively<AssessmentAssignment>(SecurityOperations.CRUDAccess, SecurityPermissionState.Allow);
                defaultRole.AddNavigationPermission(@"Application/NavigationItems/Items/Phát bài/Items/AssessmentAssignment_ListView", SecurityPermissionState.Allow);
                defaultRole.AddTypePermissionsRecursively<StudentSubmission>(SecurityOperations.CRUDAccess, SecurityPermissionState.Allow);
                defaultRole.AddNavigationPermission(@"Application/NavigationItems/Items/Chấm bài & Duyệt/Items/StudentSubmission_ListView", SecurityPermissionState.Allow);
                defaultRole.AddTypePermissionsRecursively<DevExpress.Persistent.BaseImpl.EF.FileData>(SecurityOperations.CRUDAccess, SecurityPermissionState.Allow);
            }
            return defaultRole;
        }
    }
}
