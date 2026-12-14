using System.Windows.Input;
using AssetEditor.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Shared.Core.Games;
using Shared.Core.PackFiles;
using Shared.Core.PackFiles.Models;
using Shared.Core.PackFiles.Models.Containers;
using Shared.Core.Services;
using Shared.Core.Settings;

namespace E2EVerification
{
    // The File menu's own items: when each can be used, what Build and Save write, and how Open Recent is laid out
    public class FileMenuTests
    {
        const string ReadOnlySuffix = " [Read-Only]";

        AppTestRunner _runner = null!;
        ApplicationSettingsService _settings = null!;
        string _tempFolder = null!;

        [SetUp]
        public void CreateRunner()
        {
            _runner = new AppTestRunner();
            _runner.ServiceProvider.GetRequiredService<LocalizationManager>().LoadLanguage("en");
            _settings = _runner.ServiceProvider.GetRequiredService<ApplicationSettingsService>();
            _settings.CurrentSettings.EnableDirectPackEditing = true;
            // Packs and projects are only opened once the game's own are
            _runner.CreateCaContainer();
            _tempFolder = Path.Combine(Path.GetTempPath(), $"FileMenuTests_{Guid.NewGuid():N}");
            Directory.CreateDirectory(_tempFolder);
        }

        [TearDown]
        public void DisposeRunner()
        {
            _runner.Dispose();
            Directory.Delete(_tempFolder, true);
        }

        // The main window's menu bar, whose hub hears what happens to packs and projects
        MenuBarViewModel Menu() => _runner.ScopeRepository.GetRequiredServiceRootScope<MenuBarViewModel>();

        [Test]
        public void Without_direct_pack_editing_only_Open_Pack_of_the_pack_items_can_be_used()
        {
            _settings.CurrentSettings.EnableDirectPackEditing = false;
            var pack = _runner.PackFileService.CreateNewPackFileContainer("Pack", PackFileCAType.MOD, setActive: true);
            _runner.PackFileService.AddFilesToPack(pack, [new NewPackFileEntry("folder", PackFile.CreateFromASCII("file.txt", "text"))]);
            var menu = Menu();

            Assert.Multiple(() =>
            {
                Assert.That(menu.OpenPackCommand.CanExecute(null), Is.True);
                Assert.That(menu.CreateNewPackCommand.CanExecute(null), Is.False);
                Assert.That(menu.SaveActivePackCommand.CanExecute(null), Is.False);
                Assert.That(menu.SaveAllPacksCommand.CanExecute(null), Is.False);
            });
        }

        [Test]
        public void With_direct_pack_editing_New_Pack_and_Open_Pack_can_be_used()
        {
            var menu = Menu();

            Assert.That(menu.OpenPackCommand.CanExecute(null), Is.True);
            Assert.That(menu.CreateNewPackCommand.CanExecute(null), Is.True);
        }

        [Test]
        public void Build_Pack_from_Active_Project_writes_the_active_projects_output_pack()
        {
            var menu = Menu();
            var project = CreateProject("Project");
            Assert.That(menu.BuildPackFromActiveProjectCommand.CanExecute(null), Is.False, "no project is active yet");

            var raised = RaisesCanExecuteChanged(menu.BuildPackFromActiveProjectCommand, () => _runner.PackFileService.SetActiveProject(project));
            Assert.That(raised, Is.True);
            Assert.That(menu.BuildPackFromActiveProjectCommand.CanExecute(null), Is.True);

            menu.BuildPackFromActiveProjectCommand.Execute(null);

            Assert.That(File.Exists(project.PackFileSettings.SaveLocationPath), Is.True);
        }

        [Test]
        public void Build_Packs_from_All_Projects_writes_every_projects_output_pack()
        {
            var menu = Menu();
            Assert.That(menu.BuildPacksFromAllProjectsCommand.CanExecute(null), Is.False, "no project is open yet");
            var first = CreateProject("First");
            var second = CreateProject("Second");
            Assert.That(menu.BuildPacksFromAllProjectsCommand.CanExecute(null), Is.True);

            menu.BuildPacksFromAllProjectsCommand.Execute(null);

            Assert.That(File.Exists(first.PackFileSettings.SaveLocationPath), Is.True);
            Assert.That(File.Exists(second.PackFileSettings.SaveLocationPath), Is.True);
        }

        [Test]
        public void Save_Active_Pack_saves_the_active_pack_where_the_user_chooses_when_it_has_no_file_yet()
        {
            var menu = Menu();
            Assert.That(menu.SaveActivePackCommand.CanExecute(null), Is.False, "no pack is active yet");
            var pack = _runner.PackFileService.CreateNewPackFileContainer("Pack", PackFileCAType.MOD, setActive: true);
            Assert.That(menu.SaveActivePackCommand.CanExecute(null), Is.True);
            var path = ChooseSaveLocation("Pack");

            menu.SaveActivePackCommand.Execute(null);

            Assert.That(File.Exists(path), Is.True);
            Assert.That(pack.SystemFilePath, Is.EqualTo(path));
        }

        [Test]
        public void Save_All_Packs_saves_only_the_packs_with_unsaved_changes()
        {
            var menu = Menu();
            var changed = _runner.PackFileService.CreateNewPackFileContainer("Changed", PackFileCAType.MOD);
            _runner.PackFileService.CreateNewPackFileContainer("Unchanged", PackFileCAType.MOD);
            Assert.That(menu.SaveAllPacksCommand.CanExecute(null), Is.False, "nothing has changed yet");

            var raised = RaisesCanExecuteChanged(menu.SaveAllPacksCommand,
                () => _runner.PackFileService.AddFilesToPack(changed, [new NewPackFileEntry("folder", PackFile.CreateFromASCII("file.txt", "text"))]));
            Assert.That(raised, Is.True);
            Assert.That(menu.SaveAllPacksCommand.CanExecute(null), Is.True);
            var path = ChooseSaveLocation("Changed");

            menu.SaveAllPacksCommand.Execute(null);

            Assert.That(File.Exists(path), Is.True);
            _runner.Dialogs.Verify(x => x.ShowSystemSaveFileDialog("Unchanged", It.IsAny<string>(), It.IsAny<string>()), Times.Never);
            Assert.That(menu.SaveAllPacksCommand.CanExecute(null), Is.False, "everything is saved");
        }

        [Test]
        public void Open_Recent_lists_projects_then_packs_each_newest_first_with_a_rule_between()
        {
            Recent(@"C:\Mods\OldProject", PackFileContainerType.SystemFolder);
            Recent(@"C:\Mods\old.pack", PackFileContainerType.Normal);
            Recent(@"C:\Mods\reference.pack", PackFileContainerType.Normal, isReadOnly: true);
            Recent(@"C:\Mods\NewProject", PackFileContainerType.SystemFolder);
            Recent(@"C:\Mods\new.pack", PackFileContainerType.Normal);

            Assert.That(RecentHeaders(), Is.EqualTo(new[]
            {
                @"C:\Mods\NewProject", @"C:\Mods\OldProject", "-",
                @"C:\Mods\new.pack", @"C:\Mods\reference.pack" + ReadOnlySuffix, @"C:\Mods\old.pack",
            }));
        }

        // Without direct pack editing every pack reopens read-only
        [Test]
        public void Open_Recent_marks_every_pack_read_only_without_direct_pack_editing()
        {
            _settings.CurrentSettings.EnableDirectPackEditing = false;
            Recent(@"C:\Mods\mymod.pack", PackFileContainerType.Normal);
            Recent(@"C:\Mods\reference.pack", PackFileContainerType.Normal, isReadOnly: true);

            Assert.That(RecentHeaders(), Is.EqualTo(new[] { @"C:\Mods\reference.pack" + ReadOnlySuffix, @"C:\Mods\mymod.pack" + ReadOnlySuffix }));
        }

        [Test]
        public void Open_Recent_has_no_rule_with_only_one_kind()
        {
            Recent(@"C:\Mods\First", PackFileContainerType.SystemFolder);
            Recent(@"C:\Mods\Second", PackFileContainerType.SystemFolder);

            Assert.That(RecentHeaders(), Is.EqualTo(new[] { @"C:\Mods\Second", @"C:\Mods\First" }));
        }

        [Test]
        public void Open_Recent_reopens_a_pack_last_opened_read_only_read_only()
        {
            var path = Path.Combine(_tempFolder, "reference.pack");
            var pack = _runner.PackFileService.CreateNewPackFileContainer("reference", PackFileCAType.MOD);
            _runner.PackFileService.SavePackContainer(pack, path, false);
            _runner.PackFileService.UnloadPackContainer(pack);
            _settings.CurrentSettings.RecentPackFiles.Clear();
            Recent(path, PackFileContainerType.Normal, isReadOnly: true);

            Menu().RecentPackFiles.Single().Command.Execute(null);

            var reopened = _runner.PackFileService.GetAllPackfileContainers().Single(x => x.SystemFilePath == path);
            Assert.That(reopened.IsReadOnly, Is.True);
            Assert.That(_runner.PackFileService.GetActivePack(), Is.Null);
        }

        void Recent(string path, PackFileContainerType containerType, bool isReadOnly = false) =>
            _settings.AddRecentlyOpenedPackFile(path, containerType, isReadOnly);

        string[] RecentHeaders() => Menu().RecentPackFiles.Select(x => x.IsSeparator ? "-" : x.Header).ToArray();

        string ChooseSaveLocation(string packName)
        {
            var path = Path.Combine(_tempFolder, packName + ".pack");
            _runner.Dialogs.Setup(x => x.ShowSystemSaveFileDialog(packName, It.IsAny<string>(), It.IsAny<string>())).Returns(new SystemSaveFileDialogResult(true, path));
            return path;
        }

        // A project over a folder on disk holding one file, built next to the folder
        IPackFileContainer CreateProject(string name)
        {
            var folder = Path.Combine(_tempFolder, name);
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "file.txt"), "text");

            var project = new SystemFolderContainer(folder, Game.Warhammer3, _runner.ServiceProvider.GetRequiredService<IFileSystemAccess>());
            _runner.PackFileService.AddContainer(project);
            return project;
        }

        static bool RaisesCanExecuteChanged(ICommand command, Action action)
        {
            var raised = false;
            void Handler(object? sender, EventArgs e) => raised = true;
            command.CanExecuteChanged += Handler;
            action();
            command.CanExecuteChanged -= Handler;
            return raised;
        }
    }
}
