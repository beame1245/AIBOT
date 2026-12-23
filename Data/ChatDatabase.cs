using Microsoft.Data.Sqlite;
using DeepDesktopAI.Models;

namespace DeepDesktopAI.Data;

public sealed class ChatDatabase
{
    private readonly string _databasePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DeepDesktopAI", "chats.db");
    private string ConnectionString => new SqliteConnectionStringBuilder { DataSource = _databasePath, Mode = SqliteOpenMode.ReadWriteCreate, ForeignKeys = true }.ToString();

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_databasePath)!);
        await using var connection = new SqliteConnection(ConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            PRAGMA journal_mode=WAL;
            PRAGMA foreign_keys=ON;
            CREATE TABLE IF NOT EXISTS Conversations (
              Id INTEGER PRIMARY KEY AUTOINCREMENT,
              Title TEXT NOT NULL,
              UpdatedAt TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS Messages (
              Id INTEGER PRIMARY KEY AUTOINCREMENT,
              ConversationId INTEGER NOT NULL,
              Role TEXT NOT NULL,
              Content TEXT NOT NULL,
              CreatedAt TEXT NOT NULL,
              FOREIGN KEY(ConversationId) REFERENCES Conversations(Id) ON DELETE CASCADE
            );
            CREATE INDEX IF NOT EXISTS IX_Messages_ConversationId ON Messages(ConversationId, Id);
            """;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Conversation>> GetConversationsAsync(CancellationToken ct = default)
    {
        var items = new List<Conversation>();
        await using var db = new SqliteConnection(ConnectionString); await db.OpenAsync(ct);
        await using var cmd = db.CreateCommand(); cmd.CommandText = "SELECT Id, Title, UpdatedAt FROM Conversations ORDER BY UpdatedAt DESC";
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct)) items.Add(new Conversation { Id = reader.GetInt64(0), Title = reader.GetString(1), UpdatedAt = DateTime.Parse(reader.GetString(2)).ToUniversalTime() });
        return items;
    }

    public async Task<Conversation> CreateConversationAsync(string title = "New chat", CancellationToken ct = default)
    {
        await using var db = new SqliteConnection(ConnectionString); await db.OpenAsync(ct);
        await using var cmd = db.CreateCommand(); cmd.CommandText = "INSERT INTO Conversations(Title, UpdatedAt) VALUES($title, $now); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$title", title); cmd.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("O"));
        long id = (long)(await cmd.ExecuteScalarAsync(ct) ?? 0L);
        return new Conversation { Id = id, Title = title };
    }

    public async Task<IReadOnlyList<ChatMessage>> GetMessagesAsync(long conversationId, CancellationToken ct = default)
    {
        var items = new List<ChatMessage>();
        await using var db = new SqliteConnection(ConnectionString); await db.OpenAsync(ct);
        await using var cmd = db.CreateCommand(); cmd.CommandText = "SELECT Id, ConversationId, Role, Content, CreatedAt FROM Messages WHERE ConversationId=$id ORDER BY Id";
        cmd.Parameters.AddWithValue("$id", conversationId);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct)) items.Add(new ChatMessage { Id = reader.GetInt64(0), ConversationId = reader.GetInt64(1), Role = reader.GetString(2), Content = reader.GetString(3), CreatedAt = DateTime.Parse(reader.GetString(4)).ToUniversalTime() });
        return items;
    }

    public async Task<long> AddMessageAsync(long conversationId, string role, string content, CancellationToken ct = default)
    {
        await using var db = new SqliteConnection(ConnectionString); await db.OpenAsync(ct);
        await using var transaction = await db.BeginTransactionAsync(ct);
        await using var cmd = db.CreateCommand(); cmd.Transaction = (SqliteTransaction)transaction;
        cmd.CommandText = "INSERT INTO Messages(ConversationId, Role, Content, CreatedAt) VALUES($conversationId,$role,$content,$now); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$conversationId", conversationId); cmd.Parameters.AddWithValue("$role", role);
        cmd.Parameters.AddWithValue("$content", content); cmd.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("O"));
        long id = (long)(await cmd.ExecuteScalarAsync(ct) ?? 0L);
        await using var update = db.CreateCommand(); update.Transaction = (SqliteTransaction)transaction;
        update.CommandText = "UPDATE Conversations SET UpdatedAt=$now WHERE Id=$id";
        update.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("O")); update.Parameters.AddWithValue("$id", conversationId);
        await update.ExecuteNonQueryAsync(ct); await transaction.CommitAsync(ct); return id;
    }

    public async Task UpdateTitleAsync(long id, string title, CancellationToken ct = default)
    {
        await using var db = new SqliteConnection(ConnectionString); await db.OpenAsync(ct);
        await using var cmd = db.CreateCommand(); cmd.CommandText = "UPDATE Conversations SET Title=$title, UpdatedAt=$now WHERE Id=$id";
        cmd.Parameters.AddWithValue("$title", title); cmd.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("O")); cmd.Parameters.AddWithValue("$id", id);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task ClearConversationAsync(long id, CancellationToken ct = default)
    {
        await using var db = new SqliteConnection(ConnectionString); await db.OpenAsync(ct);
        await using var cmd = db.CreateCommand(); cmd.CommandText = "DELETE FROM Messages WHERE ConversationId=$id"; cmd.Parameters.AddWithValue("$id", id);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task DeleteConversationAsync(long id, CancellationToken ct = default)
    {
        await using var db = new SqliteConnection(ConnectionString); await db.OpenAsync(ct);
        await using var cmd = db.CreateCommand(); cmd.CommandText = "DELETE FROM Conversations WHERE Id=$id"; cmd.Parameters.AddWithValue("$id", id);
        await cmd.ExecuteNonQueryAsync(ct);
    }
}
