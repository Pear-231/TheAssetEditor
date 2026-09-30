using Shared.Core.ErrorHandling;
using Shared.Core.PackFiles;
using Shared.Core.PackFiles.Models;
using Shared.Core.Services;
using Shared.Core.Settings;

namespace Shared.Ui.BaseDialogs.PackFileTree.ContextMenu.Commands
{
    public class SetAsActivePackCommand(
        IPackFileService packFileService,
        ApplicationSettingsService settingsService,
        LocalizationManager localizationManager,
        IScopedLogger scopedLogger)
        : SetActiveContainerCommand(packFileService, localizationManager, scopedLogger.ForContext<SetAsActivePackCommand>(),
            PackFileContainerType.Normal, "PackFileTree.ContextMenu.SetAsActivePack", packFileService.SetActivePack)
    {
        protected override bool IsAvailable => settingsService.CurrentSettings.EnableDirectPackEditing;
    }
}
