using Moq;
using Shared.Core.Games;
using Shared.Core.PackFiles.Models;
using Shared.Core.Services;
using Shared.Ui.BaseDialogs.PackFileTree.ContextMenu.Commands;
using Test.TestingUtility.TestUtility;

namespace Shared.UiTest.BaseDialogs.PackFileTree.ContextMenu.Commands
{
    [TestFixture]
    internal class SetAsActiveProjectCommandTests : ContextMenuCommandTestBase
    {
        [Test]
        public void ShouldAdd_WritableProjectRoot_ReturnsTrue()
        {
            AddProject("project");
            var root = PackFileBrowser().Files.First();

            var command = new SetAsActiveProjectCommand(_packFileService, new LocalizationManager(), MockScopedLogger.Create());

            Assert.That(command.ShouldAdd(root), Is.True);
        }

        [Test]
        public void IsEnabled_WritableProjectRoot_ReturnsTrue()
        {
            AddProject("project");
            var root = PackFileBrowser().Files.First();

            var command = new SetAsActiveProjectCommand(_packFileService, new LocalizationManager(), MockScopedLogger.Create());

            Assert.That(command.IsEnabled(root), Is.True);
        }

        [Test]
        public void Execute_WritableProjectRoot_SetsActiveProject()
        {
            var project = AddProject("project");
            var root = PackFileBrowser().Files.First();
            var command = new SetAsActiveProjectCommand(_packFileService, new LocalizationManager(), MockScopedLogger.Create());
            command.Configure(root);

            command.Execute();

            Assert.That(_packFileService.GetActiveProject(), Is.EqualTo(project));
        }

        [TestCase(PackFileContainerType.SystemFolder, false, false, false, true, TestName = "WritableProject_CanActivate")]
        [TestCase(PackFileContainerType.SystemFolder, true, false, false, false, TestName = "ReadOnlyProject_CannotActivate")]
        [TestCase(PackFileContainerType.SystemFolder, false, true, false, false, TestName = "CaProject_CannotActivate")]
        [TestCase(PackFileContainerType.SystemFolder, false, false, true, false, TestName = "AlreadyActiveProject_CannotActivate")]
        [TestCase(PackFileContainerType.Normal, false, false, false, false, TestName = "Pack_CannotActivateAsProject")]
        [TestCase(PackFileContainerType.Database, false, false, false, false, TestName = "Database_CannotActivateAsProject")]
        public void ShouldAddAndExecute_RequireInactiveWritableProjectRoot(
            PackFileContainerType containerType, bool isReadOnly, bool isCaPackFile, bool isActive, bool canActivate)
        {
            var container = new Mock<IPackFileContainer>();
            container.SetupGet(item => item.Name).Returns("container");
            container.SetupGet(item => item.ContainerType).Returns(containerType);
            container.SetupGet(item => item.IsReadOnly).Returns(isReadOnly);
            container.SetupGet(item => item.IsCaPackFile).Returns(isCaPackFile);
            var root = CreateRoot(container.Object);
            var packFileService = CreatePackFileService(container.Object);
            packFileService.Setup(service => service.GetActiveContainer()).Returns(isActive ? container.Object : null);
            var command = new SetAsActiveProjectCommand(packFileService.Object, new LocalizationManager(), MockScopedLogger.Create());

            Assert.That(command.ShouldAdd(root), Is.EqualTo(canActivate));

            command.Configure(root);
            command.Execute();

            packFileService.Verify(service => service.SetActiveProject(container.Object), canActivate ? Times.Once() : Times.Never());
            packFileService.Verify(service => service.SetActivePack(It.IsAny<IPackFileContainer>()), Times.Never());
        }
    }
}
