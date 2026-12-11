using Moq;
using Shared.Core.PackFiles.Models;
using Shared.Core.Services;
using Shared.Ui.BaseDialogs.PackFileTree;
using Shared.Ui.BaseDialogs.PackFileTree.ContextMenu.Commands;
using Shared.Ui.BaseDialogs.PackFileTree.Utility;
using Test.TestingUtility.TestUtility;

namespace Shared.UiTest.BaseDialogs.PackFileTree.ContextMenu.Commands
{
    [TestFixture]
    internal class CopyToActivePackCommandTests : ContextMenuCommandTestBase
    {
        [Test]
        public void ShouldAdd_FileInAnotherPack_ReturnsTrue()
        {
            var source = AddPackFiles(false, "source", "c:\\source.pack", ["folder\\file.txt"]);
            var target = AddPackFiles(false, "target", "c:\\target.pack", []);
            _packFileService.SetActivePack(target);
            var node = TreeNodeHelper.FindNode(PackFileBrowser(), source, "folder\\file.txt");

            var command = new CopyToActivePackCommand(_packFileService, new Mock<IStandardDialogs>().Object, CreateSettings(true), new LocalizationManager(), MockScopedLogger.Create());

            Assert.That(command.ShouldAdd(node), Is.True);
        }

        [Test]
        public void ShouldAdd_RootOfAnotherPack_ReturnsTrue()
        {
            var source = AddPackFiles(false, "source", "c:\\source.pack", ["folder\\file.txt"]);
            var target = AddPackFiles(false, "target", "c:\\target.pack", []);
            _packFileService.SetActivePack(target);
            var root = PackFileBrowser().Files.First(x => (x as RootTreeNode)!.Owner == source);

            var command = new CopyToActivePackCommand(_packFileService, new Mock<IStandardDialogs>().Object, CreateSettings(true), new LocalizationManager(), MockScopedLogger.Create());

            Assert.That(command.ShouldAdd(root), Is.True);
        }

        [Test]
        public void IsEnabled_FileInAnotherPack_ReturnsTrue()
        {
            var source = AddPackFiles(false, "source", "c:\\source.pack", ["folder\\file.txt"]);
            var target = AddPackFiles(false, "target", "c:\\target.pack", []);
            _packFileService.SetActivePack(target);
            var node = TreeNodeHelper.FindNode(PackFileBrowser(), source, "folder\\file.txt");

            var command = new CopyToActivePackCommand(_packFileService, new Mock<IStandardDialogs>().Object, CreateSettings(true), new LocalizationManager(), MockScopedLogger.Create());

            Assert.That(command.IsEnabled(node), Is.True);
        }

        [Test]
        public void Execute_FolderInAnotherPack_CopiesItsFilesToActivePack()
        {
            var source = AddPackFiles(false, "source", "c:\\source.pack", ["folder\\file.txt"]);
            var target = AddPackFiles(false, "target", "c:\\target.pack", []);
            _packFileService.SetActivePack(target);
            var root = PackFileBrowser().Files.First(x => (x as RootTreeNode)!.Owner == source);
            var folder = root.Children.First(x => x.NodeType == NodeType.Directory);
            var dialogs = new Mock<IStandardDialogs>();
            dialogs.Setup(x => x.ShowWaitCursor()).Returns(new Mock<IWaitCursor>().Object);
            var command = new CopyToActivePackCommand(_packFileService, dialogs.Object, CreateSettings(true), new LocalizationManager(), MockScopedLogger.Create());
            command.Configure(folder);

            command.Execute();

            Assert.That(_packFileService.FindFile("folder\\file.txt", target), Is.Not.Null);
        }

        [TestCase(true, true, false, false, false, true, TestName = "WritableActivePackWithDirectPackEditing_CanCopy")]
        [TestCase(false, true, false, false, false, false, TestName = "NoActivePack_CannotCopy")]
        [TestCase(true, false, false, false, false, false, TestName = "DirectPackEditingDisabled_CannotCopy")]
        [TestCase(true, true, true, false, false, false, TestName = "ReadOnlyActivePack_CannotCopy")]
        [TestCase(true, true, false, true, false, false, TestName = "CaActivePack_CannotCopy")]
        [TestCase(true, true, false, false, true, false, TestName = "FileAlreadyInActivePack_CannotCopy")]
        public void ShouldAddAndExecute_RequireWritableActivePackOtherThanSource(
            bool hasActivePack, bool enableDirectPackEditing, bool isReadOnly, bool isCaPackFile, bool nodeIsInActivePack, bool canCopy)
        {
            var activePack = new Mock<IPackFileContainer>();
            activePack.SetupGet(item => item.Name).Returns("activePack");
            activePack.SetupGet(item => item.IsReadOnly).Returns(isReadOnly);
            activePack.SetupGet(item => item.IsCaPackFile).Returns(isCaPackFile);
            var source = nodeIsInActivePack ? activePack.Object : CreateContainer(isCa: true);
            var node = CreateNodePath(CreateRoot(source), "file.txt");
            var packFileService = CreatePackFileService(source);
            packFileService.Setup(service => service.GetActivePack()).Returns(hasActivePack ? activePack.Object : null);
            var dialogs = new Mock<IStandardDialogs>();
            dialogs.Setup(dialog => dialog.ShowWaitCursor()).Returns(new Mock<IWaitCursor>().Object);
            var command = new CopyToActivePackCommand(packFileService.Object, dialogs.Object, CreateSettings(enableDirectPackEditing), new LocalizationManager(), MockScopedLogger.Create());

            Assert.That(command.ShouldAdd(node), Is.EqualTo(canCopy));

            command.Configure(node);
            command.Execute();

            packFileService.Verify(service => service.CopyFileFromOtherPackFile(source, "file.txt", activePack.Object), canCopy ? Times.Once() : Times.Never());
        }
    }
}
