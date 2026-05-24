using Dapper;
using MySqlConnector;
using WebApplication1.Models;

namespace WebApplication1.Data;

public class UserRepository(string connectionString)
{
    private MySqlConnection CreateConnection() => new(connectionString);

    public async Task<User?> GetByEmailAsync(string email) =>
        await CreateConnection().QuerySingleOrDefaultAsync<User>(
            "SELECT id, name, email, password_hash AS PasswordHash, created_at AS CreatedAt FROM users WHERE email = @Email",
            new { Email = email.ToLower() });

    public async Task<bool> EmailExistsAsync(string email)
    {
        var count = await CreateConnection().ExecuteScalarAsync<int>(
            "SELECT COUNT(1) FROM users WHERE email = @Email", new { Email = email.ToLower() });
        return count > 0;
    }

    public async Task CreateAsync(User user)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(
            "INSERT INTO users (name, email, password_hash) VALUES (@Name, @Email, @PasswordHash)", user);
    }
}
