using Shared.Core.PackFiles;
using Shared.Core.PackFiles.Models;
using Shared.Core.PackFiles.Models.FileSources;
using Shared.Core.PackFiles.Utility;
using Shared.Core.Services;
using Shared.GameFormats.AnimationPack;
using Shared.Ui.BaseDialogs.PackFileTree;
using Shared.Ui.BaseDialogs.PackFileTree.ContextMenu.Commands;

namespace Editors.AnimationFragmentEditor.AnimationPack.Commands
{
    // Creates an empty AnimPack in the pack or project that was right-clicked
    public abstract class NewAnimPackCommand(
        IPackFileService packFileService,
        IStandardDialogs standardDialogs,
        LocalizationManager localizationManager,
        ILogger logger,
        string displayNameKey) : IContextMenuCommand
    {
        private const string Folder = @"animations\database\battle\bin";

        private IPackFileContainer? _container;

        public string GetDisplayName(TreeNode node) => localizationManager.Get(displayNameKey);
        public bool ShouldAdd(TreeNode node) => GetContainer(node) != null;
        public bool IsEnabled(TreeNode node) => true;

        public void Configure(TreeNode node) => _container = GetContainer(node);

        public void Execute()
        {
            if (_container == null)
                return;

            var input = standardDialogs.ShowTextInputDialog(localizationManager.Get("AnimPackEditor.NewAnimPackName"));
            if (!input.Result || string.IsNullOrWhiteSpace(input.Text))
                return;

            var fileName = SaveUtility.EnsureEnding(input.Text.Trim(), ".animpack");
            var path = $"{Folder}\\{fileName}";
            if (packFileService.IsPathTaken(_container, path))
            {
                standardDialogs.ShowDialogBox(string.Format(localizationManager.Get("AnimPackEditor.FileExists"), path), localizationManager.Get("Dialog.ErrorTitle"));
                return;
            }

            var bytes = AnimationPackSerializer.ConvertToBytes(new AnimationPackFileDatabase("Placeholder"));
            packFileService.AddFilesToPack(_container, [new NewPackFileEntry(Folder, new PackFile(fileName, new MemorySource(bytes)))]);
            logger.Here().Information($"Created AnimPack '{path}' in '{_container.Name}'");
        }

        private static IPackFileContainer? GetContainer(TreeNode node)
        {
            return node is RootTreeNode { Owner: { IsReadOnly: false, IsCaPackFile: false } container } ? container : null;
        }
    }
}
