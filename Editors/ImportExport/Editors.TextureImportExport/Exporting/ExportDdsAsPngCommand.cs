using Editors.Shared.Core.ImportExport.Exporting;
using Editors.TextureImportExport.Exporting.Presentation.DdsToPng;
using Shared.Core.Events;
using Shared.Core.Services;

namespace Editors.TextureImportExport.Exporting
{
    public class ExportDdsAsPngCommand(IUiCommandFactory uiCommandFactory, IEnumerable<IExporterViewModel> exporterViewModels, LocalizationManager localizationManager)
        : ExporterContextMenuCommand(uiCommandFactory, exporterViewModels, localizationManager, typeof(DdsToPngExporterViewModel), "FileExplorer.ContextMenu.ExportAs.Png")
    {
    }
}
