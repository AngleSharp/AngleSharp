namespace AngleSharp.Html.Forms.Submitters.Json
{
    using AngleSharp.Text;
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Text;

    /// <summary>
    /// A sparse array: only the elements that were set take up memory, in the order of their index.
    /// </summary>
    sealed class JsonArray : JsonElement, IEnumerable<KeyValuePair<Int32, JsonElement>>
    {
        private readonly SortedDictionary<Int32, JsonElement> _elements = [];

        public Int32 Length { get; private set; }

        public void Add(JsonElement element) => this[Length] = element;

        public JsonElement? this[Int32 key]
        {
            get => _elements.TryGetValue(key, out var element) ? element : null;
            set
            {
                _elements[key] = value!;
                Length = Math.Max(Length, key + 1);
            }
        }

        public override void WriteTo(StringBuilder sb, ref Int32 holes)
        {
            var missing = Length - _elements.Count;

            // Too many holes: name the elements by their index instead, like for an index that
            // is too large for an array
            var asObject = missing > holes;

            if (!asObject)
            {
                holes -= missing;
            }

            sb.Append(asObject ? Symbols.CurlyBracketOpen : Symbols.SquareBracketOpen);
            var next = 0;

            foreach (var element in _elements)
            {
                if (next > 0)
                {
                    sb.Append(Symbols.Comma);
                }

                if (asObject)
                {
                    JsonValue.AppendString(sb, element.Key.ToString(CultureInfo.InvariantCulture));
                    sb.Append(Symbols.Colon);
                    next = 1;
                }
                else
                {
                    for (; next < element.Key; next++)
                    {
                        sb.Append("null,");
                    }

                    next++;
                }

                element.Value.WriteTo(sb, ref holes);
            }

            sb.Append(asObject ? Symbols.CurlyBracketClose : Symbols.SquareBracketClose);
        }

        public IEnumerator<KeyValuePair<Int32, JsonElement>> GetEnumerator() => _elements.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
