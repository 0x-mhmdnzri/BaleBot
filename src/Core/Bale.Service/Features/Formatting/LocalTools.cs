using System.Text.RegularExpressions;
using Bale.Client;

namespace Bale.Core;

public static partial class LocalTools
{
    private const string Base = "https://ble.ir/";

    public static string Link(string type, string? target, string? value, string? name = null,
        string? mode = null, bool legacyShare = false)
    {
        if (type == "share")
        {
            if (target is not null)
                _ = WebUrl(target);
            var fields = new[] { (Key: "url", Value: target), (Key: "text", Value: value) };
            return Base + (legacyShare ? "share/url" : "share") +
                (fields.Any(x => x.Value is not null) ? "?" + string.Join('&',
                    fields.Where(x => x.Value is not null).Select(x => x.Key + "=" + Uri.EscapeDataString(x.Value!))) : "");
        }
        Validation.Check(!string.IsNullOrEmpty(target), "A target is required.");
        if (type == "invite")
        {
            Validation.Check(target is not ("." or "..") && !target!.Contains("://", StringComparison.Ordinal),
                "Supply an invite token from Bale.");
            return Base + "join/" + Uri.EscapeDataString(target!);
        }
        if (type == "message")
        {
            var uri = WebUrl(target!);
            Validation.Check(uri.Scheme == "https" && uri.Host == "ble.ir" && uri.IsDefaultPort &&
                uri.Query.Length == 0 && uri.Fragment.Length == 0 && MessagePath().IsMatch(uri.AbsolutePath),
                "Supply the copied Bale message link.");
            return uri.AbsoluteUri;
        }
        Validation.Check(Name().IsMatch(target!), "Use a public Bale username without @.");
        var path = Base + target;
        return type switch
        {
            "chat" => path,
            "start" => path + "?start=" + Uri.EscapeDataString(value ?? ""),
            "miniapp" => MiniAppLink(path, value, name, mode),
            _ => throw new ValidationException("Unknown link type.")
        };
    }

    private static string MiniAppLink(string path, string? value, string? name, string? mode)
    {
        Validation.Check(mode is null or "fullscreen" or "compact", "Unsupported Mini App display mode.");
        if (name is not null)
        {
            Validation.Check(Name().IsMatch(name) && mode is null, "Named Mini Apps use a short name and no mode.");
            path += "/" + name;
        }
        var query = "?startapp" + (value is not null || mode is not null ? "=" + Uri.EscapeDataString(value ?? "") : "");
        return path + query + (mode is null ? "" : "&mode=" + mode);
    }

    public static string Format(string style, string value, string? target = null)
    {
        const string fence = "```";
        var text = Literal(value);
        return style switch
        {
            "plain" => text,
            "trusted" => value,
            "bold" => "*" + text + "*",
            "italic" => "_" + text + "_",
            "link" => $"[{text}]({WebUrl(target ?? "").AbsoluteUri.Replace("(", "%28").Replace(")", "%29")})",
            "code" when !value.Contains(fence, StringComparison.Ordinal) => fence + "\n" + value + "\n" + fence,
            "short" when target is not null && !target.Contains(fence, StringComparison.Ordinal) => $"{fence}[{text}]{target}{fence}",
            "mention" when Name().IsMatch(value) => "@" + value,
            "hashtag" when Hashtag().IsMatch(value) => "#" + value,
            "command" when Name().IsMatch(value) => "/" + value,
            "task" => "- [ ] " + text,
            "done" => "- [x] " + text,
            "uid" when long.TryParse(target, out var id) && id > 0 => $"[{text}](uid:{id})",
            "send" when target is not null && SendValue().IsMatch(target) => $"[{text}](send:{target})",
            _ => throw new ValidationException("Format or argument is unsupported.")
        };
    }

    private static string Literal(string value) =>
        string.Concat(value.Select(c => c switch
        {
            '*' => "＊", '_' => "＿", '`' => "｀", '[' => "［", ']' => "］", '(' => "（", ')' => "）",
            '@' => "＠", '#' => "＃", '/' => "／", '\r' or '\n' => " ", _ => c.ToString()
        }));

    private static Uri WebUrl(string value)
    {
        Validation.Check(Uri.TryCreate(value, UriKind.Absolute, out var url) &&
            url.Scheme is "http" or "https" && url.UserInfo.Length == 0, "Expected an HTTP or HTTPS URL.");
        return url!;
    }

    [GeneratedRegex(@"\A[A-Za-z0-9_]+\z")]
    private static partial Regex Name();
    [GeneratedRegex(@"\A[\p{L}\p{M}\p{N}_]+\z")]
    private static partial Regex Hashtag();
    [GeneratedRegex(@"\A[^()\r\n]+\z")]
    private static partial Regex SendValue();
    [GeneratedRegex(@"\A/(?:[A-Za-z0-9_]+|post/-?\d+)/\d+/\d+\z")]
    private static partial Regex MessagePath();
}
