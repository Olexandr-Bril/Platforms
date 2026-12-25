using System.Text;
using SplitBill.Business.Dtos;
using SplitBill.Business.Exceptions;
using SplitBill.Business.Helpers;

namespace SplitBill.Tests;

public class ReceiptFileValidatorTests
{
    private const long MaxSize = 5 * 1024 * 1024;

    [Fact]
    public async Task Jpeg_IsAccepted()
    {
        await CheckImage(TestImages.Jpeg, "image/jpeg", "jpg");
    }

    [Fact]
    public async Task Png_IsAccepted()
    {
        await CheckImage(TestImages.Png, "image/png", "png");
    }

    [Fact]
    public async Task Webp_IsAccepted()
    {
        await CheckImage(TestImages.Webp, "image/webp", "webp");
    }

    [Fact]
    public async Task TypeIsTakenFromContent_NotFromName()
    {
        using var stream = new MemoryStream(TestImages.Png);

        ReceiptFileInfo file = await ReceiptFileValidator.ValidateAsync(stream, "photo.jpg", MaxSize);

        Assert.Equal("image/png", file.ContentType);
        Assert.Equal("png", file.Extension);
    }

    [Fact]
    public async Task EmptyFile_Throws()
    {
        await CheckRejected(Array.Empty<byte>(), "check.jpg");
    }

    [Fact]
    public async Task TooShortFile_Throws()
    {
        await CheckRejected(new byte[] { 0xFF, 0xD8, 0xFF }, "check.jpg");
    }

    [Fact]
    public async Task TextRenamedToJpg_Throws()
    {
        await CheckRejected(Encoding.UTF8.GetBytes("this is just a text file"), "check.jpg");
    }

    [Fact]
    public async Task ExeRenamedToJpg_Throws()
    {
        byte[] exe = new byte[64];
        exe[0] = (byte)'M';
        exe[1] = (byte)'Z';

        await CheckRejected(exe, "check.jpg");
    }

    [Fact]
    public async Task RiffButNotWebp_Throws()
    {
        await CheckRejected(Encoding.ASCII.GetBytes("RIFF0000WAVEfmt "), "check.webp");
    }

    [Fact]
    public async Task FileOfMaxSize_IsAccepted()
    {
        await CheckImage(MakeJpeg(MaxSize), "image/jpeg", "jpg");
    }

    [Fact]
    public async Task FileBiggerThanMaxSize_Throws()
    {
        await CheckRejected(MakeJpeg(MaxSize + 1), "check.jpg");
    }

    [Theory]
    [InlineData("check.jpg", "check.jpg")]
    [InlineData("../../etc/check.jpg", "check.jpg")]
    [InlineData("C:\\Users\\ivan\\check.jpg", "check.jpg")]
    [InlineData("folder/", "receipt")]
    [InlineData("", "receipt")]
    public void CleanFileName_RemovesPath(string input, string expected)
    {
        Assert.Equal(expected, ReceiptFileValidator.CleanFileName(input));
    }

    [Fact]
    public void CleanFileName_CutsLongName()
    {
        string name = ReceiptFileValidator.CleanFileName(new string('a', 300) + ".jpg");

        Assert.Equal(ReceiptFileValidator.MaxFileNameLength, name.Length);
    }

    private static async Task CheckImage(byte[] content, string contentType, string extension)
    {
        using var stream = new MemoryStream(content);

        ReceiptFileInfo file = await ReceiptFileValidator.ValidateAsync(stream, "check." + extension, MaxSize);

        Assert.Equal(contentType, file.ContentType);
        Assert.Equal(extension, file.Extension);
        Assert.Equal(0, stream.Position);
    }

    private static async Task CheckRejected(byte[] content, string fileName)
    {
        using var stream = new MemoryStream(content);

        await Assert.ThrowsAsync<BadRequestException>(
            () => ReceiptFileValidator.ValidateAsync(stream, fileName, MaxSize));
    }

    private static byte[] MakeJpeg(long size)
    {
        byte[] content = new byte[size];
        TestImages.Jpeg.CopyTo(content, 0);
        return content;
    }
}
