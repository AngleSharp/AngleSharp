#nullable disable

namespace AngleSharp.Text
{
    using AngleSharp.Common;
    using System;
    using System.Buffers;
    using System.IO;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// A stream abstraction to handle encoding and more.
    /// </summary>
    public sealed class TextSource : ITextSource
    {
        // Not readonly: a stream nothing has read from yet can still be read whole, see
        // ReadStreamToEnd, and the source then goes on with its bytes.
        private WritableTextSource _writableSource;
        private IReadOnlyTextSource _readOnlyTextSource;

        private const Int32 InitialStreamBufferSize = 16384;

        /// <summary>
        /// Creates a new text source from a string. No underlying stream will
        /// be used.
        /// </summary>
        /// <param name="source">The data source.</param>
        public TextSource(String source)
        {
            _writableSource = new WritableTextSource(source);
            _readOnlyTextSource = _writableSource;
        }

        /// <summary>
        /// Creates a new text source from a stream. The underlying stream is
        /// used as an unknown data source.
        /// </summary>
        /// <param name="baseStream">
        /// The underlying stream as data source.
        /// </param>
        /// <param name="encoding">
        /// The initial encoding. Otherwise UTF-8.
        /// </param>
        public TextSource(Stream baseStream, Encoding encoding = null)
            : this(baseStream, encoding, StreamTextSourceMode.Accumulating, encodingIsCertain: false)
        {
        }

        internal TextSource(
            Stream baseStream,
            Encoding encoding,
            StreamTextSourceMode sourceMode,
            Boolean encodingIsCertain)
        {
            if (sourceMode == StreamTextSourceMode.Accumulating)
            {
                _writableSource = new WritableTextSource(baseStream, encoding, encodingIsCertain);
                _readOnlyTextSource = _writableSource;
            }
            else if (sourceMode == StreamTextSourceMode.Bounded)
            {
                _writableSource = null;
                _readOnlyTextSource = new StreamingTextSource(
                    baseStream,
                    encoding,
                    allowEncodingRestart: !encodingIsCertain);
            }
            else
            {
                throw new ArgumentOutOfRangeException(nameof(sourceMode));
            }
        }

        /// <summary>
        /// Creates a new immutable text source from a <see cref="ReadOnlyMemoryTextSource"/>. No underlying stream will be used
        /// </summary>
        public TextSource(ReadOnlyMemoryTextSource source)
        {
            _writableSource = null;
            _readOnlyTextSource = source;
        }

        /// <summary>
        /// Creates a new immutable text source from a <see cref="ReadOnlyByteTextSource"/>.
        /// No underlying stream will be used.
        /// </summary>
        /// <param name="source">The byte-backed source.</param>
        public TextSource(ReadOnlyByteTextSource source)
        {
            _writableSource = null;
            _readOnlyTextSource = source;
        }

        /// <summary>
        /// Creates a new immutable text source from a <see cref="CharArrayTextSource"/>. No underlying stream will be used
        /// </summary>
        public TextSource(CharArrayTextSource source)
        {
            _writableSource = null;
            _readOnlyTextSource = source;
        }

        /// <summary>
        /// Creates a new immutable text source from a <see cref="StringTextSource"/>. No underlying stream will be used
        /// </summary>
        public TextSource(StringTextSource source)
        {
            _writableSource = null;
            _readOnlyTextSource = source;
        }

        /// <summary>
        /// Gets the full text buffer.
        /// </summary>
        public String Text => _readOnlyTextSource.Text;

        /// <summary>
        /// Gets the length of the text buffer.
        /// </summary>
        public Int32 Length => _readOnlyTextSource.Length;

        /// <summary>
        /// Gets or sets the encoding to use.
        /// </summary>
        public Encoding CurrentEncoding
        {
            get => _readOnlyTextSource.CurrentEncoding;
            set => _readOnlyTextSource.CurrentEncoding = value;
        }

        /// <summary>
        /// Gets or sets the current index of the insertation and read point.
        /// </summary>
        public Int32 Index
        {
            get => _readOnlyTextSource.Index;
            set => _readOnlyTextSource.Index = value;
        }

        /// <summary>
        /// Gets the character at the given position in the text buffer.
        /// </summary>
        /// <param name="index">The index of the character.</param>
        /// <returns>The character.</returns>
        public Char this[Int32 index] => _readOnlyTextSource[index];

        /// <summary>
        /// Reads the next character from the buffer or underlying stream, if
        /// any.
        /// </summary>
        /// <returns>The next character.</returns>
        public Char ReadCharacter() => _readOnlyTextSource.ReadCharacter();

        /// <summary>
        /// Reads the upcoming numbers of characters from the buffer or
        /// underlying stream, if any.
        /// </summary>
        /// <param name="characters">The number of characters to read.</param>
        /// <returns>The string with the next characters.</returns>
        public String ReadCharacters(Int32 characters) => _readOnlyTextSource.ReadCharacters(characters);

        /// <inheritdoc/>
        /// <remarks>
        /// Copies results from pooled byte and streaming sources so they remain valid after
        /// further reads, encoding changes, or disposal. Other sources retain their existing
        /// memory ownership requirements.
        /// </remarks>
        public StringOrMemory ReadMemory(Int32 characters)
        {
            var content = _readOnlyTextSource.ReadMemory(characters);

            return _readOnlyTextSource is ReadOnlyByteTextSource or StreamingTextSource
                ? new StringOrMemory(content.ToString())
                : content;
        }

        /// <summary>
        /// Prefetches the number of bytes by expanding the internal buffer.
        /// </summary>
        /// <param name="length">The number of bytes to prefetch.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The awaitable task.</returns>
        public Task PrefetchAsync(Int32 length, CancellationToken cancellationToken) => _readOnlyTextSource.PrefetchAsync(length, cancellationToken);

        /// <summary>
        /// Prefetches the whole stream by expanding the internal buffer.
        /// </summary>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The awaitable task.</returns>
        public Task PrefetchAllAsync(CancellationToken cancellationToken) => _readOnlyTextSource.PrefetchAllAsync(cancellationToken);

        /// <summary>
        /// Gets the content length, if known.
        /// </summary>
        /// <param name="length">Found length if known</param>
        /// <returns>True if length is available</returns>
        public Boolean TryGetContentLength(out Int32 length) => _readOnlyTextSource.TryGetContentLength(out length);

        /// <summary>
        /// Inserts the given content at the current insertation mark. Moves the
        /// insertation mark.
        /// </summary>
        /// <param name="content">The content to insert.</param>
        public void InsertText(String content)
        {
            if (_writableSource is null)
            {
                throw new InvalidOperationException("Cannot insert text into a read-only text source.");
            }

            _writableSource.InsertText(content);
        }

        /// <summary>
        /// Disposes the text source by freeing the underlying stream, if any.
        /// </summary>
        public void Dispose() => _readOnlyTextSource.Dispose();

        /// <summary>
        /// Reads a stream nothing has read from yet to its end, and goes on with the bytes in
        /// one block, which a tokenizer reads in bulk like a string - a stream is otherwise read
        /// and copied in small parts. Only for a parse that nothing writes into (no scripting,
        /// so no document.write), as the source is read-only afterwards.
        /// </summary>
        internal void ReadStreamToEnd()
        {
            if (_writableSource?.UnreadStream is { } stream)
            {
                var buffer = ArrayPool<Byte>.Shared.Rent(GetInitialSize(stream));
                var length = 0;

                try
                {
                    while (true)
                    {
                        if (length == buffer.Length)
                        {
                            buffer = Grow(buffer, length);
                        }

                        var read = stream.Read(buffer, length, buffer.Length - length);

                        if (read == 0)
                        {
                            break;
                        }

                        length += read;
                    }
                }
                catch
                {
                    ArrayPool<Byte>.Shared.Return(buffer);
                    throw;
                }

                ContinueWithBytes(buffer, length);
            }
        }

        /// <summary>
        /// Reads a stream nothing has read from yet to its end, see <see cref="ReadStreamToEnd"/>.
        /// </summary>
        internal async Task ReadStreamToEndAsync(CancellationToken cancellationToken)
        {
            if (_writableSource?.UnreadStream is { } stream)
            {
                var buffer = ArrayPool<Byte>.Shared.Rent(GetInitialSize(stream));
                var length = 0;

                try
                {
                    while (true)
                    {
                        if (length == buffer.Length)
                        {
                            buffer = Grow(buffer, length);
                        }

                        var read = await stream.ReadAsync(buffer, length, buffer.Length - length, cancellationToken).ConfigureAwait(false);

                        if (read == 0)
                        {
                            break;
                        }

                        length += read;
                    }
                }
                catch
                {
                    ArrayPool<Byte>.Shared.Return(buffer);
                    throw;
                }

                ContinueWithBytes(buffer, length);
            }
        }

        /// <summary>
        /// Returns the bytes <see cref="ReadStreamToEnd"/> read to their pool, once the parse is
        /// over and no encoding declaration can come any more.
        /// </summary>
        internal void ReleaseStreamBytes() => (_readOnlyTextSource as ReadOnlyByteTextSource)?.ReleaseBytes();

        private void ContinueWithBytes(Byte[] buffer, Int32 length)
        {
            ReadOnlyByteTextSource source;

            try
            {
                source = new ReadOnlyByteTextSource(
                    buffer,
                    length,
                    _writableSource.CurrentEncoding,
                    _writableSource.IsEncodingCertain,
                    _writableSource.DetectsByteOrderMark);
            }
            catch
            {
                ArrayPool<Byte>.Shared.Return(buffer);
                throw;
            }

            // Gives back its builder; the stream belongs to the caller, as before
            _writableSource.Dispose();
            _writableSource = null;
            _readOnlyTextSource = source;
        }

        // A seekable stream says how much is left; one more byte lets the last read see the end
        // without growing the buffer.
        private static Int32 GetInitialSize(Stream stream)
        {
            if (stream.CanSeek)
            {
                var remaining = stream.Length - stream.Position;

                if (remaining >= 0 && remaining < Int32.MaxValue)
                {
                    return (Int32)remaining + 1;
                }
            }

            return InitialStreamBufferSize;
        }

        private static Byte[] Grow(Byte[] buffer, Int32 length)
        {
            var larger = ArrayPool<Byte>.Shared.Rent(checked(buffer.Length * 2));
            Array.Copy(buffer, larger, length);
            ArrayPool<Byte>.Shared.Return(buffer);
            return larger;
        }

        /// <summary>
        /// Gets underlying text source.
        /// </summary>
        /// <remarks>
        /// Intended for parsers and other consumers that manage the source's lifetime directly.
        /// Reading memory from this source bypasses the copies made by <see cref="ReadMemory"/>
        /// for pooled sources; the returned memory may be borrowed and must not be retained.
        /// </remarks>
        /// <returns></returns>
        public IReadOnlyTextSource GetUnderlyingTextSource() => _readOnlyTextSource;
    }
}
