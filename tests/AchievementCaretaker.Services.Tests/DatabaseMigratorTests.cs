/* AchievementCaretaker
 *
 * Copyright (c) 2026 Yaroslav V Tatarenko
 *
 * See LICENSE in the repository root.
 */

using System;
using Microsoft.Data.Sqlite;
using Xunit;

namespace AchievementCaretaker.Services.Tests;

public sealed class DatabaseMigratorTests : IDisposable
{
    private readonly TestDatabase _db = new(migrate: false);

    public void Dispose() => _db.Dispose();

    [Theory]
    [InlineData("games")]
    [InlineData("store_games")]
    public void A_library_table_from_before_accounts_were_recorded_is_made_again(string table)
    {
        Scalar($"CREATE TABLE {table} (id INTEGER PRIMARY KEY); INSERT INTO {table} VALUES (1); SELECT 0;");

        _db.Root.MigrateLibraryDatabase();

        Assert.Equal(0, Scalar($"SELECT COUNT(*) FROM {table}"));
        Assert.Equal(1, Scalar($"SELECT COUNT(*) FROM pragma_table_info('{table}') WHERE name = 'account'"));
    }

    [Theory]
    [InlineData("games")]
    [InlineData("store_games")]
    public void A_library_table_with_accounts_keeps_its_rows(string table)
    {
        Scalar($"CREATE TABLE {table} (account INTEGER, id INTEGER); INSERT INTO {table} VALUES (1, 1); SELECT 0;");

        _db.Root.MigrateLibraryDatabase();

        Assert.Equal(1, Scalar($"SELECT COUNT(*) FROM {table}"));
    }

    private long Scalar(string sql)
    {
        using SqliteConnection connection = new($"Data Source={_db.DatabasePath}");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt64(command.ExecuteScalar());
    }
}
