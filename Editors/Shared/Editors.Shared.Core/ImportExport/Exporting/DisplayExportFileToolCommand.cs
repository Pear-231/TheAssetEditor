using Shared.Core.Events;
using Shared.Core.Misc;
using Shared.Core.PackFiles.Models;

namespace Editors.Shared.Core.ImportExport.Exporting
{
    public class DisplayExportFileToolCommand : IAeCommand
    {
        private readonly IAbstractFormFactory<ExportWindow> _exportWindowFactory;
        private PackFile _packFile = null!;
        private Type? _exporterType;

        public DisplayExportFileToolCommand(IAbstractFormFactory<ExportWindow> exportWindowFactory)
        {
            _exportWindowFactory = exportWindowFactory;
        }

        /// <summary>The exporter to choose, when the user picked one from the Export as menu.</summary>
        public void Configure(PackFile packFile, Type? exporterType = null)
        {
            _packFile = packFile;
            _exporterType = exporterType;
        }

        public void Execute()
        {
            var window = _exportWindowFactory.Create();
            window.Initialize(_packFile, _exporterType);
            window.ShowDialog();
        }
    }
}
