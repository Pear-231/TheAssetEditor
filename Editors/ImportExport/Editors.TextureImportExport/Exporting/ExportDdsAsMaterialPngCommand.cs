using Editors.Shared.Core.ImportExport.Exporting;
using Editors.TextureImportExport.Exporting.Presentation.DdsToMaterialPng;
using Shared.Core.Events;
using Shared.Core.Services;

namespace Editors.TextureImportExport.Exporting
{
    public class ExportDdsAsMaterialPngCommand(IUiCommandFactory uiCommandFactory, IEnumerable<IExporterViewModel> exporterViewModels, LocalizationManager localizationManager)
        : ExporterContextMenuCommand(uiCommandFactory, exporterViewModels, localizationManager, typeof(DdsToMaterialPngViewModel), "FileExplorer.ContextMenu.ExportAs.MaterialPng")
    {
    }
}
