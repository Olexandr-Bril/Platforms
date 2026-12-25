using Microsoft.EntityFrameworkCore;
using SplitBill.Data.Entities;

namespace SplitBill.Data.Repositories;

public interface IExpenseRepository
{
    Task<Expense?> GetByIdAsync(int id);

    Task SaveChangesAsync();
}

public class ExpenseRepository : IExpenseRepository
{
    private readonly AppDbContext _db;

    public ExpenseRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<Expense?> GetByIdAsync(int id)
    {
        return _db.Expenses
            .Include(e => e.Shares)
            .Include(e => e.Group)
            .ThenInclude(g => g.Members)
            .ThenInclude(m => m.User)
            .FirstOrDefaultAsync(e => e.Id == id);
    }

    public Task SaveChangesAsync()
    {
        return _db.SaveChangesAsync();
    }
}
