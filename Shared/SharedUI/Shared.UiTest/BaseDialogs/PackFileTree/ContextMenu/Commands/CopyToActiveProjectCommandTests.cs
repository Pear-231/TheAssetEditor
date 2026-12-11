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
    internal class CopyToActiveProjectCommandTests : ContextMenuCommandTestBase
    {
        [Test]
        public void ShouldAdd_FileInPack_ReturnsTrue()
        {
            var source = AddPackFiles(false, "source", "c:\\source.pack", ["folder\\file.txt"]);
            var project = AddProject("project");
            _packFileService.SetActiveProject(project);
            var node = TreeNodeHelper.FindNode(PackFileBrowser(), source, "folder\\file.txt");

            var command = new CopyToActiveProjectCommand(_packFileService, new Mock<IStandardDialogs>().Object, new LocalizationManager(), MockScopedLogger.Create());

            Assert.That(command.ShouldAdd(node), Is.True);
        }

        [Test]
        public void IsEnabled_FileInPack_ReturnsTrue()
        {
            var source = AddPackFiles(false, "source", "c:\\source.pack", ["folder\\file.txt"]);
            var project = AddProject("project");
            _packFileService.SetActiveProject(project);
            var node = TreeNodeHelper.FindNode(PackFileBrowser(), source, "folder\\file.txt");

            var command = new CopyToActiveProjectCommand(_packFileService, new Mock<IStandardDialogs>().Object, new LocalizationManager(), MockScopedLogger.Create());

            Assert.That(command.IsEnabled(node), Is.True);
        }

        [Test]
        public void Execute_FolderInPack_CopiesItsFilesToActiveProject()
        {
            var source = AddPackFiles(false, "source", "c:\\source.pack", ["folder\\file.txt"]);
            var project = AddProject("project");
            _packFileService.SetActiveProject(project);
            var root = PackFileBrowser().Files.First(x => (x as RootTreeNode)!.Owner == source);
            var folder = root.Children.First(x => x.NodeType == NodeType.Directory);
            var dialogs = new Mock<IStandardDialogs>();
            dialogs.Setup(x => x.ShowWaitCursor()).Returns(new Mock<IWaitCursor>().Object);
            var command = new CopyToActiveProjectCommand(_packFileService, dialogs.Object, new LocalizationManager(), MockScopedLogger.Create());
            command.Configure(folder);

            command.Execute();

            Assert.That(_packFileService.FindFile("folder\\file.txt", project), Is.Not.Null);
        }

        [TestCase(true, false, false, false, true, TestName = "WritableActiveProject_CanCopy")]
        [TestCase(false, false, false, false, false, TestName = "NoActiveProject_CannotCopy")]
        [TestCase(true, true, false, false, false, TestName = "ReadOnlyActiveProject_CannotCopy")]
        [TestCase(true, false, true, false, false, TestName = "CaActiveProject_CannotCopy")]
        [TestCase(true, false, false, true, false, TestName = "FileAlreadyInActiveProject_CannotCopy")]
        public void ShouldAddAndExecute_RequireWritableActiveProjectOtherThanSource(
            bool hasActiveProject, bool isReadOnly, bool isCaPackFile, bool nodeIsInActiveProject, bool canCopy)
        {
            var activeProject = new Mock<IPackFileContainer>();
            activeProject.SetupGet(item => item.Name).Returns("activeProject");
            activeProject.SetupGet(item => item.IsReadOnly).Returns(isReadOnly);
            activeProject.SetupGet(item => item.IsCaPackFile).Returns(isCaPackFile);
            var source = nodeIsInActiveProject ? activeProject.Object : CreateContainer(isCa: true);
            var node = CreateNodePath(CreateRoot(source), "file.txt");
            var packFileService = CreatePackFileService(source);
            packFileService.Setup(service => service.GetActiveProject()).Returns(hasActiveProject ? activeProject.Object : null);
            var dialogs = new Mock<IStandardDialogs>();
            dialogs.Setup(dialog => dialog.ShowWaitCursor()).Returns(new Mock<IWaitCursor>().Object);
            var command = new CopyToActiveProjectCommand(packFileService.Object, dialogs.Object, new LocalizationManager(), MockScopedLogger.Create());

            Assert.That(command.ShouldAdd(node), Is.EqualTo(canCopy));

            command.Configure(node);
            command.Execute();

            packFileService.Verify(service => service.CopyFileFromOtherPackFile(source, "file.txt", activeProject.Object), canCopy ? Times.Once() : Times.Never());
        }
    }
}
