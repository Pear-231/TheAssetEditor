using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Shared.Core.PackFiles.Models;

namespace Editors.Shared.Core.ImportExport.Exporting
{
    public partial class ExporterCoreViewModel : ObservableObject
    {
        private readonly IEnumerable<IExporterViewModel> _exporterViewModels;
        PackFile? _inputFile;

        [ObservableProperty] IExporterViewModel? _selectedExporterViewModel;
        [ObservableProperty] ObservableCollection<IExporterViewModel> _possibleExporters = [];
        [ObservableProperty] IExporterViewModel? _selectedExporter;
        [ObservableProperty] string _systemPath = "";

        public ExporterCoreViewModel(IEnumerable<IExporterViewModel> exporterViewModels)
        {
            _exporterViewModels = exporterViewModels;
        }

        public void Initialize(PackFile packFile)
        {
            _inputFile = packFile;
            PossibleExporters.Clear();
            SelectedExporter = null;

            foreach (var viewModel in _exporterViewModels)
            {
                var supported = viewModel.CanExportFile(packFile);
                if (supported == ExportSupportEnum.NotSupported)
                    continue;

                PossibleExporters.Add(viewModel);
                viewModel.Initialize(packFile);
                if(supported == ExportSupportEnum.HighPriority)
                    SelectedExporter = viewModel;
            }

            if (SelectedExporter == null)
                SelectedExporter = PossibleExporters.FirstOrDefault();
        }

        /// <summary>Chooses the exporter the user picked from the Export as menu, when it can export the file.</summary>
        public void SelectExporter(Type exporterType)
        {
            SelectedExporter = PossibleExporters.FirstOrDefault(x => x.GetType() == exporterType) ?? SelectedExporter;
        }

        public void Export() => SelectedExporter!.Execute(_inputFile, SystemPath, true);

        [RelayCommand]
        public void BrowsePathCommand()
        {
            var dlg = new Microsoft.Win32.SaveFileDialog
            {
                FileName = Path.GetFileNameWithoutExtension(_inputFile!.Name),
                DefaultExt = SelectedExporter!.OutputExtension,
                Filter = SelectedExporter!.OutputFilter
            };

            if (dlg.ShowDialog() == true)
                SystemPath = dlg.FileName;
        }
    }
}
