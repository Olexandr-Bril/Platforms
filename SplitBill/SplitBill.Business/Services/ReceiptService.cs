using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SplitBill.Business.Dtos;
using SplitBill.Business.Exceptions;
using SplitBill.Business.Helpers;
using SplitBill.Business.Interfaces;
using SplitBill.Data.Entities;
using SplitBill.Data.Repositories;
using SplitBill.Data.Storage;

namespace SplitBill.Business.Services;

public class ReceiptService : IReceiptService
{
    private readonly IExpenseRepository _expenses;
    private readonly IFileStorageService _storage;
    private readonly StorageOptions _options;
    private readonly ILogger<ReceiptService> _logger;

    public ReceiptService(
        IExpenseRepository expenses,
        IFileStorageService storage,
        IOptions<StorageOptions> options,
        ILogger<ReceiptService> logger)
    {
        _expenses = expenses;
        _storage = storage;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<ReceiptDto> UploadAsync(int userId, int expenseId, Stream content, string fileName)
    {
        Expense expense = await ExpenseAccess.GetExpenseForUserAsync(_expenses, expenseId, userId);
        ReceiptFileInfo file = await ReceiptFileValidator.ValidateAsync(content, fileName, _options.MaxFileSizeBytes);

        string? oldKey = expense.ReceiptKey;
        string newKey = $"receipts/{expenseId}/{Guid.NewGuid()}.{file.Extension}";
        FileLink link;

        await _storage.UploadAsync(newKey, content, file.ContentType);

        try
        {
            link = await _storage.GetDownloadLinkAsync(newKey);

            expense.ReceiptKey = newKey;
            expense.ReceiptContentType = file.ContentType;
            expense.ReceiptFileName = file.FileName;
            await _expenses.SaveChangesAsync();
        }
        catch
        {
            await TryDeleteAsync(newKey);
            throw;
        }

        if (oldKey != null)
        {
            await TryDeleteAsync(oldKey);
        }

        return new ReceiptDto(link.Url, link.ExpiresAt, file.ContentType, file.FileName);
    }

    public async Task<ReceiptDto> GetAsync(int userId, int expenseId)
    {
        Expense expense = await ExpenseAccess.GetExpenseForUserAsync(_expenses, expenseId, userId);

        if (expense.ReceiptKey == null)
        {
            throw new NotFoundException("This expense has no receipt.");
        }

        FileLink link = await _storage.GetDownloadLinkAsync(expense.ReceiptKey);
        return new ReceiptDto(link.Url, link.ExpiresAt, expense.ReceiptContentType!, expense.ReceiptFileName!);
    }

    public async Task DeleteAsync(int userId, int expenseId)
    {
        Expense expense = await ExpenseAccess.GetExpenseForUserAsync(_expenses, expenseId, userId);

        if (expense.ReceiptKey == null)
        {
            throw new NotFoundException("This expense has no receipt.");
        }

        await _storage.DeleteAsync(expense.ReceiptKey);

        expense.ReceiptKey = null;
        expense.ReceiptContentType = null;
        expense.ReceiptFileName = null;
        await _expenses.SaveChangesAsync();
    }

    // якщо зайвий файл не видалився, запит через це не валимо
    private async Task TryDeleteAsync(string key)
    {
        try
        {
            await _storage.DeleteAsync(key);
        }
        catch (StorageUnavailableException ex)
        {
            _logger.LogWarning(ex, "Can't delete file {Key}", key);
        }
    }
}
