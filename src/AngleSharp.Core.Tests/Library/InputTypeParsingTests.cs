namespace AngleSharp.Core.Tests.Library
{
    using AngleSharp.Dom;
    using AngleSharp.Html.Dom;
    using NUnit.Framework;
    using System;

    /// <summary>
    /// The value and attributes of an input come from the page, so whatever they hold has to be
    /// sanitized or judged invalid rather than end in an exception.
    /// </summary>
    [TestFixture]
    public class InputTypeParsingTests
    {
        private static IHtmlInputElement Input(String type, String value, String attributes = "")
        {
            var document = $"<input type={type} value=\"{value}\" {attributes}>".ToHtmlDocument();
            return document.QuerySelector<IHtmlInputElement>("input");
        }

        [TestCase("date", "0000-01-01")]
        [TestCase("date", "99999999999-01-01")]
        [TestCase("month", "0000-01")]
        [TestCase("month", "99999999999-01")]
        [TestCase("week", "0000-W01")]
        [TestCase("week", "99999999999-W01")]
        [TestCase("week", "2020-W99999999999")]
        [TestCase("datetime-local", "0000-01-01T12:00")]
        [TestCase("datetime-local", "99999999999-01-01T12:00")]
        [TestCase("datetime-local", "2020-01-01T12:00:00.a")]
        [TestCase("datetime", "0000-01-01T12:00Z")]
        [TestCase("datetime", "99999999999-01-01T12:00Z")]
        [TestCase("datetime", "0001-01-01T00:00+12:00")]
        [TestCase("datetime", "9999-12-31T23:59-12:00")]
        [TestCase("datetime", "2020-01-01T12:00+99:99")]
        [TestCase("time", "12:00:00.a")]
        [TestCase("number", "1e500")]
        [TestCase("number", "-1e500")]
        [TestCase("range", "1e500")]
        public void IllegalValueIsSanitizedAway(String type, String value)
        {
            var input = Input(type, value);

            String result = null;
            Assert.DoesNotThrow(() => result = input.Value);
            Assert.AreEqual(type == "range" ? "50" : String.Empty, result);
            Assert.DoesNotThrow(() => _ = input.CheckValidity());
        }

        [TestCase("date", "0001-01-01")]
        [TestCase("date", "9999-12-31")]
        [TestCase("month", "0001-01")]
        [TestCase("week", "0001-W01")]
        [TestCase("time", "12:00:00.1234567890")]
        [TestCase("time", "12:00:00.5")]
        [TestCase("datetime-local", "2020-01-01T12:00:00.123456")]
        public void LegalValueIsKept(String type, String value)
        {
            var input = Input(type, value);

            Assert.AreEqual(value, input.Value);
            Assert.IsTrue(input.CheckValidity());
        }

        [Test]
        public void FractionOfASecondKeepsTheMilliseconds()
        {
            var input = Input("time", "12:00:00.1239");

            Assert.AreEqual(new DateTime(1970, 1, 1, 12, 0, 0, 123, DateTimeKind.Utc), input.ValueAsDate);
        }

        [TestCase("2020-01-01T12:00+02:30", 9, 30)]
        [TestCase("2020-01-01T12:00-02:30", 14, 30)]
        [TestCase("2020-01-01T12:00Z", 12, 0)]
        public void TimezoneOffsetIsTakenOffToGetUtc(String value, Int32 hour, Int32 minute)
        {
            var input = Input("datetime", value);

            Assert.AreEqual(new DateTime(2020, 1, 1, hour, minute, 0, DateTimeKind.Utc), input.ValueAsDate);
        }

        [TestCase("1e500", "1")]
        [TestCase("1", "1e500")]
        [TestCase("1e29", "1")]
        [TestCase("-1e29", "1")]
        [TestCase("1e300", "0.1")]
        public void StepValidationBeyondTheRangeOfADecimal(String value, String step)
        {
            var input = Input("number", value, $"step=\"{step}\" min=\"-1e300\"");

            Assert.DoesNotThrow(() => _ = input.Validity.IsStepMismatch);
            Assert.DoesNotThrow(() => _ = input.CheckValidity());
        }

        [TestCase("1e29", "1", "0", false)]
        [TestCase("1e29", "1e28", "5e27", true)]
        [TestCase("0.3", "0.1", "0", false)]
        [TestCase("0.35", "0.1", "0", true)]
        public void StepMismatchIsStillDecided(String value, String step, String min, Boolean mismatch)
        {
            var input = Input("number", value, $"step=\"{step}\" min=\"{min}\"");

            Assert.AreEqual(mismatch, input.Validity.IsStepMismatch);
        }
    }
}
