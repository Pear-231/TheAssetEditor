using Shared.Core.ErrorHandling;
using Shared.Core.PackFiles;
using Shared.Core.Services;

namespace Editors.AnimationFragmentEditor.AnimationPack.Commands
{
    public class NewWarhammer3AnimPackCommand(IPackFileService packFileService, IStandardDialogs standardDialogs, LocalizationManager localizationManager, IScopedLogger scopedLogger)
        : NewAnimPackCommand(packFileService, standardDialogs, localizationManager, scopedLogger.ForContext<NewWarhammer3AnimPackCommand>(), "FileExplorer.ContextMenu.New.AnimPackWarhammer3")
    {
    }
}
