using Shared.Core.ErrorHandling;
using Shared.Core.Games;
using Shared.Core.PackFiles;
using Shared.Core.Services;

namespace Shared.Ui.BaseDialogs.PackFileTree.ContextMenu.Commands
{
    // The project keeps its output location: this writes its folder to another pack
    public class BuildPackToCommand(IPackFileService packFileService, IStandardDialogs standardDialogs, LocalizationManager localization, IScopedLogger scopedLogger)
        : SaveContainerAsCommand(packFileService, standardDialogs, localization, scopedLogger.ForContext<BuildPackToCommand>(),
            PackFileContainerType.SystemFolder, "PackFileTree.ContextMenu.BuildPackTo")
    {
    }
}
