using Moq;
using Shared.Core.PackFiles;
using Shared.Core.PackFiles.Models;
using Shared.Core.Services;
using Shared.Ui.BaseDialogs.PackFileTree;
using Shared.Ui.BaseDialogs.PackFileTree.ContextMenu.Commands;
using Shared.Ui.BaseDialogs.PackFileTree.Utility;
using Test.TestingUtility.TestUtility;

namespace Shared.UiTest.BaseDialogs.PackFileTree.ContextMenu.Commands
{
    [TestFixture]
    internal class DuplicateNodeCommandTests : ContextMenuCommandTestBase
    {
        [TestCase("animation\\meta\\testfile.anm")]
        [TestCase("animation\\meta")]
        public void ShouldAdd_InTheActivePack_ReturnsTrue(string path)
        {
            var container = AddPackFiles(false, "modfile", "c:\\mymod.pack", ["animation\\meta\\testfile.anm"]);
            _packFileService.SetActivePack(container);
            var node = TreeNodeHelper.FindNode(PackFileBrowser(), container, path);

            Assert.That(Create().ShouldAdd(node), Is.True);
        }

        [TestCase("animation\\meta\\testfile.anm")]
        [TestCase("animation\\meta")]
        public void ShouldAdd_OutsideTheActivePackOrProject_ReturnsFalse(string path)
        {
            var container = AddPackFiles(false, "modfile", "c:\\mymod.pack", ["animation\\meta\\testfile.anm"]);
            var active = AddPackFiles(false, "active", "c:\\active.pack", []);
            _packFileService.SetActivePack(active);
            var node = TreeNodeHelper.FindNode(PackFileBrowser(), container, path);

            Assert.That(Create().ShouldAdd(node), Is.False);
        }

        [Test]
        public void ShouldAdd_Root_ReturnsFalse()
        {
            var container = AddPackFiles(false, "modfile", "c:\\mymod.pack", ["animation\\meta\\testfile.anm"]);
            _packFileService.SetActivePack(container);
            var root = PackFileBrowser().Files.First(x => (x as RootTreeNode)!.Owner == container);

            Assert.That(Create().ShouldAdd(root), Is.False);
        }

        [TestCase("testfile", "testfile_copy")]
        [TestCase("testfile.anm", "testfile_copy.anm")]
        [TestCase("testfile.anm.meta", "testfile_copy.anm.meta")]
        public void Execute_FileInTheActivePack_DuplicatesBesideIt(string fileName, string result)
        {
            var container = AddPackFiles(false, "modfile", "c:\\mymod.pack", ["animation\\meta\\" + fileName]);
            _packFileService.SetActivePack(container);

            Execute(container, "animation\\meta\\" + fileName);

            Assert.That(container.FindFile("animation\\meta\\" + result), Is.Not.Null);
        }

        [Test]
        public void Execute_FileInTheActiveProject_DuplicatesBesideIt()
        {
            var project = AddProject("Project");
            _packFileService.AddFilesToPack(project, [new NewPackFileEntry("animation\\meta", PackFile.CreateFromASCII("testfile.anm", "data"))]);
            _packFileService.SetActiveProject(project);

            Execute(project, "animation\\meta\\testfile.anm");

            Assert.That(project.FindFile("animation\\meta\\testfile_copy.anm"), Is.Not.Null);
        }

        [Test]
        public void DuplicatingAFileAgain_KeepsTheFirstCopy()
        {
            var container = AddPackFiles(false, "OutputPack", "c:\\output.pack", ["folder\\file.anm.meta"]);
            _packFileService.SetActivePack(container);
            var command = Configure(container, "folder\\file.anm.meta");

            command.Execute();
            var first = container.FindFile("folder\\file_copy.anm.meta");
            command.Execute();

            Assert.That(first, Is.Not.Null);
            Assert.That(container.FindFile("folder\\file_copy.anm.meta"), Is.SameAs(first));
            Assert.That(container.FindFile("folder\\file_copy2.anm.meta"), Is.Not.Null);
        }

        [Test]
        public void Execute_Folder_CopiesEveryFileUnderIt()
        {
            var container = AddPackFiles(false, "modfile", "c:\\mymod.pack", ["animation\\meta\\a.anm", "animation\\meta\\sub\\b.anm"]);
            _packFileService.SetActivePack(container);

            Execute(container, "animation\\meta");

            Assert.That(container.FindFile("animation\\meta_copy\\a.anm"), Is.Not.Null);
            Assert.That(container.FindFile("animation\\meta_copy\\sub\\b.anm"), Is.Not.Null);
            Assert.That(container.FindFile("animation\\meta\\a.anm"), Is.Not.Null);
        }

        [Test]
        public void Execute_TopLevelFolder_CopiesItAtTheTop()
        {
            var container = AddPackFiles(false, "modfile", "c:\\mymod.pack", ["animation\\a.anm"]);
            _packFileService.SetActivePack(container);

            Execute(container, "animation");

            Assert.That(container.FindFile("animation_copy\\a.anm"), Is.Not.Null);
        }

        [Test]
        public void DuplicatingAFolderAgain_UsesTheNextFreeName()
        {
            var container = AddPackFiles(false, "modfile", "c:\\mymod.pack", ["animation\\meta\\a.anm"]);
            _packFileService.SetActivePack(container);
            var command = Configure(container, "animation\\meta");

            command.Execute();
            command.Execute();

            Assert.That(container.FindFile("animation\\meta_copy\\a.anm"), Is.Not.Null);
            Assert.That(container.FindFile("animation\\meta_copy2\\a.anm"), Is.Not.Null);
        }

        private DuplicateNodeCommand Create() => new(_packFileService, new Mock<IStandardDialogs>().Object, new LocalizationManager(), MockScopedLogger.Create());

        private DuplicateNodeCommand Configure(IPackFileContainer container, string path)
        {
            var command = Create();
            command.Configure(TreeNodeHelper.FindNode(PackFileBrowser(), container, path));
            return command;
        }

        private void Execute(IPackFileContainer container, string path) => Configure(container, path).Execute();
    }
}
