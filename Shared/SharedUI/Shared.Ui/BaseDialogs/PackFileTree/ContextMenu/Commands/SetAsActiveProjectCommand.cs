using Shared.Core.ErrorHandling;
using Shared.Core.Games;
using Shared.Core.PackFiles;
using Shared.Core.Services;

namespace Shared.Ui.BaseDialogs.PackFileTree.ContextMenu.Commands
{
    public class SetAsActiveProjectCommand(
        IPackFileService packFileService,
        LocalizationManager localizationManager,
        IScopedLogger scopedLogger)
        : SetActiveContainerCommand(packFileService, localizationManager, scopedLogger.ForContext<SetAsActiveProjectCommand>(),
            PackFileContainerType.SystemFolder, "FileExplorer.ContextMenu.SetAsActiveProject", packFileService.SetActiveProject)
    {
    }
}
