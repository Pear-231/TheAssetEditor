using System.IO;
using Shared.Core.ErrorHandling;
using Shared.Core.PackFiles;
using Shared.Core.PackFiles.Models;
using Shared.Core.PackFiles.Models.FileSources;
using Shared.Core.Services;
using Shared.Ui.BaseDialogs.PackFileTree.Utility;

namespace Shared.Ui.BaseDialogs.PackFileTree.ContextMenu.Commands
{
    // Only offered in the active pack or project, so the copy lands where the user is working
    public class DuplicateNodeCommand(IPackFileService packFileService, IStandardDialogs standardDialogs, LocalizationManager localization, IScopedLogger scopedLogger) : IContextMenuCommand
    {
        private readonly ILogger _logger = scopedLogger.ForContext<DuplicateNodeCommand>();

        public string GetDisplayName(TreeNode node) => localization.Get("PackFileTree.ContextMenu.Duplicate");

        public bool ShouldAdd(TreeNode node)
        {
            var container = TreeNodeHelper.GetPackFileContainer(node);
            if (container is not { IsReadOnly: false } || container != packFileService.GetActiveContainer())
                return false;

            return (node.NodeType == NodeType.File && TreeNodeHelper.GetPackFile(node) != null) || node.NodeType == NodeType.Directory;
        }

        public bool IsEnabled(TreeNode node) => true;

        private TreeNode _node = null!;

        public void Configure(TreeNode node)
        {
            _node = node;
        }

        public void Execute()
        {
            var container = NodePack.FindEditable(_node, standardDialogs, localization, _logger);
            if (container == null)
                return;

            _logger.Here().Information($"Duplicating node '{CommandLoggingHelper.DescribeNode(_node)}'");
            if (_node.NodeType == NodeType.Directory)
                DuplicateDirectory(container);
            else if (TreeNodeHelper.GetPackFile(_node) is { } packFile)
                DuplicateFile(container, packFile);
        }

        private void DuplicateFile(IPackFileContainer container, PackFile packFile)
        {
            var fileName = packFile.Name;
            var extension = string.Empty;
            if (Path.HasExtension(packFile.Name))
            {
                var index = packFile.Name.IndexOf('.');
                fileName = packFile.Name.Substring(0, index);
                extension = packFile.Name.Substring(index);
            }

            var folder = _node.Parent?.GetFullPath() ?? string.Empty;
            var newName = FindFreeName(container, folder, fileName + "_copy", extension);
            var bytes = packFile.DataSource.ReadData();

            packFileService.AddFilesToPack(container, [new NewPackFileEntry(folder, new PackFile(newName, new MemorySource(bytes)))]);
            _logger.Here().Information($"Duplicated file '{_node.GetFullPath()}' as '{PathOf(folder, newName)}' in '{CommandLoggingHelper.DescribePack(container)}'");
        }

        private void DuplicateDirectory(IPackFileContainer container)
        {
            var sourcePath = _node.GetFullPath();
            var parentFolder = _node.Parent?.GetFullPath() ?? string.Empty;
            var newName = FindFreeName(container, parentFolder, _node.Name + "_copy", string.Empty);
            var destinationPath = PathOf(parentFolder, newName);

            // Folders only exist through their files, so an empty folder has nothing to copy
            var files = _node.GetAllChildFileNodes();
            var entries = files
                .Select(x => (Node: x, PackFile: TreeNodeHelper.GetPackFile(x)))
                .Where(x => x.PackFile != null)
                .Select(x =>
                {
                    var relativeFolder = Path.GetDirectoryName(x.Node.GetFullPath()[(sourcePath.Length + 1)..]) ?? string.Empty;
                    var folder = PathOf(destinationPath, relativeFolder);
                    return new NewPackFileEntry(folder, new PackFile(x.PackFile!.Name, new MemorySource(x.PackFile.DataSource.ReadData())));
                })
                .ToList();

            if (entries.Count == 0)
            {
                _logger.Here().Information($"Duplicate of '{sourcePath}' skipped: the folder has no files");
                return;
            }

            packFileService.AddFilesToPack(container, entries);
            _logger.Here().Information($"Duplicated folder '{sourcePath}' as '{destinationPath}' ({entries.Count} file(s)) in '{CommandLoggingHelper.DescribePack(container)}'");
        }

        // The first free name: _copy, _copy2, _copy3 ...
        private string FindFreeName(IPackFileContainer container, string folder, string nameStart, string extension)
        {
            var newName = nameStart + extension;
            for (var i = 2; IsNameTaken(container, folder, newName); i++)
                newName = nameStart + i + extension;
            return newName;
        }

        // The tree also has empty folders, which the pack doesn't know about
        private bool IsNameTaken(IPackFileContainer container, string folder, string name)
        {
            return _node.Parent?.Children.Any(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase)) == true
                || packFileService.IsPathTaken(container, PathOf(folder, name));
        }

        private static string PathOf(string folder, string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return folder;
            return string.IsNullOrWhiteSpace(folder) ? name : $"{folder}\\{name}";
        }
    }
}
