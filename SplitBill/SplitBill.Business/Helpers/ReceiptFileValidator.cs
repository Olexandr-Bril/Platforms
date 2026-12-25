using SplitBill.Business.Dtos;
using SplitBill.Business.Exceptions;

namespace SplitBill.Business.Helpers;

public static class ReceiptFileValidator
{
    public const int MaxFileNameLength = 100;

    private const int HeaderSize = 12;

    public static async Task<ReceiptFileInfo> ValidateAsync(Stream content, string fileName, long maxSize)
    {
        if (content.Length == 0)
        {
            throw new BadRequestException("File is empty.");
        }

        if (content.Length > maxSize)
        {
            throw new BadRequestException($"File is too big (max {maxSize / 1024 / 1024} MB).");
        }

        byte[] header = new byte[HeaderSize];
        int read = await content.ReadAtLeastAsync(header, HeaderSize, throwOnEndOfStream: false);
        content.Position = 0;

        if (read < HeaderSize)
        {
            throw new BadRequestException("File is not an image.");
        }

        string name = CleanFileName(fileName);

        if (IsJpeg(header))
        {
            return new ReceiptFileInfo("image/jpeg", "jpg", name);
        }

        if (IsPng(header))
        {
            return new ReceiptFileInfo("image/png", "png", name);
        }

        if (IsWebp(header))
        {
            return new ReceiptFileInfo("image/webp", "webp", name);
        }

        throw new BadRequestException("Only JPEG, PNG and WebP images are allowed.");
    }

    public static string CleanFileName(string fileName)
    {
        // Path.GetFileName на Linux не розуміє "\", тому ріжемо самі
        string name = fileName.Split('/', '\\').Last();
        name = new string(name.Where(c => !char.IsControl(c)).ToArray()).Trim();

        if (name.Length == 0)
        {
            return "receipt";
        }

        return name.Length > MaxFileNameLength ? name.Substring(0, MaxFileNameLength) : name;
    }

    private static bool IsJpeg(byte[] header)
    {
        return header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
    }

    private static bool IsPng(byte[] header)
    {
        byte[] signature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        return header.Take(signature.Length).SequenceEqual(signature);
    }

    // WebP: "RIFF", 4 байти розміру, "WEBP"
    private static bool IsWebp(byte[] header)
    {
        return header.Take(4).SequenceEqual("RIFF"u8.ToArray())
            && header.Skip(8).Take(4).SequenceEqual("WEBP"u8.ToArray());
    }
}
