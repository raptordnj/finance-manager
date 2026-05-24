using Dapper;
using MySqlConnector;
using WebApplication1.Models;

namespace WebApplication1.Data;

public class CategoryRepository(string connectionString)
{
    private MySqlConnection CreateConnection() => new(connectionString);

    public async Task<IEnumerable<Category>> GetAllAsync(int userId) =>
        await CreateConnection().QueryAsync<Category>(
            "SELECT * FROM categories WHERE user_id=@UserId ORDER BY type, name", new { UserId = userId });

    public async Task<IEnumerable<Category>> GetByTypeAsync(string type, int userId) =>
        await CreateConnection().QueryAsync<Category>(
            "SELECT * FROM categories WHERE user_id=@UserId AND type=@Type ORDER BY name",
            new { UserId = userId, Type = type });

    public async Task<Category?> GetByIdAsync(int id, int userId) =>
        await CreateConnection().QuerySingleOrDefaultAsync<Category>(
            "SELECT * FROM categories WHERE id=@Id AND user_id=@UserId", new { Id = id, UserId = userId });

    public async Task<bool> ExistsAsync(string name, string type, int userId, int? excludeId = null)
    {
        var sql = "SELECT COUNT(1) FROM categories WHERE name=@Name AND type=@Type AND user_id=@UserId";
        if (excludeId.HasValue) sql += " AND id<>@ExcludeId";
        var count = await CreateConnection().ExecuteScalarAsync<int>(sql,
            new { Name = name, Type = type, UserId = userId, ExcludeId = excludeId });
        return count > 0;
    }

    public async Task CreateAsync(Category c)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(
            "INSERT INTO categories (user_id, name, type) VALUES (@UserId, @Name, @Type)", c);
    }

    public async Task UpdateAsync(Category c)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(
            "UPDATE categories SET name=@Name, type=@Type WHERE id=@Id AND user_id=@UserId", c);
    }

    public async Task DeleteAsync(int id, int userId)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(
            "DELETE FROM categories WHERE id=@Id AND user_id=@UserId", new { Id = id, UserId = userId });
    }

    public async Task<bool> IsUsedByTransactionAsync(int id, int userId)
    {
        var cat = await GetByIdAsync(id, userId);
        if (cat == null) return false;
        var count = await CreateConnection().ExecuteScalarAsync<int>(
            "SELECT COUNT(1) FROM transactions WHERE user_id=@UserId AND category=@Name AND type=@Type",
            new { UserId = userId, cat.Name, cat.Type });
        return count > 0;
    }
}
