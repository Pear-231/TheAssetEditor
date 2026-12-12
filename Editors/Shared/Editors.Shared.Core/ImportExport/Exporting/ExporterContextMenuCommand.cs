using Shared.Core.Events;
using Shared.Core.Services;
using Shared.Ui.BaseDialogs.PackFileTree;
using Shared.Ui.BaseDialogs.PackFileTree.ContextMenu.Commands;
using Shared.Ui.BaseDialogs.PackFileTree.Utility;

namespace Editors.Shared.Core.ImportExport.Exporting
{
    /// <summary>
    /// An Export as submenu item for one exporter: a plugin that adds an <see cref="IExporterViewModel"/> adds one of
    /// these too, so the format is offered only for files the exporter takes, and only while its plugin is on.
    /// </summary>
    public abstract class ExporterContextMenuCommand(IUiCommandFactory uiCommandFactory, IEnumerable<IExporterViewModel> exporterViewModels, LocalizationManager localizationManager, Type exporterType, string displayNameKey) : IContextMenuCommand
    {
        private TreeNode _node = null!;

        public string GetDisplayName(TreeNode node) => localizationManager.Get(displayNameKey);

        public bool ShouldAdd(TreeNode node)
        {
            var packFile = TreeNodeHelper.GetPackFile(node);
            var exporter = exporterViewModels.FirstOrDefault(x => x.GetType() == exporterType);
            return packFile != null && exporter != null && exporter.CanExportFile(packFile) != ExportSupportEnum.NotSupported;
        }

        public bool IsEnabled(TreeNode node) => true;

        public void Configure(TreeNode node) => _node = node;

        public void Execute()
        {
            var packFile = TreeNodeHelper.GetPackFile(_node);
            if (packFile == null)
                return;

            uiCommandFactory.Create<DisplayExportFileToolCommand>(x => x.Configure(packFile, exporterType)).Execute();
        }
    }
}
