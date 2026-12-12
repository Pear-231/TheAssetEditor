using Editors.Shared.Core.ImportExport.Exporting;
using Editors.TextureImportExport.Exporting.Presentation.DdsToNormalPng;
using Shared.Core.Events;
using Shared.Core.Services;

namespace Editors.TextureImportExport.Exporting
{
    public class ExportDdsAsNormalPngCommand(IUiCommandFactory uiCommandFactory, IEnumerable<IExporterViewModel> exporterViewModels, LocalizationManager localizationManager)
        : ExporterContextMenuCommand(uiCommandFactory, exporterViewModels, localizationManager, typeof(DdsToNormalPngViewModel), "FileExplorer.ContextMenu.ExportAs.NormalPng")
    {
    }
}
