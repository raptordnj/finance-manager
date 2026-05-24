using Dapper;
using MySqlConnector;
using WebApplication1.Models;

namespace WebApplication1.Data;

public class TransactionRepository(string connectionString)
{
    private MySqlConnection CreateConnection() => new(connectionString);

    public async Task<TransactionSummary> GetSummaryAsync(int userId, int? month = null, int? year = null)
    {
        using var conn = CreateConnection();
        var p = DateParams(userId, month, year);

        var income = await conn.ExecuteScalarAsync<decimal>(BuildSql(
            "SELECT COALESCE(SUM(amount), 0) FROM transactions WHERE user_id=@UserId AND type='income'", month, year), p);
        var expense = await conn.ExecuteScalarAsync<decimal>(BuildSql(
            "SELECT COALESCE(SUM(amount), 0) FROM transactions WHERE user_id=@UserId AND type='expense'", month, year), p);
        var recent = await conn.QueryAsync<Transaction>(BuildSql(
            "SELECT * FROM transactions WHERE user_id=@UserId", month, year) + " ORDER BY date DESC, id DESC LIMIT 10", p);

        return new TransactionSummary
        {
            TotalIncome = income,
            TotalExpense = expense,
            RecentTransactions = recent.ToList()
        };
    }

    public async Task<IEnumerable<Transaction>> GetAllAsync(
        int userId, string? type = null, string? category = null, int? month = null, int? year = null)
    {
        using var conn = CreateConnection();
        var sql = "SELECT * FROM transactions WHERE user_id=@UserId";
        var p = new DynamicParameters();
        p.Add("UserId", userId);

        if (!string.IsNullOrEmpty(type))     { sql += " AND type=@Type";         p.Add("Type", type); }
        if (!string.IsNullOrEmpty(category)) { sql += " AND category=@Category"; p.Add("Category", category); }
        if (year.HasValue && month.HasValue)  { sql += " AND YEAR(date)=@Year AND MONTH(date)=@Month"; p.Add("Year", year); p.Add("Month", month); }
        else if (year.HasValue)               { sql += " AND YEAR(date)=@Year";   p.Add("Year", year); }

        return await conn.QueryAsync<Transaction>(sql + " ORDER BY date DESC, id DESC", p);
    }

    public async Task<Transaction?> GetByIdAsync(int id, int userId)
    {
        using var conn = CreateConnection();
        return await conn.QuerySingleOrDefaultAsync<Transaction>(
            "SELECT * FROM transactions WHERE id=@Id AND user_id=@UserId", new { Id = id, UserId = userId });
    }

    public async Task CreateAsync(Transaction t)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(
            "INSERT INTO transactions (user_id, type, category, amount, description, date) VALUES (@UserId, @Type, @Category, @Amount, @Description, @Date)", t);
    }

    public async Task UpdateAsync(Transaction t)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(
            "UPDATE transactions SET type=@Type, category=@Category, amount=@Amount, description=@Description, date=@Date WHERE id=@Id AND user_id=@UserId", t);
    }

    public async Task DeleteAsync(int id, int userId)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(
            "DELETE FROM transactions WHERE id=@Id AND user_id=@UserId", new { Id = id, UserId = userId });
    }

    private static string BuildSql(string base_, int? month, int? year)
    {
        if (year.HasValue && month.HasValue) return base_ + " AND YEAR(date)=@Year AND MONTH(date)=@Month";
        if (year.HasValue)                   return base_ + " AND YEAR(date)=@Year";
        return base_;
    }

    private static DynamicParameters DateParams(int userId, int? month, int? year)
    {
        var p = new DynamicParameters();
        p.Add("UserId", userId);
        if (year.HasValue)  p.Add("Year", year);
        if (month.HasValue) p.Add("Month", month);
        return p;
    }
}
