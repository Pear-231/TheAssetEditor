using K4os.Compression.LZ4;
using K4os.Compression.LZ4.Encoders;
using K4os.Compression.LZ4.Streams;
using SevenZip;
using SevenZip.Compression.LZMA;
using Shared.Core.Settings;
using ZstdSharp;
using ZstdSharp.Unsafe;

namespace Shared.Core.PackFiles.Utility
{
    // The enum values are the corresponding IDs used in the file entries of PFH6 (other than Troy's), PFH7 and PFH8 packs.
    public enum CompressionFormat
    {
        None = 0,

        // New format introduced in WH3 6.2.
        // This is a standard Lz4 implementation, with the following tweaks:
        // | Bytes | Type      | Data                                          |
        // | ----- | --------- | --------------------------------------------- |
        // |  4    | [u32]     | Uncompressed size (as u32, max at 4GB).       |
        // |  *    | &[[`u8`]] | Lz4 data, starting with the Lz4 Magic Number. |
        Lz4 = 1,

        // New format introduced in WH3 6.2.

        // This is a standard Zstd implementation, with the following tweaks:
        // | Bytes | Type      | Data                                            |
        // | ----- | --------- | ----------------------------------------------- |
        // |  4    | [u32]     | Uncompressed size (as u32, max at 4GB).         |
        // |  *    | &[[`u8`]] | Zstd data, starting with the Zstd Magic Number. |

        // By default the Zstd compression is done with the checksum and content size flags enabled.
        Zstd = 2,

        // The game has no ID for Lzma1 so it has the next unused ID.
        // Legacy format. Supported by all PFH5 games (all Post-WH2 games).

        // Specifically, Total War games use the Non-Streamed LZMA1 format with the following custom header:
        // | Bytes | Type  | Data                                                                                |
        // | ----- | ----- | ----------------------------------------------------------------------------------- |
        // |  4    | [u32] | Uncompressed size (as u32, max at 4GB).                                             |
        // |  1    | [u8]  | LZMA model properties (lc, lp, pb) in encoded form... I think. Usually it's `0x5D`. |
        // |  4    | [u32] | Dictionary size (as u32)... I think. It's usually `[0x00, 0x00, 0x40, 0x00]`.       |

        // For reference, a normal Non-Streamed LZMA1 header (from the original spec) contains:
        // | Bytes | Type          | Data                                                        |
        // | ----- | ------------- | ----------------------------------------------------------- |
        // |  1    | [u8]          | LZMA model properties (lc, lp, pb) in encoded form.         |
        // |  4    | [u32]         | Dictionary size (32-bit unsigned integer, little-endian).   |
        // |  8    | [prim@u64]    | Uncompressed size (64-bit unsigned integer, little-endian). |

        // This means one has to move the uncompressed size to the correct place in order for a compressed file to be readable,
        // and one has to remove the uncompressed size and prepend it to the file in order for the game to read the compressed file.
        Lzma1 = 3,
    }

    public static class FileCompression
    {
        private const byte LzmaPropertiesIdentifier = 0x5D;
        private const uint Lz4MagicNumber = 0x184D_2204;
        private const uint ZstdMagicNumber = 0xfd2f_b528;

        // In PFH5 style file entries (PFH5 and earlier packs, and Troy's PFH6 packs) compressed data starts with its 4 byte uncompressed size.
        // In the file entries of every other PFH6 pack and PFH7 and PFH8 packs the uncompressed size is in the pack's index instead.
        public static byte[] Decompress(byte[] data, int outputSize, CompressionFormat compressionFormat, bool hasUncompressedSizePrefix = true)
        {
            using var stream = new MemoryStream(data, false);
            using var reader = new BinaryReader(stream);

            if (hasUncompressedSizePrefix)
            {
                var uncompressedSize = reader.ReadUInt32();
                if (outputSize > uncompressedSize)
                    throw new InvalidDataException($"Output size {outputSize:N0} cannot be greater than the uncompressed size {uncompressedSize:N0}.");
            }

            if (compressionFormat == CompressionFormat.Zstd)
                return DecompressZstd(reader.BaseStream, outputSize);
            if (compressionFormat == CompressionFormat.Lz4)
                return DecompressLz4(reader.BaseStream, outputSize);
            else if (compressionFormat == CompressionFormat.Lzma1)
                return DecompressLzma(reader.BaseStream, outputSize);
            else
                throw new InvalidDataException("Uh oh, the data is either not compressed or has some unknown compression format.");
        }

        private static byte[] DecompressZstd(Stream compressedDataStream, int outputSize)
        {
            var output = new byte[outputSize];
            using var decompressionStream = new DecompressionStream(compressedDataStream);
            ReadExactly(decompressionStream, output, 0, outputSize);
            return output;
        }

        private static byte[] DecompressLz4(Stream compressedDataStream, int outputSize)
        {
            var output = new byte[outputSize];
            using var decompressionStream = new LZ4DecoderStream(compressedDataStream, i => new LZ4ChainDecoder(i.BlockSize, 0));
            ReadExactly(decompressionStream, output, 0, outputSize);
            return output;
        }

        private static byte[] DecompressLzma(Stream stream, int outputSize)
        {
            // Read the property bytes
            var lzmaPropertiesSize = 5;
            var lzmaProperties = new byte[lzmaPropertiesSize];
            ReadExactly(stream, lzmaProperties, 0, lzmaPropertiesSize);

            var remainingInputSize = stream.Length - stream.Position;

            var output = new byte[outputSize];
            using var outputStream = new MemoryStream(output, 0, outputSize, writable: true, publiclyVisible: true);

            var decoder = new Decoder();
            decoder.SetDecoderProperties(lzmaProperties);
            decoder.Code(stream, outputStream, remainingInputSize, outputSize, null);

            if (outputStream.Position != outputSize)
                throw new InvalidDataException($"Expected uncompressed bytes {outputSize:N0} but only received {outputStream.Position:N0} decompressed bytes.");

            return output;
        }

        private static void ReadExactly(Stream stream, byte[] buffer, int offset, int count)
        {
            var totalBytesRead = 0;
            while (totalBytesRead < count)
            {
                var bytesRead = stream.Read(buffer, offset + totalBytesRead, count - totalBytesRead);
                if (bytesRead == 0)
                    throw new InvalidDataException($"Requested {count:N0} bytes but only received {totalBytesRead:N0} bytes.");

                totalBytesRead += bytesRead;
            }
        }

        public static byte[] Compress(byte[] data, CompressionFormat compressionFormat, bool hasUncompressedSizePrefix = true)
        {
            byte[] compressedData;
            if(compressionFormat == CompressionFormat.Zstd)
                compressedData = CompressZstd(data);
            else if(compressionFormat == CompressionFormat.Lz4)
                compressedData = CompressLz4(data, hasUncompressedSizePrefix);
            else if (compressionFormat == CompressionFormat.Lzma1)
                compressedData = CompressLzma1(data);
            else
                throw new InvalidDataException("Uh oh, the data either cannot be compressed or has some unknown compression format.");

            if (!hasUncompressedSizePrefix)
                return compressedData;

            var uncompressedSize = BitConverter.GetBytes((uint)data.Length);
            return [.. uncompressedSize, .. compressedData];
        }

        private static byte[] CompressZstd(byte[] data)
        {
            using var stream = new MemoryStream();

            using (var compressor = new CompressionStream(stream, 3, leaveOpen: true))
            {
                compressor.SetParameter(ZSTD_cParameter.ZSTD_c_contentSizeFlag, 1);
                compressor.SetParameter(ZSTD_cParameter.ZSTD_c_checksumFlag, 1);
                compressor.SetPledgedSrcSize((ulong)data.Length);
                compressor.Write(data, 0, data.Length);
            }

            return stream.ToArray();
        }


        private static byte[] CompressLz4(byte[] data, bool hasUncompressedSizePrefix)
        {
            using var stream = new MemoryStream();

            // Where the uncompressed size is in the pack's index the frames have a content checksum and match Lz4's high compression level 3
            var settings = new LZ4EncoderSettings();
            if (!hasUncompressedSizePrefix)
            {
                settings.ContentChecksum = true;
                settings.CompressionLevel = LZ4Level.L03_HC;
            }

            using (var encoder = LZ4Stream.Encode(stream, settings, leaveOpen: true))
                encoder.Write(data, 0, data.Length);

            return stream.ToArray();
        }

        private static byte[] CompressLzma1(byte[] data)
        {
            using var stream = new MemoryStream();

            var encoder = new Encoder();
            encoder.SetCoderProperties(
                [
                    CoderPropID.DictionarySize,
                    CoderPropID.PosStateBits,
                    CoderPropID.LitContextBits,
                    CoderPropID.LitPosBits
                ],
                [
                    0x0040_0000,
                    2,
                    3,
                    0
                ]);

            // Read the property bytes
            encoder.WriteCoderProperties(stream);

            // Write the payload
            using var input = new MemoryStream(data, writable: false);
            encoder.Code(input, stream, input.Length, -1, null);

            return stream.ToArray();
        }

        // Any ID that is not 0, 1 or 2 is decoded with an Lzma1 style decoder
        public static CompressionFormat GetCompressionFormatFromId(byte compressionFormatId)
        {
            if (compressionFormatId > (byte)CompressionFormat.Zstd)
                return CompressionFormat.Lzma1;

            return (CompressionFormat)compressionFormatId;
        }

        public static byte GetCompressionFormatId(CompressionFormat compressionFormat)
        {
            return (byte)compressionFormat;
        }

        public static CompressionFormat GetCompressionFormat(byte[] compressionFormatBytes)
        {
            // Lzma1 is identified by the properties
            if (compressionFormatBytes[0] == LzmaPropertiesIdentifier)
                return CompressionFormat.Lzma1;

            // Zstd and Lz4 are identified by their magic numbers
            var magicNumber = BitConverter.ToUInt32(compressionFormatBytes);
            if (magicNumber == ZstdMagicNumber)
                return CompressionFormat.Zstd;
            else if (magicNumber == Lz4MagicNumber)
                return CompressionFormat.Lz4;
            else
                return CompressionFormat.None;
        }

        public static CompressionFormat GetCompressionFormat(GameInformation gameInformation, string fileName)
        {
            GameInformationDatabase.GetGameById(gameInformation.Type);
            if (!gameInformation.SupportsCompression())
                return CompressionFormat.None;

            var extension = Path.GetExtension(fileName);
            var firstFilePathPart = fileName.Split(['\\', '/'], StringSplitOptions.RemoveEmptyEntries).First();

            // We use the root folder for db tables because they don't have an extension
            var isTable = firstFilePathPart == "db" || extension == ".loc";
            if (isTable)
                return gameInformation.TablesCompressionFormat;

            foreach (var (compressionFormat, fileTypes) in gameInformation.FileTypeCompressionFormats)
            {
                if (fileTypes.Contains(extension, StringComparer.OrdinalIgnoreCase))
                    return compressionFormat;
            }

            return gameInformation.DefaultCompressionFormat;
        }
    }
}
