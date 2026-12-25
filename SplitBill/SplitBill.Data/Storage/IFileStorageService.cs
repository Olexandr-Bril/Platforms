namespace SplitBill.Data.Storage;

public record FileLink(string Url, DateTime ExpiresAt);

public interface IFileStorageService
{
    Task UploadAsync(string key, Stream content, string contentType);

    Task<FileLink> GetDownloadLinkAsync(string key);

    Task DeleteAsync(string key);
}
