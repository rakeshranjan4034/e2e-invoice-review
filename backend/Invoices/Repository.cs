using Microsoft.Data.Sqlite;

sealed class Repository
{
    readonly string connectionString;

    public Repository(Config config)
    {
        Directory.CreateDirectory(config.Data);
        connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(config.Data, "reviews.sqlite")
        }.ToString();
        using var db = Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS documents (
                seq INTEGER PRIMARY KEY, id TEXT UNIQUE NOT NULL,
                payload TEXT NOT NULL, original BLOB NOT NULL
            )
            """;
        cmd.ExecuteNonQuery();
    }

    SqliteConnection Open()
    {
        var db = new SqliteConnection(connectionString);
        db.Open();
        return db;
    }

    public List<Document> List()
    {
        using var db = Open();
        return Read(db);
    }

    static List<Document> Read(SqliteConnection db, SqliteTransaction? transaction = null)
    {
        using var cmd = db.CreateCommand();
        cmd.Transaction = transaction;
        cmd.CommandText = "SELECT payload FROM documents ORDER BY seq DESC";
        using var rows = cmd.ExecuteReader();
        List<Document> documents = [];
        while (rows.Read()) documents.Add(JsonSerializer.Deserialize<Document>(rows.GetString(0))!);
        return documents;
    }

    public (byte[], string) File(string id)
    {
        using var db = Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT original, json_extract(payload,'$.ContentType') FROM documents WHERE id=$id";
        cmd.Parameters.AddWithValue("$id", id);
        using var row = cmd.ExecuteReader();
        if (!row.Read()) throw new ReviewError("Document not found.", 404);
        return ((byte[])row[0], row.GetString(1));
    }

    // Serialize changes and duplicate checks together. No remote I/O inside the transaction.
    public Document? Write(string id, byte[]? original, Func<List<Document>, Document?> change)
    {
        using var db = Open();
        using var tx = db.BeginTransaction(deferred: false);
        var result = change(Read(db, tx));
        using var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        cmd.Parameters.AddWithValue("$id", id);
        if (result == null) cmd.CommandText = "DELETE FROM documents WHERE id=$id";
        else
        {
            cmd.Parameters.AddWithValue("$payload", JsonSerializer.Serialize(result));
            if (original == null)
                cmd.CommandText = "UPDATE documents SET payload=$payload WHERE id=$id";
            else
            {
                cmd.CommandText = "INSERT INTO documents(id,payload,original) VALUES($id,$payload,$original)";
                cmd.Parameters.AddWithValue("$original", original);
            }
        }
        if (cmd.ExecuteNonQuery() != 1) throw new ReviewError("Document not found.", 404);
        tx.Commit();
        return result;
    }
}
