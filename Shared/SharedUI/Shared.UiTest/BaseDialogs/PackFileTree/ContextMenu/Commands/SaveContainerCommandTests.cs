using System.IO;
using Moq;
using Shared.Core.Games;
using Shared.Core.PackFiles;
using Shared.Core.PackFiles.ErrorHandling;
using Shared.Core.PackFiles.Models;
using Shared.Core.PackFiles.Utility;
using Shared.Core.Services;
using Shared.Core.Settings;
using Shared.TestUtility;
using Shared.Ui.BaseDialogs.PackFileTree;
using Shared.Ui.BaseDialogs.PackFileTree.ContextMenu.Commands;
using Test.TestingUtility.TestUtility;

namespace Shared.UiTest.BaseDialogs.PackFileTree.ContextMenu.Commands
{
    [TestFixture]
    internal class SaveContainerCommandTests : ContextMenuCommandTestBase
    {
        [Test]
        public void ShouldAdd_ReturnsTrueForRoot()
        {
            var container = AddPackFiles(false, "modfile", "c:\\mymod.pack", ["rootfolder\\file.txt"]);
            var viewModel = PackFileBrowser();
            var root = viewModel.Files.First();

            var command = Create(_packFileService, new Mock<IStandardDialogs>().Object, PackFileServiceTestHelper.CreateSettings());

            Assert.That(command.ShouldAdd(root), Is.True);
        }

        [Test]
        public void Save_IsOnlyForPacks_AndBuildPack_OnlyForProjects()
        {
            var (_, packRoot) = DirectPack(@"c:\mymod.pack");
            var (_, projectRoot) = Project(@"c:\mods", @"c:\mods\project.pack");
            var dialogs = new Mock<IStandardDialogs>().Object;
            var service = CreateService(new Mock<IPackFileService>().Object, dialogs, PackFileServiceTestHelper.CreateSettings());
            var save = new SavePackCommand(service, dialogs, new LocalizationManager(), MockScopedLogger.Create());
            var buildPack = new BuildPackCommand(service, dialogs, new LocalizationManager(), MockScopedLogger.Create());

            Assert.Multiple(() =>
            {
                Assert.That(save.ShouldAdd(packRoot), Is.True);
                Assert.That(save.ShouldAdd(projectRoot), Is.False);
                Assert.That(buildPack.ShouldAdd(projectRoot), Is.True);
                Assert.That(buildPack.ShouldAdd(packRoot), Is.False);
            });
        }

        [Test]
        public void IsEnabled_ReturnsTrue()
        {
            var container = AddPackFiles(false, "modfile", "c:\\mymod.pack", ["rootfolder\\file.txt"]);
            var viewModel = PackFileBrowser();
            var root = viewModel.Files.First();

            var command = Create(_packFileService, new Mock<IStandardDialogs>().Object, PackFileServiceTestHelper.CreateSettings());

            Assert.That(command.IsEnabled(root), Is.True);
        }

        [Test]
        public void Execute_SavesPackContainer()
        {
            var packPath = Path.Combine(Path.GetTempPath(), "mymod.pack");
            var (container, root) = DirectPack(packPath);
            var packFileService = new Mock<IPackFileService>();
            var dialogs = new Mock<IStandardDialogs>();
            var command = Create(packFileService.Object, dialogs.Object, PackFileServiceTestHelper.CreateSettings());
            command.Configure(root);

            command.Execute();

            packFileService.Verify(x => x.SavePackContainer(container.Object, packPath, It.IsAny<bool>()), Times.Once);
            dialogs.Verify(x => x.ShowDialogBox(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Test]
        public void SaveActivePack_NoActivePack_ShowsError()
        {
            var packFileService = new Mock<IPackFileService>();
            var dialogs = new Mock<IStandardDialogs>();
            var service = CreateService(packFileService.Object, dialogs.Object, PackFileServiceTestHelper.CreateSettings());

            service.SaveActivePack();

            dialogs.Verify(x => x.ShowDialogBox("No active pack selected.", "Error"), Times.Once);
            packFileService.Verify(x => x.SavePackContainer(It.IsAny<IPackFileContainer>(), It.IsAny<string>(), It.IsAny<bool>()), Times.Never);
        }

        [Test]
        public void SaveActivePack_WithActivePack_SavesIt()
        {
            var packPath = Path.Combine(Path.GetTempPath(), "mymod.pack");
            var (container, _) = DirectPack(packPath);
            var packFileService = new Mock<IPackFileService>();
            packFileService.Setup(x => x.GetActivePack()).Returns(container.Object);
            var service = CreateService(packFileService.Object, new Mock<IStandardDialogs>().Object, PackFileServiceTestHelper.CreateSettings());

            service.SaveActivePack();

            packFileService.Verify(x => x.SavePackContainer(container.Object, packPath, It.IsAny<bool>()), Times.Once);
        }

        [Test]
        public void BuildActiveProjectPack_NoActiveProject_ShowsError()
        {
            var packFileService = new Mock<IPackFileService>();
            var dialogs = new Mock<IStandardDialogs>();
            var service = CreateService(packFileService.Object, dialogs.Object, PackFileServiceTestHelper.CreateSettings());

            service.BuildActiveProjectPack();

            dialogs.Verify(x => x.ShowDialogBox("No active project selected.", "Error"), Times.Once);
            packFileService.Verify(x => x.SavePackContainer(It.IsAny<IPackFileContainer>(), It.IsAny<string>(), It.IsAny<bool>()), Times.Never);
        }

        [Test]
        public void BuildActiveProjectPack_WithActiveProject_WritesToOutputLocation()
        {
            var outputDir = CreateOutputFolder();
            try
            {
                var outputPath = Path.Combine(outputDir, "generated.pack");
                var (container, _) = Project(outputDir, outputPath);
                var dialogs = new Mock<IStandardDialogs>();
                dialogs.Setup(x => x.ShowWaitCursor()).Returns(new Mock<IWaitCursor>().Object);
                var packFileService = new Mock<IPackFileService>();
                packFileService.Setup(x => x.GetActiveProject()).Returns(container.Object);
                var service = CreateService(packFileService.Object, dialogs.Object, CreateSettings(true, true));

                service.BuildActiveProjectPack();

                packFileService.Verify(x => x.SavePackContainer(container.Object, outputPath, false), Times.Once);
            }
            finally
            {
                Directory.Delete(outputDir, true);
            }
        }

        [Test]
        public void BuildPack_Project_WritesToOutputLocation()
        {
            var outputDir = CreateOutputFolder();
            try
            {
                var outputPath = Path.Combine(outputDir, "generated.pack");
                var (container, root) = Project(outputDir, outputPath);
                var dialogs = new Mock<IStandardDialogs>();
                dialogs.Setup(x => x.ShowWaitCursor()).Returns(new Mock<IWaitCursor>().Object);
                var packFileService = new Mock<IPackFileService>();

                var command = new BuildPackCommand(CreateService(packFileService.Object, dialogs.Object, CreateSettings(true, true)), dialogs.Object, new LocalizationManager(), MockScopedLogger.Create());
                command.Configure(root);

                command.Execute();

                packFileService.Verify(x => x.SavePackContainer(container.Object, outputPath, false), Times.Once);
            }
            finally
            {
                Directory.Delete(outputDir, true);
            }
        }

        [Test]
        public void BuildAllProjectPacks_WritesEveryWritableProjectToItsOutputLocation()
        {
            var outputDir = CreateOutputFolder();
            try
            {
                var (first, _) = Project(outputDir, Path.Combine(outputDir, "first.pack"));
                var (second, _) = Project(outputDir, Path.Combine(outputDir, "second.pack"));
                var (readOnly, _) = Project(outputDir, Path.Combine(outputDir, "readonly.pack"));
                readOnly.Object.IsReadOnly = true;
                var (pack, _) = DirectPack(Path.Combine(outputDir, "mymod.pack"));
                var packFileService = new Mock<IPackFileService>();
                packFileService.Setup(x => x.GetAllPackfileContainers()).Returns([first.Object, pack.Object, readOnly.Object, second.Object]);
                packFileService.Setup(x => x.HasUnsavedChanges(pack.Object)).Returns(true);
                var service = CreateService(packFileService.Object, new Mock<IStandardDialogs>().Object, CreateSettings(true, false));

                service.BuildAllProjectPacks();

                packFileService.Verify(x => x.SavePackContainer(first.Object, Path.Combine(outputDir, "first.pack"), false), Times.Once);
                packFileService.Verify(x => x.SavePackContainer(second.Object, Path.Combine(outputDir, "second.pack"), false), Times.Once);
                packFileService.Verify(x => x.SavePackContainer(readOnly.Object, It.IsAny<string>(), It.IsAny<bool>()), Times.Never);
                packFileService.Verify(x => x.SavePackContainer(pack.Object, It.IsAny<string>(), It.IsAny<bool>()), Times.Never);
            }
            finally
            {
                Directory.Delete(outputDir, true);
            }
        }

        [Test]
        public void SaveAllPacks_SavesEveryWritablePackWithUnsavedChanges()
        {
            var outputDir = CreateOutputFolder();
            try
            {
                var (changed, _) = DirectPack(Path.Combine(outputDir, "changed.pack"));
                var (unchanged, _) = DirectPack(Path.Combine(outputDir, "unchanged.pack"));
                var (readOnly, _) = DirectPack(Path.Combine(outputDir, "readonly.pack"));
                readOnly.Object.IsReadOnly = true;
                var (project, _) = Project(outputDir, Path.Combine(outputDir, "project.pack"));
                var packFileService = new Mock<IPackFileService>();
                packFileService.Setup(x => x.GetAllPackfileContainers()).Returns([changed.Object, unchanged.Object, readOnly.Object, project.Object]);
                packFileService.Setup(x => x.HasUnsavedChanges(changed.Object)).Returns(true);
                packFileService.Setup(x => x.HasUnsavedChanges(readOnly.Object)).Returns(true);
                packFileService.Setup(x => x.HasUnsavedChanges(project.Object)).Returns(true);
                var service = CreateService(packFileService.Object, new Mock<IStandardDialogs>().Object, CreateSettings(true, false));

                service.SaveAllPacks();

                packFileService.Verify(x => x.SavePackContainer(changed.Object, Path.Combine(outputDir, "changed.pack"), false), Times.Once);
                packFileService.Verify(x => x.SavePackContainer(It.IsAny<IPackFileContainer>(), It.IsAny<string>(), It.IsAny<bool>()), Times.Once);
            }
            finally
            {
                Directory.Delete(outputDir, true);
            }
        }

        [Test]
        public void SaveAllPacks_NeverSavedPack_AsksWhereToSaveIt()
        {
            var outputDir = CreateOutputFolder();
            try
            {
                var (pack, _) = DirectPack(null);
                var packFileService = new Mock<IPackFileService>();
                packFileService.Setup(x => x.GetAllPackfileContainers()).Returns([pack.Object]);
                packFileService.Setup(x => x.HasUnsavedChanges(pack.Object)).Returns(true);
                var dialogs = new Mock<IStandardDialogs>();
                var chosenPath = Path.Combine(outputDir, "chosen.pack");
                dialogs.Setup(x => x.ShowSystemSaveFileDialog("mymod", It.IsAny<string>(), It.IsAny<string>())).Returns(new SystemSaveFileDialogResult(true, chosenPath));
                var service = CreateService(packFileService.Object, dialogs.Object, CreateSettings(true, false));

                service.SaveAllPacks();

                packFileService.Verify(x => x.SavePackContainer(pack.Object, chosenPath, false), Times.Once);
            }
            finally
            {
                Directory.Delete(outputDir, true);
            }
        }

        private static string CreateOutputFolder()
        {
            var outputDir = Path.Combine(Path.GetTempPath(), "SaveContainerCommandTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(outputDir);
            return outputDir;
        }

        private static (Mock<IPackFileContainer> Container, RootTreeNode Root) Project(string projectParentFolder, string outputPath)
        {
            var container = new Mock<IPackFileContainer>();
            container.SetupGet(x => x.Name).Returns("project");
            container.SetupGet(x => x.SystemFilePath).Returns(Path.Combine(projectParentFolder, "project"));
            container.SetupGet(x => x.ContainerType).Returns(PackFileContainerType.SystemFolder);
            container.SetupGet(x => x.PackFileSettings).Returns(new PackFileSettings { SaveLocationPath = outputPath });
            container.SetupProperty(x => x.IsReadOnly, false);
            return (container, new RootTreeNode("project", container.Object));
        }

        private static (Mock<IPackFileContainer> Container, RootTreeNode Root) DirectPack(string? packPath)
        {
            var container = new Mock<IPackFileContainer>();
            container.SetupGet(x => x.Name).Returns("mymod");
            container.SetupGet(x => x.SystemFilePath).Returns(packPath);
            container.SetupGet(x => x.ContainerType).Returns(PackFileContainerType.Normal);
            container.SetupGet(x => x.PackFileSettings).Returns(new PackFileSettings());
            container.SetupProperty(x => x.IsReadOnly, false);
            return (container, new RootTreeNode("mymod", container.Object));
        }

        private static PackSaveService CreateService(IPackFileService packFileService, IStandardDialogs dialogs, ApplicationSettingsService settings) =>
            new(packFileService, dialogs, settings, new LocalizationManager(), MockScopedLogger.Create());

        private static SavePackCommand Create(IPackFileService packFileService, IStandardDialogs dialogs, ApplicationSettingsService settings) =>
            new(CreateService(packFileService, dialogs, settings), dialogs, new LocalizationManager(), MockScopedLogger.Create());

        private static ApplicationSettingsService CreateSettings(bool enableDirectPackEditing, bool backupPacksOnFirstSave)
        {
            var settings = CreateSettings(enableDirectPackEditing);
            settings.CurrentSettings.BackupPacksOnFirstSave = backupPacksOnFirstSave;
            return settings;
        }

        [TestCase(true, true, true)]
        [TestCase(true, false, false)]
        [TestCase(false, true, false)]
        public void Execute_DirectPack_KeepsBackupOnlyWhenTurnedOn(bool directEditing, bool backups, bool expectBackup)
        {
            var packPath = Path.Combine(Path.GetTempPath(), "mymod.pack");
            var (container, root) = DirectPack(packPath);
            var packFileService = new Mock<IPackFileService>();
            var command = Create(packFileService.Object, new Mock<IStandardDialogs>().Object, CreateSettings(directEditing, backups));
            command.Configure(root);

            command.Execute();

            packFileService.Verify(x => x.SavePackContainer(container.Object, packPath, expectBackup), Times.Once);
        }

        [TestCase(ShowMessageBoxResult.OK, 1)]
        [TestCase(ShowMessageBoxResult.Cancel, 0)]
        public void Execute_BackupFails_AsksBeforeSavingWithoutOne(ShowMessageBoxResult answer, int savesWithoutBackup)
        {
            var packPath = Path.Combine(Path.GetTempPath(), "mymod.pack");
            var (container, root) = DirectPack(packPath);
            var packFileService = new Mock<IPackFileService>();
            packFileService.Setup(x => x.SavePackContainer(container.Object, packPath, true))
                .Throws(new PackBackupFailedException(packPath, packPath + "1", new IOException("in use")));
            var dialogs = new Mock<IStandardDialogs>();
            dialogs.Setup(x => x.ShowYesNoBox(It.IsAny<string>(), It.IsAny<string>())).Returns(answer);
            var command = Create(packFileService.Object, dialogs.Object, CreateSettings(true, true));
            command.Configure(root);

            command.Execute();

            dialogs.Verify(x => x.ShowYesNoBox(It.IsAny<string>(), It.IsAny<string>()), Times.Once);
            dialogs.Verify(x => x.ShowDialogBox(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
            packFileService.Verify(x => x.SavePackContainer(container.Object, packPath, false), Times.Exactly(savesWithoutBackup));
        }
    }
}
