using Shared.Core.Games;
using Shared.Core.PackFiles;
using Shared.Core.Services;
using Shared.Ui.BaseDialogs.PackFileTree.Utility;

namespace Shared.Ui.BaseDialogs.PackFileTree.ContextMenu.Commands
{
    // Writes a writable root of one kind to a .pack the user chooses
    public abstract class SaveContainerAsCommand(
        IPackFileService packFileService,
        IStandardDialogs standardDialogs,
        LocalizationManager localization,
        ILogger logger,
        PackFileContainerType containerType,
        string displayNameKey) : IContextMenuCommand
    {
        private TreeNode _node = null!;

        public string GetDisplayName(TreeNode node) => localization.Get(displayNameKey);

        public bool ShouldAdd(TreeNode node)
        {
            var container = TreeNodeHelper.GetPackFileContainer(node);
            return node.NodeType == NodeType.Root && container is { IsReadOnly: false } && container.ContainerType == containerType;
        }

        public bool IsEnabled(TreeNode node) => true;

        public void Configure(TreeNode node) => _node = node;

        public void Execute()
        {
            var container = NodePack.Find(_node, standardDialogs, localization, logger);
            if (container == null)
                return;

            var packDescription = CommandLoggingHelper.DescribePack(container);
            var saveDialogResult = standardDialogs.ShowSystemSaveFileDialog(container.Name, "PackFile | *.pack", "pack");
            if (!saveDialogResult.Result || string.IsNullOrEmpty(saveDialogResult.FilePath))
            {
                logger.Here().Information($"Save As cancelled for pack file container '{packDescription}'");
                return;
            }

            using (standardDialogs.ShowWaitCursor())
            {
                try
                {
                    logger.Here().Information($"Saving pack file container '{packDescription}' as '{saveDialogResult.FilePath}'");
                    packFileService.SavePackContainer(container, saveDialogResult.FilePath, false);
                    (_node as RootTreeNode)?.UnsavedChanges.ClearAll();
                    logger.Here().Information($"Saved pack file container '{packDescription}' as '{saveDialogResult.FilePath}'");
                }
                catch (Exception e)
                {
                    logger.Here().Error(e, "Exception while saving");
                    standardDialogs.ShowDialogBox(string.Format(localization.Get("PackFileTree.SaveFailed"), e.Message), localization.Get("Dialog.ErrorTitle"));
                }
            }
        }
    }
}
