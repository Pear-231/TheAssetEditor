using Editors.GltfImportExport.Exporting.Presentation.RmvToGltf;
using Editors.Shared.Core.ImportExport.Exporting;
using Shared.Core.Events;
using Shared.Core.Services;

namespace Editors.GltfImportExport.Exporting
{
    public class ExportRigidModelV2AsGltfStaticPoseCommand(IUiCommandFactory uiCommandFactory, IEnumerable<IExporterViewModel> exporterViewModels, LocalizationManager localizationManager)
        : ExporterContextMenuCommand(uiCommandFactory, exporterViewModels, localizationManager, typeof(RmvToGltfStaticExporterViewModel), "FileExplorer.ContextMenu.ExportAs.GltfStaticPose")
    {
    }
}
