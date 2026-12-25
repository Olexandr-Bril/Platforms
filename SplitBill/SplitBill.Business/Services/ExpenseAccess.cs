using SplitBill.Business.Exceptions;
using SplitBill.Data.Entities;
using SplitBill.Data.Repositories;

namespace SplitBill.Business.Services;

internal static class ExpenseAccess
{
    public static async Task<Expense> GetExpenseForUserAsync(IExpenseRepository repository, int expenseId, int userId)
    {
        Expense? expense = await repository.GetByIdAsync(expenseId);

        if (expense == null)
        {
            throw new NotFoundException($"Expense {expenseId} not found.");
        }

        bool hasAccess = expense.PaidById == userId
            || expense.Shares.Any(s => s.UserId == userId)
            || expense.Group.Members.Any(m => m.UserId == userId);

        if (!hasAccess)
        {
            throw new ForbiddenException("You don't have access to this expense.");
        }

        return expense;
    }
}
