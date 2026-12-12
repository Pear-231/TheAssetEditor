using Editors.AnimationFragmentEditor.AnimationBatchExporter;
using Editors.AnimationFragmentEditor.AnimationFilePreviewEditor;
using Editors.AnimationFragmentEditor.AnimationPack;
using Editors.AnimationFragmentEditor.AnimationPack.Commands;
using Editors.AnimationFragmentEditor.Reports;
using Editors.Shared.Core.Editors.TextEditor;
using Microsoft.Extensions.DependencyInjection;
using Shared.Core.DevConfig;
using Shared.Core.Plugins;
using Shared.Core.ToolCreation;
using Shared.Ui.BaseDialogs.PackFileTree.ContextMenu;

[assembly: AssetEditorPlugin(typeof(Editors.AnimationFragmentEditor.AnimationFragmentEditorPlugin))]

namespace Editors.AnimationFragmentEditor
{
    public class AnimationFragmentEditorPlugin : AssetEditorPlugin
    {
        public static readonly EditorId AnimationPackEditor = new("AnimationPack_Editor");
        public static readonly EditorId AnimTextEditor = new("XML_Anim_Editor");
        public static readonly EditorId InvBoneTextEditor = new("XML_InvBoneEditor");
        public static readonly EditorId AnimationBatchExporterEditor = new("AnimationBatchExporter_Editor");

        public override PluginInfo Info => new("animation-pack-editor", "Animation Pack Editor");

        public override void ConfigureServices(IServiceCollection services)
        {
            services.AddTransient<CreateEmptyWarhammer3AnimSetFileCommand>();
            services.AddTransient<NewWarhammer3AnimPackCommand>();
            services.AddTransient<NewThreeKingdomsAnimPackCommand>();
            services.AddSingleton<IPackFileContextMenuRegistration, AnimationPackFileContextMenuRegistration>();
            services.AddTransient<ExportAnimationSlotCommand>();
            services.AddTransient<RemoveSelectedFileCommand>();
            services.AddTransient<RenameSelectedFileCommand>();

            RegisterAnimPack(services);
            RegisterAnimFileViewer(services);
            RegisterBatchConverter(services);

            services.AddTransient<GenerateMetaJsonDataReportCommand>();
            services.AddTransient<AnimMetaDataJsonGenerator>();

            RegisterAllAsInterface<IDeveloperConfiguration>(services, ServiceLifetime.Transient);
        }

        public override void Register(IPluginRegistrar registrar)
        {
            registrar
                .AddEditor<AnimPackViewModel, AnimationPackView>(AnimationPackEditor, "Animation Pack Editor")
                .AddExtension(".animpack", EditorPriority.High)
                .AddToToolsMenu(ToolsMenuSection.Animation);

            registrar
                .AddEditor<TextEditorViewModel<AnimFileToTextConverter>, TextEditorView>(AnimTextEditor, "Animation Text Viewer")
                .AddExtension(".anim", EditorPriority.Default);

            registrar
                .AddEditor<TextEditorViewModel<InvMatrixToTextConverter>, TextEditorView>(InvBoneTextEditor, "Inverse Bone Matrix Viewer")
                .AddExtension(".bone_inv_trans_mats", EditorPriority.Default);


            registrar
                .AddEditor<AnimationBatchExportViewModel, AnimationBatchExportView>(AnimationBatchExporterEditor, "Animation Batch Exporter")
                .AddToToolsMenu(ToolsMenuSection.Animation);

            // Dumps the animation tables as XML, which needs this plugin's converter, with the META files and .anim headers as JSON
            registrar.AddMenuItem<GenerateMetaJsonDataReportCommand>(MainMenu.Reports, "MenuBar.Reports.MetaJsons");
        }

        private static void RegisterAnimFileViewer(IServiceCollection services)
        {
            services.AddTransient<AnimFileToTextConverter>();
            services.AddTransient<TextEditorViewModel<AnimFileToTextConverter>>();

            services.AddTransient<InvMatrixToTextConverter>();
            services.AddTransient<TextEditorViewModel<InvMatrixToTextConverter>>();
        }

        private static void RegisterBatchConverter(IServiceCollection services)
        {
            services.AddTransient<AnimationBatchExportViewModel>();
            services.AddTransient<AnimationBatchExportView>();
        }

        private static void RegisterAnimPack(IServiceCollection services)
        {
            services.AddTransient<AnimationPackView>();
            services.AddTransient<AnimPackViewModel>();
        }
    }

    public class AnimationPackFileContextMenuRegistration : IPackFileContextMenuRegistration
    {
        public void Register(PackFileContextMenuRegistry registry)
        {
            registry.RegisterPackFileContextMenuItem<NewWarhammer3AnimPackCommand>(ContextMenuType.MainApplication, path: ContextMenuGroups.New, priority: 1, ContextMenuCluster.ContentTransfer);
            registry.RegisterPackFileContextMenuItem<NewThreeKingdomsAnimPackCommand>(ContextMenuType.MainApplication, path: ContextMenuGroups.New, priority: 2, ContextMenuCluster.ContentTransfer);
        }
    }
}
