using Editors.AnimationFragmentEditor.AnimationPack.Commands;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Shared.Core.Games;
using Shared.Core.PackFiles;
using Shared.Core.PackFiles.Models;
using Shared.Core.PackFiles.Models.Containers;
using Shared.Core.PackFiles.Utility;
using Shared.Core.Services;
using Shared.Core.Settings;
using Shared.GameFormats.AnimationPack;
using Shared.Ui.BaseDialogs.PackFileTree;
using Shared.Ui.BaseDialogs.PackFileTree.ContextMenu;
using Shared.Ui.BaseDialogs.PackFileTree.ContextMenu.Commands;
using Shared.Ui.BaseDialogs.PackFileTree.Utility;

namespace E2EVerification
{
    // The File Explorer's context menu as the host and the built-in plugins register it, for every kind of node and
    // container it can be opened on
    public class FileExplorerContextMenuTests
    {
        const string ExportAsTexture = "Export as ▸ [PNG, Material PNG, Normal PNG]";
        const string ImportAll = "Import ▸ [File, Folder, PNG as DDS, glTF as Rigid Model V2]";
        const string NewOnRoot = "New ▸ [Folder, AnimPack (Warhammer III), AnimPack (Three Kingdoms)]";
        const string OpenWith = "Open with ▸ [HxD, Notepad++]";

        AppTestRunner _runner = null!;
        IServiceScope _scope = null!;
        IPackFileContainer _pack = null!;
        IPackFileContainer _active = null!;
        string _tempFolder = null!;

        [SetUp]
        public void CreatePacks()
        {
            _runner = new AppTestRunner();
            _runner.ServiceProvider.GetRequiredService<LocalizationManager>().LoadLanguage("en");
            _runner.ServiceProvider.GetRequiredService<ApplicationSettingsService>().CurrentSettings.EnableDirectPackEditing = true;
            _scope = _runner.ServiceProvider.CreateScope();
            _tempFolder = Path.Combine(Path.GetTempPath(), $"FileExplorerContextMenuTests_{Guid.NewGuid():N}");
            Directory.CreateDirectory(_tempFolder);

            _pack = _runner.PackFileService.CreateNewPackFileContainer("Pack", PackFileCAType.MOD);
            _runner.PackFileService.AddFilesToPack(_pack, [new NewPackFileEntry(@"folder\sub", PackFile.CreateFromASCII("file.txt", "text"))]);
            _active = _runner.PackFileService.CreateNewPackFileContainer("Active", PackFileCAType.MOD, setActive: true);
        }

        [TearDown]
        public void DisposeRunner()
        {
            _scope.Dispose();
            _runner.Dispose();
            Directory.Delete(_tempFolder, true);
        }

        // Reload from Disk is missing because this pack was never saved, so there's nothing on disk to reload
        [Test]
        public void Pack_root()
        {
            Assert.That(Menu(Root(_pack)), Is.EqualTo(new[]
            {
                "Save", "Save As", "Set as Active Pack", "Close", "-",
                NewOnRoot, ImportAll, "Export", "-",
                "Copy to Active Pack", "-",
                "Open in Windows File Explorer", "-",
                "Expand All", "Collapse All",
            }));
        }

        [Test]
        public void Active_pack_root()
        {
            _runner.PackFileService.SetActivePack(_pack);

            Assert.That(Menu(Root(_pack)), Is.EqualTo(new[]
            {
                "Save", "Save As", "Close", "-",
                NewOnRoot, ImportAll, "Export", "-",
                "Open in Windows File Explorer", "-",
                "Expand All", "Collapse All",
            }));
        }

        [Test]
        public void Pack_root_opened_from_disk()
        {
            var pack = OpenPackFromDisk("Opened", isReadOnly: false);

            Assert.That(Menu(Root(pack)), Is.EqualTo(new[]
            {
                "Save", "Save As", "Set as Active Pack", "Reload from Disk", "Close", "-",
                NewOnRoot, ImportAll, "Export", "-",
                "Copy to Active Pack", "-",
                "Open in Windows File Explorer", "-",
                "Expand All", "Collapse All",
            }));
        }

        [Test]
        public void Pack_root_without_direct_pack_editing()
        {
            _runner.ServiceProvider.GetRequiredService<ApplicationSettingsService>().CurrentSettings.EnableDirectPackEditing = false;

            Assert.That(Menu(Root(_pack)), Is.EqualTo(new[]
            {
                "Save", "Save As", "Close", "-",
                NewOnRoot, ImportAll, "Export", "-",
                "Open in Windows File Explorer", "-",
                "Expand All", "Collapse All",
            }));
        }

        [Test]
        public void Project_root()
        {
            var project = CreateProject();

            Assert.That(Menu(Root(project)), Is.EqualTo(new[]
            {
                "Build Pack", "Build Pack To", "Set as Active Project", "Change Output Location", "Close", "-",
                NewOnRoot, ImportAll, "Export", "-",
                "Copy to Active Pack", "-",
                "Open in Windows File Explorer", "-",
                "Expand All", "Collapse All",
            }));
        }

        [Test]
        public void Active_project_root()
        {
            var project = CreateProject();
            _runner.PackFileService.SetActiveProject(project);

            Assert.That(Menu(Root(project)), Is.EqualTo(new[]
            {
                "Build Pack", "Build Pack To", "Change Output Location", "Close", "-",
                NewOnRoot, ImportAll, "Export", "-",
                "Open in Windows File Explorer", "-",
                "Expand All", "Collapse All",
            }));
        }

        // Projects don't depend on direct pack editing
        [Test]
        public void Project_root_without_direct_pack_editing()
        {
            var project = CreateProject();
            _runner.ServiceProvider.GetRequiredService<ApplicationSettingsService>().CurrentSettings.EnableDirectPackEditing = false;

            Assert.That(Menu(Root(project)), Is.EqualTo(new[]
            {
                "Build Pack", "Build Pack To", "Set as Active Project", "Change Output Location", "Close", "-",
                NewOnRoot, ImportAll, "Export", "-",
                "Open in Windows File Explorer", "-",
                "Expand All", "Collapse All",
            }));
        }

        [Test]
        public void Read_only_pack_root()
        {
            var pack = OpenPackFromDisk("Reference", isReadOnly: true);

            Assert.That(Menu(Root(pack)), Is.EqualTo(new[]
            {
                "Reload from Disk", "Close", "-",
                "Export", "-",
                "Copy to Active Pack", "-",
                "Expand All", "Collapse All",
            }));
        }

        [Test]
        public void CA_pack_root()
        {
            var pack = CreateCaPack();

            Assert.That(Menu(Root(pack)), Is.EqualTo(new[]
            {
                "Close", "-",
                "Export", "-",
                "Copy to Active Pack", "-",
                "Expand All", "Collapse All",
            }));
        }

        // Open in Windows File Explorer is missing because the folder is inside the .pack file, not on disk
        [Test]
        public void Folder_in_a_pack()
        {
            Assert.That(Menu(Node(_pack, @"folder\sub")), Is.EqualTo(new[]
            {
                "New ▸ [Folder]", ImportAll, "Export", "-",
                "Rename", "Delete", "Copy to Active Pack", "-",
                "Copy Path", "-",
                "Expand All", "Collapse All",
            }));
        }

        [Test]
        public void Folder_in_the_active_pack()
        {
            _runner.PackFileService.SetActivePack(_pack);

            Assert.That(Menu(Node(_pack, @"folder\sub")), Is.EqualTo(new[]
            {
                "New ▸ [Folder]", ImportAll, "Export", "-",
                "Rename", "Delete", "Duplicate", "-",
                "Copy Path", "-",
                "Expand All", "Collapse All",
            }));
        }

        [Test]
        public void Folder_in_a_project()
        {
            var project = CreateProject();

            Assert.That(Menu(Node(project, @"folder\sub")), Is.EqualTo(new[]
            {
                "New ▸ [Folder]", ImportAll, "Export", "-",
                "Rename", "Delete", "Copy to Active Pack", "-",
                "Copy Path", "Open in Windows File Explorer", "-",
                "Expand All", "Collapse All",
            }));
        }

        [Test]
        public void Folder_in_a_read_only_pack()
        {
            var pack = OpenPackFromDisk("Reference", isReadOnly: true);

            Assert.That(Menu(Node(pack, @"folder\sub")), Is.EqualTo(new[]
            {
                "Export", "-",
                "Copy to Active Pack", "-",
                "Copy Path", "-",
                "Expand All", "Collapse All",
            }));
        }

        [Test]
        public void Folder_in_a_CA_pack()
        {
            var pack = CreateCaPack();

            Assert.That(Menu(Node(pack, @"folder\sub")), Is.EqualTo(new[]
            {
                "Export", "-",
                "Copy to Active Pack", "-",
                "Copy Path", "-",
                "Expand All", "Collapse All",
            }));
        }

        [Test]
        public void File_in_a_pack()
        {
            Assert.That(Menu(Node(_pack, @"folder\sub\file.txt")), Is.EqualTo(new[]
            {
                "Export", "-",
                "Rename", "Delete", "Copy to Active Pack", "-",
                "Copy Path", OpenWith,
            }));
        }

        [Test]
        public void File_in_the_active_pack()
        {
            _runner.PackFileService.SetActivePack(_pack);

            Assert.That(Menu(Node(_pack, @"folder\sub\file.txt")), Is.EqualTo(new[]
            {
                "Export", "-",
                "Rename", "Delete", "Duplicate", "-",
                "Copy Path", OpenWith,
            }));
        }

        [Test]
        public void File_in_a_project()
        {
            var project = CreateProject();

            Assert.That(Menu(Node(project, @"folder\sub\file.txt")), Is.EqualTo(new[]
            {
                "Export", "-",
                "Rename", "Delete", "Copy to Active Pack", "-",
                "Copy Path", "Open in Windows File Explorer", OpenWith, "-",
                "Add to Ignored Files",
            }));
        }

        [Test]
        public void Ignored_file_in_a_project()
        {
            var project = CreateProject();
            var file = Node(project, @"folder\sub\file.txt");
            Execute<ToggleIgnoredForSerializationCommand>(file);

            Assert.That(Menu(file), Is.EqualTo(new[]
            {
                "Export", "-",
                "Rename", "Delete", "Copy to Active Pack", "-",
                "Copy Path", "Open in Windows File Explorer", OpenWith, "-",
                "Remove from Ignored Files",
            }));
        }

        [Test]
        public void File_in_a_read_only_pack()
        {
            var pack = OpenPackFromDisk("Reference", isReadOnly: true);

            Assert.That(Menu(Node(pack, @"folder\sub\file.txt")), Is.EqualTo(new[]
            {
                "Export", "-",
                "Copy to Active Pack", "-",
                "Copy Path", OpenWith,
            }));
        }

        [Test]
        public void File_in_a_CA_pack()
        {
            var pack = CreateCaPack();

            Assert.That(Menu(Node(pack, @"folder\sub\file.txt")), Is.EqualTo(new[]
            {
                "Export", "-",
                "Copy to Active Pack", "-",
                "Copy Path", OpenWith,
            }));
        }

        [Test]
        public void Texture_file()
        {
            Assert.That(Menu(AddFile(_pack, "texture.dds")), Is.EqualTo(new[]
            {
                "Export", ExportAsTexture, "-",
                "Rename", "Delete", "Copy to Active Pack", "-",
                "Copy Path", OpenWith,
            }));
        }

        [Test]
        public void Rigid_model_file()
        {
            Assert.That(Menu(AddFile(_pack, "model.rigid_model_v2")), Is.EqualTo(new[]
            {
                "Export", "Export as ▸ [glTF, glTF (Static Pose)]", "-",
                "Rename", "Delete", "Copy to Active Pack", "-",
                "Copy Path", OpenWith, "-",
                "Reports ▸ [Rigid Model V2 to Text]",
            }));
        }

        [Test]
        public void Video_file()
        {
            Assert.That(Menu(AddFile(_pack, "movie.ca_vp8")), Is.EqualTo(new[]
            {
                "Export", "Export as ▸ [WebM, IVF]", "-",
                "Rename", "Delete", "Copy to Active Pack", "-",
                "Copy Path", OpenWith,
            }));
        }

        [Test]
        public void BMD_prefab_file()
        {
            Assert.That(Menu(AddFile(_pack, "building.bmd")), Is.EqualTo(new[]
            {
                "Export", "Export as ▸ [Terry Project]", "-",
                "Rename", "Delete", "Copy to Active Pack", "-",
                "Copy Path", OpenWith,
            }));
        }

        // Converting only reads the file, so it's offered wherever the file is
        [Test]
        public void Texture_file_in_a_CA_pack()
        {
            var pack = CreateCaPack(new NewPackFileEntry("other", PackFile.CreateFromASCII("texture.dds", "data")));

            Assert.That(Menu(Node(pack, @"other\texture.dds")), Is.EqualTo(new[]
            {
                "Export", ExportAsTexture, "-",
                "Copy to Active Pack", "-",
                "Copy Path", OpenWith,
            }));
        }

        [Test]
        public void Copy_to_Active_Project_when_a_project_is_active()
        {
            var project = CreateProject();
            _runner.PackFileService.SetActiveProject(project);

            Assert.That(Menu(Node(_pack, @"folder\sub\file.txt")), Is.EqualTo(new[]
            {
                "Export", "-",
                "Rename", "Delete", "Copy to Active Project", "-",
                "Copy Path", OpenWith,
            }));
        }

        [Test]
        public void Nothing_to_copy_to_when_nothing_is_active()
        {
            _runner.PackFileService.SetActiveContainer(null);

            Assert.That(Menu(Node(_pack, @"folder\sub\file.txt")), Is.EqualTo(new[]
            {
                "Export", "-",
                "Rename", "Delete", "-",
                "Copy Path", OpenWith,
            }));
        }

        [Test]
        public void Submenus_are_named_in_the_selected_language()
        {
            _runner.ServiceProvider.GetRequiredService<LocalizationManager>().LoadLanguage("cn");

            Assert.That(Submenus(Root(_pack)), Is.EqualTo(new[] { "新建", "导入" }));
            Assert.That(Submenus(AddFile(_pack, "model.rigid_model_v2")), Is.EqualTo(new[] { "导出为", "打开方式", "报告" }));
        }

        // A plugin may name its own submenu rather than use one of the shared ones
        [Test]
        public void A_submenu_that_isnt_a_language_key_is_named_as_written()
        {
            _runner.ServiceProvider.GetRequiredService<PackFileContextMenuRegistry>()
                .RegisterPackFileContextMenuItem<CopyNodePathCommand>(ContextMenuType.MainApplication, path: "My Tools", priority: 0, ContextMenuCluster.Reports);

            Assert.That(Menu(Node(_pack, @"folder\sub\file.txt")), Does.Contain("My Tools ▸ [Copy Path]"));
        }

        // The pack's files go to the same paths in the active pack, not into a folder named after the pack
        [Test]
        public void Copy_to_Active_Pack_on_a_CA_pack_root_copies_its_contents()
        {
            var pack = CreateCaPack(new NewPackFileEntry("other", PackFile.CreateFromASCII("texture.dds", "data")));

            Execute<CopyToActivePackCommand>(Root(pack));

            Assert.That(_active.GetAllFiles().Keys, Is.EquivalentTo(new[] { @"folder\sub\file.txt", @"other\texture.dds" }));
        }

        [Test]
        public void New_AnimPack_is_created_in_the_clicked_pack_not_the_active_one()
        {
            _runner.Dialogs.Setup(x => x.ShowTextInputDialog(It.IsAny<string>(), It.IsAny<string>())).Returns(new TextInputDialogResult(true, "my_pack"));

            Execute<NewWarhammer3AnimPackCommand>(Root(_pack));

            var created = _pack.FindFile(@"animations\database\battle\bin\my_pack.animpack");
            Assert.That(created, Is.Not.Null);
            Assert.That(created!.DataSource.ReadData(), Is.EqualTo(AnimationPackSerializer.ConvertToBytes(new AnimationPackFileDatabase("Placeholder"))));
            Assert.That(_active.FindFile(@"animations\database\battle\bin\my_pack.animpack"), Is.Null);
        }

        [Test]
        public void New_AnimPack_with_a_taken_name_leaves_the_existing_file()
        {
            _runner.Dialogs.Setup(x => x.ShowTextInputDialog(It.IsAny<string>(), It.IsAny<string>())).Returns(new TextInputDialogResult(true, "my_pack"));
            Execute<NewThreeKingdomsAnimPackCommand>(Root(_pack));
            var first = _pack.FindFile(@"animations\database\battle\bin\my_pack.animpack");

            Execute<NewThreeKingdomsAnimPackCommand>(Root(_pack));

            Assert.That(_pack.FindFile(@"animations\database\battle\bin\my_pack.animpack"), Is.SameAs(first));
            _runner.Dialogs.Verify(x => x.ShowDialogBox(It.Is<string>(m => m.Contains("my_pack.animpack")), It.IsAny<string>()), Times.Once);
        }

        [Test]
        public void New_AnimPack_cancelled_creates_nothing()
        {
            _runner.Dialogs.Setup(x => x.ShowTextInputDialog(It.IsAny<string>(), It.IsAny<string>())).Returns(new TextInputDialogResult(false, ""));

            Execute<NewWarhammer3AnimPackCommand>(Root(_pack));

            Assert.That(_pack.GetAllFiles().Keys, Has.None.EndsWith(".animpack"));
        }

        // A project over a folder on disk holding folder\sub\file.txt, as Open Project loads it
        IPackFileContainer CreateProject()
        {
            var folder = Path.Combine(_tempFolder, "Project");
            Directory.CreateDirectory(Path.Combine(folder, "folder", "sub"));
            File.WriteAllText(Path.Combine(folder, "folder", "sub", "file.txt"), "text");

            var project = new SystemFolderContainer(folder, Game.Warhammer3, _runner.ServiceProvider.GetRequiredService<IFileSystemAccess>());
            _runner.PackFileService.AddContainer(project);
            return project;
        }

        // A .pack file holding folder\sub\file.txt, opened writable or read-only as Open Pack opens it
        IPackFileContainer OpenPackFromDisk(string name, bool isReadOnly) => OpenPackFromDisk(name, isReadOnly, false, []);

        // A .pack file opened read-only as one of the game's own packs, as AE loads the game's data
        IPackFileContainer CreateCaPack(params NewPackFileEntry[] extraFiles) => OpenPackFromDisk("CA", true, true, extraFiles);

        IPackFileContainer OpenPackFromDisk(string name, bool isReadOnly, bool isCaPackFile, NewPackFileEntry[] extraFiles)
        {
            var path = Path.Combine(_tempFolder, $"{name}.pack");
            var source = _runner.PackFileService.CreateNewPackFileContainer(name, PackFileCAType.MOD);
            _runner.PackFileService.AddFilesToPack(source, [new NewPackFileEntry(@"folder\sub", PackFile.CreateFromASCII("file.txt", "text")), .. extraFiles]);
            _runner.PackFileService.SavePackContainer(source, path, false);
            _runner.PackFileService.UnloadPackContainer(source);

            var pack = _runner.ServiceProvider.GetRequiredService<IPackFileContainerLoader>().CreateFromPackFile(PackFileContainerType.Normal, path, isReadOnly);
            pack.IsCaPackFile = isCaPackFile;
            _runner.PackFileService.AddContainer(pack);
            return pack;
        }

        TreeNode AddFile(IPackFileContainer container, string fileName)
        {
            _runner.PackFileService.AddFilesToPack(container, [new NewPackFileEntry("other", PackFile.CreateFromASCII(fileName, "data"))]);
            return Node(container, $@"other\{fileName}");
        }

        // The container's whole tree, as the File Explorer builds it
        static RootTreeNode Root(IPackFileContainer container)
        {
            var root = new RootTreeNode(container.Name, container);
            PackFileTreeBuilder.BuildTreeFromFiles(root, container, false);
            return root;
        }

        static TreeNode Node(IPackFileContainer container, string path)
        {
            TreeNode current = Root(container);
            foreach (var name in path.Split('\\'))
                current = current.Children.Single(x => x.Name == name);
            return current;
        }

        List<string> Menu(TreeNode node)
        {
            var menu = _scope.ServiceProvider.GetRequiredService<PackFileContextMenuComposer>().Build(ContextMenuType.MainApplication, node);
            return menu.Select(x => x == null ? "-" : x.ContextMenu.Count == 0 ? x.Name : $"{x.Name} ▸ [{string.Join(", ", x.ContextMenu.Select(y => y?.Name ?? "-"))}]").ToList();
        }

        List<string> Submenus(TreeNode node)
        {
            var menu = _scope.ServiceProvider.GetRequiredService<PackFileContextMenuComposer>().Build(ContextMenuType.MainApplication, node);
            return menu.Where(x => x != null && x.ContextMenu.Count > 0).Select(x => x!.Name).ToList();
        }

        void Execute<TCommand>(TreeNode node) where TCommand : IContextMenuCommand
        {
            var command = _scope.ServiceProvider.GetRequiredService<TCommand>();
            command.Configure(node);
            command.Execute();
        }
    }
}
