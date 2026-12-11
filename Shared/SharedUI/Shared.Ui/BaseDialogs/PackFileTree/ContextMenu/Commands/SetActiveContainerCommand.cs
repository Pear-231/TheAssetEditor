using Shared.Core.Games;
using Shared.Core.PackFiles;
using Shared.Core.PackFiles.Models;
using Shared.Core.Services;

namespace Shared.Ui.BaseDialogs.PackFileTree.ContextMenu.Commands
{
    public abstract class SetActiveContainerCommand(
        IPackFileService packFileService,
        LocalizationManager localizationManager,
        ILogger logger,
        PackFileContainerType containerType,
        string displayNameKey,
        Action<IPackFileContainer> activate) : IContextMenuCommand
    {
        private TreeNode? _node;

        protected virtual bool IsAvailable => true;

        public string GetDisplayName(TreeNode node) => localizationManager.Get(displayNameKey);
        public bool ShouldAdd(TreeNode node) => GetEligibleContainer(node) != null;
        public bool IsEnabled(TreeNode node) => ShouldAdd(node);

        public void Configure(TreeNode node) => _node = node;

        public void Execute()
        {
            var container = GetEligibleContainer(_node);
            if (container == null)
            {
                logger.Here().Warning($"Set active {containerType} blocked for '{CommandLoggingHelper.DescribeNode(_node)}'");
                return;
            }

            logger.Here().Information($"Setting pack file container '{CommandLoggingHelper.DescribePack(container)}' as active");
            activate(container);
        }

        private IPackFileContainer? GetEligibleContainer(TreeNode? node)
        {
            if (!IsAvailable || node is not RootTreeNode { Owner: { IsReadOnly: false, IsCaPackFile: false } container })
                return null;

            if (container.ContainerType != containerType || packFileService.GetActiveContainer() == container)
                return null;

            return container;
        }
    }
}
