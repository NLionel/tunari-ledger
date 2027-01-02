using System.Reflection;
using System.Text.Json;
using TunariLedger.Api.Http;
using Xunit;

namespace TunariLedger.UnitTests;

public sealed class ErrorCodeTests
{
    [Fact]
    public void Every_error_code_has_a_text_in_en_json_and_no_text_is_left_over()
    {
        var codes = typeof(ErrorCodes)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Select(field => (string)field.GetRawConstantValue()!)
            .Order(StringComparer.Ordinal);

        using var translations = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "en.json")));
        var texts = Flatten(translations.RootElement.GetProperty("errors"), "").ToList();

        Assert.Equal(codes, texts.Select(text => text.Key).Order(StringComparer.Ordinal));
        Assert.All(texts, text => Assert.False(string.IsNullOrWhiteSpace(text.Value), text.Key));
    }

    private static IEnumerable<KeyValuePair<string, string?>> Flatten(JsonElement element, string key) =>
        element.ValueKind == JsonValueKind.Object
            ? element.EnumerateObject().SelectMany(
                property => Flatten(property.Value, key.Length == 0 ? property.Name : $"{key}.{property.Name}"))
            : [new(key, element.GetString())];
}
