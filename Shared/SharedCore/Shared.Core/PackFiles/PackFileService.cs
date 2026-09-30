using System.Windows;
using Shared.Core.Events;
using Shared.Core.PackFiles.Events;
using Shared.Core.PackFiles.Models;
using Shared.Core.PackFiles.Models.Containers;
using Shared.Core.PackFiles.Models.FileSources;
using Shared.Core.PackFiles.Serialization;
using Shared.Core.PackFiles.Utility;
using Shared.Core.Settings;

namespace Shared.Core.PackFiles
{
    class PackFileService : IPackFileService
    {
        private readonly ILogger _logger = Logging.Create<PackFileService>();
        private readonly IGlobalEventHub? _globalEventHub;
        private readonly ApplicationSettingsService _settingsService;

        private readonly List<IPackFileContainerInternal> _packFileContainers = [];
        private IPackFileContainerInternal? _activeContainer;

        // We use this instead of the standard dialog helper, to avaid a circular dependency
        public ISimpleMessageBox MessageBoxProvider { get; set; } = new SimpleMessageBox();
        public bool EnableFileLookUpEvents { get; set; } = false;
        public bool EnforceGameFilesMustBeLoaded { get; set; } = true;

        public PackFileService(IGlobalEventHub? globalEventHub, ApplicationSettingsService settingsService)
        {
            _globalEventHub = globalEventHub;
            _settingsService = settingsService;
        }

        internal static IPackFileContainerInternal CastContainer(IPackFileContainer container) => (IPackFileContainerInternal)container;

        public List<IPackFileContainer> GetAllPackfileContainers() => _packFileContainers.Cast<IPackFileContainer>().ToList();

        public List<IPackFileContainer> GetActiveGamePackFileContainers() =>
            GetContainersForActiveGame().Cast<IPackFileContainer>().ToList();

        private IEnumerable<IPackFileContainerInternal> GetContainersForActiveGame()
        {
            var game = _settingsService.CurrentSettings.CurrentGame;
            return _packFileContainers.Where(container => container.PackFileSettings.Game == game);
        }

        public bool IsPackFileLoaded(string packFilePath)
        {
            if (string.IsNullOrWhiteSpace(packFilePath))
                return false;

            var normalizedPath = NormalizeSystemPath(packFilePath);
            foreach (var container in _packFileContainers)
            {
                if (PathsEqual(container.SystemFilePath, normalizedPath))
                    return true;

                var sourcePackFilePaths = container switch
                {
                    PackFileContainer packFileContainer => packFileContainer.SourcePackFilePaths,
                    CachedPackFileContainer cachedPackFileContainer => cachedPackFileContainer.SourcePackFilePaths,
                    _ => []
                };

                if (sourcePackFilePaths.Any(path => PathsEqual(path, normalizedPath)))
                    return true;
            }

            return false;
        }

        public IPackFileContainer? AddContainer(IPackFileContainer container, bool setToMainPackIfFirst = false)
        {
            var pf = CastContainer(container);

            GameInformation gameInformation;
            if (pf.IsCaPackFile && pf.IsReadOnly)
                gameInformation = GameInformationDatabase.GetGameById(pf.PackFileSettings.Game);
            else
                gameInformation = _settingsService.GameInformation;

            GameInformationDatabase.ValidateGame(gameInformation, pf.PackFileSettings.Game);
            if (EnforceGameFilesMustBeLoaded)
            {
                var caPacksLoaded = _packFileContainers.Count(x => x.IsCaPackFile && x.PackFileSettings.Game == gameInformation.Game);
                if (caPacksLoaded == 0 && pf.IsCaPackFile == false)
                {
                    _logger.Here().Warning($"Rejected loading pack file '{DescribeContainer(pf)}' because no CA pack files are loaded yet");
                    MessageBoxProvider.ShowDialogBox("You are trying to load a pack file before loading CA packfile. Most editors EXPECT the CA packfiles to be loaded and will cause issues if they are not.\nFile not loaded!", "Error");
                    return null;
                }
            }

            // Check if already added! Normalize paths so the same pack loaded via a
            // differently-cased or non-canonical path is still detected as a duplicate.
            if (string.IsNullOrEmpty(pf.SystemFilePath) == false)
            {
                var newPath = NormalizeSystemPath(pf.SystemFilePath);
                foreach (var packFile in _packFileContainers)
                {
                    if (string.IsNullOrEmpty(packFile.SystemFilePath))
                        continue;

                    if (NormalizeSystemPath(packFile.SystemFilePath) == newPath)
                    {
                        _logger.Here().Warning($"Rejected loading duplicate pack file '{packFile.SystemFilePath}'");
                        MessageBoxProvider.ShowDialogBox($"Pack file \"{packFile.SystemFilePath}\" is already loaded.", "Error");
                        return null;
                    }
                }
            }

            AddContainerInternal(pf, setToMainPackIfFirst);
            return pf;
        }

        void AddContainerInternal(IPackFileContainerInternal container, bool setToMainPackIfFirst = false)
        {
            _packFileContainers.Add(container);
            if (container is SystemFolderContainer systemFolderContainer)
            {
                systemFolderContainer.FilesAddedExternally += OnSystemFolderContainerFilesAddedExternally;
                systemFolderContainer.FilesRemovedExternally += OnSystemFolderContainerFilesRemovedExternally;
                systemFolderContainer.FilesChangedExternally += OnSystemFolderContainerFilesChangedExternally;
            }

            var notCaPacksLoaded = _packFileContainers.Count(x => !x.IsCaPackFile);
            _logger.Here().Information($"Added pack file container '{DescribeContainer(container)}' (CA:{container.IsCaPackFile}). Loaded containers: {_packFileContainers.Count}, editable containers: {notCaPacksLoaded}");
            _globalEventHub?.PublishGlobalEvent(new PackFileContainerAddedEvent(container));

            // Skip read-only containers because setting one active would throw after it was added.
            if (container.IsCaPackFile == false && container.IsReadOnly == false && setToMainPackIfFirst)
            {
                _logger.Here().Information($"Setting '{DescribeContainer(container)}' as the active container after load");
                SetActiveContainer(container);
            }
        }

        public IPackFileContainer CreateNewPackFileContainer(string name, PackFileCAType type, bool setActive = false)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new Exception("Name can not be empty");

            var information = _settingsService.GameInformation;
            var packFileVersion = information.GetPackFileVersion(type);
            var versionString = PackFileVersionConverter.ToString(packFileVersion);
            var newPackFile = PackFileContainer.CreatePackFile(name, information.Game, null, packFileVersion);
            newPackFile.Header.ByteMask = (int)type;

            _logger.Here().Information($"Creating new pack file container '{name}' with version '{versionString}' and type '{type}'");
            AddContainerInternal(newPackFile, setActive);

            return newPackFile;
        }

        public void AddFilesToPack(IPackFileContainer container, List<NewPackFileEntry> newFiles)
        {
            var gameInformation = _settingsService.GameInformation;
            GameInformationDatabase.ValidateGame(gameInformation, container.PackFileSettings.Game);
            var pf = CastContainer(container);
            if (pf.IsReadOnly)
                throw new Exception("Can not add files to readonly pack file");

            _logger.Here().Information($"Adding {newFiles.Count} file(s) to '{DescribeContainer(pf)}'");
            var addedFiles = pf.AddFiles(newFiles);
            _logger.Here().Information($"Added {addedFiles.Count} file(s) to '{DescribeContainer(pf)}'");
            _globalEventHub?.PublishGlobalEvent(new PackFileContainerFilesAddedEvent(pf, addedFiles));
        }

        public void CopyFileFromOtherPackFile(IPackFileContainer source, string path, IPackFileContainer target)
        {
            var gameInformation = _settingsService.GameInformation;
            GameInformationDatabase.GetGameById(source.PackFileSettings.Game);
            GameInformationDatabase.ValidateGame(gameInformation, target.PackFileSettings.Game);
            var pf = CastContainer(target);
            if (pf.IsReadOnly)
                throw new Exception("Can not add files to readonly pack file");

            var sourceContainer = CastContainer(source);
            var targetContainer = CastContainer(target);
            var lowerPath = PathNormalization.NormalizeFileName(path);
            var file = sourceContainer.FindFile(lowerPath);
            if (file != null)
            {
                var data = file.DataSource.ReadData();
                var newFile = new PackFile(file.Name, new MemorySource(data));
                targetContainer.AddOrUpdateFile(lowerPath, newFile);

                var storedFile = targetContainer.FindFile(lowerPath)!;

                _logger.Here().Information($"Copied '{lowerPath}' from '{DescribeContainer(sourceContainer)}' to '{DescribeContainer(targetContainer)}'");

                _globalEventHub?.PublishGlobalEvent(new PackFileContainerFilesAddedEvent(targetContainer, [storedFile]));
            }
            else
            {
                _logger.Here().Warning($"Unable to copy '{lowerPath}' from '{DescribeContainer(sourceContainer)}' because the file was not found");
            }
        }

        public void SetActiveContainer(IPackFileContainer? pf)
        {
            if (pf != null && pf.IsReadOnly)
                throw new Exception("Cannot make a read-only pack file container active.");
            _activeContainer = pf != null ? CastContainer(pf) : null;
            _logger.Here().Information($"Active container set to '{DescribeContainer(_activeContainer)}'");
            _globalEventHub?.PublishGlobalEvent(new PackFileContainerSetAsActiveEvent(pf));
        }

        public void SetActivePack(IPackFileContainer pack)
        {
            if (pack.ContainerType != PackFileContainerType.Normal)
                throw new ArgumentException("Expected a pack file container.", nameof(pack));

            SetActiveContainer(pack);
        }

        public void SetActiveProject(IPackFileContainer project)
        {
            if (project.ContainerType != PackFileContainerType.SystemFolder)
                throw new ArgumentException("Expected a project container.", nameof(project));

            SetActiveContainer(project);
        }

        public IPackFileContainer? GetActiveContainer() => _activeContainer;

        public IPackFileContainer? GetActivePack() =>
            _activeContainer is { ContainerType: PackFileContainerType.Normal } pack ? pack : null;

        public IPackFileContainer? GetActiveProject() =>
            _activeContainer is { ContainerType: PackFileContainerType.SystemFolder } project ? project : null;

        public void UnloadPackContainer(IPackFileContainer pf)
        {
            var container = CastContainer(pf);
            _logger.Here().Information($"Unload requested for pack file container '{DescribeContainer(container)}'");
            var e = new BeforePackFileContainerRemovedEvent(container);
            _globalEventHub?.PublishGlobalEvent(e);

            if (e.AllowClose == false)
            {
                _logger.Here().Information($"Unload cancelled for pack file container '{DescribeContainer(container)}'");
                return;
            }

            if (container is SystemFolderContainer systemFolderContainer)
            {
                systemFolderContainer.FilesAddedExternally -= OnSystemFolderContainerFilesAddedExternally;
                systemFolderContainer.FilesRemovedExternally -= OnSystemFolderContainerFilesRemovedExternally;
                systemFolderContainer.FilesChangedExternally -= OnSystemFolderContainerFilesChangedExternally;
            }

            _packFileContainers.Remove(container);
            if (_activeContainer == container)
                SetActiveContainer(null);

            _logger.Here().Information($"Unloaded pack file container '{DescribeContainer(container)}'. Remaining containers: {_packFileContainers.Count}");
            _globalEventHub?.PublishGlobalEvent(new PackFileContainerRemovedEvent(container));

            if (container is IDisposable disposable)
                disposable.Dispose();
        }

        public bool HasChangedOnDisk(IPackFileContainer pf) => CastContainer(pf) is PackFileContainer container && container.HasChangedOnDisk();

        public bool HasUnsavedChanges(IPackFileContainer pf) => CastContainer(pf) is PackFileContainer container && container.HasUnsavedChanges();

        public void ReloadPackContainer(IPackFileContainer pf)
        {
            var gameInformation = _settingsService.GameInformation;
            GameInformationDatabase.ValidateGame(gameInformation, pf.PackFileSettings.Game);
            if (CastContainer(pf) is not PackFileContainer container)
                throw new InvalidOperationException($"Only packs opened from a .pack file can be reloaded ('{DescribeContainer(pf)}')");

            _logger.Here().Information($"Reloading '{DescribeContainer(container)}' from disk");
            var keptUnsaved = container.ReloadFromDisk(gameInformation.Game);
            _logger.Here().Information($"Reloaded '{DescribeContainer(container)}': {container.GetFileCount()} files, {keptUnsaved.Count} unsaved AE edit(s) kept");
            _globalEventHub?.PublishGlobalEvent(new PackFileContainerReloadedEvent(container, keptUnsaved));
        }

        private void OnSystemFolderContainerFilesAddedExternally(object? sender, SystemFolderContainerFilesChangedEventArgs e)
        {
            if (sender is IPackFileContainer container)
                _globalEventHub?.PublishGlobalEvent(new PackFileContainerFilesAddedEvent(container, e.Files));
        }

        private void OnSystemFolderContainerFilesRemovedExternally(object? sender, SystemFolderContainerFilesChangedEventArgs e)
        {
            if (sender is IPackFileContainer container)
                _globalEventHub?.PublishGlobalEvent(new PackFileContainerFilesRemovedEvent(container, e.Files));
        }

        // Editors with one of the files open reload it (ChangedOnDisk); anything showing them refreshes (FilesUpdated)
        private void OnSystemFolderContainerFilesChangedExternally(object? sender, SystemFolderContainerFilesChangedEventArgs e)
        {
            if (sender is not IPackFileContainer container)
                return;

            _logger.Here().Information($"{e.Files.Count} file(s) in '{DescribeContainer(container)}' changed on disk: {string.Join(", ", e.Files.Take(5).Select(x => DescribeFile(container, x)))}");
            _globalEventHub?.PublishGlobalEvent(new PackFileContainerFilesChangedOnDiskEvent(container, e.Files));
            _globalEventHub?.PublishGlobalEvent(new PackFileContainerFilesUpdatedEvent(container, e.Files));
        }

        public List<(string FileName, PackFile Pack)> FindAllWithExtention(string extention, IPackFileContainer? pf = null)
        {
            if (pf != null)
            {
                var container = CastContainer(pf);
                return container.FindAllWithExtention(extention);
            }

            var output = new List<(string, PackFile)>();
            foreach (var instance in GetContainersForActiveGame())
                output.AddRange(instance.FindAllWithExtention(extention));
            return output;
        }

        public void DeleteFolder(IPackFileContainer pf, string folder)
        {
            var gameInformation = _settingsService.GameInformation;
            GameInformationDatabase.ValidateGame(gameInformation, pf.PackFileSettings.Game);
            var container = CastContainer(pf);
            if (container.IsReadOnly)
                throw new Exception("Can not delete folder inside readonly pack file");

            _logger.Here().Information($"Deleting folder '{folder}' from '{DescribeContainer(container)}'");
            _globalEventHub?.PublishGlobalEvent(new PackFileContainerFolderRemovedEvent(container, folder));
            container.DeleteFolder(folder);
        }

        public void DeleteFile(IPackFileContainer pf, PackFile file)
        {
            var gameInformation = _settingsService.GameInformation;
            GameInformationDatabase.ValidateGame(gameInformation, pf.PackFileSettings.Game);
            var container = CastContainer(pf);
            if (container.IsReadOnly)
                throw new Exception("Can not delete files inside readonly pack file");

            _logger.Here().Information($"Deleting file '{DescribeFile(container, file)}' from '{DescribeContainer(container)}'");
            _globalEventHub?.PublishGlobalEvent(new PackFileContainerFilesRemovedEvent(container, [file]));
            container.DeleteFile(file);
        }

        public void MoveFile(IPackFileContainer pf, PackFile file, string newFolderPath)
        {
            var gameInformation = _settingsService.GameInformation;
            GameInformationDatabase.ValidateGame(gameInformation, pf.PackFileSettings.Game);
            var container = CastContainer(pf);
            if (container.IsReadOnly)
                throw new Exception("Can not move files inside readonly pack file");

            var key = container.GetFullPath(file);
            _globalEventHub?.PublishGlobalEvent(new PackFileContainerFilesRemovedEvent(container, [file]));
            container.MoveFile(file, newFolderPath);
            _logger.Here().Information($"Moved file '{key ?? file.Name}' to '{newFolderPath}' in '{DescribeContainer(container)}'");
            _globalEventHub?.PublishGlobalEvent(new PackFileContainerFilesAddedEvent(container, [file]));
        }

        public void RenameDirectory(IPackFileContainer pf, string currentNodeName, string newName)
        {
            var gameInformation = _settingsService.GameInformation;
            GameInformationDatabase.ValidateGame(gameInformation, pf.PackFileSettings.Game);
            var container = CastContainer(pf);
            if (container.IsReadOnly)
                throw new Exception("Can not rename in readonly pack file");

            if (string.IsNullOrWhiteSpace(newName))
                throw new Exception("Name can not be empty");

            var newNodePath = container.RenameDirectory(currentNodeName, newName);
            _logger.Here().Information($"Renamed directory '{currentNodeName}' to '{newNodePath}' in '{DescribeContainer(container)}'");
            _globalEventHub?.PublishGlobalEvent(new PackFileContainerFolderRenamedEvent(container, currentNodeName, newNodePath));
        }

        public void RenameFile(IPackFileContainer pf, PackFile file, string newName)
        {
            var gameInformation = _settingsService.GameInformation;
            GameInformationDatabase.ValidateGame(gameInformation, pf.PackFileSettings.Game);
            var container = CastContainer(pf);
            if (container.IsReadOnly)
                throw new Exception("Can not rename file in readonly pack file");

            if (string.IsNullOrWhiteSpace(newName))
                throw new Exception("Name can not be empty");

            var previousPath = container.GetFullPath(file) ?? file.Name;
            container.RenameFile(file, newName);
            _logger.Here().Information($"Renamed file '{previousPath}' to '{DescribeFile(container, file)}' in '{DescribeContainer(container)}'");
            _globalEventHub?.PublishGlobalEvent(new PackFileContainerFilesUpdatedEvent(container, [file]));
        }

        public void SaveFile(PackFile file, byte[] data)
        {
            var pf = _activeContainer;
            if (pf == null)
                throw new Exception("No active container is set");
            var gameInformation = _settingsService.GameInformation;
            GameInformationDatabase.ValidateGame(gameInformation, pf.PackFileSettings.Game);
            if (pf.IsReadOnly)
                throw new Exception("Can not save readonly pack file");

            _logger.Here().Information($"Saving file '{DescribeFile(pf, file)}' to '{DescribeContainer(pf)}' ({data.Length} bytes)");
            pf.SaveFileData(file, data);
            _globalEventHub?.PublishGlobalEvent(new PackFileContainerFilesUpdatedEvent(pf, [file]));
            _globalEventHub?.PublishGlobalEvent(new PackFileSavedEvent(file));
        }

        public void SavePackContainer(IPackFileContainer pf, string path, bool createBackup)
        {
            var gameInformation = _settingsService.GameInformation;
            GameInformationDatabase.ValidateGame(gameInformation, pf.PackFileSettings.Game);
            var container = CastContainer(pf);
            if (container.IsReadOnly)
                throw new Exception("Can not save readonly pack file");

            _logger.Here().Information($"Saving pack file container '{DescribeContainer(container)}' to '{path}' (CreateBackup:{createBackup}, Game:{gameInformation.DisplayName})");
            container.SaveToDisk(path, createBackup, gameInformation);
            _logger.Here().Information($"Saved pack file container '{DescribeContainer(container)}' to '{path}'");
            _globalEventHub?.PublishGlobalEvent(new PackFileContainerSavedEvent(container));
        }

        public IPackFileContainer? GetPackFileContainer(PackFile file)
        {
            var found = ResolveFile(file);
            if (found != null)
                return found.Value.Container;

            _logger.Here().Warning($"Unknown packfile container for file '{file.Name}'");
            return null;
        }

        // An exact match in any container wins over a name match, or a mod file named like a vanilla one resolves to the vanilla path
        (IPackFileContainerInternal Container, string Path)? ResolveFile(PackFile file)
        {
            foreach (var pf in _packFileContainers)
            {
                var exactPath = pf.GetExactFullPath(file);
                if (exactPath != null)
                    return (pf, exactPath);
            }

            foreach (var pf in _packFileContainers)
            {
                var path = pf.GetFullPath(file);
                if (path != null)
                    return (pf, path);
            }

            return null;
        }

        public PackFile? FindFile(string path, IPackFileContainer? container = null)
        {
            if (container == null)
            {
                for (var i = _packFileContainers.Count - 1; i >= 0; i--)
                {
                    var candidate = _packFileContainers[i];
                    if (candidate.PackFileSettings.Game != _settingsService.CurrentSettings.CurrentGame)
                        continue;

                    var result = candidate.FindFile(path);
                    if (result != null)
                    {
                        if (EnableFileLookUpEvents)
                            _globalEventHub?.PublishGlobalEvent(new PackFileLookUpEvent(path, _packFileContainers[i], true));
                        return result;
                    }
                }
            }
            else
            {
                var concreteContainer = CastContainer(container);
                var result = concreteContainer.FindFile(path);
                if (result != null)
                {
                    if (EnableFileLookUpEvents)
                        _globalEventHub?.PublishGlobalEvent(new PackFileLookUpEvent(path, concreteContainer, true));
                    return result;
                }
            }

            if (EnableFileLookUpEvents)
                _globalEventHub?.PublishGlobalEvent(new PackFileLookUpEvent(path, null, false));
            return null;
        }

        public string GetFullPath(PackFile file, IPackFileContainer? container = null)
        {
            if (container == null)
            {
                var found = ResolveFile(file);
                if (found != null)
                    return found.Value.Path;
            }
            else
            {
                var concreteContainer = CastContainer(container);
                var res = concreteContainer.GetFullPath(file);
                if (res != null)
                    return res;
            }

            _logger.Here().Warning($"Unable to resolve full path for file '{file.Name}'");
            throw new Exception("Unknown path for " + file.Name);
        }

        private static string DescribeContainer(IPackFileContainer? container)
        {
            if (container == null)
                return "<none>";

            var concreteContainer = CastContainer(container);
            return concreteContainer.SystemFilePath ?? concreteContainer.Name;
        }

        private static string NormalizeSystemPath(string path)
        {
            try
            {
                return Path.GetFullPath(path).TrimEnd('\\', '/').ToLowerInvariant();
            }
            catch
            {
                return path.Replace('/', '\\').TrimEnd('\\').Trim().ToLowerInvariant();
            }
        }

        private static bool PathsEqual(string? path, string normalizedPath)
        {
            return string.IsNullOrWhiteSpace(path) == false
                && NormalizeSystemPath(path) == normalizedPath;
        }

        private static string DescribeFile(IPackFileContainer container, PackFile file)
        {
            var concreteContainer = CastContainer(container);
            return concreteContainer.GetFullPath(file) ?? file.Name;
        }
    }

    public record NewPackFileEntry(string DirectoyPath, PackFile PackFile);

    public interface ISimpleMessageBox
    {
        void ShowDialogBox(string message, string title);
    }

    public class SimpleMessageBox : ISimpleMessageBox
    {
        public void ShowDialogBox(string message, string title) => MessageBox.Show(message, title);
    }
}
