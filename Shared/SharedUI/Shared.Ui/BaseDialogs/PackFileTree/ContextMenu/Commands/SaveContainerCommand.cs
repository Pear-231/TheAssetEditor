using Shared.Core.Games;
using Shared.Core.PackFiles.Utility;
using Shared.Core.Services;
using Shared.Ui.BaseDialogs.PackFileTree.Utility;

namespace Shared.Ui.BaseDialogs.PackFileTree.ContextMenu.Commands
{
    // Saves a writable root of one kind where it belongs: a pack to its file, a project to its output pack
    public abstract class SaveContainerCommand(
        PackSaveService packSaveService,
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

            packSaveService.Save(container);
        }
    }
}
