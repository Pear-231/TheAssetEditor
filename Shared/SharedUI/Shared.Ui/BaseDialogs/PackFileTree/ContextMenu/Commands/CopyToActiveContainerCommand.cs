using Shared.Core.PackFiles;
using Shared.Core.PackFiles.Models;
using Shared.Core.Services;
using Shared.Ui.BaseDialogs.PackFileTree.Utility;

namespace Shared.Ui.BaseDialogs.PackFileTree.ContextMenu.Commands
{
    public abstract class CopyToActiveContainerCommand(
        IPackFileService packFileService,
        IStandardDialogs standardDialogs,
        LocalizationManager localizationManager,
        ILogger logger,
        PackFileContainerType destinationType,
        string displayNameKey) : IContextMenuCommand
    {
        private TreeNode? _node;

        protected virtual bool IsAvailable => true;

        public string GetDisplayName(TreeNode node) => localizationManager.Get(displayNameKey);

        public bool ShouldAdd(TreeNode node)
        {
            var destination = GetEligibleDestination();
            var source = TreeNodeHelper.GetPackFileContainer(node);
            return destination != null && source != null && source != destination;
        }

        public bool IsEnabled(TreeNode node) => ShouldAdd(node);

        public void Configure(TreeNode node) => _node = node;

        public void Execute()
        {
            var node = _node;
            var destination = GetEligibleDestination();
            if (destination == null)
            {
                logger.Here().Warning($"Copy blocked because there is no active writable {destinationType} for '{CommandLoggingHelper.DescribeNode(node)}'");
                standardDialogs.ShowDialogBox("The active destination is no longer available.");
                return;
            }

            var source = TreeNodeHelper.GetPackFileContainer(node);
            if (node == null || source == null)
            {
                logger.Here().Warning($"Copy blocked because no source container was resolved for '{CommandLoggingHelper.DescribeNode(node)}'");
                standardDialogs.ShowDialogBox("Unable to resolve selected packfile");
                return;
            }

            if (source == destination)
                return;

            using (standardDialogs.ShowWaitCursor())
            {
                var files = node.GetAllChildFileNodes();
                logger.Here().Information($"Copying {files.Count} file(s) from '{CommandLoggingHelper.DescribeNode(node)}' to '{CommandLoggingHelper.DescribePack(destination)}'");
                foreach (var file in files)
                    packFileService.CopyFileFromOtherPackFile(source, file.GetFullPath(), destination);

                logger.Here().Information($"Copied {files.Count} file(s) from '{CommandLoggingHelper.DescribeNode(node)}' to '{CommandLoggingHelper.DescribePack(destination)}'");
            }
        }

        private IPackFileContainer? GetEligibleDestination()
        {
            if (!IsAvailable || packFileService.GetEditablePack() is not { IsReadOnly: false, IsCaPackFile: false } destination)
                return null;

            return destination.ContainerType == destinationType ? destination : null;
        }
    }
}
