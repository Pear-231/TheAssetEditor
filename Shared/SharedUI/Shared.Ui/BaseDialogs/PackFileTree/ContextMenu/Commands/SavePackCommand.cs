using Shared.Core.ErrorHandling;
using Shared.Core.Games;
using Shared.Core.PackFiles.Utility;
using Shared.Core.Services;

namespace Shared.Ui.BaseDialogs.PackFileTree.ContextMenu.Commands
{
    public class SavePackCommand(PackSaveService packSaveService, IStandardDialogs standardDialogs, LocalizationManager localization, IScopedLogger scopedLogger)
        : SaveContainerCommand(packSaveService, standardDialogs, localization, scopedLogger.ForContext<SavePackCommand>(),
            PackFileContainerType.Normal, "PackFileTree.ContextMenu.Save")
    {
    }
}
