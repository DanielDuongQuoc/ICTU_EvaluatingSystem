using System.ComponentModel;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Actions;
using DevExpress.ExpressApp.DC;
using DevExpress.ExpressApp.Editors;
using DevExpress.ExpressApp.Model;
using DevExpress.ExpressApp.Model.Core;
using DevExpress.ExpressApp.Model.DomainLogics;
using DevExpress.ExpressApp.Model.NodeGenerators;
using DevExpress.ExpressApp.Updating;
using DevExpress.Persistent.Base;

namespace ICTU_EvaluatingSystem.Module
{
    // For more typical usage scenarios, be sure to check out https://docs.devexpress.com/eXpressAppFramework/DevExpress.ExpressApp.ModuleBase.
    public sealed class ICTU_EvaluatingSystemModule : ModuleBase
    {
        public ICTU_EvaluatingSystemModule()
        {
            //
            // ICTU_EvaluatingSystemModule
            //
            AdditionalExportedTypes.Add(typeof(ICTU_EvaluatingSystem.Module.BusinessObjects.ApplicationUser));
            AdditionalExportedTypes.Add(typeof(DevExpress.Persistent.BaseImpl.EF.PermissionPolicy.PermissionPolicyRole));
            AdditionalExportedTypes.Add(typeof(ICTU_EvaluatingSystem.Module.BusinessObjects.Assignment));
            AdditionalExportedTypes.Add(typeof(ICTU_EvaluatingSystem.Module.BusinessObjects.Submission));
            AdditionalExportedTypes.Add(typeof(ICTU_EvaluatingSystem.Module.BusinessObjects.Cohort));
            AdditionalExportedTypes.Add(typeof(ICTU_EvaluatingSystem.Module.BusinessObjects.ClassRoom));
            AdditionalExportedTypes.Add(typeof(ICTU_EvaluatingSystem.Module.BusinessObjects.Student));
            AdditionalExportedTypes.Add(typeof(ICTU_EvaluatingSystem.Module.BusinessObjects.QuestionBank));
            AdditionalExportedTypes.Add(typeof(ICTU_EvaluatingSystem.Module.BusinessObjects.Assessment));
            AdditionalExportedTypes.Add(typeof(ICTU_EvaluatingSystem.Module.BusinessObjects.AssessmentQuestion));
            AdditionalExportedTypes.Add(typeof(ICTU_EvaluatingSystem.Module.BusinessObjects.AssessmentAssignment));
            AdditionalExportedTypes.Add(typeof(ICTU_EvaluatingSystem.Module.BusinessObjects.StudentSubmission));
            AdditionalExportedTypes.Add(typeof(ICTU_EvaluatingSystem.Module.BusinessObjects.Subject));
            AdditionalExportedTypes.Add(typeof(DevExpress.Persistent.BaseImpl.EF.FileData));
            AdditionalExportedTypes.Add(typeof(DevExpress.Persistent.BaseImpl.EF.ModelDifference));
            AdditionalExportedTypes.Add(typeof(DevExpress.Persistent.BaseImpl.EF.ModelDifferenceAspect));
            // AI Agent Module
            AdditionalExportedTypes.Add(typeof(ICTU_EvaluatingSystem.Module.BusinessObjects.AIAgent.EvaluationJob));
            AdditionalExportedTypes.Add(typeof(ICTU_EvaluatingSystem.Module.BusinessObjects.AIAgent.EvaluationContextSnapshot));
            AdditionalExportedTypes.Add(typeof(ICTU_EvaluatingSystem.Module.BusinessObjects.AIAgent.ModelExecutionLog));
            RequiredModuleTypes.Add(typeof(DevExpress.ExpressApp.SystemModule.SystemModule));
            RequiredModuleTypes.Add(typeof(DevExpress.ExpressApp.Security.SecurityModule));
            RequiredModuleTypes.Add(typeof(DevExpress.ExpressApp.ConditionalAppearance.ConditionalAppearanceModule));
            RequiredModuleTypes.Add(typeof(DevExpress.ExpressApp.Validation.ValidationModule));
            DevExpress.ExpressApp.Security.SecurityModule.UsedExportedTypes = DevExpress.Persistent.Base.UsedExportedTypes.Custom;
        }
        public override IEnumerable<ModuleUpdater> GetModuleUpdaters(IObjectSpace objectSpace, Version versionFromDB)
        {
            ModuleUpdater updater = new DatabaseUpdate.Updater(objectSpace, versionFromDB);
            return new ModuleUpdater[] { updater };
        }
        public override void Setup(XafApplication application)
        {
            base.Setup(application);
            // Manage various aspects of the application UI and behavior at the module level.
        }
    }
}
