using Shared.Core.ErrorHandling;
using Shared.Core.PackFiles;
using Shared.Core.PackFiles.Models;
using Shared.Core.Services;

namespace Shared.Ui.BaseDialogs.PackFileTree.ContextMenu.Commands
{
    public class CopyToActiveProjectCommand(
        IPackFileService packFileService,
        IStandardDialogs standardDialogs,
        LocalizationManager localizationManager,
        IScopedLogger scopedLogger)
        : CopyToActiveContainerCommand(packFileService, standardDialogs, localizationManager, scopedLogger.ForContext<CopyToActiveProjectCommand>(),
            PackFileContainerType.SystemFolder, "PackFileTree.ContextMenu.CopyToActiveProject")
    {
    }
}
