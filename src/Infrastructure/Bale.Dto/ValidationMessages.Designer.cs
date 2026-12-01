using System.Globalization;
using System.Resources;

namespace Bale.Dto;

public static class ValidationMessages
{
    private static readonly ResourceManager Manager = new(typeof(ValidationMessages));

    public static string Required => Get(nameof(Required));
    public static string Email => Get(nameof(Email));
    public static string Length => Get(nameof(Length));
    public static string Field_Email => Get(nameof(Field_Email));
    public static string Range => Get(nameof(Range));

    public static string DataTablesDraw => Get(nameof(DataTablesDraw));
    public static string DataTablesStart => Get(nameof(DataTablesStart));
    public static string DataTablesLength => Get(nameof(DataTablesLength));

    private static string Get(string key) => Manager.GetString(key, CultureInfo.CurrentUICulture)
        ?? throw new InvalidOperationException(key);
}
