using Microsoft.Extensions.DependencyInjection;
using Shared.Core.DependencyInjection;
using Shared.Core.PackFiles;
using Shared.Core.Plugins;
using Shared.Core.Services;
using Shared.Core.ToolCreation;
using Shared.Ui.BaseDialogs.PackFileTree;
using Shared.Ui.BaseDialogs.PackFileTree.ContextMenu;
using Shared.Ui.BaseDialogs.PackFileTree.ContextMenu.Commands;
using Shared.Ui.BaseDialogs.StandardDialog;
using Shared.Ui.BaseDialogs.StandardDialog.LongRunningTask;
using Shared.Ui.BaseDialogs.ToolSelector;
using Shared.Ui.Common;

namespace Shared.Ui
{
    public class DependencyInjectionContainer : DependencyContainer
    {
        public DependencyInjectionContainer()
        {
        }

        public override IReadOnlyList<Type> ExtensionPoints => [typeof(IPackFileContextMenuRegistration), typeof(IPackFileTooltipProvider)];

        public override void ConfigureServices(IServiceCollection services)
        {
            // Implement required interfaces
            services.AddScoped<IWindowsKeyboard, WindowKeyboard>();
            services.AddSingleton<IMessageDialogs, MessageDialogs>();
            services.AddScoped<IStandardDialogs, StandardDialogs>();
            services.AddScoped<IPackFileDialogs, PackFileDialogs>();
            services.AddSingleton<ILongRunningTaskRunner, LongRunningTaskRunner>();
            services.AddTransient<IToolSelectorUiProvider, ToolSelectorUiProvider>();
            services.AddScoped<PackFileTreeViewFactory>();
            services.AddSingleton<PackFileIconLookup>();
            // Scoped, so a plugin's provider may be any lifetime
            services.AddScoped<PackFileTooltipService>();

            // Context menu
            services.AddSingleton(provider =>
            {
                var registry = new PackFileContextMenuRegistry();
                RegisterPackFileContextMenuItems(registry);
                RegisterNewFileTemplates(registry, provider.GetServices<NewFileTemplate>());

                foreach (var registration in provider.GetServices<IPackFileContextMenuRegistration>())
                    registration.Register(registry);

                return registry;
            });
            services.AddScoped<PackFileContextMenuComposer>();

            // Transient: each menu item's command holds the node its menu was opened on
            services.AddTransient<CopyNodePathCommand>();
            services.AddTransient<ChangeOutputLocationCommand>();
            services.AddTransient<ClosePackContainerFileCommand>();
            services.AddTransient<CopyToActiveProjectCommand>();
            services.AddTransient<CopyToActivePackCommand>();
            services.AddTransient<CreateFolderCommand>();
            services.AddTransient<CollapseNodeCommand>();
            services.AddTransient<DuplicateNodeCommand>();
            services.AddTransient<DeleteNodeCommand>();
            services.AddTransient<ExportToDirectoryCommand>();
            services.AddTransient<ExpandNodeCommand>();
            services.AddTransient<ImportDirectoryCommand>();
            services.AddTransient<ImportFileCommand>();
            services.AddTransient<RenameNodeCommand>();
            services.AddTransient<OpenNodeInNotepadCommand>();
            services.AddTransient<OpenNodeInHxDCommand>();
            services.AddTransient<OpenPackInFileExplorerCommand>();
            services.AddTransient<ReloadPackFromDiskCommand>();
            services.AddTransient<BuildPackCommand>();
            services.AddTransient<BuildPackToCommand>();
            services.AddTransient<SavePackAsCommand>();
            services.AddTransient<SavePackCommand>();
            services.AddTransient<SetAsActiveProjectCommand>();
            services.AddTransient<SetAsActivePackCommand>();
            services.AddTransient<ToggleIgnoredForSerializationCommand>();
        }

        // Plugin templates follow the built-in New items in registration order
        private static void RegisterNewFileTemplates(PackFileContextMenuRegistry registry, IEnumerable<NewFileTemplate> templates)
        {
            var priority = 100;
            foreach (var template in templates)
            {
                registry.RegisterPackFileContextMenuItem(sp => ActivatorUtilities.CreateInstance<NewFileFromTemplateCommand>(sp, template),
                    ContextMenuType.MainApplication, path: ContextMenuGroups.New, priority: priority++, ContextMenuCluster.ContentTransfer);
            }
        }

        private static void RegisterPackFileContextMenuItems(PackFileContextMenuRegistry registry)
        {
            // MainApplication context menu
            registry.RegisterPackFileContextMenuItem<SavePackCommand>(ContextMenuType.MainApplication, path: "", priority: 0, ContextMenuCluster.PackFileOperation);
            registry.RegisterPackFileContextMenuItem<BuildPackCommand>(ContextMenuType.MainApplication, path: "", priority: 0, ContextMenuCluster.PackFileOperation);
            registry.RegisterPackFileContextMenuItem<SavePackAsCommand>(ContextMenuType.MainApplication, path: "", priority: 10, ContextMenuCluster.PackFileOperation);
            registry.RegisterPackFileContextMenuItem<BuildPackToCommand>(ContextMenuType.MainApplication, path: "", priority: 10, ContextMenuCluster.PackFileOperation);
            registry.RegisterPackFileContextMenuItem<SetAsActiveProjectCommand>(ContextMenuType.MainApplication, path: "", priority: 20, ContextMenuCluster.PackFileOperation);
            registry.RegisterPackFileContextMenuItem<SetAsActivePackCommand>(ContextMenuType.MainApplication, path: "", priority: 20, ContextMenuCluster.PackFileOperation);
            registry.RegisterPackFileContextMenuItem<ChangeOutputLocationCommand>(ContextMenuType.MainApplication, path: "", priority: 30, ContextMenuCluster.PackFileOperation);
            registry.RegisterPackFileContextMenuItem<ReloadPackFromDiskCommand>(ContextMenuType.MainApplication, path: "", priority: 35, ContextMenuCluster.PackFileOperation);
            registry.RegisterPackFileContextMenuItem<ClosePackContainerFileCommand>(ContextMenuType.MainApplication, path: "", priority: 40, ContextMenuCluster.PackFileOperation);

            registry.RegisterPackFileContextMenuItem<CreateFolderCommand>(ContextMenuType.MainApplication, path: ContextMenuGroups.New, priority: 0, ContextMenuCluster.ContentTransfer);
            registry.RegisterPackFileContextMenuItem<ImportFileCommand>(ContextMenuType.MainApplication, path: ContextMenuGroups.Import, priority: 10, ContextMenuCluster.ContentTransfer);
            registry.RegisterPackFileContextMenuItem<ImportDirectoryCommand>(ContextMenuType.MainApplication, path: ContextMenuGroups.Import, priority: 11, ContextMenuCluster.ContentTransfer);
            registry.RegisterPackFileContextMenuItem<ExportToDirectoryCommand>(ContextMenuType.MainApplication, path: "", priority: 20, ContextMenuCluster.ContentTransfer);

            registry.RegisterPackFileContextMenuItem<RenameNodeCommand>(ContextMenuType.MainApplication, path: "", priority: 0, ContextMenuCluster.FileOperation);
            registry.RegisterPackFileContextMenuItem<DeleteNodeCommand>(ContextMenuType.MainApplication, path: "", priority: 10, ContextMenuCluster.FileOperation);
            registry.RegisterPackFileContextMenuItem<DuplicateNodeCommand>(ContextMenuType.MainApplication, path: "", priority: 20, ContextMenuCluster.FileOperation);
            registry.RegisterPackFileContextMenuItem<CopyToActiveProjectCommand>(ContextMenuType.MainApplication, path: "", priority: 30, ContextMenuCluster.FileOperation);
            registry.RegisterPackFileContextMenuItem<CopyToActivePackCommand>(ContextMenuType.MainApplication, path: "", priority: 30, ContextMenuCluster.FileOperation);

            registry.RegisterPackFileContextMenuItem<CopyNodePathCommand>(ContextMenuType.MainApplication, path: "", priority: 0, ContextMenuCluster.InspectAndOpen);
            registry.RegisterPackFileContextMenuItem<OpenPackInFileExplorerCommand>(ContextMenuType.MainApplication, path: "", priority: 10, ContextMenuCluster.InspectAndOpen);
            registry.RegisterPackFileContextMenuItem<OpenNodeInHxDCommand>(ContextMenuType.MainApplication, path: ContextMenuGroups.OpenWith, priority: 20, ContextMenuCluster.InspectAndOpen);
            registry.RegisterPackFileContextMenuItem<OpenNodeInNotepadCommand>(ContextMenuType.MainApplication, path: ContextMenuGroups.OpenWith, priority: 30, ContextMenuCluster.InspectAndOpen);

            registry.RegisterPackFileContextMenuItem<ToggleIgnoredForSerializationCommand>(ContextMenuType.MainApplication, path: "", priority: 0, ContextMenuCluster.Serialisation);

            registry.RegisterPackFileContextMenuItem<ExpandNodeCommand>(ContextMenuType.MainApplication, path: "", priority: 0, ContextMenuCluster.ViewState);
            registry.RegisterPackFileContextMenuItem<CollapseNodeCommand>(ContextMenuType.MainApplication, path: "", priority: 10, ContextMenuCluster.ViewState);

            // Simple context menu
            registry.RegisterPackFileContextMenuItem<CreateFolderCommand>(ContextMenuType.Simple, path: ContextMenuGroups.New, priority: 0, ContextMenuCluster.ContentTransfer);
            registry.RegisterPackFileContextMenuItem<ExpandNodeCommand>(ContextMenuType.Simple, path: "", priority: 0, ContextMenuCluster.ViewState);
            registry.RegisterPackFileContextMenuItem<CollapseNodeCommand>(ContextMenuType.Simple, path: "", priority: 10, ContextMenuCluster.ViewState);
        }
    }
}
