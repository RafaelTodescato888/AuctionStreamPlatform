
using Npgsql;
using Testcontainers.PostgreSql;

namespace User.IntegrationTests.Fixtures;

public sealed class DatabaseFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container =
        new PostgreSqlBuilder("postgres:18.3")
            .WithDatabase("postgres")
            .WithUsername("postgres")
            .WithPassword("postgres")
            .Build();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
    }

    public async Task DisposeAsync()
    {
        await _container.DisposeAsync();
    }

    public async Task<string> CreateDatabaseAsync()
    {
        var databaseName = $"user_it_{Guid.NewGuid():N}";

        var connectionString = new NpgsqlConnectionStringBuilder(
            _container.GetConnectionString())
        {
            Database = "postgres"
        };

        await using var connection =
            new NpgsqlConnection(connectionString.ConnectionString);

        await connection.OpenAsync();

        await using var command = new NpgsqlCommand(
            $"CREATE DATABASE \"{databaseName}\"",
            connection);

        await command.ExecuteNonQueryAsync();

        return new NpgsqlConnectionStringBuilder(
            _container.GetConnectionString())
        {
            Database = databaseName
        }.ConnectionString;
    }

    public async Task DropDatabaseAsync(string databaseName)
    {
        var connectionString = new NpgsqlConnectionStringBuilder(
            _container.GetConnectionString())
        {
            Database = "postgres"
        };

        await using var connection =
            new NpgsqlConnection(connectionString.ConnectionString);

        await connection.OpenAsync();

        await using var terminateCommand = new NpgsqlCommand(
            """
            SELECT pg_terminate_backend(pid)
            FROM pg_stat_activity
            WHERE datname = @databaseName
              AND pid <> pg_backend_pid();
            """,
            connection);

        terminateCommand.Parameters.AddWithValue(
            "databaseName",
            databaseName);

        await terminateCommand.ExecuteNonQueryAsync();

        await using var dropCommand = new NpgsqlCommand(
            $"DROP DATABASE IF EXISTS \"{databaseName}\"",
            connection);

        await dropCommand.ExecuteNonQueryAsync();
    }
}
