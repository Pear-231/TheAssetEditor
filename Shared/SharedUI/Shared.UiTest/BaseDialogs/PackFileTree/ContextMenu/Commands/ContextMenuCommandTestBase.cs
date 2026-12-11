using System.IO;
using Moq;
using Shared.Core.PackFiles;
using Shared.Core.PackFiles.Models;
using Shared.Core.Services;
using Shared.Core.Settings;
using Shared.TestUtility;
using Shared.Ui.BaseDialogs.PackFileTree;

namespace Shared.UiTest.BaseDialogs.PackFileTree.ContextMenu.Commands
{
    internal abstract class ContextMenuCommandTestBase : PackFileTreeTestBase
    {
        private readonly List<string> _projectFolders = [];
        private readonly List<IDisposable> _projects = [];

        [TearDown]
        public void DeleteProjects()
        {
            foreach (var project in _projects)
                project.Dispose();

            foreach (var folder in _projectFolders.Where(Directory.Exists))
                Directory.Delete(folder, true);

            _projects.Clear();
            _projectFolders.Clear();
        }

        protected IPackFileContainer AddProject(string name)
        {
            var folder = Path.Combine(Path.GetTempPath(), $"{name}_{Guid.NewGuid():N}");
            Directory.CreateDirectory(folder);
            _projectFolders.Add(folder);

            var project = PackFileServiceTestHelper.OpenProject(folder, new FileSystemAccess());
            _projects.Add(project);
            _packFileService.AddContainer(project);
            return project;
        }

        protected static ApplicationSettingsService CreateSettings(bool enableDirectPackEditing)
        {
            var settings = PackFileServiceTestHelper.CreateSettings();
            settings.CurrentSettings.EnableDirectPackEditing = enableDirectPackEditing;
            return settings;
        }

        protected static IPackFileContainer CreateContainer(bool isCa = false, string name = "pack", string systemFilePath = "C:\\temp\\pack.pack")
        {
            var container = new Mock<IPackFileContainer>();
            container.SetupGet(x => x.Name).Returns(name);
            container.SetupGet(x => x.SystemFilePath).Returns(systemFilePath);
            container.SetupProperty(x => x.IsCaPackFile, isCa);
            return container.Object;
        }

        protected static Mock<IPackFileService> CreatePackFileService(IPackFileContainer? container = null, PackFile? packFile = null)
        {
            var service = new Mock<IPackFileService>();
            service.Setup(x => x.GetAllPackfileContainers()).Returns(container == null ? [] : [container]);

            if (container != null && packFile != null)
                service.Setup(x => x.GetPackFileContainer(packFile)).Returns(container);

            return service;
        }

        protected static TreeNode CreateRoot(IPackFileContainer container) => new RootTreeNode(container.Name, container);

        protected static TreeNode CreateNodePath(TreeNode root, string path, NodeType leafType = NodeType.File)
        {
            var segments = path.Split(['\\', '/'], StringSplitOptions.RemoveEmptyEntries);
            var current = root;

            for (var i = 0; i < segments.Length; i++)
            {
                var nodeType = i == segments.Length - 1 ? leafType : NodeType.Directory;
                var child = new TreeNode(segments[i], nodeType, current);
                current.AddChild(child);
                current = child;
            }

            return current;
        }
    }
}
