using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Options;
using Moq;
using SplitBill.Data.Storage;

namespace SplitBill.Tests;

public class S3FileStorageServiceTests
{
    private const string Key = "receipts/1/file.jpg";

    private static readonly DateTimeOffset Now = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly Mock<IAmazonS3> _s3 = new();
    private readonly StorageOptions _options = new()
    {
        ServiceUrl = "https://storage.test",
        Region = "eu-central-1",
        BucketName = "receipts-bucket",
        AccessKeyId = "test-id",
        SecretAccessKey = "test-secret",
    };

    [Fact]
    public async Task Upload_SendsRightRequest()
    {
        PutObjectRequest? request = null;
        _s3.Setup(s => s.PutObjectAsync(It.IsAny<PutObjectRequest>(), It.IsAny<CancellationToken>()))
            .Callback((PutObjectRequest r, CancellationToken _) => request = r)
            .ReturnsAsync(new PutObjectResponse());
        using var stream = new MemoryStream(TestImages.Jpeg);

        await CreateService().UploadAsync(Key, stream, "image/jpeg");

        Assert.NotNull(request);
        Assert.Equal("receipts-bucket", request.BucketName);
        Assert.Equal(Key, request.Key);
        Assert.Equal("image/jpeg", request.ContentType);
        Assert.Same(stream, request.InputStream);
    }

    [Fact]
    public async Task GetDownloadLink_ExpiresIn15Minutes()
    {
        GetPreSignedUrlRequest? request = null;
        _s3.Setup(s => s.GetPreSignedURLAsync(It.IsAny<GetPreSignedUrlRequest>()))
            .Callback((GetPreSignedUrlRequest r) => request = r)
            .ReturnsAsync("https://storage.test/signed");

        FileLink link = await CreateService().GetDownloadLinkAsync(Key);

        DateTime expected = Now.UtcDateTime.AddMinutes(15);
        Assert.Equal("https://storage.test/signed", link.Url);
        Assert.Equal(expected, link.ExpiresAt);
        Assert.NotNull(request);
        Assert.Equal(expected, request.Expires);
        Assert.Equal(HttpVerb.GET, request.Verb);
        Assert.Equal(Key, request.Key);
    }

    [Fact]
    public async Task Delete_SendsBucketAndKey()
    {
        await CreateService().DeleteAsync(Key);

        _s3.Verify(s => s.DeleteObjectAsync("receipts-bucket", Key, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task S3Error_BecomesStorageUnavailable()
    {
        _s3.Setup(s => s.DeleteObjectAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new AmazonS3Exception("access denied"));

        await Assert.ThrowsAsync<StorageUnavailableException>(() => CreateService().DeleteAsync(Key));
    }

    [Fact]
    public async Task NotConfigured_ThrowsAndDoesNotCreateClient()
    {
        var client = new Lazy<IAmazonS3>(() => throw new InvalidOperationException("should not be called"));
        var service = new S3FileStorageService(client, Options.Create(new StorageOptions()), TimeProvider.System);

        await Assert.ThrowsAsync<StorageUnavailableException>(() => service.GetDownloadLinkAsync(Key));

        Assert.False(client.IsValueCreated);
    }

    private S3FileStorageService CreateService()
    {
        return new S3FileStorageService(
            new Lazy<IAmazonS3>(() => _s3.Object),
            Options.Create(_options),
            new FixedTimeProvider());
    }

    private class FixedTimeProvider : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
