using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using SplitBill.Business.Dtos;
using SplitBill.Business.Exceptions;
using SplitBill.Business.Services;
using SplitBill.Data.Entities;
using SplitBill.Data.Repositories;
using SplitBill.Data.Storage;

namespace SplitBill.Tests;

public class ReceiptServiceTests
{
    private const int ExpenseId = 7;
    private const int PayerId = 1;
    private const int ShareUserId = 2;
    private const int GroupMemberId = 3;
    private const int StrangerId = 99;
    private const string OldKey = "receipts/7/old.png";

    private readonly Mock<IExpenseRepository> _expenses = new();
    private readonly Mock<IFileStorageService> _storage = new();
    private readonly Expense _expense;
    private readonly ReceiptService _service;

    public ReceiptServiceTests()
    {
        _expense = new Expense
        {
            Id = ExpenseId,
            PaidById = PayerId,
            Shares = { new ExpenseShare { UserId = ShareUserId } },
            Group = new Group { Members = { new GroupMember { UserId = GroupMemberId } } },
        };

        _expenses.Setup(r => r.GetByIdAsync(ExpenseId)).ReturnsAsync(_expense);
        _storage.Setup(s => s.GetDownloadLinkAsync(It.IsAny<string>()))
            .ReturnsAsync((string key) => new FileLink("https://storage.test/" + key, DateTime.UtcNow.AddMinutes(15)));

        _service = new ReceiptService(
            _expenses.Object,
            _storage.Object,
            Options.Create(new StorageOptions()),
            NullLogger<ReceiptService>.Instance);
    }

    [Theory]
    [InlineData(PayerId)]
    [InlineData(ShareUserId)]
    [InlineData(GroupMemberId)]
    public async Task Upload_ByUserWithAccess_SavesReceipt(int userId)
    {
        ReceiptDto receipt = await UploadAsync(userId);

        Assert.Equal("image/jpeg", receipt.ContentType);
        Assert.Equal("check.jpg", receipt.FileName);
        Assert.StartsWith("receipts/7/", _expense.ReceiptKey);
        Assert.EndsWith(".jpg", _expense.ReceiptKey);
        Assert.Equal("https://storage.test/" + _expense.ReceiptKey, receipt.Url);
        _storage.Verify(s => s.UploadAsync(_expense.ReceiptKey!, It.IsAny<Stream>(), "image/jpeg"), Times.Once);
        _storage.Verify(s => s.DeleteAsync(It.IsAny<string>()), Times.Never);
        _expenses.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task Upload_SecondTime_DeletesOldFile()
    {
        SetOldReceipt();

        await UploadAsync(PayerId);

        Assert.NotEqual(OldKey, _expense.ReceiptKey);
        _storage.Verify(s => s.DeleteAsync(OldKey), Times.Once);
    }

    [Fact]
    public async Task Upload_OldFileNotDeleted_StillWorks()
    {
        SetOldReceipt();
        _storage.Setup(s => s.DeleteAsync(OldKey)).ThrowsAsync(new StorageUnavailableException("error"));

        await UploadAsync(PayerId);

        Assert.NotEqual(OldKey, _expense.ReceiptKey);
    }

    [Fact]
    public async Task Upload_DbError_DeletesNewFile()
    {
        SetOldReceipt();
        string? newKey = null;
        _storage.Setup(s => s.UploadAsync(It.IsAny<string>(), It.IsAny<Stream>(), It.IsAny<string>()))
            .Callback((string key, Stream _, string _) => newKey = key)
            .Returns(Task.CompletedTask);
        _expenses.Setup(r => r.SaveChangesAsync()).ThrowsAsync(new InvalidOperationException("db error"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => UploadAsync(PayerId));

        Assert.NotNull(newKey);
        _storage.Verify(s => s.DeleteAsync(newKey), Times.Once);
        _storage.Verify(s => s.DeleteAsync(OldKey), Times.Never);
    }

    [Fact]
    public async Task Upload_StorageError_DoesNotTouchDb()
    {
        _storage.Setup(s => s.UploadAsync(It.IsAny<string>(), It.IsAny<Stream>(), It.IsAny<string>()))
            .ThrowsAsync(new StorageUnavailableException("error"));

        await Assert.ThrowsAsync<StorageUnavailableException>(() => UploadAsync(PayerId));

        Assert.Null(_expense.ReceiptKey);
        _expenses.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task Upload_NotImage_DoesNotCallStorage()
    {
        using var stream = new MemoryStream(new byte[50]);

        await Assert.ThrowsAsync<BadRequestException>(
            () => _service.UploadAsync(PayerId, ExpenseId, stream, "check.jpg"));

        _storage.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Stranger_GetsForbidden_WithoutStorageCalls()
    {
        SetOldReceipt();

        await Assert.ThrowsAsync<ForbiddenException>(() => UploadAsync(StrangerId));
        await Assert.ThrowsAsync<ForbiddenException>(() => _service.GetAsync(StrangerId, ExpenseId));
        await Assert.ThrowsAsync<ForbiddenException>(() => _service.DeleteAsync(StrangerId, ExpenseId));

        _storage.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UnknownExpense_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetAsync(PayerId, 1000));
        await Assert.ThrowsAsync<NotFoundException>(() => _service.DeleteAsync(PayerId, 1000));
    }

    [Fact]
    public async Task Get_ReturnsLink()
    {
        SetOldReceipt();

        ReceiptDto receipt = await _service.GetAsync(ShareUserId, ExpenseId);

        Assert.Equal("https://storage.test/" + OldKey, receipt.Url);
        Assert.Equal("image/png", receipt.ContentType);
        Assert.Equal("old.png", receipt.FileName);
    }

    [Fact]
    public async Task NoReceipt_GetAndDelete_ThrowNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetAsync(PayerId, ExpenseId));
        await Assert.ThrowsAsync<NotFoundException>(() => _service.DeleteAsync(PayerId, ExpenseId));
    }

    [Fact]
    public async Task Delete_RemovesFileAndClearsFields()
    {
        SetOldReceipt();

        await _service.DeleteAsync(PayerId, ExpenseId);

        Assert.Null(_expense.ReceiptKey);
        Assert.Null(_expense.ReceiptContentType);
        Assert.Null(_expense.ReceiptFileName);
        _storage.Verify(s => s.DeleteAsync(OldKey), Times.Once);
        _expenses.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task Delete_StorageError_KeepsReceipt()
    {
        SetOldReceipt();
        _storage.Setup(s => s.DeleteAsync(OldKey)).ThrowsAsync(new StorageUnavailableException("error"));

        await Assert.ThrowsAsync<StorageUnavailableException>(() => _service.DeleteAsync(PayerId, ExpenseId));

        Assert.Equal(OldKey, _expense.ReceiptKey);
        _expenses.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    private async Task<ReceiptDto> UploadAsync(int userId)
    {
        using var stream = new MemoryStream(TestImages.Jpeg);
        return await _service.UploadAsync(userId, ExpenseId, stream, "check.jpg");
    }

    private void SetOldReceipt()
    {
        _expense.ReceiptKey = OldKey;
        _expense.ReceiptContentType = "image/png";
        _expense.ReceiptFileName = "old.png";
    }
}
