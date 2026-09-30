using System.IO;
using Shared.Core.ErrorHandling;
using Shared.Core.PackFiles;
using Shared.Core.PackFiles.Models;
using Shared.Core.PackFiles.Models.FileSources;
using Shared.Core.Services;
using Shared.Ui.BaseDialogs.PackFileTree.Utility;

namespace Shared.Ui.BaseDialogs.PackFileTree.ContextMenu.Commands
{
    public class DuplicateFileCommand(IPackFileService packFileService, IStandardDialogs standardDialogs, LocalizationManager localizationManager, IScopedLogger scopedLogger) : IContextMenuCommand
    {
        private readonly ILogger _logger = scopedLogger.ForContext<DuplicateFileCommand>();

        public string GetDisplayName(TreeNode node) => localizationManager.Get("PackFileTree.ContextMenu.Duplicate");

        public bool ShouldAdd(TreeNode node)
        {
            var container = TreeNodeHelper.GetPackFileContainer(node);
            var packFile = TreeNodeHelper.GetPackFile(node);
            return node.NodeType == NodeType.File && packFile != null && container is { IsReadOnly: false };
        }

        public bool IsEnabled(TreeNode node) => true;

        private TreeNode _node = null!;

        public void Configure(TreeNode node)
        {
            _node = node;
        }

        public void Execute()
        {
            var packFile = TreeNodeHelper.GetPackFile(_node);
            if (packFile == null)
                return;

            _logger.Here().Information($"Duplicating file node '{CommandLoggingHelper.DescribeNode(_node)}'");
            DuplicatePackFile(packFile);
        }

        public void DuplicatePackFile(PackFile item)
        {
            var fileName = item.Name;
            var extension = "";
            if (Path.HasExtension(item.Name) == true)
            {
                var index = item.Name.IndexOf('.');
                fileName = item.Name.Substring(0, index);
                extension = item.Name.Substring(index);
            }
            var newName = fileName + "_copy" + extension;
            ReadAndSave(newName, item);
        }

        private void ReadAndSave(string newName, PackFile item)
        {
            var activeContainer = packFileService.GetActiveContainer();
            if (activeContainer == null)
            {
                _logger.Here().Warning($"Duplicate requested for '{item.Name}' but no active project or pack is selected");
                standardDialogs.ShowDialogBox("No active project or pack selected.");
                return;
            }

            var bytes = item.DataSource.ReadData();
            var packFile = new PackFile(newName, new MemorySource(bytes));
            var parentPath = packFileService.GetFullPath(item);
            var path = Path.GetDirectoryName(parentPath);
            var duplicatePath = string.IsNullOrWhiteSpace(path) ? newName : $"{path}\\{newName}";

            var fileEntry = new NewPackFileEntry(path, packFile);
            packFileService.AddFilesToPack(activeContainer, [fileEntry]);
            _logger.Here().Information($"Duplicated file '{parentPath}' as '{duplicatePath}' in active container '{CommandLoggingHelper.DescribePack(activeContainer)}'");
        }
    }
}
