namespace AndreasReitberger.Shared.Core.Licensing.Envato
{
    /// <summary>
    /// Reads numbers as <c>string</c>, because Envato returns some values (such as the id of an item) as number.
    /// </summary>
    internal sealed class NumberToStringConverter : JsonConverter<string>
    {
        public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.Number) return reader.GetString();
            using JsonDocument number = JsonDocument.ParseValue(ref reader);
            return number.RootElement.GetRawText();
        }

        public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options) => writer.WriteStringValue(value);
    }
}
