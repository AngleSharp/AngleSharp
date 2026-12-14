namespace AngleSharp.Benchmarks
{
    using AngleSharp.Text;
    using BenchmarkDotNet.Attributes;
    using System;
    using System.Linq;
    using System.Text;

    /// <summary>
    /// Measures <see cref="TextEncoding.Parse"/> across typical <c>&lt;meta http-equiv="content-type"&gt;</c>
    /// values as well as long and repeated-<c>charset</c> inputs.
    /// </summary>
    [MemoryDiagnoser]
    public class TextEncodingBenchmark
    {
        private const String TypicalUnquoted = "text/html; charset=utf-8";
        private const String TypicalQuoted = "text/html; charset=\"windows-1252\"";
        private const String WithoutCharset = "text/html; version=5";

        private String _longPrefix;
        private String _repeatedCharset;

        static TextEncodingBenchmark()
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        }

        [GlobalSetup]
        public void GlobalSetup()
        {
            _longPrefix = new String('a', 10_000) + "; charset=utf-8";
            _repeatedCharset = String.Concat(Enumerable.Repeat("charset", 500)) + "; charset=utf-8";
        }

        [Benchmark]
        public Encoding ParseTypicalUnquoted() => TextEncoding.Parse(TypicalUnquoted);

        [Benchmark]
        public Encoding ParseTypicalQuoted() => TextEncoding.Parse(TypicalQuoted);

        [Benchmark]
        public Encoding ParseWithoutCharset() => TextEncoding.Parse(WithoutCharset);

        [Benchmark]
        public Encoding ParseLongPrefix10K() => TextEncoding.Parse(_longPrefix);

        [Benchmark]
        public Encoding ParseRepeatedCharset500() => TextEncoding.Parse(_repeatedCharset);
    }
}
