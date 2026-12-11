using System.IO;
using Shared.Core.Events;
using Shared.Core.PackFiles;
using Shared.Core.PackFiles.Utility;
using Shared.Core.Services;
using Shared.Ui.BaseDialogs;

namespace AssetEditor.UiCommands
{
    public class CreateNewProjectCommand : IAeCommand
    {
        private readonly IPackFileService _packFileService;
        private readonly IStandardDialogs _standardDialogs;
        private readonly ISystemFolderContainerFactory _systemFolderContainerFactory;

        private readonly LocalizationManager _localizationManager;

        public CreateNewProjectCommand(
            IPackFileService packFileService,
            IStandardDialogs standardDialogs,
            ISystemFolderContainerFactory systemFolderContainerFactory,
            LocalizationManager localizationManager)
        {
            _packFileService = packFileService;
            _standardDialogs = standardDialogs;
            _systemFolderContainerFactory = systemFolderContainerFactory;
            _localizationManager = localizationManager;
        }

        public void Execute()
        {
            var window = new NewPackFileWindow(_localizationManager);
            if (window.ShowDialog() != true)
                return;

            if (string.IsNullOrWhiteSpace(window.SelectedFolderPath))
            {
                _standardDialogs.ShowDialogBox("No folder was selected", "Error");
                return;
            }

            if (string.IsNullOrWhiteSpace(window.SelectedOutputFolderPath))
            {
                _standardDialogs.ShowDialogBox("No output folder was selected", "Error");
                return;
            }

            var projectFolderName = Path.GetFileName(window.SelectedFolderPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            if (string.IsNullOrWhiteSpace(projectFolderName))
                projectFolderName = "project";

            var outputPath = Path.Combine(window.SelectedOutputFolderPath, projectFolderName + ".pack");

            var project = _systemFolderContainerFactory.Create(window.SelectedFolderPath);
            project.PackFileSettings.SaveLocationPath = outputPath;
            project.PackFileSettings.EnablePackFileCorruptionDetection = window.EnablePackFileCorruptionDetection;
            project.SaveSettings();
            // Refused, e.g. already open or no game packs loaded: don't make a project that isn't loaded the active project
            if (_packFileService.AddContainer(project) == null)
            {
                (project as IDisposable)?.Dispose();
                return;
            }
            _packFileService.SetActiveProject(project);
        }
    }
}
