using Moq;
using Shared.Core.PackFiles.Models;
using Shared.Core.Services;
using Shared.Core.Settings;
using Shared.TestUtility;
using Shared.Ui.BaseDialogs.PackFileTree.ContextMenu.Commands;
using Test.TestingUtility.TestUtility;

namespace Shared.UiTest.BaseDialogs.PackFileTree.ContextMenu.Commands
{
    [TestFixture]
    internal class SetAsActivePackCommandTests : ContextMenuCommandTestBase
    {
        [Test]
        public void ShouldAdd_ReturnsTrueForRoot()
        {
            AddPackFiles(false, "modfile", "c:\\mymod.pack", ["rootfolder\\file.txt"]);
            var viewModel = PackFileBrowser();
            var root = viewModel.Files.First();

            var command = new SetAsActivePackCommand(_packFileService, CreateSettings(true), new LocalizationManager(), MockScopedLogger.Create());

            Assert.That(command.ShouldAdd(root), Is.True);
        }

        [Test]
        public void IsEnabled_ReturnsTrue()
        {
            AddPackFiles(false, "modfile", "c:\\mymod.pack", ["rootfolder\\file.txt"]);
            var viewModel = PackFileBrowser();
            var root = viewModel.Files.First();

            var command = new SetAsActivePackCommand(_packFileService, CreateSettings(true), new LocalizationManager(), MockScopedLogger.Create());

            Assert.That(command.IsEnabled(root), Is.True);
        }

        [Test]
        public void Execute_SetsActivePack()
        {
            // Arrange
            var container = AddPackFiles(false, "modfile", "c:\\mymod.pack", ["rootfolder\\file.txt"]);
            var viewModel = PackFileBrowser();
            var root = viewModel.Files.First();

            // Act
            var command = new SetAsActivePackCommand(_packFileService, CreateSettings(true), new LocalizationManager(), MockScopedLogger.Create());
            command.Configure(root);

            command.Execute();

            // Assert
            Assert.That(_packFileService.GetActivePack(), Is.EqualTo(container));
        }

        [TestCase(PackFileContainerType.SystemFolder, false, false, true, false)]
        [TestCase(PackFileContainerType.SystemFolder, true, false, true, false)]
        [TestCase(PackFileContainerType.Normal, true, false, false, true)]
        [TestCase(PackFileContainerType.Normal, false, false, false, false)]
        [TestCase(PackFileContainerType.Normal, true, true, false, false)]
        [TestCase(PackFileContainerType.SystemFolder, true, true, false, false)]
        [TestCase(PackFileContainerType.Database, true, false, false, false)]
        public void Commands_OnlyShowAndActivateTheirOwnEditableRoot(
            PackFileContainerType containerType, bool directEditingEnabled, bool isReadOnly, bool canActivateProject, bool canActivatePack)
        {
            var container = new Mock<IPackFileContainer>();
            container.SetupGet(item => item.Name).Returns("editable item");
            container.SetupGet(item => item.ContainerType).Returns(containerType);
            container.SetupGet(item => item.IsReadOnly).Returns(isReadOnly);
            var root = CreateRoot(container.Object);
            var packService = CreatePackFileService(container.Object);
            var localisation = new LocalizationManager();
            var logger = MockScopedLogger.Create();
            var project = new SetAsActiveProjectCommand(packService.Object, localisation, logger);
            var pack = new SetAsActivePackCommand(packService.Object, CreateSettings(directEditingEnabled), localisation, logger);

            Assert.That(project.ShouldAdd(root), Is.EqualTo(canActivateProject));
            Assert.That(pack.ShouldAdd(root), Is.EqualTo(canActivatePack));

            project.Configure(root);
            project.Execute();
            packService.Verify(service => service.SetActiveProject(container.Object), canActivateProject ? Times.Once() : Times.Never());
            packService.Verify(service => service.SetActivePack(It.IsAny<IPackFileContainer>()), Times.Never());

            packService.Invocations.Clear();
            pack.Configure(root);
            pack.Execute();
            packService.Verify(service => service.SetActivePack(container.Object), canActivatePack ? Times.Once() : Times.Never());
            packService.Verify(service => service.SetActiveProject(It.IsAny<IPackFileContainer>()), Times.Never());
        }

        private static ApplicationSettingsService CreateSettings(bool directEditingEnabled)
        {
            var settings = PackFileServiceTestHelper.CreateSettings();
            settings.CurrentSettings.EnableDirectPackEditing = directEditingEnabled;
            return settings;
        }
    }
}
