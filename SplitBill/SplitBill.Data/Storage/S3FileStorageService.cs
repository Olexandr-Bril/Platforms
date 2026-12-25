using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Options;

namespace SplitBill.Data.Storage;

public class S3FileStorageService : IFileStorageService
{
    private readonly Lazy<IAmazonS3> _client;
    private readonly StorageOptions _options;
    private readonly TimeProvider _timeProvider;

    public S3FileStorageService(Lazy<IAmazonS3> client, IOptions<StorageOptions> options, TimeProvider timeProvider)
    {
        _client = client;
        _options = options.Value;
        _timeProvider = timeProvider;
    }

    public Task UploadAsync(string key, Stream content, string contentType)
    {
        var request = new PutObjectRequest
        {
            BucketName = _options.BucketName,
            Key = key,
            InputStream = content,
            ContentType = contentType,
        };

        return CallAsync(s3 => s3.PutObjectAsync(request));
    }

    public async Task<FileLink> GetDownloadLinkAsync(string key)
    {
        DateTime expiresAt = _timeProvider.GetUtcNow().UtcDateTime.AddMinutes(_options.UrlLifetimeMinutes);

        var request = new GetPreSignedUrlRequest
        {
            BucketName = _options.BucketName,
            Key = key,
            Verb = HttpVerb.GET,
            Expires = expiresAt,
        };

        string url = await CallAsync(s3 => s3.GetPreSignedURLAsync(request));
        return new FileLink(url, expiresAt);
    }

    public Task DeleteAsync(string key)
    {
        return CallAsync(s3 => s3.DeleteObjectAsync(_options.BucketName, key));
    }

    private async Task<T> CallAsync<T>(Func<IAmazonS3, Task<T>> action)
    {
        if (!IsConfigured())
        {
            throw new StorageUnavailableException("File storage is not configured.");
        }

        try
        {
            return await action(_client.Value);
        }
        catch (Exception ex)
        {
            throw new StorageUnavailableException("File storage is not available, try again later.", ex);
        }
    }

    private bool IsConfigured()
    {
        return !string.IsNullOrWhiteSpace(_options.ServiceUrl)
            && !string.IsNullOrWhiteSpace(_options.Region)
            && !string.IsNullOrWhiteSpace(_options.BucketName)
            && !string.IsNullOrWhiteSpace(_options.AccessKeyId)
            && !string.IsNullOrWhiteSpace(_options.SecretAccessKey);
    }
}
