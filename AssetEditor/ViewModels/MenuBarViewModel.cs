using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows.Input;
using AssetEditor.Services;
using AssetEditor.UiCommands;
using CommunityToolkit.Mvvm.Input;
using Shared.Core.Events;
using Shared.Core.Games;
using Shared.Core.Misc;
using Shared.Core.PackFiles;
using Shared.Core.PackFiles.Events;
using Shared.Core.PackFiles.Utility;
using Shared.Core.Services;
using Shared.Core.Settings;
using Shared.Core.ToolCreation;

namespace AssetEditor.ViewModels
{
    public partial class MenuBarViewModel : IDisposable
    {
        private readonly IPackFileService _packfileService;
        private readonly ApplicationSettingsService _settingsService;
        private readonly IEditorDatabase _editorDatabase;
        private readonly IUiCommandFactory _uiCommandFactory;
        private readonly TouchedFilesRecorder _touchedFilesRecorder;
        private readonly PackSaveService _packSaveService;
        private readonly IPackFileContainerLoader _packFileContainerLoader;
        private readonly IStandardDialogs _standardDialogs;
        private readonly LocalizationManager _localizationManager;
        private readonly MainMenuRegistry _mainMenuRegistry;
        private readonly IEventHub _eventHub;

        public IReadOnlyList<GamePackMenuItem> SupportedGames => GameInformationDatabase.Games.Values
            .Select(game =>
            {
                var key = $"MenuBar.File.Game{game.Game}";
                var translatedName = _localizationManager.Get(key);
                return new GamePackMenuItem(translatedName == key ? game.DisplayName : translatedName, game.Game, OpenGamePacksCommand);
            })
            .ToList();

        public sealed record GamePackMenuItem(string Header, Game Game, ICommand Command);

        public ObservableCollection<RecentPackFileItem> RecentPackFiles { get; set; } = [];
        /// <summary>Tools menu entries: <see cref="EditorShortcutViewModel"/>s, with a
        /// <see cref="ToolsMenuSectionHeaderViewModel"/> before each titled section.</summary>
        public ObservableCollection<object> Editors { get; set; } = [];

        public MenuBarViewModel(IPackFileService packfileService, 
            ApplicationSettingsService settingsService, 
            IEditorDatabase editorDatabase, 
            IUiCommandFactory uiCommandFactory,
            TouchedFilesRecorder touchedFilesRecorder, 
            PackSaveService packSaveService,
            IPackFileContainerLoader packFileContainerLoader,
            IStandardDialogs standardDialogs,
            LocalizationManager localizationManager,
            MainMenuRegistry mainMenuRegistry,
            IEventHub eventHub)
        {
            _packfileService = packfileService;
            _settingsService = settingsService;
            _editorDatabase = editorDatabase;
            _uiCommandFactory = uiCommandFactory;
            _touchedFilesRecorder = touchedFilesRecorder;
            _packSaveService = packSaveService;
            _packFileContainerLoader = packFileContainerLoader;
            _standardDialogs = standardDialogs;
            _localizationManager = localizationManager;
            _mainMenuRegistry = mainMenuRegistry;
            _eventHub = eventHub;
            var settings = settingsService.CurrentSettings;
            settings.RecentPackFiles.CollectionChanged += OnRecentPackFilePathsChanged;
            CreateRecentPackFilesItems();
            CreateTools();

            _eventHub.Register<ActiveContainerChangedEvent>(this, _ => RefreshSaveCommands());
            _eventHub.Register<PackFileContainerManipulationEvent>(this, _ => RefreshSaveCommands());
            _eventHub.Register<PackFileContainerSavedEvent>(this, _ => RefreshSaveCommands());
        }

        private void OnRecentPackFilePathsChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            CreateRecentPackFilesItems();
        }

        public void Dispose()
        {
            _settingsService.CurrentSettings.RecentPackFiles.CollectionChanged -= OnRecentPackFilePathsChanged;
            _eventHub.UnRegister(this);
        }

        [RelayCommand] private void OpenSettingsWindow() => _uiCommandFactory.Create<OpenSettingsDialogCommand>().Execute();
        [RelayCommand] private void OpenProjectFolder() => _uiCommandFactory.Create<OpenProjectCommand>().Execute();
        [RelayCommand] private void ImportPackAsProject() => _uiCommandFactory.Create<ImportPackAsAsProjectCommand>().Execute();
        [RelayCommand] private void CreateNewProject() => _uiCommandFactory.Create<CreateNewProjectCommand>().Execute();
        [RelayCommand] private void OpenPack() => _uiCommandFactory.Create<OpenPackCommand>().Execute();

        // Read once: changing settings already asks for a restart. Without it, packs open read-only, so the items
        // that make or save a writable pack are greyed out.
        public bool IsDirectPackEditingEnabled => _settingsService.CurrentSettings.EnableDirectPackEditing;

        [RelayCommand(CanExecute = nameof(IsDirectPackEditingEnabled))]
        private void CreateNewPack() => _uiCommandFactory.Create<CreateNewPackCommand>().Execute();

        [RelayCommand(CanExecute = nameof(CanBuildPackFromActiveProject))]
        private void BuildPackFromActiveProject() => _packSaveService.BuildActiveProjectPack();

        private bool CanBuildPackFromActiveProject() => _packfileService.GetActiveProject() is { IsReadOnly: false };

        [RelayCommand(CanExecute = nameof(CanBuildPacksFromAllProjects))]
        private void BuildPacksFromAllProjects() => _packSaveService.BuildAllProjectPacks();

        private bool CanBuildPacksFromAllProjects() => _packSaveService.GetProjectsToBuild().Count != 0;

        [RelayCommand(CanExecute = nameof(CanSaveActivePack))]
        private void SaveActivePack() => _packSaveService.SaveActivePack();

        private bool CanSaveActivePack() => IsDirectPackEditingEnabled && _packfileService.GetActivePack() is { IsReadOnly: false };

        [RelayCommand(CanExecute = nameof(CanSaveAllPacks))]
        private void SaveAllPacks() => _packSaveService.SaveAllPacks();

        private bool CanSaveAllPacks() => IsDirectPackEditingEnabled && _packSaveService.GetPacksToSave().Count != 0;

        private void RefreshSaveCommands()
        {
            BuildPackFromActiveProjectCommand.NotifyCanExecuteChanged();
            BuildPacksFromAllProjectsCommand.NotifyCanExecuteChanged();
            SaveActivePackCommand.NotifyCanExecuteChanged();
            SaveAllPacksCommand.NotifyCanExecuteChanged();
        }

        [RelayCommand] private void TouchedFileRecorderStart() => _touchedFilesRecorder.Start();
        [RelayCommand] private void TouchedFileRecorderPrint() => _touchedFilesRecorder.Print();
        [RelayCommand] private void TouchedFileRecorderExtract() => _touchedFilesRecorder.ExtractFilesToPack(@"c:\temp\extractedPack.pack");
        [RelayCommand] private void TouchedFileRecorderStop() => _touchedFilesRecorder.Stop();

        public bool IsDebuggerAttached => Debugger.IsAttached;

        [RelayCommand] private void ClearConsole() => Console.Clear();
        [RelayCommand] private void PrintScope() => _uiCommandFactory.Create<PrintScopesCommand>().Execute();
        [RelayCommand] private void PrintTrackedGraphicsResources() => _uiCommandFactory.Create<PrintTrackedGraphicsResourcesCommand>().Execute();
        [RelayCommand] private void OpenGamePacks(Game game) => _uiCommandFactory.Create<OpenGamePackCommand>(command => command.Configure(game)).Execute();

        [RelayCommand] private void OpenAnimatedPropTutorial() => _uiCommandFactory.Create<OpenWebpageCommand>(x => x.Configure("https://www.youtube.com/watch?v=b68hSHZ5raY")).Execute();
        [RelayCommand] private void OpenAnimationBasicsTutorial() => _uiCommandFactory.Create<OpenWebpageCommand>(x => x.Configure("https://youtu.be/H10jDrHJ_Uo?si=XnePs_0X5CQjxLZZ")).Execute();
        [RelayCommand] private void OpenAssetEdBasic0Tutorial() => _uiCommandFactory.Create<OpenWebpageCommand>(x => x.Configure("https://www.youtube.com/watch?v=iVjAVEn8jYc")).Execute();
        [RelayCommand] private void OpenAssetEdBasic1Tutorial() => _uiCommandFactory.Create<OpenWebpageCommand>(x => x.Configure("https://www.youtube.com/watch?v=7HN4oA2LsFM")).Execute();
        [RelayCommand] private void OpenSkragTutorial() => _uiCommandFactory.Create<OpenWebpageCommand>(x => x.Configure("https://www.youtube.com/watch?v=MhvbZfNp8Qw")).Execute();
        [RelayCommand] private void OpenTzarGuardTutorial() => _uiCommandFactory.Create<OpenWebpageCommand>(x => x.Configure("https://www.youtube.com/watch?v=ONRAKJUmuiM")).Execute();
        [RelayCommand] private void OpenKostalynTutorial() => _uiCommandFactory.Create<OpenWebpageCommand>(x => x.Configure("https://www.youtube.com/watch?v=AXw99yc74CY")).Execute();
        [RelayCommand] private void OpenRecolouringModelsTutorial() => _uiCommandFactory.Create<OpenWebpageCommand>(x => x.Configure("https://youtu.be/azDq2IRnr1U?si=GammGsisnCzGKYiA")).Execute();

        [RelayCommand] private void OpenHelp()
        {
            var appDirectory = AppDomain.CurrentDomain.BaseDirectory;
            var fullPath = Path.Combine(appDirectory, "docs", "index.html");
            _uiCommandFactory.Create<OpenWebpageCommand>(x => x.Configure(fullPath)).Execute();
        }
        [RelayCommand] private void OpenModdingWiki() => _uiCommandFactory.Create<OpenWebpageCommand>(x => x.Configure("https://tw-modding.com/index.php/Tutorial:AssetEditor")).Execute();
        
        [RelayCommand] private void OpenPatreon() => _uiCommandFactory.Create<OpenWebpageCommand>(x => x.Configure("https://www.patreon.com/TheAssetEditor")).Execute();
        [RelayCommand] private void OpenDiscord() => _uiCommandFactory.Create<OpenWebpageCommand>(x => x.Configure("https://discord.gg/6Djf2sCczC")).Execute();
        [RelayCommand] private void OpenAbout() => _uiCommandFactory.Create<OpenAboutWindowCommand>().Execute();
        [RelayCommand] private void DownloadRme() => _uiCommandFactory.Create<OpenWebpageCommand>(x => x.Configure("https://github.com/mr-phazer/RME_Release/releases/latest")).Execute();

        [RelayCommand] private static void OpenAssetEditorFolder() => Process.Start("explorer.exe", DirectoryHelper.ApplicationDirectory);

        // Keeps the Plugins folder, so the user's installed plugins survive
        [RelayCommand] private static void ClearAssetEditorFolder() => ApplicationFolderCleaner.Clear(DirectoryHelper.ApplicationDirectory);

        void CreateRecentPackFilesItems()
        {
            RecentPackFiles.Clear();

            // The settings keep the newest last
            var newestFirst = _settingsService.CurrentSettings.RecentPackFiles.Reverse().ToList();
            var projects = newestFirst.Where(x => x.ContainerType == PackFileContainerType.SystemFolder).Select(CreateRecentProjectItem).ToList();
            var packs = newestFirst.Where(x => x.ContainerType != PackFileContainerType.SystemFolder).Select(CreateRecentPackItem).ToList();

            foreach (var project in projects)
                RecentPackFiles.Add(project);
            if (projects.Count != 0 && packs.Count != 0)
                RecentPackFiles.Add(RecentPackFileItem.Separator);
            foreach (var pack in packs)
                RecentPackFiles.Add(pack);
        }

        private RecentPackFileItem CreateRecentProjectItem(RecentPackFileInfo info) => new(info.Path, () =>
        {
            var container = _packFileContainerLoader.CreateFromSystemFolder(info.Path);
            if (container == null)
            {
                _standardDialogs.ShowDialogBox(string.Format(_localizationManager.Get("MenuBar.RecentPackLoadFailed"), info.Path), _localizationManager.Get("Dialog.ErrorTitle"));
                return;
            }

            _packfileService.AddContainer(container, true);
        });

        // A pack last opened editable reopens for editing (and gets backed up) only while direct editing is on
        private RecentPackFileItem CreateRecentPackItem(RecentPackFileInfo info)
        {
            var isReadOnly = info.IsReadOnly || IsDirectPackEditingEnabled == false;
            var header = isReadOnly ? info.Path + _localizationManager.Get("Dialog.PackFileBrowser.ReadOnlySuffix") : info.Path;
            return new RecentPackFileItem(header, () => _uiCommandFactory.Create<OpenPackCommand>().Open(info.Path, isReadOnly));
        }

        /// <summary>The items plugins added to one menu, with a separator between groups.</summary>
        public IReadOnlyList<PluginMenuItemViewModel> GetPluginMenuItems(string menu)
        {
            var output = new List<PluginMenuItemViewModel>();
            string? previousGroup = null;
            foreach (var item in _mainMenuRegistry.Get(menu))
            {
                if (previousGroup != null && previousGroup != item.Group)
                    output.Add(PluginMenuItemViewModel.Separator);
                previousGroup = item.Group;

                var execute = item.Execute;
                output.Add(new PluginMenuItemViewModel(_localizationManager.Get(item.LanguageKey), new RelayCommand(() => execute(_uiCommandFactory)), _mainMenuRegistry.GetShortcut(item)));
            }
            return output;
        }

        /// <summary>Every plugin menu item that has a shortcut, in every menu, for the main window to bind.</summary>
        public IReadOnlyList<PluginMenuItemViewModel> GetPluginShortcuts() => _mainMenuRegistry.Menus
            .SelectMany(GetPluginMenuItems)
            .Where(x => x.Shortcut != null)
            .ToList();

        /// <summary>The menus plugins added that the menu bar doesn't have, with their titles.</summary>
        public IReadOnlyList<(string Menu, string Title)> GetPluginOnlyMenus()
        {
            return _mainMenuRegistry.Menus
                .Where(x => MainMenu.Known.Contains(x) == false)
                .Select(x =>
                {
                    var key = MainMenu.LanguageKey(x);
                    var title = _localizationManager.Get(key);
                    return (x, title == key ? x : title);
                })
                .ToList();
        }

        void CreateTools()
        {
            var sections = _editorDatabase
                .GetEditorInfos()
                .Where(x => x.ShowInToolsMenu)
                .GroupBy(x => x.ToolsMenuSection)
                .OrderBy(x => x.Key, ToolsMenuSection.Comparer);

            foreach (var section in sections)
            {
                if (section.Key != ToolsMenuSection.Top)
                {
                    var key = ToolsMenuSection.LanguageKey(section.Key);
                    var title = _localizationManager.Get(key);
                    Editors.Add(new ToolsMenuSectionHeaderViewModel(title == key ? section.Key : title));
                }

                foreach (var item in section.OrderBy(x => x.DisplayName))
                    Editors.Add(new EditorShortcutViewModel(item, _uiCommandFactory) { DisplayName = _localizationManager.GetEditorName(item) });
            }
        }
    }
}
