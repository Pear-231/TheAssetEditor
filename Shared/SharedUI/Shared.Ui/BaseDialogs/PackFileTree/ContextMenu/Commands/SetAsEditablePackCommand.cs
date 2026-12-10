using Shared.Core.ErrorHandling;
using Shared.Core.PackFiles;
using Shared.Core.PackFiles.Models;
using Shared.Core.Services;
using Shared.Core.Settings;

namespace Shared.Ui.BaseDialogs.PackFileTree.ContextMenu.Commands
{
    public class SetAsEditablePackCommand(
        IPackFileService packFileService,
        ApplicationSettingsService settingsService,
        LocalizationManager localizationManager,
        IScopedLogger scopedLogger)
        : SetActiveContainerCommand(packFileService, localizationManager, scopedLogger.ForContext<SetAsEditablePackCommand>(),
            PackFileContainerType.Normal, "PackFileTree.ContextMenu.SetAsActivePack")
    {
        protected override bool IsAvailable => settingsService.CurrentSettings.EnableDirectPackEditing;
    }
}
