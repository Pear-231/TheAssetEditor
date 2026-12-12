using Shared.Core.ErrorHandling;
using Shared.Core.PackFiles;
using Shared.Core.Services;

namespace Editors.AnimationFragmentEditor.AnimationPack.Commands
{
    public class NewThreeKingdomsAnimPackCommand(IPackFileService packFileService, IStandardDialogs standardDialogs, LocalizationManager localizationManager, IScopedLogger scopedLogger)
        : NewAnimPackCommand(packFileService, standardDialogs, localizationManager, scopedLogger.ForContext<NewThreeKingdomsAnimPackCommand>(), "FileExplorer.ContextMenu.New.AnimPackThreeKingdoms")
    {
    }
}
