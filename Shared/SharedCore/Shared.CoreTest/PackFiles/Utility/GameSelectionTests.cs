using System.Text;
using System.Text.Json;
using Moq;
using Shared.Core.PackFiles.Models;
using Shared.Core.PackFiles.Models.Containers;
using Shared.Core.PackFiles.Models.FileSources;
using Shared.Core.PackFiles.Serialization;
using Shared.Core.PackFiles.Utility;
using Shared.Core.Services;
using Shared.Core.Settings;
using Shared.TestUtility;
using Test.TestingUtility.TestUtility;

namespace Shared.CoreTest.PackFiles.Utility
{
    internal class GameSelectionTests
    {
        [TestCase(Game.Unknown)]
        [TestCase(Game.RomeRemastered)]
        [TestCase((Game)999)]
        public void ReadHeader_InvalidGame_ThrowsBeforeReading(Game game)
        {
            using var stream = new MemoryStream([1, 2, 3, 4]);
            using var reader = new BinaryReader(stream);
            Assert.Throws<InvalidOperationException>(() => PackFileSerializerLoader.ReadHeader(reader, game));
            Assert.That(stream.Position, Is.Zero);
            Assert.Throws<InvalidOperationException>(() => PackFileSerializerLoader.Load("unused.pack", stream.Length,
                reader, new CaPackDuplicateFileResolver(), game));
            Assert.That(stream.Position, Is.Zero);
        }

        [Test]
        public void ReadData_UnknownGame_ThrowsBeforeOpeningTheSource()
        {
            var parent = new PackedFileSourceParent { FilePath = "missing.pack", Game = Game.Unknown };
            var source = new PackedFileSource(parent, 0, 1, false, false, CompressionFormat.None, 0);
            using var stream = new MemoryStream([1]);

            Assert.Throws<InvalidOperationException>(() => source.ReadData());
            Assert.Throws<InvalidOperationException>(() => source.ReadData(stream));
            Assert.Throws<InvalidOperationException>(() => source.PeekData(1));
            Assert.Throws<InvalidOperationException>(() => source.ReadDataWithoutDecompressing());
            Assert.That(stream.Position, Is.Zero);
        }

        [Test]
        public void Encryption_UnknownGame_ThrowsEvenForEmptyData()
        {
            Assert.Throws<InvalidOperationException>(() => FileEncryption.Encrypt([], Game.Unknown));
            Assert.Throws<InvalidOperationException>(() => FileEncryption.Decrypt([], Game.Unknown));
            Assert.Throws<InvalidOperationException>(() => FileEncryption.DecryptInPlace([], 0, Game.Unknown));
        }

        [Test]
        public void Save_UnknownGame_ThrowsWithoutWriting()
        {
            var container = PackFileContainer.CreatePackFile("test", Game.Warhammer3);
            var game = new GameInformation { Game = Game.Unknown, DisplayName = "Unknown", PackFileVersion = PackFileVersion.PFH5 };
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);

            Assert.Throws<InvalidOperationException>(() => PackFileSerializerWriter.SaveToByteArray("unused.pack", container, writer, game));
            Assert.That(stream.Length, Is.Zero);
            Assert.That(container.PackFileSettings.Game, Is.EqualTo(Game.Warhammer3));
        }

        [TestCase(Game.Unknown)]
        [TestCase(Game.RomeRemastered)]
        [TestCase((Game)999)]
        public void CreatePack_UnsupportedGame_Throws(Game game)
        {
            Assert.Throws<InvalidOperationException>(() => PackFileContainer.CreatePackFile("test", game));
            Assert.Throws<InvalidOperationException>(() => PackFileContainer.CreateReadOnlyPackFile("test", game));
            Assert.Throws<InvalidOperationException>(() => PackFileContainer.CreateCaPackFile("test", game));
        }

        [TestCase(Game.Warhammer3, PackFileVersion.PFH5)]
        [TestCase(Game.Troy, PackFileVersion.PFH6)]
        [TestCase(Game.Attila, PackFileVersion.PFH4)]
        public void CreatePack_RecordsTheGameAndUsesItsModPackVersion(Game game, PackFileVersion version)
        {
            var container = PackFileContainer.CreatePackFile("test", game);

            Assert.That(container.PackFileSettings.Game, Is.EqualTo(game));
            Assert.That(container.Header.Version, Is.EqualTo(version));
        }

        [Test]
        public void ValidateGame_DifferentGame_ThrowsWithoutChangingTheRecordedGame()
        {
            var settings = new PackFileSettings();
            settings.Game = Game.Warhammer3;
            Assert.Throws<InvalidOperationException>(() => GameInformationDatabase.ValidateGame(GameInformationDatabase.GetGameById(Game.Warhammer2), settings.Game));
            Assert.That(settings.Game, Is.EqualTo(Game.Warhammer3));
        }

        [TestCase(Game.Unknown)]
        [TestCase(Game.RomeRemastered)]
        [TestCase((Game)999)]
        public void ValidateGame_UnsupportedIntendedGame_Throws(Game game)
        {
            var intendedGame = new GameInformation { Game = game, DisplayName = "Unsupported", PackFileVersion = PackFileVersion.PFH5 };

            Assert.Throws<InvalidOperationException>(() => GameInformationDatabase.ValidateGame(intendedGame, Game.Warhammer3));
        }

        [TestCase(Game.Unknown)]
        [TestCase(Game.RomeRemastered)]
        [TestCase((Game)999)]
        public void ValidateGame_UnsupportedRecordedGame_Throws(Game recordedGame)
        {
            var gameInformation = GameInformationDatabase.GetGameById(Game.Warhammer3);

            Assert.Throws<InvalidOperationException>(() => GameInformationDatabase.ValidateGame(gameInformation, recordedGame));
        }

        [Test]
        public void ValidateGame_MatchingGame_Succeeds()
        {
            var gameInformation = GameInformationDatabase.GetGameById(Game.Warhammer3);

            Assert.DoesNotThrow(() => GameInformationDatabase.ValidateGame(gameInformation, Game.Warhammer3));
        }

        [Test]
        public void AddContainer_DifferentGame_ThrowsWithoutLoadingIt()
        {
            var service = PackFileServiceTestHelper.Create(enforceGameFilesMustBeLoaded: false, settingsService: new ApplicationSettingsService(Game.Warhammer3));
            var container = PackFileContainer.CreatePackFile("test", Game.Warhammer2);

            Assert.Throws<InvalidOperationException>(() => service.AddContainer(container));
            Assert.That(service.GetActiveGamePackFileContainers(), Is.Empty);
            Assert.That(container.PackFileSettings.Game, Is.EqualTo(Game.Warhammer2));
        }

        [TestCase(Game.Attila, "pfh4_32_bit_keystream.pack", PackFileContainerType.Normal)]
        [TestCase(Game.Attila, "pfh4_32_bit_keystream.pack", PackFileContainerType.Database)]
        [TestCase(Game.Warhammer2, "pfh5_64_bit_keystream.pack", PackFileContainerType.Normal)]
        [TestCase(Game.Warhammer2, "pfh5_64_bit_keystream.pack", PackFileContainerType.Database)]
        public void AddContainer_OtherGamesFiles_KeepTheirGameAndCanBeCopiedFrom(Game otherGame, string fixture, PackFileContainerType type)
        {
            var directory = Path.Combine(Path.GetTempPath(), "GameSelectionTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            var cache = new InMemoryPackFileContainerCacheHelper();
            try
            {
                File.Copy(PathHelper.GetDataFile("EncryptionTests/" + fixture), Path.Combine(directory, "data.pack"));
                File.WriteAllText(Path.Combine(directory, "manifest.txt"), "data.pack\t1\t1");
                var settings = new ApplicationSettingsService(Game.Warhammer3);
                settings.CurrentSettings.GameDirectories.Add(new(otherGame, directory));
                var dialogs = new Mock<IStandardDialogs>();
                dialogs.Setup(x => x.ShowWaitCursor()).Returns(Mock.Of<IWaitCursor>());
                var loader = new PackFileContainerLoader(settings, dialogs.Object, new LocalizationManager(), cache,
                    Mock.Of<ISystemFolderContainerFactory>());
                var gameFiles = loader.CreateFromGame(type, otherGame)!;
                if (type == PackFileContainerType.Database)
                {
                    ((IDisposable)gameFiles).Dispose();
                    gameFiles = loader.CreateFromGame(type, otherGame)!;
                }
                try
                {
                    // Only another game's packs are loaded here, which on its own would refuse the active game's project
                    var service = PackFileServiceTestHelper.Create(enforceGameFilesMustBeLoaded: false, settingsService: settings);
                    Assert.That(service.AddContainer(gameFiles), Is.SameAs(gameFiles));
                    Assert.That(gameFiles.PackFileSettings.Game, Is.EqualTo(otherGame));
                    var projectPath = Path.Combine(directory, "project");
                    Directory.CreateDirectory(projectPath);
                    using var project = new SystemFolderContainer(projectPath, Game.Warhammer3, new FileSystemAccess());
                    Assert.That(service.AddContainer(project), Is.SameAs(project));
                    const string fileName = "i_am_encrypted.txt";
                    service.CopyFileFromOtherPackFile(gameFiles, fileName, project);
                    Assert.That(File.ReadAllText(Path.Combine(projectPath, fileName)), Is.EqualTo("I am encrypted!"));
                    Assert.That(gameFiles.FindFile(fileName)!.DataSource, Is.InstanceOf<PackedFileSource>());
                    var output = Path.Combine(directory, "output.pack");
                    service.SavePackContainer(project, output, false);
                    using var stream = File.OpenRead(output);
                    using var reader = new BinaryReader(stream);
                    var saved = PackFileSerializerLoader.Load(output, stream.Length, reader, new CaPackDuplicateFileResolver(), Game.Warhammer3);
                    Assert.That(Encoding.ASCII.GetString(saved.FindFile(fileName)!.DataSource.ReadData()), Is.EqualTo("I am encrypted!"));
                    Assert.That(settings.GameInformation.Game, Is.EqualTo(Game.Warhammer3));
                }
                finally
                {
                    (gameFiles as IDisposable)?.Dispose();
                }
            }
            finally
            {
                cache.Dispose();
                Directory.Delete(directory, true);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AddContainer_UnknownRecordedGame_ThrowsWithoutAssigningAGame(bool isCaPackFile)
        {
            var service = PackFileServiceTestHelper.Create(enforceGameFilesMustBeLoaded: false, settingsService: new ApplicationSettingsService(Game.Warhammer3));
            // As a pack whose settings record no game would be
            var container = PackFileContainer.CreatePackFile("unassigned", Game.Warhammer3);
            container.PackFileSettings.Game = Game.Unknown;
            container.IsCaPackFile = isCaPackFile;

            Assert.Throws<InvalidOperationException>(() => service.AddContainer(container));
            Assert.That(container.PackFileSettings.Game, Is.EqualTo(Game.Unknown));
            Assert.That(service.GetActiveGamePackFileContainers(), Is.Empty);
        }

        [Test]
        public void CopyFileFromOtherPackFile_DestinationForDifferentGame_Throws()
        {
            var service = PackFileServiceTestHelper.Create(settingsService: new ApplicationSettingsService(Game.Warhammer3));
            var source = PackFileContainer.CreatePackFile("source", Game.Attila);
            var destination = PackFileContainer.CreatePackFile("destination", Game.Warhammer2);
            Assert.Throws<InvalidOperationException>(() => service.CopyFileFromOtherPackFile(source, "unused.txt", destination));
            Assert.That(destination.GetAllFiles(), Is.Empty);
        }

        [Test]
        public void WritePack_UnknownRecordedGame_ThrowsBeforeWriting()
        {
            // As a pack whose settings record no game would be
            var container = PackFileContainer.CreatePackFile("unassigned", Game.Warhammer3);
            container.PackFileSettings.Game = Game.Unknown;
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            var gameInformation = GameInformationDatabase.GetGameById(Game.Warhammer3);

            Assert.Throws<InvalidOperationException>(() =>
                PackFileSerializerWriter.SaveToByteArray("unused.pack", container, writer, gameInformation));
            Assert.That(stream.Length, Is.Zero);
        }

        [Test]
        public void AddContainer_UnknownActiveGame_ThrowsWithoutAssigningAGame()
        {
            var service = PackFileServiceTestHelper.Create(settingsService: new ApplicationSettingsService(Game.Unknown));
            var container = PackFileContainer.CreatePackFile("test", Game.Warhammer3);
            Assert.Throws<InvalidOperationException>(() => service.AddContainer(container));
            Assert.That(service.GetActiveGamePackFileContainers(), Is.Empty);
            Assert.That(container.PackFileSettings.Game, Is.EqualTo(Game.Warhammer3));
        }

        [TestCase(PackFileCAType.MOD, PackFileVersion.PFH6)]
        [TestCase(PackFileCAType.MOVIE, PackFileVersion.PFH5)]
        public void CreateNewPack_UsesTheSelectedGameAndPackType(PackFileCAType type, PackFileVersion version)
        {
            var service = PackFileServiceTestHelper.Create(settingsService: new ApplicationSettingsService(Game.Troy));
            var container = (PackFileContainer)service.CreateNewPackFileContainer("test", type);
            Assert.That(container.PackFileSettings.Game, Is.EqualTo(Game.Troy));
            Assert.That(container.Header.Version, Is.EqualTo(version));
            Assert.That(container.Header.PackFileType, Is.EqualTo(type));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OpenProject_WithoutRecordedGame_PersistsTheActiveGame(bool writeUnknownGame)
        {
            var folder = Path.Combine(Path.GetTempPath(), "ProjectGame_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                var settingsPath = Path.Combine(folder, "aeproject.json");
                if (writeUnknownGame)
                    File.WriteAllText(settingsPath, """{ "Game": "Unknown" }""");

                var game = PackFileServiceTestHelper.PackGame.Game;
                using var project = new SystemFolderContainer(folder, game, new FileSystemAccess());

                Assert.That(project.PackFileSettings.Game, Is.EqualTo(game));
                using var saved = JsonDocument.Parse(File.ReadAllText(settingsPath));
                Assert.That(saved.RootElement.GetProperty(nameof(PackFileSettings.Game)).GetString(), Is.EqualTo(game.ToString()));
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        [Test]
        public void OpenProject_UnknownGame_ThrowsBeforeAccessingTheFolder()
        {
            var fileSystem = new Mock<IFileSystemAccess>();

            Assert.Throws<InvalidOperationException>(() => new SystemFolderContainer(@"c:\project", Game.Unknown, fileSystem.Object));
            fileSystem.VerifyNoOtherCalls();
        }

        // GameVersion is the key projects were saved with before Game
        [TestCase("Game", "Warhammer2")]
        [TestCase("Game", "NotAGame")]
        [TestCase("GameVersion", "Warhammer2")]
        [TestCase("GameVersion", "NotAGame")]
        public void OpenProject_InvalidOrDifferentRecordedGame_ThrowsBeforeWritingSettings(string key, string recordedGame)
        {
            var fileSystem = new Mock<IFileSystemAccess>();
            fileSystem.Setup(x => x.DirectoryExists(@"c:\project")).Returns(true);
            fileSystem.Setup(x => x.FileExists(@"c:\project\aeproject.json")).Returns(true);
            fileSystem.Setup(x => x.FileReadAllBytes(@"c:\project\aeproject.json"))
                .Returns(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new Dictionary<string, string> { [key] = recordedGame })));

            var watcher = new Mock<IFileSystemWatcher>();
            var factory = new SystemFolderContainerFactory(fileSystem.Object, () => watcher.Object, new ApplicationSettingsService(Game.Warhammer3));

            Assert.Throws<InvalidOperationException>(() => factory.Create(@"c:\project"));
            fileSystem.Verify(x => x.FileWriteAllBytes(It.IsAny<string>(), It.IsAny<byte[]>()), Times.Never);
            watcher.Verify(x => x.Dispose(), Times.Once);
        }
    }
}
