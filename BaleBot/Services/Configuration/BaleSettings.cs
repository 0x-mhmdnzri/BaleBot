using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Bale.Client;

namespace Bale.Core;

public sealed partial record BaleSettings(string Profile, string DataDirectory, string? BotToken,
    string? BusinessToken, string? SafirKey, string? StateKey, string? ProviderToken, string? WebhookSecret)
{
    public override string ToString() => $"Bale settings for profile {Profile}";

    public static BaleSettings FromEnvironment(string profile)
    {
        Validation.Check(ProfileName().IsMatch(profile), "Profile must contain only lowercase letters, digits or hyphens.");
        static string? EnvironmentValue(string variable) =>
            Environment.GetEnvironmentVariable(variable) is { Length: > 0 } value ? value : null;
        string? Read(string name) => EnvironmentValue($"BALE_{profile.Replace('-', '_').ToUpperInvariant()}_{name}")
            ?? (profile == "default" ? EnvironmentValue("BALE_" + name) : null);
        var root = EnvironmentValue("BALE_STATE_DIR") ?? Path.Combine(Environment.CurrentDirectory, ".bale");
        return new(profile, Path.Combine(Path.GetFullPath(root), profile), Read("BOT_TOKEN"),
            Read("BUSINESS_BOT_TOKEN"), Read("SAFIR_ACCESS_KEY"), Read("STATE_KEY"), Read("PAYMENT_PROVIDER_TOKEN"),
            Read("WEBHOOK_SECRET"));
    }

    public string BotDatabase
    {
        get
        {
            var bot = BaleClient.Token(BotToken).Split(':')[0];
            return Path.Combine(DataDirectory, $"bot-{bot}.sqlite");
        }
    }

    public string SafirDatabase
    {
        get
        {
            if (string.IsNullOrEmpty(SafirKey))
                throw new ConfigurationException("Configure the Safir access key for this profile.");
            var fingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(SafirKey)))[..16];
            return Path.Combine(DataDirectory, $"safir-{fingerprint}.sqlite");
        }
    }

    public BaleState OpenState(TimeProvider? time = null) =>
        new(BotDatabase, BaleState.StateKey(StateKey), time ?? TimeProvider.System);

    [GeneratedRegex(@"\A[a-z][a-z0-9-]{0,31}\z")]
    private static partial Regex ProfileName();
}
