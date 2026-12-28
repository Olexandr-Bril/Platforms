using Amazon.S3;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SplitBill.Business.Interfaces;
using SplitBill.Business.Services;
using SplitBill.Data;
using SplitBill.Data.Repositories;
using SplitBill.Data.Storage;

namespace SplitBill.Business;

public static class DependencyInjection
{
    public static IServiceCollection AddBusiness(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(ConnectionStrings.ToNpgsql(connectionString)));

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IGroupService, GroupService>();
        services.AddScoped<IExpenseService, ExpenseService>();
        services.AddScoped<IBalanceService, BalanceService>();
        services.AddScoped<IReceiptService, ReceiptService>();
        services.AddScoped<IExpenseRepository, ExpenseRepository>();

        // клієнт S3 створюється при першому зверненні, щоб застосунок запускався і без ключів
        services.AddSingleton(sp => new Lazy<IAmazonS3>(
            () => S3ClientFactory.Create(sp.GetRequiredService<IOptions<StorageOptions>>().Value)));
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IFileStorageService, S3FileStorageService>();

        return services;
    }
}
