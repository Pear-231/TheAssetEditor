using Shared.Core.ErrorHandling;
using Shared.Core.Games;
using Shared.Core.PackFiles.Utility;
using Shared.Core.Services;

namespace Shared.Ui.BaseDialogs.PackFileTree.ContextMenu.Commands
{
    // A project is never unsaved: this writes its folder to its output pack
    public class BuildPackCommand(PackSaveService packSaveService, IStandardDialogs standardDialogs, LocalizationManager localization, IScopedLogger scopedLogger)
        : SaveContainerCommand(packSaveService, standardDialogs, localization, scopedLogger.ForContext<BuildPackCommand>(),
            PackFileContainerType.SystemFolder, "PackFileTree.ContextMenu.BuildPack")
    {
    }
}
