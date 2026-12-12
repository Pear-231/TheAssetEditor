using Editors.GltfImportExport.Importing.Presentation.RmvToGltf;
using Editors.Shared.Core.ImportExport.Importing;
using Shared.Core.Events;
using Shared.Core.Services;

namespace Editors.GltfImportExport.Importing
{
    public class ImportGltfAsRigidModelV2Command(IUiCommandFactory uiCommandFactory, LocalizationManager localizationManager)
        : ImporterContextMenuCommand(uiCommandFactory, localizationManager, typeof(RmvToGltfImporterViewModel), "FileExplorer.ContextMenu.Import.GltfAsRigidModelV2")
    {
    }
}
