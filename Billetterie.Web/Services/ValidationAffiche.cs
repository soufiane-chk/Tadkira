using System.Buffers.Binary;

namespace Billetterie.Web.Services;

/// <summary>Vérification structurelle du format (sans décodage ni réencodage de l'image).</summary>
public static class ValidationAffiche
{
    public const int TailleMax = 3 * 1024 * 1024;

    public static bool ExtensionAcceptee(string extension) =>
        extension.ToLowerInvariant() is ".jpg" or ".jpeg" or ".png" or ".webp";

    public static bool EstImageCompatible(ReadOnlySpan<byte> octets, string extension)
    {
        if (octets.Length < 12 || octets.Length > TailleMax) return false;
        return extension.ToLowerInvariant() switch
        {
            ".png" => EstPng(octets),
            ".jpg" or ".jpeg" => EstJpeg(octets),
            ".webp" => EstWebp(octets),
            _ => false
        };
    }

    private static bool EstPng(ReadOnlySpan<byte> b)
    {
        if (!b[..8].SequenceEqual(new byte[] {137,80,78,71,13,10,26,10})) return false;
        int p = 8;
        bool ihdr = false, idat = false;
        while (p <= b.Length - 12)
        {
            uint n = BinaryPrimitives.ReadUInt32BigEndian(b.Slice(p, 4));
            if (n > b.Length - p - 12) return false;
            var type = b.Slice(p + 4, 4);
            if (!ihdr)
            {
                if (!type.SequenceEqual("IHDR"u8) || n != 13) return false;
                uint w = BinaryPrimitives.ReadUInt32BigEndian(b.Slice(p + 8, 4));
                uint h = BinaryPrimitives.ReadUInt32BigEndian(b.Slice(p + 12, 4));
                if (w == 0 || h == 0 || w > 10000 || h > 10000) return false;
                ihdr = true;
            }
            if (type.SequenceEqual("IDAT"u8) && n > 0) idat = true;
            if (type.SequenceEqual("IEND"u8)) return n == 0 && idat && p + 12 == b.Length;
            p += (int)n + 12;
        }
        return false;
    }

    private static bool EstJpeg(ReadOnlySpan<byte> b)
    {
        if (b[0] != 0xFF || b[1] != 0xD8 || b[^2] != 0xFF || b[^1] != 0xD9) return false;
        int p = 2;
        bool cadre = false;
        while (p < b.Length - 2)
        {
            if (b[p++] != 0xFF) return false;
            while (p < b.Length && b[p] == 0xFF) p++;
            if (p >= b.Length - 2) return false;
            byte marqueur = b[p++];
            if (marqueur == 0x00 || marqueur == 0xD9 || marqueur == 0xD8) return false;
            if (p > b.Length - 2) return false;
            int n = BinaryPrimitives.ReadUInt16BigEndian(b.Slice(p, 2));
            if (n < 2 || n > b.Length - p - 2) return false;
            if (marqueur is 0xC0 or 0xC1 or 0xC2 or 0xC3 or 0xC5 or 0xC6 or 0xC7 or 0xC9 or 0xCA or 0xCB or 0xCD or 0xCE or 0xCF)
            {
                if (n < 8) return false;
                int h = BinaryPrimitives.ReadUInt16BigEndian(b.Slice(p + 3, 2));
                int w = BinaryPrimitives.ReadUInt16BigEndian(b.Slice(p + 5, 2));
                if (w == 0 || h == 0 || w > 10000 || h > 10000) return false;
                cadre = true;
            }
            // Le flux compressé commence au marqueur SOS.
            if (marqueur == 0xDA) return cadre && n >= 6 && p + n < b.Length - 2;
            p += n;
        }
        return false;
    }

    private static bool EstWebp(ReadOnlySpan<byte> b)
    {
        if (!b[..4].SequenceEqual("RIFF"u8) || !b.Slice(8, 4).SequenceEqual("WEBP"u8)) return false;
        if (BinaryPrimitives.ReadUInt32LittleEndian(b.Slice(4, 4)) != b.Length - 8) return false;
        int p = 12;
        bool image = false;
        while (p <= b.Length - 8)
        {
            var type = b.Slice(p, 4);
            uint n = BinaryPrimitives.ReadUInt32LittleEndian(b.Slice(p + 4, 4));
            if (n > b.Length - p - 8) return false;
            if (type.SequenceEqual("VP8 "u8) && n >= 10 &&
                b.Slice(p + 11, 3).SequenceEqual(new byte[] {0x9D,0x01,0x2A})) image = true;
            if (type.SequenceEqual("VP8L"u8) && n >= 5 && b[p + 8] == 0x2F) image = true;
            // Les WEBP animés ne sont pas pris en charge.
            if (type.SequenceEqual("ANIM"u8) || type.SequenceEqual("ANMF"u8)) return false;
            p += 8 + (int)n + (int)(n % 2);
        }
        return image && p == b.Length;
    }
}
