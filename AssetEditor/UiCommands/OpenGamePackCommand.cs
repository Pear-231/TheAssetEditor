using System.Windows.Forms;
using Shared.Core.Events;
using Shared.Core.PackFiles;
using Shared.Core.PackFiles.Models;
using Shared.Core.PackFiles.Utility;
using Shared.Core.Settings;
using Shared.Ui.Common;
namespace AssetEditor.UiCommands
{
    internal class OpenGamePackCommand : IAeCommand
    {
        private readonly IPackFileService _packFileService;
        private readonly IPackFileContainerLoader _packFileContainerLoader;
        private readonly ApplicationSettingsService _applicationSettingsService;

        public OpenGamePackCommand(IPackFileService packFileService, IPackFileContainerLoader packFileContainerLoader, ApplicationSettingsService applicationSettingsService)
        {
            _packFileService = packFileService;
            _packFileContainerLoader = packFileContainerLoader;
            _applicationSettingsService = applicationSettingsService;
        }

        private Game _game;

        public void Configure(Game game)
        {
            GameInformationDatabase.GetGameById(game);
            _game = game;
        }

        public void Execute()
        {
            var gameInformation = GameInformationDatabase.GetGameById(_game);
            var settingsService = _applicationSettingsService;
            var settings = settingsService.CurrentSettings;
            var gamePath = settings.GameDirectories.FirstOrDefault(x => x.Game == gameInformation.Game);

            if (gamePath == null || string.IsNullOrWhiteSpace(gamePath.Path))
            {
                System.Windows.MessageBox.Show("No path provided for game");
                return;
            }

            var isAlreadyLoaded = _packFileService.GetAllPackfileContainers()
                .Any(container => container.IsCaPackFile && container.PackFileSettings.GameVersion == gameInformation.Game);
            if (isAlreadyLoaded)
            {
                MessageBox.Show($"Pack files for \"{gameInformation.DisplayName}\" are already loaded.", "Error");
                return;
            }

            using (new WaitCursor())
            {
                var res = _packFileContainerLoader.CreateFromGame(PackFileContainerType.Database, gameInformation.Game);
                if (res == null)
                {
                    System.Windows.MessageBox.Show($"Unable to load the game packs in '{gamePath.Path}'. Check the folder in Settings.");
                    return;
                }
                _packFileService.AddContainer(res);
            }
        }
    }
}
