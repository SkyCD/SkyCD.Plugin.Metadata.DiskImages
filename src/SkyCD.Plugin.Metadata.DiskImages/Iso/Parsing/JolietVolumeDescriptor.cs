using System;
using System.IO;
using DiscUtils.Iso9660;

namespace SkyCD.Plugin.Metadata.DiskImages.Iso.Parsing;

internal static class JolietVolumeDescriptor
{
    private const int SectorSize = 2048;
    private const int FirstDescriptorSector = 16;
    private const byte SupplementaryDescriptor = 2;
    private const byte DescriptorSetTerminator = 255;
    private const int EscapeSequenceOffset = 88;
    private const int EscapeSequenceLength = 3;

    public static bool IsActive(CDReader reader, Stream image)
    {
        return reader.ActiveVariant == Iso9660Variant.Joliet ||
               (reader.ActiveVariant == Iso9660Variant.Iso9660 && HasJolietEscapeSequence(image));
    }

    private static bool HasJolietEscapeSequence(Stream image)
    {
        // DiscUtils 0.16.13 reads the last supplementary descriptor but reports Iso9660 for Joliet.
        var savedPosition = image.Position;
        try
        {
            Span<byte> header = stackalloc byte[EscapeSequenceOffset + EscapeSequenceLength];
            var isJoliet = false;
            for (long offset = FirstDescriptorSector * SectorSize; offset <= image.Length - SectorSize; offset += SectorSize)
            {
                image.Position = offset;
                if (image.ReadAtLeast(header, header.Length, throwOnEndOfStream: false) != header.Length ||
                    !header.Slice(1, 5).SequenceEqual("CD001"u8) || header[0] == DescriptorSetTerminator)
                {
                    break;
                }

                if (header[0] == SupplementaryDescriptor)
                {
                    var escapeSequence = header.Slice(EscapeSequenceOffset, EscapeSequenceLength);
                    isJoliet = escapeSequence.StartsWith("%/"u8) &&
                        escapeSequence[2] is (byte)'@' or (byte)'C' or (byte)'E';
                }
            }

            return isJoliet;
        }
        finally
        {
            image.Position = savedPosition;
        }
    }
}
