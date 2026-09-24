using CSO_MVC.Models;
using MySqlConnector;

namespace CSO_MVC.DAL;

public sealed class UserRepository(DBConnector db)
{
    public async Task<UserLoginRecord?> FindByUsernameAsync(string username, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT user_id, username, first_name, last_name, user_level_id,
                   province_id, userpass
            FROM users
            WHERE username = @username AND deleted = 0
            LIMIT 1
            """;

        await using var connection = db.GetConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@username", username);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        var user = new AppUser(
            reader.GetInt32("user_id"),
            reader.GetString("username"),
            reader.GetString("first_name"),
            reader.IsDBNull(reader.GetOrdinal("last_name")) ? null : reader.GetString("last_name"),
            reader.GetInt32("user_level_id"),
            reader.GetInt32("province_id"));

        return new UserLoginRecord(user, reader.GetString("userpass"));
    }
}

public sealed record UserLoginRecord(AppUser User, string StoredPassword);
