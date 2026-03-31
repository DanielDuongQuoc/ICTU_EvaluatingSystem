using DevExpress.ExpressApp.Design;
using DevExpress.ExpressApp.EFCore.DesignTime;
using DevExpress.ExpressApp.EFCore.Updating;
using DevExpress.Persistent.BaseImpl.EF;
using DevExpress.Persistent.BaseImpl.EF.PermissionPolicy;
using ICTU_EvaluatingSystem.Module.BusinessObjects.AIAgent;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ICTU_EvaluatingSystem.Module.BusinessObjects
{
    [TypesInfoInitializer(typeof(DbContextTypesInfoInitializer<ICTU_EvaluatingSystemEFCoreDbContext>))]
    public class ICTU_EvaluatingSystemEFCoreDbContext : DbContext
    {
        public ICTU_EvaluatingSystemEFCoreDbContext(DbContextOptions<ICTU_EvaluatingSystemEFCoreDbContext> options) : base(options)
        {
        }
        //public DbSet<ModuleInfo> ModulesInfo { get; set; }
        public DbSet<ModelDifference> ModelDifferences { get; set; }
        public DbSet<ModelDifferenceAspect> ModelDifferenceAspects { get; set; }
        public DbSet<PermissionPolicyRole> Roles { get; set; }
        public DbSet<ICTU_EvaluatingSystem.Module.BusinessObjects.ApplicationUser> Users { get; set; }
        public DbSet<ICTU_EvaluatingSystem.Module.BusinessObjects.ApplicationUserLoginInfo> UserLoginsInfo { get; set; }
        public DbSet<Assignment> Assignments { get; set; }
        public DbSet<Submission> Submissions { get; set; }
        public DbSet<Cohort> Cohorts { get; set; }
        public DbSet<ClassRoom> ClassRooms { get; set; }
        public DbSet<Student> Students { get; set; }
        public DbSet<QuestionBank> QuestionBanks { get; set; }
        public DbSet<Assessment> Assessments { get; set; }
        public DbSet<AssessmentQuestion> AssessmentQuestions { get; set; }
        public DbSet<AssessmentAssignment> AssessmentAssignments { get; set; }
        public DbSet<StudentSubmission> StudentSubmissions { get; set; }
        public DbSet<Subject> Subjects { get; set; }
        public DbSet<DevExpress.Persistent.BaseImpl.EF.FileData> FileData { get; set; }
        // ── AI Agent Module ──────────────────────────────────────────────
        public DbSet<EvaluationJob> EvaluationJobs { get; set; }
        public DbSet<EvaluationContextSnapshot> EvaluationContextSnapshots { get; set; }
        public DbSet<ModelExecutionLog> ModelExecutionLogs { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.UseDeferredDeletion(this);
            modelBuilder.UseOptimisticLock();
            modelBuilder.SetOneToManyAssociationDeleteBehavior(DeleteBehavior.SetNull, DeleteBehavior.Cascade);
            modelBuilder.HasChangeTrackingStrategy(ChangeTrackingStrategy.ChangingAndChangedNotificationsWithOriginalValues);
            modelBuilder.UsePropertyAccessMode(PropertyAccessMode.PreferFieldDuringConstruction);
            modelBuilder.Entity<ICTU_EvaluatingSystem.Module.BusinessObjects.ApplicationUserLoginInfo>(b =>
            {
                b.HasIndex(nameof(DevExpress.ExpressApp.Security.ISecurityUserLoginInfo.LoginProviderName), nameof(DevExpress.ExpressApp.Security.ISecurityUserLoginInfo.ProviderUserKey)).IsUnique();
            });
            modelBuilder.Entity<ModelDifference>()
                .HasMany(t => t.Aspects)
                .WithOne(t => t.Owner)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
