using Shared.Core.Events;
using Shared.Core.Services;
using Shared.Ui.BaseDialogs.PackFileTree;
using Shared.Ui.BaseDialogs.PackFileTree.ContextMenu.Commands;
using Shared.Ui.BaseDialogs.PackFileTree.Utility;

namespace Editors.Shared.Core.ImportExport.Importing
{
    /// <summary>
    /// An Import submenu item for one importer: a plugin that adds an <see cref="IImporterViewModel"/> adds one of these
    /// too, so the importer is offered only while its plugin is on.
    /// </summary>
    public abstract class ImporterContextMenuCommand(IUiCommandFactory uiCommandFactory, LocalizationManager localizationManager, Type importerType, string displayNameKey) : IContextMenuCommand
    {
        private TreeNode _node = null!;

        public string GetDisplayName(TreeNode node) => localizationManager.Get(displayNameKey);

        public bool ShouldAdd(TreeNode node)
        {
            var container = TreeNodeHelper.GetPackFileContainer(node);
            return node.NodeType != NodeType.File && container is { IsReadOnly: false, IsCaPackFile: false };
        }

        public bool IsEnabled(TreeNode node) => true;

        public void Configure(TreeNode node) => _node = node;

        public void Execute()
        {
            var container = TreeNodeHelper.GetPackFileContainer(_node);
            if (container == null)
                return;

            uiCommandFactory.Create<DisplayImportFileToolCommand>(x => x.Configure(container, _node.GetFullPath(), importerType)).Execute();
        }
    }
}
