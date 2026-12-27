using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace AmongUsChristmasTheme.Tests;

public sealed record PngInspectionResult(
    int Width,
    int Height,
    byte BitDepth,
    byte ColorType,
    byte CompressionMethod,
    byte FilterMethod,
    byte InterlaceMethod,
    long DecodedRgbaBytes,
    int TransparentPixelCount,
    int OpaquePixelCount,
    int SemiTransparentPixelCount,
    int DarkOutlinePixelCount,
    int DistinctOpaqueColorCount)
{
    public bool IsPowerOfTwoDimensions =>
        PngInspector.IsPowerOfTwo(Width) && PngInspector.IsPowerOfTwo(Height);

    public bool HasFullyTransparentPixel => TransparentPixelCount > 0;

    public bool HasFullyOpaquePixel => OpaquePixelCount > 0;
}

/// <summary>
/// Pure .NET PNG IHDR + zlib-compressed IDAT parser with full scanline unfiltering (types 0..4).
/// </summary>
public static class PngInspector
{
    private static readonly byte[] PngSignature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

    public static bool IsPowerOfTwo(int value) => value > 0 && (value & (value - 1)) == 0;

    public static PngInspectionResult Inspect(string filePath)
    {
        byte[] data = File.ReadAllBytes(filePath);
        return Inspect(data, filePath);
    }

    public static PngInspectionResult Inspect(byte[] data, string sourceName = "<memory>")
    {
        if (data.Length < PngSignature.Length)
        {
            throw new InvalidDataException($"'{sourceName}' is too small to be a valid PNG ({data.Length} bytes).");
        }

        for (int i = 0; i < PngSignature.Length; i++)
        {
            if (data[i] != PngSignature[i])
            {
                throw new InvalidDataException($"'{sourceName}' does not start with a valid PNG signature.");
            }
        }

        int offset = PngSignature.Length;
        bool seenIhdr = false;
        bool seenIend = false;

        int width = 0;
        int height = 0;
        byte bitDepth = 0;
        byte colorType = 0;
        byte compressionMethod = 0;
        byte filterMethod = 0;
        byte interlaceMethod = 0;

        using var idatCompressed = new MemoryStream();

        while (offset + 12 <= data.Length)
        {
            uint chunkLength = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset, 4));
            string chunkType = Encoding.ASCII.GetString(data, offset + 4, 4);
            offset += 8;

            if (chunkLength > int.MaxValue || offset + (long)chunkLength + 4 > data.Length)
            {
                throw new InvalidDataException($"'{sourceName}' has truncated PNG chunk '{chunkType}'.");
            }

            ReadOnlySpan<byte> chunkData = data.AsSpan(offset, (int)chunkLength);
            offset += (int)chunkLength + 4; // skip payload + 4-byte CRC

            if (!seenIhdr)
            {
                if (chunkType != "IHDR" || chunkData.Length != 13)
                {
                    throw new InvalidDataException($"'{sourceName}' must start with a 13-byte IHDR chunk.");
                }

                width = BinaryPrimitives.ReadInt32BigEndian(chunkData[0..4]);
                height = BinaryPrimitives.ReadInt32BigEndian(chunkData[4..8]);
                bitDepth = chunkData[8];
                colorType = chunkData[9];
                compressionMethod = chunkData[10];
                filterMethod = chunkData[11];
                interlaceMethod = chunkData[12];
                seenIhdr = true;
                continue;
            }

            if (chunkType == "IDAT")
            {
                idatCompressed.Write(chunkData);
            }
            else if (chunkType == "IEND")
            {
                seenIend = true;
                break;
            }
        }

        if (!seenIhdr || !seenIend)
        {
            throw new InvalidDataException($"'{sourceName}' is missing IHDR or IEND chunk.");
        }

        if (width <= 0 || height <= 0)
        {
            throw new InvalidDataException($"'{sourceName}' has invalid PNG dimensions {width}x{height}.");
        }

        if (compressionMethod != 0 || filterMethod != 0)
        {
            throw new InvalidDataException($"'{sourceName}' has unsupported PNG compression/filter method ({compressionMethod}/{filterMethod}).");
        }

        if (interlaceMethod != 0)
        {
            throw new InvalidDataException($"'{sourceName}' uses Adam7 interlacing, which is unsupported.");
        }

        if (colorType != 6 || bitDepth != 8)
        {
            throw new InvalidDataException($"'{sourceName}' must be 8-bit RGBA (colorType=6, bitDepth=8), got colorType={colorType}, bitDepth={bitDepth}.");
        }

        const int bytesPerPixel = 4; // 8-bit RGBA
        int stride = checked(width * bytesPerPixel);
        int expectedRawBytes = checked(height * (1 + stride));

        idatCompressed.Position = 0;
        using var zlib = new ZLibStream(idatCompressed, CompressionMode.Decompress);
        using var decompressed = new MemoryStream(expectedRawBytes);
        zlib.CopyTo(decompressed);

        byte[] raw = decompressed.ToArray();
        if (raw.Length != expectedRawBytes)
        {
            throw new InvalidDataException($"'{sourceName}' IDAT decompressed to {raw.Length} bytes; expected {expectedRawBytes} bytes for {width}x{height} RGBA.");
        }

        byte[] pixels = UnfilterScanlines(raw, width, height, bytesPerPixel, sourceName);

        int transparentCount = 0;
        int opaqueCount = 0;
        int semiTransparentCount = 0;
        int darkOutlineCount = 0;
        var distinctOpaqueColors = new System.Collections.Generic.HashSet<int>();

        for (int i = 0; i < pixels.Length; i += 4)
        {
            byte r = pixels[i];
            byte g = pixels[i + 1];
            byte b = pixels[i + 2];
            byte alpha = pixels[i + 3];
            if (alpha == 0)
            {
                transparentCount++;
            }
            else if (alpha == 255)
            {
                opaqueCount++;
                distinctOpaqueColors.Add((r << 16) | (g << 8) | b);
                if (r <= 60 && g <= 60 && b <= 60)
                {
                    darkOutlineCount++;
                }
            }
            else
            {
                semiTransparentCount++;
            }
        }

        return new PngInspectionResult(
            Width: width,
            Height: height,
            BitDepth: bitDepth,
            ColorType: colorType,
            CompressionMethod: compressionMethod,
            FilterMethod: filterMethod,
            InterlaceMethod: interlaceMethod,
            DecodedRgbaBytes: (long)width * height * bytesPerPixel,
            TransparentPixelCount: transparentCount,
            OpaquePixelCount: opaqueCount,
            SemiTransparentPixelCount: semiTransparentCount,
            DarkOutlinePixelCount: darkOutlineCount,
            DistinctOpaqueColorCount: distinctOpaqueColors.Count);
    }

    private static byte[] UnfilterScanlines(byte[] raw, int width, int height, int bpp, string sourceName)
    {
        int stride = width * bpp;
        byte[] recon = new byte[height * stride];

        for (int y = 0; y < height; y++)
        {
            int rawRowStart = y * (stride + 1);
            byte filterType = raw[rawRowStart];
            int rawDataStart = rawRowStart + 1;
            int reconRowStart = y * stride;
            int prevRowStart = (y - 1) * stride;

            for (int x = 0; x < stride; x++)
            {
                byte rawByte = raw[rawDataStart + x];
                int a = x >= bpp ? recon[reconRowStart + x - bpp] : 0;
                int b = y > 0 ? recon[prevRowStart + x] : 0;
                int c = (x >= bpp && y > 0) ? recon[prevRowStart + x - bpp] : 0;

                byte value = filterType switch
                {
                    0 => rawByte, // None
                    1 => unchecked((byte)(rawByte + a)), // Sub
                    2 => unchecked((byte)(rawByte + b)), // Up
                    3 => unchecked((byte)(rawByte + ((a + b) >> 1))), // Average
                    4 => unchecked((byte)(rawByte + PaethPredictor(a, b, c))), // Paeth
                    _ => throw new InvalidDataException($"'{sourceName}' contains unsupported PNG filter type {filterType} at scanline {y}.")
                };

                recon[reconRowStart + x] = value;
            }
        }

        return recon;
    }

    private static int PaethPredictor(int a, int b, int c)
    {
        int p = a + b - c;
        int pa = Math.Abs(p - a);
        int pb = Math.Abs(p - b);
        int pc = Math.Abs(p - c);

        if (pa <= pb && pa <= pc)
        {
            return a;
        }

        return pb <= pc ? b : c;
    }
}
