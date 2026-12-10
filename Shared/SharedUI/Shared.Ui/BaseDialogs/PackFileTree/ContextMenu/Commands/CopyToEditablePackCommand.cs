using Shared.Core.ErrorHandling;
using Shared.Core.PackFiles;
using Shared.Core.PackFiles.Models;
using Shared.Core.Services;
using Shared.Core.Settings;

namespace Shared.Ui.BaseDialogs.PackFileTree.ContextMenu.Commands
{
    public class CopyToEditablePackCommand(
        IPackFileService packFileService,
        IStandardDialogs standardDialogs,
        ApplicationSettingsService settingsService,
        LocalizationManager localizationManager,
        IScopedLogger scopedLogger)
        : CopyToActiveContainerCommand(packFileService, standardDialogs, localizationManager, scopedLogger.ForContext<CopyToEditablePackCommand>(),
            PackFileContainerType.Normal, "PackFileTree.ContextMenu.CopyToActivePack")
    {
        protected override bool IsAvailable => settingsService.CurrentSettings.EnableDirectPackEditing;
    }
}
