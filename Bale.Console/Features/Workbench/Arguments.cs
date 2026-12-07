using System.Text;
using Bale.Client;

namespace Bale.Cli;

internal sealed class Arguments
{
    private static readonly HashSet<string> Flags =
    ["dry-run", "json", "live", "confirm", "help", "legacy-share", "raw"];
    private readonly Dictionary<string, List<string>> options = new(StringComparer.Ordinal);
    internal List<string> Words { get; } = [];

    internal Arguments(IReadOnlyList<string> args)
    {
        for (var index = 0; index < args.Count; index++)
        {
            var arg = args[index];
            if (!arg.StartsWith("--", StringComparison.Ordinal))
            {
                Words.Add(arg);
                continue;
            }
            var pair = arg[2..].Split('=', 2);
            var key = pair[0];
            Validation.Check(key.Length > 0, "Empty option name.");
            var isFlag = Flags.Contains(key);
            if (!options.TryGetValue(key, out var values))
                options.Add(key, values = []);
            Validation.Check(key == "file" || values.Count == 0, "Duplicate option.");
            Validation.Check(!isFlag || pair.Length == 1, "Flags take no value.");
            if (isFlag)
                values.Add("true");
            else if (pair.Length == 2)
                values.Add(pair[1]);
            else
            {
                Validation.Check(index + 1 < args.Count && !args[index + 1].StartsWith("--", StringComparison.Ordinal),
                    $"A value is required for --{key}.");
                values.Add(args[++index]);
            }
        }
    }

    internal bool Flag(string name) => Take(name) is not null;
    internal string? Take(string name) => options.Remove(name, out var values) ? values.Single() : null;
    internal string Need(string name) => Take(name) ?? throw new ValidationException($"Supply --{name}.");
    internal IReadOnlyList<string> Many(string name) => options.Remove(name, out var values) ? values : [];
    internal void Complete() => Validation.Check(options.Count == 0, "An option is unsupported for this command.");

    internal static string[] Tokenize(string line)
    {
        var result = new List<string>();
        var token = new StringBuilder();
        var quote = '\0';
        var started = false;
        foreach (var character in line)
        {
            if (character == quote)
            {
                quote = '\0';
                continue;
            }
            if (quote == '\0' && char.IsWhiteSpace(character))
            {
                if (started)
                    result.Add(token.ToString());
                token.Clear();
                started = false;
                continue;
            }
            started = true;
            if (quote == '\0' && character is '"' or '\'')
                quote = character;
            else
                token.Append(character);
        }
        Validation.Check(quote == '\0', "Unclosed quoted argument.");
        if (started)
            result.Add(token.ToString());
        return result.ToArray();
    }
}
