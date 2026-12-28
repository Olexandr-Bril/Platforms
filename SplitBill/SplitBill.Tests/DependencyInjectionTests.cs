using Microsoft.Extensions.DependencyInjection;
using SplitBill.Business;
using SplitBill.Business.Interfaces;
using SplitBill.Data.Storage;

namespace SplitBill.Tests;

public class DependencyInjectionTests
{
    [Fact]
    public async Task WithoutS3Keys_ServicesAreCreated_ButStorageIsUnavailable()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddOptions();
        services.AddBusiness("Host=localhost;Database=test");

        using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IReceiptService>());

        var storage = scope.ServiceProvider.GetRequiredService<IFileStorageService>();
        await Assert.ThrowsAsync<StorageUnavailableException>(() => storage.DeleteAsync("key"));
    }
}
