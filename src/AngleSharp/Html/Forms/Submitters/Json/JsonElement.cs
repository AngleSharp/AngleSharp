namespace AngleSharp.Html.Forms.Submitters.Json
{
    using AngleSharp.Text;
    using System;
    using System.Text;

    abstract class JsonElement
    {
        // JSON has no notation for a hole, only null. A single short name such as a[10000] asks for
        // 50 KB of them, so there is a limit for the whole text that ordinary forms do not get near.
        private const Int32 MaxHoles = 100_000;

        public virtual JsonElement? this[String key]
        {
            get => throw new InvalidOperationException();
            set => throw new InvalidOperationException();
        }

        /// <summary>
        /// Appends the JSON text of the element.
        /// </summary>
        /// <param name="sb">The builder to append to.</param>
        /// <param name="holes">How many holes of arrays may still be written out as null.</param>
        public abstract void WriteTo(StringBuilder sb, ref Int32 holes);

        public sealed override String ToString()
        {
            var sb = StringBuilderPool.Obtain();
            var holes = MaxHoles;
            WriteTo(sb, ref holes);
            return sb.ToPool();
        }
    }
}
