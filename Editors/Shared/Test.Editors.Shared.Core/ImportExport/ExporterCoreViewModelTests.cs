using Editors.Shared.Core.ImportExport;
using Editors.Shared.Core.ImportExport.Exporting;
using Shared.Core.PackFiles.Models;

namespace Test.Editors.Shared.Core.ImportExport
{
    // The File Explorer's Export as items open the Export window with the format the user picked
    public class ExporterCoreViewModelTests
    {
        [Test]
        public void SelectExporter_ChoosesTheExporterPickedFromTheMenu()
        {
            var picked = new PngExporter();
            var other = new MaterialPngExporter();
            var viewModel = new ExporterCoreViewModel([picked, other]);
            viewModel.Initialize(PackFile.CreateFromASCII("texture.dds", "data"));
            Assert.That(viewModel.SelectedExporter, Is.SameAs(other), "the last high-priority exporter is chosen by default");

            viewModel.SelectExporter(typeof(PngExporter));

            Assert.That(viewModel.SelectedExporter, Is.SameAs(picked));
        }

        [Test]
        public void SelectExporter_KeepsTheDefaultWhenThePickedExporterCannotExportTheFile()
        {
            var other = new MaterialPngExporter();
            var viewModel = new ExporterCoreViewModel([other]);
            viewModel.Initialize(PackFile.CreateFromASCII("texture.dds", "data"));

            viewModel.SelectExporter(typeof(PngExporter));

            Assert.That(viewModel.SelectedExporter, Is.SameAs(other));
        }

        private sealed class PngExporter : IExporterViewModel
        {
            public string DisplayName => "png";
            public string OutputExtension => ".png";
            public void Execute(PackFile exportSource, string outputPath, bool generateImporter) { }
            public ExportSupportEnum CanExportFile(PackFile file) => ExportSupportEnum.HighPriority;
        }

        private sealed class MaterialPngExporter : IExporterViewModel
        {
            public string DisplayName => "material png";
            public string OutputExtension => ".png";
            public void Execute(PackFile exportSource, string outputPath, bool generateImporter) { }
            public ExportSupportEnum CanExportFile(PackFile file) => ExportSupportEnum.HighPriority;
        }
    }
}
