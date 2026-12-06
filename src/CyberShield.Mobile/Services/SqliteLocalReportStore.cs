using System.Text.Json;
using CyberShield.Application.Dtos;
using CyberShield.Shared.Services;
using Microsoft.Data.Sqlite;

namespace CyberShield.Mobile.Services;

// Local SQLite database on the phone: a READ-ONLY copy of the employee's own reports,
// so "My Reports" opens without internet. Every online load replaces the copy.
public class SqliteLocalReportStore : ILocalReportStore
{
    private readonly string _connectionString;
    private bool _created;

    public SqliteLocalReportStore(string databasePath)
    {
        _connectionString = new SqliteConnectionStringBuilder { DataSource = databasePath }.ToString();
    }

    public async Task SaveMyReportsAsync(Guid userId, IReadOnlyList<IncidentDto> reports)
    {
        await using var connection = await OpenAsync();
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync();

        var delete = connection.CreateCommand();
        delete.Transaction = transaction;
        delete.CommandText = "DELETE FROM MyReports WHERE UserId = $user";
        delete.Parameters.AddWithValue("$user", userId.ToString());
        await delete.ExecuteNonQueryAsync();

        foreach (var report in reports)
        {
            var insert = connection.CreateCommand();
            insert.Transaction = transaction;
            insert.CommandText = "INSERT INTO MyReports (Id, UserId, CreatedAt, Json) VALUES ($id, $user, $created, $json)";
            insert.Parameters.AddWithValue("$id", report.Id.ToString());
            insert.Parameters.AddWithValue("$user", userId.ToString());
            insert.Parameters.AddWithValue("$created", report.CreatedAt.ToString("O"));
            insert.Parameters.AddWithValue("$json", JsonSerializer.Serialize(report, CyberShieldApi.Json));
            await insert.ExecuteNonQueryAsync();
        }

        await transaction.CommitAsync();
    }

    public async Task<IReadOnlyList<IncidentDto>> GetMyReportsAsync(Guid userId)
    {
        await using var connection = await OpenAsync();
        var select = connection.CreateCommand();
        select.CommandText = "SELECT Json FROM MyReports WHERE UserId = $user ORDER BY CreatedAt DESC";
        select.Parameters.AddWithValue("$user", userId.ToString());

        var list = new List<IncidentDto>();
        await using var reader = await select.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var dto = JsonSerializer.Deserialize<IncidentDto>(reader.GetString(0), CyberShieldApi.Json);
            if (dto is not null) list.Add(dto);
        }
        return list;
    }

    // Opens the database file and creates the table the first time.
    private async Task<SqliteConnection> OpenAsync()
    {
        var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        if (!_created)
        {
            var create = connection.CreateCommand();
            create.CommandText = """
                CREATE TABLE IF NOT EXISTS MyReports (
                    Id TEXT NOT NULL,
                    UserId TEXT NOT NULL,
                    CreatedAt TEXT NOT NULL,
                    Json TEXT NOT NULL,
                    PRIMARY KEY (Id, UserId)
                )
                """;
            await create.ExecuteNonQueryAsync();
            _created = true;
        }
        return connection;
    }
}
