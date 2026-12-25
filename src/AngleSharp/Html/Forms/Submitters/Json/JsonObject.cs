namespace AngleSharp.Html.Forms.Submitters.Json
{
    using AngleSharp.Text;
    using System;
    using System.Collections.Generic;
    using System.Text;

    sealed class JsonObject : JsonElement
    {
        private readonly Dictionary<String, JsonElement?> _properties = [];

        public override JsonElement? this[String key]
        {
            get
            {
                _properties.TryGetValue(key.ToString(), out var tmp);
                return tmp;
            }
            set => _properties[key] = value;
        }

        public override void WriteTo(StringBuilder sb, ref Int32 holes)
        {
            sb.Append(Symbols.CurlyBracketOpen);
            var needsComma = false;

            foreach (var property in _properties)
            {
                if (needsComma)
                {
                    sb.Append(Symbols.Comma);
                }

                // the key is the name of a form field, which may hold anything a value can
                JsonValue.AppendString(sb, property.Key);
                sb.Append(Symbols.Colon);
                property.Value!.WriteTo(sb, ref holes);
                needsComma = true;
            }

            sb.Append(Symbols.CurlyBracketClose);
        }
    }
}
