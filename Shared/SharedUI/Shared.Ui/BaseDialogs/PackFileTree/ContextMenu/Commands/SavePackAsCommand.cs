using Shared.Core.ErrorHandling;
using Shared.Core.Games;
using Shared.Core.PackFiles;
using Shared.Core.Services;

namespace Shared.Ui.BaseDialogs.PackFileTree.ContextMenu.Commands
{
    // The pack is saved to the new file and edited there from then on
    public class SavePackAsCommand(IPackFileService packFileService, IStandardDialogs standardDialogs, LocalizationManager localization, IScopedLogger scopedLogger)
        : SaveContainerAsCommand(packFileService, standardDialogs, localization, scopedLogger.ForContext<SavePackAsCommand>(),
            PackFileContainerType.Normal, "PackFileTree.ContextMenu.SaveAs")
    {
    }
}
