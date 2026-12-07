using Bale.Client;

namespace Bale.Core;

public sealed class SafirLedger(string path) : ISafirLedger
{
    public string? Reserve(string requestId, string digest)
    {
        using var db = new Sqlite(path);
        db.Execute("CREATE TABLE IF NOT EXISTS safir_requests (id TEXT PRIMARY KEY, digest TEXT NOT NULL)");
        db.Execute("CREATE TABLE IF NOT EXISTS safir_receipts (id TEXT PRIMARY KEY, message_id TEXT NOT NULL)");
        return db.Transaction(() =>
        {
            db.Execute("INSERT OR IGNORE INTO safir_requests VALUES (?,?)", requestId, digest);
            var prior = db.Query("SELECT digest FROM safir_requests WHERE id = ?", row => row.Text(0), requestId).Single();
            Validation.Check(prior == digest, "This Safir request_id was reserved for a different request.");
            return db.Query("SELECT message_id FROM safir_receipts WHERE id=?", row => row.Text(0), requestId).SingleOrDefault();
        });
    }

    public void Complete(string requestId, string messageId)
    {
        using var db = new Sqlite(path);
        db.Execute("INSERT OR IGNORE INTO safir_receipts VALUES (?,?)", requestId, messageId);
    }
}
