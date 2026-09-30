using Moq;
using Shared.Core.PackFiles.Models;
using Shared.Core.Services;
using Shared.Core.Settings;
using Shared.TestUtility;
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
        public void ShouldAdd_ReturnsTrueWhenActivePackExists()
        {
            var source = AddPackFiles(false, "source", "c:\\source.pack", ["folder\\file.txt"]);
            var target = AddPackFiles(false, "target", "c:\\target.pack", []);
            _packFileService.SetActivePack(target);

            var viewModel = PackFileBrowser();
            var node = TreeNodeHelper.FindNode(viewModel, source, "folder\\file.txt");

            var command = new CopyToActivePackCommand(_packFileService, new Mock<IStandardDialogs>().Object, CreateSettings(true), new LocalizationManager(), MockScopedLogger.Create());

            Assert.That(command.ShouldAdd(node), Is.True);
        }

        [Test]
        public void ShouldAdd_ReturnsTrueForRootOfDifferentPack()
        {
            var source = AddPackFiles(false, "source", "c:\\source.pack", ["folder\\file.txt"]);
            var target = AddPackFiles(false, "target", "c:\\target.pack", []);
            _packFileService.SetActivePack(target);

            var viewModel = PackFileBrowser();
            var root = viewModel.Files.First(x => (x as RootTreeNode)!.Owner == source);
            var command = new CopyToActivePackCommand(_packFileService, new Mock<IStandardDialogs>().Object, CreateSettings(true), new LocalizationManager(), MockScopedLogger.Create());

            Assert.That(command.ShouldAdd(root), Is.True);
        }

        [Test]
        public void IsEnabled_ReturnsTrue()
        {
            var source = AddPackFiles(false, "source", "c:\\source.pack", ["folder\\file.txt"]);
            var target = AddPackFiles(false, "target", "c:\\target.pack", []);
            _packFileService.SetActivePack(target);
            var viewModel = PackFileBrowser();
            var node = TreeNodeHelper.FindNode(viewModel, source, "folder\\file.txt");

            var command = new CopyToActivePackCommand(_packFileService, new Mock<IStandardDialogs>().Object, CreateSettings(true), new LocalizationManager(), MockScopedLogger.Create());

            Assert.That(command.IsEnabled(node), Is.True);
        }

        [Test]
        public void Execute_CopiesChildFilesToActivePack()
        {
            // Arrange
            var source = AddPackFiles(false, "source", "c:\\source.pack", ["folder\\file.txt"]);
            var target = AddPackFiles(false, "target", "c:\\target.pack", []);
            _packFileService.SetActivePack(target);

            var viewModel = PackFileBrowser();
            var root = viewModel.Files.First(x => (x as RootTreeNode)!.Owner == source);
            var folder = root.Children.First(x => x.NodeType == NodeType.Directory);

            var dialogs = new Mock<IStandardDialogs>();
            var waitCursor = new Mock<IWaitCursor>();
            dialogs.Setup(x => x.ShowWaitCursor()).Returns(waitCursor.Object);

            // Act
            var command = new CopyToActivePackCommand(_packFileService, dialogs.Object, CreateSettings(true), new LocalizationManager(), MockScopedLogger.Create());
            command.Configure(folder);

            command.Execute();

            // Assert
            var copiedFile = target.FindFile("folder\\file.txt");
            Assert.That(copiedFile, Is.Not.Null);
        }

        [TestCase(PackFileContainerType.SystemFolder, false, false, true, false)]
        [TestCase(PackFileContainerType.SystemFolder, true, false, true, false)]
        [TestCase(PackFileContainerType.Normal, true, false, false, true)]
        [TestCase(PackFileContainerType.Normal, false, false, false, false)]
        [TestCase(PackFileContainerType.Normal, true, true, false, false)]
        [TestCase(PackFileContainerType.SystemFolder, true, true, false, false)]
        [TestCase(PackFileContainerType.Database, true, false, false, false)]
        public void Commands_OnlyCopyToTheirOwnActiveDestination(
            PackFileContainerType destinationType, bool directEditingEnabled, bool destinationReadOnly, bool canCopyToProject, bool canCopyToPack)
        {
            var source = CreateContainer(isCa: true);
            source.IsReadOnly = true;
            var node = CreateNodePath(CreateRoot(source), "file.txt");
            var destination = new Mock<IPackFileContainer>();
            destination.SetupGet(item => item.ContainerType).Returns(destinationType);
            destination.SetupGet(item => item.IsReadOnly).Returns(destinationReadOnly);
            var packService = CreatePackFileService(source);
            packService.Setup(service => service.GetActiveContainer()).Returns(destination.Object);
            packService.Setup(service => service.GetActivePack()).Returns(destinationType == PackFileContainerType.Normal ? destination.Object : null);
            packService.Setup(service => service.GetActiveProject()).Returns(destinationType == PackFileContainerType.SystemFolder ? destination.Object : null);
            var dialogs = new Mock<IStandardDialogs>();
            dialogs.Setup(dialog => dialog.ShowWaitCursor()).Returns(new Mock<IWaitCursor>().Object);
            var localisation = new LocalizationManager();
            var logger = MockScopedLogger.Create();
            var project = new CopyToActiveProjectCommand(packService.Object, dialogs.Object, localisation, logger);
            var pack = new CopyToActivePackCommand(packService.Object, dialogs.Object, CreateSettings(directEditingEnabled), localisation, logger);

            Assert.That(project.ShouldAdd(node), Is.EqualTo(canCopyToProject));
            Assert.That(pack.ShouldAdd(node), Is.EqualTo(canCopyToPack));

            project.Configure(node);
            project.Execute();
            packService.Verify(service => service.CopyFileFromOtherPackFile(source, "file.txt", destination.Object),
                canCopyToProject ? Times.Once() : Times.Never());

            packService.Invocations.Clear();
            pack.Configure(node);
            pack.Execute();
            packService.Verify(service => service.CopyFileFromOtherPackFile(source, "file.txt", destination.Object),
                canCopyToPack ? Times.Once() : Times.Never());
        }

        private static ApplicationSettingsService CreateSettings(bool directEditingEnabled)
        {
            var settings = PackFileServiceTestHelper.CreateSettings();
            settings.CurrentSettings.EnableDirectPackEditing = directEditingEnabled;
            return settings;
        }
    }
}
