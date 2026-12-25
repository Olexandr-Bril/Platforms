namespace SplitBill.Business.Dtos;

public record ReceiptDto(string Url, DateTime ExpiresAt, string ContentType, string FileName);

public record ReceiptFileInfo(string ContentType, string Extension, string FileName);
