using Moq;
using Shared.Core.Games;
using Shared.Core.PackFiles.Models;
using Shared.Core.Services;
using Shared.Ui.BaseDialogs.PackFileTree.ContextMenu.Commands;
using Test.TestingUtility.TestUtility;

namespace Shared.UiTest.BaseDialogs.PackFileTree.ContextMenu.Commands
{
    [TestFixture]
    internal class SetAsActivePackCommandTests : ContextMenuCommandTestBase
    {
        [Test]
        public void ShouldAdd_WritablePackRoot_ReturnsTrue()
        {
            AddPackFiles(false, "modfile", "c:\\mymod.pack", ["rootfolder\\file.txt"]);
            var root = PackFileBrowser().Files.First();

            var command = new SetAsActivePackCommand(_packFileService, CreateSettings(true), new LocalizationManager(), MockScopedLogger.Create());

            Assert.That(command.ShouldAdd(root), Is.True);
        }

        [Test]
        public void IsEnabled_WritablePackRoot_ReturnsTrue()
        {
            AddPackFiles(false, "modfile", "c:\\mymod.pack", ["rootfolder\\file.txt"]);
            var root = PackFileBrowser().Files.First();

            var command = new SetAsActivePackCommand(_packFileService, CreateSettings(true), new LocalizationManager(), MockScopedLogger.Create());

            Assert.That(command.IsEnabled(root), Is.True);
        }

        [Test]
        public void Execute_WritablePackRoot_SetsActivePack()
        {
            var pack = AddPackFiles(false, "modfile", "c:\\mymod.pack", ["rootfolder\\file.txt"]);
            var root = PackFileBrowser().Files.First();
            var command = new SetAsActivePackCommand(_packFileService, CreateSettings(true), new LocalizationManager(), MockScopedLogger.Create());
            command.Configure(root);

            command.Execute();

            Assert.That(_packFileService.GetActivePack(), Is.EqualTo(pack));
        }

        [TestCase(PackFileContainerType.Normal, true, false, false, false, true, TestName = "WritablePackWithDirectPackEditing_CanActivate")]
        [TestCase(PackFileContainerType.Normal, false, false, false, false, false, TestName = "DirectPackEditingDisabled_CannotActivate")]
        [TestCase(PackFileContainerType.Normal, true, true, false, false, false, TestName = "ReadOnlyPack_CannotActivate")]
        [TestCase(PackFileContainerType.Normal, true, false, true, false, false, TestName = "CaPack_CannotActivate")]
        [TestCase(PackFileContainerType.Normal, true, false, false, true, false, TestName = "AlreadyActivePack_CannotActivate")]
        [TestCase(PackFileContainerType.SystemFolder, true, false, false, false, false, TestName = "Project_CannotActivateAsPack")]
        [TestCase(PackFileContainerType.Database, true, false, false, false, false, TestName = "Database_CannotActivateAsPack")]
        public void ShouldAddAndExecute_RequireInactiveWritablePackRootWithDirectPackEditing(
            PackFileContainerType containerType, bool enableDirectPackEditing, bool isReadOnly, bool isCaPackFile, bool isActive, bool canActivate)
        {
            var container = new Mock<IPackFileContainer>();
            container.SetupGet(item => item.Name).Returns("container");
            container.SetupGet(item => item.ContainerType).Returns(containerType);
            container.SetupGet(item => item.IsReadOnly).Returns(isReadOnly);
            container.SetupGet(item => item.IsCaPackFile).Returns(isCaPackFile);
            var root = CreateRoot(container.Object);
            var packFileService = CreatePackFileService(container.Object);
            packFileService.Setup(service => service.GetActiveContainer()).Returns(isActive ? container.Object : null);
            var command = new SetAsActivePackCommand(packFileService.Object, CreateSettings(enableDirectPackEditing), new LocalizationManager(), MockScopedLogger.Create());

            Assert.That(command.ShouldAdd(root), Is.EqualTo(canActivate));

            command.Configure(root);
            command.Execute();

            packFileService.Verify(service => service.SetActivePack(container.Object), canActivate ? Times.Once() : Times.Never());
            packFileService.Verify(service => service.SetActiveProject(It.IsAny<IPackFileContainer>()), Times.Never());
        }
    }
}
