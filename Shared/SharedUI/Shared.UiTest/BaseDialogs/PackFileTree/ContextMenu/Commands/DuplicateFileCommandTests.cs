using Moq;
using Shared.Core.Services;
using Shared.Ui.BaseDialogs.PackFileTree.ContextMenu.Commands;
using Shared.Ui.BaseDialogs.PackFileTree.Utility;
using Test.TestingUtility.TestUtility;

namespace Shared.UiTest.BaseDialogs.PackFileTree.ContextMenu.Commands
{
    [TestFixture]
    internal class DuplicateFileCommandTests : ContextMenuCommandTestBase
    {
        [Test]
        public void ShouldAdd_ReturnsTrueForFileNode()
        {
            var container = AddPackFiles(false, "modfile", "c:\\mymod.pack", ["animation\\meta\\testfile.anm"]);
            var viewModel = PackFileBrowser();
            var node = TreeNodeHelper.FindNode(viewModel, container, "animation\\meta\\testfile.anm");

            var command = new DuplicateFileCommand(_packFileService, new Mock<IStandardDialogs>().Object, new LocalizationManager(), MockScopedLogger.Create());

            Assert.That(command.ShouldAdd(node), Is.True);
        }

        [Test]
        public void IsEnabled_ReturnsTrue()
        {
            var container = AddPackFiles(false, "modfile", "c:\\mymod.pack", ["animation\\meta\\testfile.anm"]);
            var viewModel = PackFileBrowser();
            var node = TreeNodeHelper.FindNode(viewModel, container, "animation\\meta\\testfile.anm");

            var command = new DuplicateFileCommand(_packFileService, new Mock<IStandardDialogs>().Object, new LocalizationManager(), MockScopedLogger.Create());

            Assert.That(command.IsEnabled(node), Is.True);
        }

        [Test]
        public void Execute_DuplicatesFileIntoActivePack()
        {
            // Arrange
            var sourceContainer = AddPackFiles(false, "SourcePack", "c:\\source.pack", ["animation\\meta\\testfile.anm"]);
            var outputContainer = AddPackFiles(false, "OutputPack", "c:\\output.pack", []);
            _packFileService.SetActivePack(outputContainer);

            var viewModel = PackFileBrowser();
            var node = TreeNodeHelper.FindNode(viewModel, sourceContainer, "animation\\meta\\testfile.anm");

            // Act
            var command = new DuplicateFileCommand(_packFileService, new Mock<IStandardDialogs>().Object, new LocalizationManager(), MockScopedLogger.Create());
            command.Configure(node);

            command.Execute();

            // Assert
            var foundFile = outputContainer.FindFile("animation\\meta\\testfile_copy.anm");
            Assert.That(foundFile, Is.Not.Null);
        }

        [Test]
        [TestCase("testfile", "testfile_copy")]
        [TestCase("testfile.anm", "testfile_copy.anm")]
        [TestCase("testfile.anm.meta", "testfile_copy.anm.meta")]
        public void Execute_ActivePack_DuplicatesIntoIt(string fileName, string result)
        {
            // Arrange
            var sourceContainer = AddPackFiles(false, "SourcePack", "c:\\source.pack", ["animation\\meta\\" + fileName]);
            var outputContainer = AddPackFiles(false, "OutputPack", "c:\\output.pack", []);
            _packFileService.SetActivePack(outputContainer);

            var viewModel = PackFileBrowser();
            var node = TreeNodeHelper.FindNode(viewModel, sourceContainer, "animation\\meta\\" + fileName);

            // Act
            var command = new DuplicateFileCommand(_packFileService, new Mock<IStandardDialogs>().Object, new LocalizationManager(), MockScopedLogger.Create());
            command.Configure(node);

            command.Execute();

            // Assert
            var foundFile = outputContainer.FindFile("animation\\meta\\" + result);
            Assert.That(foundFile, Is.Not.Null);
        }

        [TestCase("testfile.anm", "testfile_copy.anm")]
        [TestCase("testfile.anm.meta", "testfile_copy.anm.meta")]
        public void Execute_ActiveProject_DuplicatesIntoIt(string fileName, string result)
        {
            var sourceContainer = AddPackFiles(false, "SourcePack", "c:\\source.pack", ["animation\\meta\\" + fileName]);
            var project = AddProject("OutputProject");
            _packFileService.SetActiveProject(project);
            var node = TreeNodeHelper.FindNode(PackFileBrowser(), sourceContainer, "animation\\meta\\" + fileName);
            var command = new DuplicateFileCommand(_packFileService, new Mock<IStandardDialogs>().Object, new LocalizationManager(), MockScopedLogger.Create());
            command.Configure(node);

            command.Execute();

            Assert.That(project.FindFile("animation\\meta\\" + result), Is.Not.Null);
        }

        [Test]
        public void DuplicatingAgain_KeepsTheFirstCopy()
        {
            var container = AddPackFiles(false, "OutputPack", "c:\\output.pack", ["folder\\file.anm.meta"]);
            _packFileService.SetActivePack(container);
            var node = TreeNodeHelper.FindNode(PackFileBrowser(), container, "folder\\file.anm.meta");
            var command = new DuplicateFileCommand(_packFileService, new Mock<IStandardDialogs>().Object, new LocalizationManager(), MockScopedLogger.Create());
            command.Configure(node);

            command.Execute();
            var first = container.FindFile("folder\\file_copy.anm.meta");
            command.Execute();

            Assert.That(first, Is.Not.Null);
            Assert.That(container.FindFile("folder\\file_copy.anm.meta"), Is.SameAs(first));
            Assert.That(container.FindFile("folder\\file_copy2.anm.meta"), Is.Not.Null);
        }
    }
}
