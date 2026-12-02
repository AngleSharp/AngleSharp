namespace AngleSharp.Benchmarks
{
    using AngleSharp.Dom;
    using AngleSharp.Html.Parser;
    using BenchmarkDotNet.Attributes;
    using System;
    using System.IO;

    /// <summary>
    /// Gate for the attribute map's storage: removing an attribute must stay linear in either
    /// order (#1432), without the parser, building elements or the usual attribute writes paying
    /// for it in time or allocations.
    /// </summary>
    [MemoryDiagnoser]
    public class AttributeRemovalBenchmark
    {
        // A loop long enough that the work, not the BenchmarkDotNet overhead, is what is timed.
        private const Int32 Count = 1000;

        private const Int32 ManyAttributes = 5000;

        private static readonly String[] Names = CreateNames(ManyAttributes);

        private String _page;
        private String _complexDocument;
        private HtmlParser _parser;
        private IDocument _document;
        private IElement _host;

        [GlobalSetup]
        public void GlobalSetup()
        {
            _page = File.ReadAllText("page.html");
            _complexDocument = ComplexDocument.Create();
            _parser = new HtmlParser();
            _document = _parser.ParseDocument("<!doctype html><body><div id=host class=box title=t data-a=1 data-b=2>text</div></body>");
            _host = _document.GetElementById("host");
        }

        /// <summary>
        /// A real-world page (~125 KB) with a typical number of attributes per element.
        /// </summary>
        [Benchmark]
        public IDocument ParsePage() => _parser.ParseDocument(_page);

        /// <summary>
        /// The synthetic document that exercises most of the parser, attributes included.
        /// </summary>
        [Benchmark]
        public IDocument ParseComplexDocument() => _parser.ParseDocument(_complexDocument);

        /// <summary>
        /// Builds elements with four attributes each, as script or a templating step would.
        /// </summary>
        [Benchmark]
        public Int32 CreateElementsWithAttributes()
        {
            var total = 0;

            for (var i = 0; i < Count; i++)
            {
                var element = _document.CreateElement("a");
                element.SetAttribute("href", "#");
                element.SetAttribute("class", "link");
                element.SetAttribute("title", "t");
                element.SetAttribute("data-id", "1");
                total += element.Attributes.Length;
            }

            return total;
        }

        /// <summary>
        /// Adds and removes an attribute of an element that has a few others, as normal use does.
        /// </summary>
        [Benchmark]
        public Int32 SetAndRemoveAttribute()
        {
            var host = _host;

            for (var i = 0; i < Count; i++)
            {
                host.SetAttribute("aria-hidden", "true");
                host.RemoveAttribute("aria-hidden");
            }

            return host.Attributes.Length;
        }

        /// <summary>
        /// Builds an element with five attributes and removes them all in document order.
        /// </summary>
        [Benchmark]
        public Int32 RemoveFewAttributesInOrder() => RemoveAll(5, Count, false);

        /// <summary>
        /// Builds an element with five attributes and removes them all in reverse order.
        /// </summary>
        [Benchmark]
        public Int32 RemoveFewAttributesInReverse() => RemoveAll(5, Count, true);

        /// <summary>
        /// The pathological case of #1432: many attributes removed one at a time in document order
        /// (each removal shifted all the others along).
        /// </summary>
        [Benchmark]
        public Int32 RemoveManyAttributesInOrder() => RemoveAll(ManyAttributes, 1, false);

        /// <summary>
        /// The pathological case of #1432 in reverse order (each removal scanned all the others).
        /// </summary>
        [Benchmark]
        public Int32 RemoveManyAttributesInReverse() => RemoveAll(ManyAttributes, 1, true);

        private Int32 RemoveAll(Int32 attributes, Int32 elements, Boolean reverse)
        {
            var total = 0;

            for (var e = 0; e < elements; e++)
            {
                var element = _document.CreateElement("div");

                for (var i = 0; i < attributes; i++)
                {
                    element.SetAttribute(Names[i], "v");
                }

                for (var i = 0; i < attributes; i++)
                {
                    element.RemoveAttribute(Names[reverse ? attributes - 1 - i : i]);
                }

                total += element.Attributes.Length;
            }

            return total;
        }

        private static String[] CreateNames(Int32 count)
        {
            var names = new String[count];

            for (var i = 0; i < count; i++)
            {
                names[i] = "a" + i.ToString();
            }

            return names;
        }
    }
}
