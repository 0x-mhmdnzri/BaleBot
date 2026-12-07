using System.Security.Cryptography;
using System.Diagnostics.Metrics;
using System.Text;
using System.Text.Json;
using Bale.Client;

namespace Bale.Core;

public sealed record InboxEntry(long Id, string Kind, long ReceivedAt, Update Update);
public sealed record Order(string Id, string Payload, long Amount, long Payer, string State,
    string? CheckoutId, string? InvoiceReference, long ExpiresAt);

public sealed partial class BaleState(string path, byte[] key, TimeProvider time)
{
    private static readonly Meter Meter = new("Bale.Core");
    private static readonly Counter<long> Received = Meter.CreateCounter<long>("bale.inbox.received");
    private static readonly Counter<long> Duplicates = Meter.CreateCounter<long>("bale.inbox.duplicates");
    private static readonly Histogram<long> Backlog = Meter.CreateHistogram<long>("bale.inbox.backlog", "{update}");
    public static byte[] StateKey(string? base64)
    {
        try
        {
            var bytes = Convert.FromBase64String(base64 ?? "");
            if (bytes.Length == 32)
                return bytes;
        }
        catch (FormatException) { }
        throw new ConfigurationException("BALE_STATE_KEY must be 32 random bytes encoded as Base64.");
    }

    public long Now => time.GetUtcNow().ToUnixTimeSeconds();

    public long? Offset()
    {
        using var db = Open();
        return db.Query("SELECT next_offset FROM polling WHERE id=1", row => row.Long(0)).Select(id => (long?)id).SingleOrDefault();
    }

    public int Receive(IEnumerable<Update> updates, bool polling)
    {
        var batch = updates.OrderBy(x => x.UpdateId).ToArray();
        Validation.Check(batch.All(update => update.UpdateId is >= 0 and < long.MaxValue), "Invalid update ID.");
        using var db = Open();
        var stored = db.Transaction(() =>
        {
            var count = 0;
            foreach (var update in batch)
            {
                var kind = Kind(update);
                var payload = Encrypt(JsonSerializer.Serialize(update, BaleClient.Json), $"update:{update.UpdateId}");
                var inserted = db.Execute("INSERT OR IGNORE INTO inbox (id,kind,received,body) VALUES (?,?,?,?)",
                    update.UpdateId, kind, Now, payload);
                if (inserted > 0)
                    TrackRecipient(db, update);
                count += inserted;
            }
            if (polling && batch.Length > 0)
            {
                var next = batch[^1].UpdateId + 1;
                db.Execute("INSERT OR IGNORE INTO polling VALUES (1,?)", next);
                db.Execute("UPDATE polling SET next_offset=? WHERE id=1 AND next_offset<?", next, next);
            }
            return count;
        });
        Received.Add(stored);
        Duplicates.Add(batch.Length - stored);
        return stored;
    }

    public InboxEntry? Claim()
    {
        using var db = Open();
        return db.Transaction(() =>
        {
            var row = db.Query("""
                SELECT id,kind,received,body FROM inbox WHERE state='pending' AND available<=?
                ORDER BY CASE kind WHEN 'pre_checkout' THEN 0 ELSE 1 END,id LIMIT 1
                """, row => (Id: row.Long(0), Kind: row.Text(1)!, Received: row.Long(2), Body: row.Text(3)!), Now).SingleOrDefault();
            if (row.Body is null)
                return null;
            var update = JsonSerializer.Deserialize<Update>(Decrypt(row.Body, $"update:{row.Id}"), BaleClient.Json)!;
            TrackRecipient(db, update);
            db.Execute("UPDATE inbox SET state='processing',attempts=attempts+1,available=? WHERE id=?", Now + 120, row.Id);
            return new InboxEntry(row.Id, row.Kind, row.Received, update);
        });
    }

    public void Recover()
    {
        using var db = Open();
        db.Execute("UPDATE inbox SET state='pending' WHERE state='processing' AND available<=?", Now);
    }

    public void Finish(long id, bool succeeded)
    {
        using var db = Open();
        if (succeeded)
            db.Execute("UPDATE inbox SET state='done',body=NULL WHERE id=? AND state='processing'", id);
        else
            db.Execute("""
                UPDATE inbox SET state=CASE WHEN attempts>=3 THEN 'dead' ELSE 'pending' END,available=?
                WHERE id=? AND state='processing'
                """, Now + 2, id);
    }

    public long ReplayDead()
    {
        using var db = Open();
        return db.Execute("UPDATE inbox SET state='pending',attempts=0,available=0 WHERE state='dead' AND kind<>'pre_checkout'");
    }

    public void Prune()
    {
        using var db = Open();
        db.Execute("DELETE FROM inbox WHERE state IN ('done','dead') AND received<?", Now - 7 * 86400);
        db.Execute("DELETE FROM miniapp_replays WHERE expires<?", Now);
        db.Execute("UPDATE orders SET status='expired' WHERE expires<? AND status IN ('created','issued')", Now);
        Backlog.Record(db.Query("SELECT COUNT(*) FROM inbox WHERE state IN ('pending','processing')",
            row => row.Long(0)).Single());
    }

    public Order ReserveOrder(string id, long amount, long payer)
    {
        Validation.Check(id.Length is > 0 and <= 128 && amount > 0 && payer > 0, "Invalid local order ID, amount or payer.");
        using var db = Open();
        var payload = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
        if (db.Execute("INSERT OR IGNORE INTO orders (id,payload,amount,payer,status,expires) VALUES (?,?,?,?,'created',?)",
            id, payload, amount, payer, Now + 1800) != 1)
            throw new ValidationException("Order already exists. Inspect or reconcile the original order before another issuance.");
        return LoadOrder(id)!;
    }

    public Order? LoadOrder(string id)
    {
        using var db = Open();
        return FindOrder(db, "id", id);
    }

    public void Issuance(string id, string status, string? reference = null)
    {
        using var db = Open();
        db.Execute("UPDATE orders SET status=?,invoice=? WHERE id=? AND status='created'", status,
            reference is null ? null : Encrypt(reference, $"invoice:{id}"), id);
    }

    public string? InvoiceForPayer(string id, long payer)
    {
        var order = LoadOrder(id);
        return order?.Payer == payer && order.State == "issued" && order.ExpiresAt >= Now && order.InvoiceReference is string reference
            ? Decrypt(reference, $"invoice:{id}") : null;
    }

    public bool? PrepareCheckout(PreCheckoutQuery query)
    {
        if (!GoodId(query.Id))
            return null;
        using var db = Open();
        return db.Transaction<bool?>(() =>
        {
            if (db.Execute("INSERT OR IGNORE INTO checkout_attempts VALUES (?,?)", query.Id, Now) != 1)
                return null;
            var order = FindOrder(db, "payload", query.InvoicePayload);
            if (!Matches(order, query.Currency, query.TotalAmount, query.From.Id) ||
                order!.State is not ("issued" or "created" or "unknown") || order.ExpiresAt < Now)
                return false;
            return db.Execute("UPDATE OR IGNORE orders SET status='approval_pending',checkout=? WHERE id=?",
                query.Id, order.Id) == 1;
        });
    }

    public void MarkApproved(string queryId)
    {
        using var db = Open();
        db.Execute("UPDATE orders SET status='approved' WHERE checkout=? AND status='approval_pending'", queryId);
    }

    public bool Settle(SuccessfulPayment payment, long? payer)
    {
        using var db = Open();
        return db.Transaction(() =>
        {
            var order = FindOrder(db, "payload", payment.InvoicePayload);
            if (!Matches(order, payment.Currency, payment.TotalAmount, payer) ||
                order!.CheckoutId != payment.TelegramPaymentChargeId || !GoodId(payment.ProviderPaymentChargeId))
                return false;
            return Enqueue(db, order, payment.ProviderPaymentChargeId);
        });
    }

    public bool CanDeferSettlement(SuccessfulPayment payment, long? payer)
    {
        using var db = Open();
        var order = FindOrder(db, "payload", payment.InvoicePayload);
        return Matches(order, payment.Currency, payment.TotalAmount, payer) && order!.CheckoutId is null &&
            order.State is "created" or "issued" or "unknown";
    }

    public bool Reconcile(string orderId, Client.Transaction transaction)
    {
        using var db = Open();
        return db.Transaction(() =>
        {
            var order = FindOrder(db, "id", orderId);
            if (!Matches(order, "IRR", transaction.Amount, transaction.UserId) || !GoodId(transaction.Id) ||
                transaction.Id != order!.CheckoutId)
                return false;
            if (transaction.Status == "paid")
                return Enqueue(db, order, null);
            if (transaction.Status is "failed" or "rejected")
                db.Execute("UPDATE orders SET status=? WHERE id=? AND status IN ('approval_pending','approved')",
                    transaction.Status, order.Id);
            return transaction.Status is "pending" or "failed" or "rejected";
        });
    }

    public int Fulfill()
    {
        using var db = Open();
        return db.Transaction(() =>
        {
            var ids = db.Query("SELECT order_id FROM outbox WHERE delivered=0 ORDER BY order_id LIMIT 100", row => row.Text(0)!);
            foreach (var id in ids)
            {
                db.Execute("INSERT OR IGNORE INTO entitlements VALUES (?,?)", id, Now);
                db.Execute("UPDATE orders SET status='fulfilled' WHERE id=? AND status='paid'", id);
                db.Execute("UPDATE outbox SET delivered=1 WHERE order_id=?", id);
            }
            return ids.Count;
        });
    }

    public bool UseMiniAppHash(string digest, long expires)
    {
        using var db = Open();
        return db.Execute("INSERT OR IGNORE INTO miniapp_replays VALUES (?,?)", digest, expires) == 1;
    }

    private static bool GoodId(string? value) => value is { Length: > 0 and <= 512 };
    private static bool Matches(Order? order, string currency, long amount, long? payer) =>
        order is not null && currency == "IRR" && amount == order.Amount && payer == order.Payer;

    private static Order? FindOrder(Sqlite db, string field, string value) =>
        db.Query($"SELECT id,payload,amount,payer,status,checkout,invoice,expires FROM orders WHERE {field}=?",
            row => new Order(row.Text(0)!, row.Text(1)!, row.Long(2), row.Long(3),
                row.Text(4)!, row.Text(5), row.Text(6), row.Long(7)), value).SingleOrDefault();

    private static bool Enqueue(Sqlite db, Order order, string? providerCharge)
    {
        if (order.State is "paid" or "fulfilled")
        {
            if (providerCharge is null)
                return true;
            var existing = db.Query("SELECT provider_charge FROM orders WHERE id=?", row => row.Text(0), order.Id).Single();
            return existing == providerCharge || existing is null &&
                db.Execute("UPDATE OR IGNORE orders SET provider_charge=? WHERE id=? AND provider_charge IS NULL",
                    providerCharge, order.Id) == 1;
        }
        if (order.State is not ("approval_pending" or "approved"))
            return false;
        if (db.Execute("UPDATE OR IGNORE orders SET status='paid',provider_charge=? WHERE id=?", providerCharge, order.Id) != 1)
            return false;
        db.Execute("INSERT OR IGNORE INTO outbox (order_id) VALUES (?)", order.Id);
        return true;
    }

    private Sqlite Open()
    {
        var db = new Sqlite(path);
        try
        {
            db.Execute("PRAGMA journal_mode=WAL");
            db.Execute("PRAGMA synchronous=FULL");
            db.Execute("CREATE TABLE IF NOT EXISTS polling (id INTEGER PRIMARY KEY, next_offset INTEGER NOT NULL)");
            db.Execute("""
                CREATE TABLE IF NOT EXISTS inbox (id INTEGER PRIMARY KEY, kind TEXT NOT NULL, received INTEGER NOT NULL,
                body TEXT, state TEXT NOT NULL DEFAULT 'pending', attempts INTEGER NOT NULL DEFAULT 0, available INTEGER NOT NULL DEFAULT 0)
                """);
            db.Execute("""
                CREATE TABLE IF NOT EXISTS orders (id TEXT PRIMARY KEY, payload TEXT UNIQUE NOT NULL, amount INTEGER NOT NULL,
                payer INTEGER NOT NULL, status TEXT NOT NULL, checkout TEXT UNIQUE, provider_charge TEXT UNIQUE, invoice TEXT, expires INTEGER NOT NULL)
                """);
            db.Execute("CREATE TABLE IF NOT EXISTS outbox (order_id TEXT PRIMARY KEY, delivered INTEGER NOT NULL DEFAULT 0)");
            db.Execute("CREATE TABLE IF NOT EXISTS entitlements (order_id TEXT PRIMARY KEY, created INTEGER NOT NULL)");
            db.Execute("CREATE TABLE IF NOT EXISTS checkout_attempts (id TEXT PRIMARY KEY, attempted INTEGER NOT NULL)");
            db.Execute("CREATE TABLE IF NOT EXISTS miniapp_replays (hash TEXT PRIMARY KEY, expires INTEGER NOT NULL)");
            db.Execute("""
                CREATE TABLE IF NOT EXISTS private_recipients (
                    chat_id INTEGER PRIMARY KEY, last_seen INTEGER NOT NULL, update_id INTEGER NOT NULL,
                    profile TEXT NOT NULL, phone_hint TEXT)
                """);
            return db;
        }
        catch { db.Dispose(); throw; }
    }

    private string Encrypt(string text, string context)
    {
        using var aes = new AesGcm(key, 16);
        var plain = Encoding.UTF8.GetBytes(text);
        var output = new byte[28 + plain.Length];
        RandomNumberGenerator.Fill(output.AsSpan(0, 12));
        aes.Encrypt(output.AsSpan(0, 12), plain, output.AsSpan(28), output.AsSpan(12, 16), Encoding.UTF8.GetBytes(context));
        return Convert.ToBase64String(output);
    }

    private string Decrypt(string encrypted, string context)
    {
        var input = Convert.FromBase64String(encrypted);
        var plain = new byte[input.Length - 28];
        using var aes = new AesGcm(key, 16);
        aes.Decrypt(input.AsSpan(0, 12), input.AsSpan(28), input.AsSpan(12, 16), plain, Encoding.UTF8.GetBytes(context));
        return Encoding.UTF8.GetString(plain);
    }

    public static string Kind(Update update) => update switch
    {
        { PreCheckoutQuery: not null } => "pre_checkout",
        { Message.SuccessfulPayment: not null } => "successful_payment",
        { Message.WebAppData: not null } => "web_app_data",
        { Message.Contact: not null } => "contact",
        { Message.Location: not null } => "location",
        { Message.ForumTopicCreated: not null } => "forum_topic_created",
        { Message.NewChatMembers: not null } => "new_chat_members",
        { Message.LeftChatMember: not null } => "left_chat_member",
        { Message.Invoice: not null } => "invoice",
        { Message: { Photo: not null } or { Video: not null } or { Audio: not null } or { Voice: not null } or
            { Document: not null } or { Animation: not null } or { Sticker: not null } } => "media",
        { Message: not null } => "message",
        { EditedMessage: not null } => "edited_message",
        { CallbackQuery: not null } => "callback_query",
        _ => "unknown"
    };
}
