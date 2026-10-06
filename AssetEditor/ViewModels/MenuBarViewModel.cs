using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows.Data;
using AssetEditor.Services;
using AssetEditor.UiCommands;
using CommunityToolkit.Mvvm.Input;
using Shared.Core.Events;
using Shared.Core.Misc;
using Shared.Core.PackFiles;
using Shared.Core.PackFiles.Events;
using Shared.Core.PackFiles.Models;
using Shared.Core.PackFiles.Utility;
using Shared.Core.Services;
using Shared.Core.Settings;
using Shared.Core.ToolCreation;
using Shared.Ui.BaseDialogs.PackFileTree.ContextMenu.Commands;

namespace AssetEditor.ViewModels
{
    public partial class MenuBarViewModel : IDisposable
    {
        private readonly IPackFileService _packfileService;
        private readonly ApplicationSettingsService _settingsService;
        private readonly IEditorDatabase _editorDatabase;
        private readonly IUiCommandFactory _uiCommandFactory;
        private readonly TouchedFilesRecorder _touchedFilesRecorder;
        private readonly IPackFileContainerLoader _packFileContainerLoader;
        private readonly IStandardDialogs _standardDialogs;
        private readonly LocalizationManager _localizationManager;
        private readonly MainMenuRegistry _mainMenuRegistry;
        private readonly IEventHub _eventHub;

        public IReadOnlyList<GameInformation> SupportedGames { get; } = GameInformationDatabase.Games.Values
            .OrderBy(game => game.DisplayName)
            .ToArray();

        public ObservableCollection<RecentPackFileItem> RecentPackFiles { get; set; } = [];
        public ICollectionView RecentPackFilesView { get; }
        /// <summary>Tools menu entries: <see cref="EditorShortcutViewModel"/>s, with a
        /// <see cref="ToolsMenuSectionHeaderViewModel"/> before each titled section.</summary>
        public ObservableCollection<object> Editors { get; set; } = [];

        public MenuBarViewModel(IPackFileService packfileService,
            ApplicationSettingsService settingsService,
            IEditorDatabase editorDatabase,
            IUiCommandFactory uiCommandFactory,
            TouchedFilesRecorder touchedFilesRecorder, 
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
            _packFileContainerLoader = packFileContainerLoader;
            _standardDialogs = standardDialogs;
            _localizationManager = localizationManager;
            _mainMenuRegistry = mainMenuRegistry;
            _eventHub = eventHub;
            var settings = settingsService.CurrentSettings;
            RecentPackFilesView = CollectionViewSource.GetDefaultView(RecentPackFiles);
            settings.RecentPackFiles.CollectionChanged += OnRecentPackFilePathsChanged;
            CreateRecentPackFilesItems();
            CreateTools();
            _eventHub.Register<PackFileContainerSetAsActiveEvent>(this, _ => RefreshSaveCommands());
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

        public event Action? SettingsDialogClosed;

        [RelayCommand]
        private void OpenSettingsWindow()
        {
            _uiCommandFactory.Create<OpenSettingsDialogCommand>().Execute();
            RefreshSaveCommands();
            SettingsDialogClosed?.Invoke();
        }

        [RelayCommand] private void OpenProjectFolder() => _uiCommandFactory.Create<OpenProjectCommand>().Execute();
        [RelayCommand] private void ImportPackAsProject() => _uiCommandFactory.Create<ImportPackAsAsProjectCommand>().Execute();
        [RelayCommand] private void ImportReferencePack() => _uiCommandFactory.Create<ImportReferencePackCommand>().Execute();
        [RelayCommand] private void CreateNewProject() => _uiCommandFactory.Create<CreateNewProjectCommand>().Execute();
        [RelayCommand] private void OpenPackForEditing() => _uiCommandFactory.Create<OpenPackForEditingCommand>().Execute();
        [RelayCommand] private void CreateNewPack() => _uiCommandFactory.Create<CreateNewPackCommand>().Execute();

        // Changing this setting requires a restart.
        public bool IsDirectPackEditingEnabled => _settingsService.CurrentSettings.EnableDirectPackEditing;
        public bool IsDirectPackEditingDisabled => IsDirectPackEditingEnabled == false;
        
        [RelayCommand(CanExecute = nameof(CanSaveActiveProject))]
        private void SaveActiveProject()
        {
            if (CanSaveActiveProject())
                _uiCommandFactory.Create<SavePackFileContainerCommand>().ExecuteForActiveProject();
        }

        private bool CanSaveActiveProject() =>
            _packfileService.GetActiveProject() is { IsReadOnly: false };

        [RelayCommand(CanExecute = nameof(CanSaveActivePack))]
        private void SaveActivePack()
        {
            if (CanSaveActivePack())
                _uiCommandFactory.Create<SavePackFileContainerCommand>().ExecuteForActivePack();
        }

        private bool CanSaveActivePack() =>
            IsDirectPackEditingEnabled &&
            _packfileService.GetActivePack() is { IsReadOnly: false };

        private void RefreshSaveCommands()
        {
            SaveActiveProjectCommand.NotifyCanExecuteChanged();
            SaveActivePackCommand.NotifyCanExecuteChanged();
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

        [RelayCommand]
        private void OpenHelp()
        {
            var appDirectory = AppDomain.CurrentDomain.BaseDirectory;
            var fullPath = Path.Combine(appDirectory, "docs", "index.html");
            _uiCommandFactory.Create<OpenWebpageCommand>(x => x.Configure(fullPath)).Execute();
        }
        [RelayCommand] private void OpenModdingWiki() => _uiCommandFactory.Create<OpenWebpageCommand>(x => x.Configure("https://tw-modding.com/index.php/Tutorial:AssetEditor")).Execute();
        
        [RelayCommand] private void OpenPatreon() => _uiCommandFactory.Create<OpenWebpageCommand>(x => x.Configure("https://www.patreon.com/TheAssetEditor")).Execute();
        [RelayCommand] private void OpenDiscord() => _uiCommandFactory.Create<OpenWebpageCommand>(x => x.Configure("https://discord.gg/6Djf2sCczC")).Execute();
        [RelayCommand] private void DownloadRme() => _uiCommandFactory.Create<OpenWebpageCommand>(x => x.Configure("https://github.com/mr-phazer/RME_Release/releases/latest")).Execute();

        [RelayCommand] private static void OpenAssetEditorFolder() => Process.Start("explorer.exe", DirectoryHelper.ApplicationDirectory);

        // Keeps the Plugins folder, so the user's installed plugins survive
        [RelayCommand] private static void ClearAssetEditorFolder() => ApplicationFolderCleaner.Clear(DirectoryHelper.ApplicationDirectory);

        [RelayCommand] private void TogglePackFileExplorer() => _uiCommandFactory.Create<TogglePackFileExplorerCommand>().Execute();

        void CreateRecentPackFilesItems()
        {
            var settings = _settingsService.CurrentSettings;

            RecentPackFiles.Clear();
            var menuItemViewModels = settings.RecentPackFiles.Select(info => new RecentPackFileItem(
                info.Path,
                info.ContainerType == PackFileContainerType.SystemFolder,
                () =>
                {
                    // Moved or deleted since AE started (the list is only pruned at startup)
                    if (info.ContainerType != PackFileContainerType.SystemFolder && File.Exists(info.Path) == false)
                    {
                        _standardDialogs.ShowDialogBox(string.Format(_localizationManager.Get("OpenPackForEditingCommand.NotFound"), info.Path), _localizationManager.Get("OpenPackForEditingCommand.Title"));
                        return;
                    }

                    // A pack last opened editable reopens for editing (and gets backed up) only while direct
                    // editing is on; otherwise it opens read-only like a reference pack
                    var openForEditing = info.ContainerType != PackFileContainerType.SystemFolder
                        && info.IsReadOnly == false
                        && _settingsService.CurrentSettings.EnableDirectPackEditing;
                    if (openForEditing)
                    {
                        _uiCommandFactory.Create<OpenPackForEditingCommand>().Open(info.Path);
                        return;
                    }

                    var container = info.ContainerType == PackFileContainerType.SystemFolder
                        ? _packFileContainerLoader.CreateFromSystemFolder(info.Path)
                        : _packFileContainerLoader.CreateFromPackFile(info.ContainerType, info.Path, true);

                    if (container == null)
                    {
                        System.Windows.MessageBox.Show($"Unable to load packfiles {info.Path}");
                        return;
                    }

                    // Reopening a project makes it active. Reference packs leave the active selection alone.
                    _packfileService.AddContainer(container, setToActive: info.ContainerType == PackFileContainerType.SystemFolder);
                }
            ));
            foreach (var menuItem in menuItemViewModels.Reverse().OrderByDescending(item => item.IsSystemFolder))
            {
                RecentPackFiles.Add(menuItem);
            }

            RecentPackFilesView.GroupDescriptions.Clear();
            if (RecentPackFiles.Any(item => item.IsSystemFolder) && RecentPackFiles.Any(item => !item.IsSystemFolder))
                RecentPackFilesView.GroupDescriptions.Add(new PropertyGroupDescription(nameof(RecentPackFileItem.IsSystemFolder)));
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
                output.Add(new PluginMenuItemViewModel(_localizationManager.Get(item.LanguageKey), new RelayCommand(() => execute(_uiCommandFactory))));
            }
            return output;
        }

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
