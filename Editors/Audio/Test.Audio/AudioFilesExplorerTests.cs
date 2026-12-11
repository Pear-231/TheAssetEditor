using Editors.Audio;
using Editors.Audio.AudioEditor.Presentation;
using Editors.Audio.AudioEditor.Presentation.AudioFilesExplorer;
using Editors.Audio.AudioEditor.Presentation.Shared.Models;
using Shared.Core.Commands;
using Shared.Core.PackFiles;
using Shared.Core.PackFiles.Models;
using Shared.Core.Services;
using Shared.TestUtility;
using Test.TestingUtility.Shared;

namespace Test.Audio
{
    // The list of .wav files follows the active pack or project
    [Apartment(ApartmentState.STA)]
    internal class AudioFilesExplorerTests
    {
        AssetEditorTestRunner _runner = null!;
        IPackFileContainer _mod = null!;
        AudioFilesExplorerViewModel _explorer = null!;

        [SetUp]
        public void Setup()
        {
            _runner = new AssetEditorTestRunner([new AudioEditorPlugin()]);
            _runner.CreateCaContainer();
            _mod = _runner.CreateEmptyPackFile("mod", true);
            _runner.PackFileService.AddFilesToPack(_mod, [
                new NewPackFileEntry(@"audio\a", PackFile.CreateFromBytes("one.wav", [1])),
                new NewPackFileEntry(@"audio\b", PackFile.CreateFromBytes("two.wav", [1]))]);
            _explorer = ((AudioEditorViewModel)_runner.CommandFactory.Create<OpenEditorCommand>().Execute(AudioEditorPlugin.AudioEditor)).AudioFilesExplorerViewModel;
        }

        [TearDown]
        public void DisposeRunner() => _runner.Dispose();

        List<string> ListedFiles()
        {
            return Files(_explorer.AudioFilesTree).Order().ToList();

            static IEnumerable<string> Files(IEnumerable<AudioFilesTreeNode> nodes) =>
                nodes.SelectMany(x => x.Type == AudioFilesTreeNodeType.WavFile ? [x.FilePath] : Files(x.Children));
        }

        [Test]
        public void WithActivePack_ItsFilesAreListed()
        {
            Assert.That(ListedFiles(), Is.EqualTo(new[] { @"audio\a\one.wav", @"audio\b\two.wav" }));
            Assert.That(_explorer.IsImportWavFilesButtonEnabled, Is.True);
        }

        [Test]
        public void WithActiveProject_ItsFilesAreListed()
        {
            var folder = Path.Combine(Path.GetTempPath(), $"AudioFilesExplorerTests_{Guid.NewGuid():N}");
            Directory.CreateDirectory(folder);
            try
            {
                var project = PackFileServiceTestHelper.OpenProject(folder, new FileSystemAccess());
                _runner.PackFileService.AddContainer(project);
                _runner.PackFileService.AddFilesToPack(project, [new NewPackFileEntry(@"audio\c", PackFile.CreateFromBytes("three.wav", [1]))]);

                _runner.PackFileService.SetActiveProject(project);

                Assert.That(ListedFiles(), Is.EqualTo(new[] { @"audio\c\three.wav" }));
                Assert.That(_explorer.IsImportWavFilesButtonEnabled, Is.True);
                _runner.PackFileService.UnloadPackContainer(project);
                (project as IDisposable)?.Dispose();
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        [Test]
        public void DeletedFiles_AreNoLongerListed()
        {
            Assert.That(ListedFiles(), Is.EqualTo(new[] { @"audio\a\one.wav", @"audio\b\two.wav" }));

            _runner.PackFileService.DeleteFile(_mod, _mod.FindFile(@"audio\a\one.wav")!);
            Assert.That(ListedFiles(), Is.EqualTo(new[] { @"audio\b\two.wav" }));

            _runner.PackFileService.DeleteFolder(_mod, @"audio\b");
            Assert.That(ListedFiles(), Is.Empty);
        }

        [Test]
        public void ARenamedFolder_IsListedUnderItsNewName()
        {
            _runner.PackFileService.RenameDirectory(_mod, @"audio\a", "c");

            Assert.That(ListedFiles(), Is.EqualTo(new[] { @"audio\b\two.wav", @"audio\c\one.wav" }));
        }

        [Test]
        public void WithNoActiveContainer_NothingIsListed()
        {
            _runner.PackFileService.SetActiveContainer(null);

            Assert.That(ListedFiles(), Is.Empty);
            Assert.That(_explorer.IsImportWavFilesButtonEnabled, Is.False);
        }
    }
}
