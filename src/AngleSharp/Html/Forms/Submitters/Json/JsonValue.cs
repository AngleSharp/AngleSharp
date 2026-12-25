namespace AngleSharp.Html.Forms.Submitters.Json
{
    using AngleSharp.Text;
    using System;
    using System.Globalization;
    using System.Text;

    sealed class JsonValue : JsonElement
    {
        private readonly String _value;

        public JsonValue(String value)
        {
            var sb = StringBuilderPool.Obtain();
            AppendString(sb, value);
            _value = sb.ToPool();
        }

        public JsonValue(Double value)
        {
            _value = value.ToString(CultureInfo.InvariantCulture);
        }

        public JsonValue(Boolean value)
        {
            _value = value ? "true" : "false";
        }

        public override void WriteTo(StringBuilder sb, ref Int32 holes) => sb.Append(_value);

        /// <summary>
        /// Appends the given text as a JSON string (RFC 8259, 7). The CSS escapes used before
        /// are no JSON: "\7b " for a curly bracket, an exception for a NUL character.
        /// </summary>
        internal static void AppendString(StringBuilder sb, String? value)
        {
            sb.Append(Symbols.DoubleQuote);

            if (value is not null)
            {
                foreach (var character in value)
                {
                    switch (character)
                    {
                        case Symbols.DoubleQuote:
                            sb.Append("\\\"");
                            break;
                        case Symbols.ReverseSolidus:
                            sb.Append("\\\\");
                            break;
                        case Symbols.LineFeed:
                            sb.Append("\\n");
                            break;
                        case Symbols.CarriageReturn:
                            sb.Append("\\r");
                            break;
                        case Symbols.Tab:
                            sb.Append("\\t");
                            break;
                        default:
                            if (character < 0x20)
                            {
                                sb.Append("\\u").Append(((Int32)character).ToString("x4", CultureInfo.InvariantCulture));
                            }
                            else
                            {
                                sb.Append(character);
                            }

                            break;
                    }
                }
            }

            sb.Append(Symbols.DoubleQuote);
        }
    }
}
