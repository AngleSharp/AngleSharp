namespace AngleSharp.Html.Forms.Submitters
{
    using AngleSharp.Io.Dom;
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Text;

    sealed class MultipartFormDataSetVisitor : IFormSubmitter
    {
        #region Fields

        private static readonly String DashDash = "--";

        private readonly IHtmlEncoder _htmlEncoder;
        private readonly Encoding _encoding;
        private readonly List<Action<StreamWriter>> _writers;
        private readonly String _boundary;

        #endregion

        #region ctor

        public MultipartFormDataSetVisitor(IHtmlEncoder htmlEncoder, Encoding encoding, String boundary)
        {
            _htmlEncoder = htmlEncoder;
            _encoding = encoding;
            _writers = [];
            _boundary = boundary;
        }

        #endregion

        #region Methods

        public void Text(FormDataSetEntry entry, String value)
        {
            if (entry.HasName && value != null)
            {
                _writers.Add(stream =>
                {
                    stream.WriteLine("Content-Disposition: form-data; name=\"{0}\"", EscapeHeaderParam(_htmlEncoder.Encode(entry.Name, _encoding)));
                    stream.WriteLine();
                    stream.WriteLine(_htmlEncoder.Encode(value, _encoding));
                });
            }
        }

        public void File(FormDataSetEntry entry, String fileName, String contentType, IFile content)
        {
            if (entry.HasName)
            {
                _writers.Add(stream =>
                {
                    var hasContent = content != null && content?.Name != null && content.Type != null && content.Body != null;

                    stream.WriteLine("Content-Disposition: form-data; name=\"{0}\"; filename=\"{1}\"",
                        EscapeHeaderParam(_htmlEncoder.Encode(entry.Name, _encoding)), EscapeHeaderParam(_htmlEncoder.Encode(fileName, _encoding)));
                    stream.WriteLine("Content-Type: {0}", SanitizeHeaderValue(contentType));
                    stream.WriteLine();

                    if (hasContent)
                    {
                        stream.Flush();
                        content!.Body!.CopyTo(stream.BaseStream);
                    }

                    stream.WriteLine();
                });
            }
        }

        private static String EscapeHeaderParam(String? value)
        {
            if (String.IsNullOrEmpty(value))
            {
                return String.Empty;
            }

            if (value!.IndexOfAny(['"', '\r', '\n']) < 0)
            {
                return value;
            }

            return value
                .Replace("\r", "%0D")
                .Replace("\n", "%0A")
                .Replace("\"", "%22");
        }

        private static String SanitizeHeaderValue(String? value)
        {
            if (String.IsNullOrEmpty(value))
            {
                return String.Empty;
            }

            if (value!.IndexOfAny(['\r', '\n']) < 0)
            {
                return value;
            }

            return value.Replace("\r", String.Empty).Replace("\n", String.Empty);
        }

        public void Serialize(StreamWriter stream)
        {
            stream.NewLine = "\r\n";    // multipart/form-data linefeed must be CRLF

            foreach (var writer in _writers)
            {
                stream.Write(DashDash);
                stream.WriteLine(_boundary);
                writer(stream);
            }

            stream.Write(DashDash);
            stream.Write(_boundary);
            stream.Write(DashDash);
        }

        #endregion
    }
}
