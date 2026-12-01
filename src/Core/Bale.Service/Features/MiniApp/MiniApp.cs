using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Bale.Client;

namespace Bale.Core;

public static class MiniApp
{
    public static MiniAppIdentity Validate(string initData, string token, TimeProvider time,
        TimeSpan maxAge, TimeSpan skew)
    {
        Validation.Check(initData.Length is > 0 and <= 16_384, "Missing or oversized Mini App initData.");
        var fields = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in initData.Split('&'))
        {
            var split = pair.IndexOf('=');
            Validation.Check(split > 0, "Invalid Mini App key-value pair.");
            var name = Decode(pair[..split]);
            var value = Decode(pair[(split + 1)..]);
            Validation.Check(name.All(c => char.IsAsciiLetterOrDigit(c) || c == '_') &&
                name.Length > 0 && !value.Contains('\n') && !value.Contains('\r') && fields.TryAdd(name, value),
                "Invalid or duplicate Mini App field.");
        }
        Validation.Check(fields.Remove("hash", out var hash) && hash is { Length: 64 } && hash.All(Uri.IsHexDigit),
            "Missing or invalid Mini App hash.");
        var secret = HMACSHA256.HashData("WebAppData"u8, Encoding.UTF8.GetBytes(token));
        var check = string.Join('\n', fields.Select(field => field.Key + "=" + field.Value));
        var expected = HMACSHA256.HashData(secret, Encoding.UTF8.GetBytes(check));
        Validation.Check(CryptographicOperations.FixedTimeEquals(expected, Convert.FromHexString(hash!)),
            "Mini App signature is invalid.");

        var now = time.GetUtcNow().ToUnixTimeSeconds();
        Validation.Check(long.TryParse(fields.GetValueOrDefault("auth_date"), NumberStyles.None,
            CultureInfo.InvariantCulture, out var stamp) &&
            stamp >= now - maxAge.TotalSeconds && stamp <= now + skew.TotalSeconds,
            "Mini App authentication timestamp is outside the allowed window.");
        try
        {
            var user = JsonSerializer.Deserialize<MiniAppUser>(fields.GetValueOrDefault("user") ?? "null", BaleClient.Json);
            Validation.Check(user is { Id: > 0, FirstName: not null }, "Mini App user is missing.");
            return new(user!, stamp, fields.GetValueOrDefault("query_id"), Convert.ToHexString(expected),
                fields.GetValueOrDefault("start_param"));
        }
        catch (JsonException)
        {
            throw new ValidationException("Mini App user has an invalid shape.");
        }
    }

    private static string Decode(string encoded)
    {
        for (var index = 0; index < encoded.Length; index++)
        {
            if (encoded[index] != '%')
                continue;
            Validation.Check(index + 2 < encoded.Length && Uri.IsHexDigit(encoded[index + 1]) &&
                Uri.IsHexDigit(encoded[index + 2]), "Invalid Mini App percent encoding.");
            index += 2;
        }
        var decoded = WebUtility.UrlDecode(encoded);
        Validation.Check(!decoded.Contains('\ufffd') && !decoded.Contains('\0'), "Invalid Mini App encoding.");
        return decoded;
    }
}
