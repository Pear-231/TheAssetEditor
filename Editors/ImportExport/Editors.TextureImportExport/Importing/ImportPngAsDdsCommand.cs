using Editors.Shared.Core.ImportExport.Importing;
using Editors.TextureImportExport.Importing.Presentation.PngToDds;
using Shared.Core.Events;
using Shared.Core.Services;

namespace Editors.TextureImportExport.Importing
{
    public class ImportPngAsDdsCommand(IUiCommandFactory uiCommandFactory, LocalizationManager localizationManager)
        : ImporterContextMenuCommand(uiCommandFactory, localizationManager, typeof(PngToDdsImporterViewModel), "FileExplorer.ContextMenu.Import.PngAsDds")
    {
    }
}
