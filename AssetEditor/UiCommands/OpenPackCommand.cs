using System.IO;
using Shared.Core.Events;
using Shared.Core.Games;
using Shared.Core.PackFiles;
using Shared.Core.PackFiles.Utility;
using Shared.Core.Services;
using Shared.Core.Settings;

namespace AssetEditor.UiCommands
{
    // Direct pack editing opens a pack which can be edited in place, as AE did before folder projects otherwise it opens read-only.
    public class OpenPackCommand : IAeCommand
    {
        private readonly IPackFileService _packFileService;
        private readonly IPackFileContainerLoader _packFileContainerLoader;
        private readonly IStandardDialogs _standardDialogs;
        private readonly ApplicationSettingsService _settingsService;
        private readonly LocalizationManager _localizationManager;

        public OpenPackCommand(
            IPackFileService packFileService,
            IPackFileContainerLoader packFileContainerLoader,
            IStandardDialogs standardDialogs,
            ApplicationSettingsService settingsService,
            LocalizationManager localizationManager)
        {
            _packFileService = packFileService;
            _packFileContainerLoader = packFileContainerLoader;
            _standardDialogs = standardDialogs;
            _settingsService = settingsService;
            _localizationManager = localizationManager;
        }

        public void Execute()
        {
            var dialog = _standardDialogs.ShowSystemOpenFileDialog(filter: "Pack files (*.pack)|*.pack|All files (*.*)|*.*");
            if (dialog.Result == false || dialog.FilePaths.Count == 0)
                return;

            Open(dialog.FilePaths[0]);
        }

        public void Open(string packPath, bool isReadOnly = false)
        {
            // The loader skips a missing file, which would give an empty pack that saves over the old path
            if (File.Exists(packPath) == false)
            {
                _standardDialogs.ShowDialogBox(string.Format(_localizationManager.Get("OpenPackForEditingCommand.NotFound"), packPath), _localizationManager.Get("OpenPackForEditingCommand.Title"));
                return;
            }

            // Checked before loading, so an open pack isn't read a second time just to be refused
            if (_packFileService.IsPackFileLoaded(packPath))
            {
                _standardDialogs.ShowDialogBox(string.Format(_localizationManager.Get("OpenPackForEditingCommand.AlreadyOpen"), packPath), _localizationManager.Get("OpenPackForEditingCommand.Title"));
                return;
            }

            var loadAsReadOnly = isReadOnly || _settingsService.CurrentSettings.EnableDirectPackEditing == false;
            var container = _packFileContainerLoader.CreateFromPackFile(PackFileContainerType.Normal, packPath, loadAsReadOnly);

            // If the loader opened it read-only, it said why (AE can't write it back safely); it can still be browsed
            _packFileService.AddContainer(container, container.IsReadOnly == false);
        }
    }
}
