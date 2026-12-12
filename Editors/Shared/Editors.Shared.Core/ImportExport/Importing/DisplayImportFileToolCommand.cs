using System.IO;
using Shared.Core.Events;
using Shared.Core.Misc;
using Shared.Core.PackFiles.Models;
using Shared.Core.PackFiles.Models.FileSources;
using Shared.Core.Services;

namespace Editors.Shared.Core.ImportExport.Importing
{
    /// <summary>Asks for a file on disk that one importer can read, then opens the Import window for it with that importer chosen.</summary>
    public class DisplayImportFileToolCommand : IAeCommand
    {
        private readonly IEnumerable<IImporterViewModel> _importerViewModels;
        private readonly IAbstractFormFactory<ImportWindow> _importWindowFactory;
        private readonly IStandardDialogs _standardDialogs;
        private IPackFileContainer _packFileContainer = null!;
        private string _packPath = string.Empty;
        private Type _importerType = null!;

        public DisplayImportFileToolCommand(IAbstractFormFactory<ImportWindow> importWindowFactory, IEnumerable<IImporterViewModel> importerViewModels, IStandardDialogs standardDialogs)
        {
            _importWindowFactory = importWindowFactory;
            _importerViewModels = importerViewModels;
            _standardDialogs = standardDialogs;
        }

        public void Configure(IPackFileContainer packFileContainer, string packPath, Type importerType)
        {
            _packFileContainer = packFileContainer;
            _packPath = packPath;
            _importerType = importerType;
        }

        public void Execute()
        {
            // The menu item only exists while its plugin is on, so this importer is always registered
            var importer = _importerViewModels.First(x => x.GetType() == _importerType);

            var openFileDialog = new Microsoft.Win32.OpenFileDialog { Filter = GetFileDialogFilter(importer) };
            if (openFileDialog.ShowDialog() != true)
                return;

            var diskFilePath = openFileDialog.FileName;
            var inputFile = new PackFile(diskFilePath, new FileSystemSource(diskFilePath));
            if (importer.CanImportFile(inputFile) == ImportSupportEnum.NotSupported)
            {
                _standardDialogs.ShowDialogBox(UnsupportedFileMessage(importer, diskFilePath), "Import");
                return;
            }

            var window = _importWindowFactory.Create();
            window.Initialize(_packFileContainer, _packPath, diskFilePath, _importerType);
            window.ShowDialog();
        }

        internal static string UnsupportedFileMessage(IImporterViewModel importer, string diskFilePath)
        {
            var extension = Path.GetExtension(diskFilePath);
            var kind = string.IsNullOrEmpty(extension) ? "this file" : $"{extension} files";
            return $"{importer.DisplayName} can't import {kind}. It imports {string.Join(", ", importer.InputExtensions)} files.";
        }

        // A file dialog filter such as "Png_to_Dds (*.png;*.jpg)|*.png;*.jpg"
        private static string GetFileDialogFilter(IImporterViewModel importer)
        {
            var extensions = $"*{string.Join(";*", importer.InputExtensions)}";
            return $"{importer.DisplayName} ({extensions})|{extensions}";
        }
    }
}
