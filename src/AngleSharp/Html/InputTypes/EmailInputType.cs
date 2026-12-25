namespace AngleSharp.Html.InputTypes
{
    using AngleSharp.Html.Dom;
    using System;
    using System.Diagnostics;
    using System.Text.RegularExpressions;

    class EmailInputType : BaseInputType
    {
        #region Fields

        // A pattern may take up to the timeout of the matcher for every single address
        private static readonly TimeSpan PatternTimeout = TimeSpan.FromMilliseconds(100);

        private static readonly Regex emailPattern = new("^[a-zA-Z0-9.!#$%&'*+/=?^_`{|}~-]+@[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?(?:\\.[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?)*$", RegexOptions.Compiled);

        #endregion

        #region ctor

        public EmailInputType(IHtmlInputElement input, String name)
            : base(input, name, validate: true)
        {
        }

        #endregion

        #region Methods

        public override ValidationErrors Check(IValidityState current)
        {
            var value = Input.Value ?? String.Empty;
            var result = GetErrorsFrom(current);

            if (IsInvalidPattern(value))
            {
                result |= ValidationErrors.PatternMismatch;
            }

            if (IsInvalidEmail(Input.IsMultiple, value) && !String.IsNullOrEmpty(value))
            {
                result |= ValidationErrors.TypeMismatch | ValidationErrors.BadInput;
            }

            return result;
        }

        private Boolean IsInvalidPattern(String value)
        {
            if (!Input.IsMultiple)
            {
                return IsPatternMismatch(value);
            }

            var pattern = Input.Pattern;
            var matcher = Input.Owner?.Context.GetService<IPatternMatcher>();

            if (matcher is null || String.IsNullOrEmpty(pattern) || String.IsNullOrEmpty(value))
            {
                return false;
            }

            var elapsed = Stopwatch.StartNew();

            // HTML 4.10.5.3.6: with multiple the pattern applies to every address on its own
            foreach (var mail in value.Split(','))
            {
                if (elapsed.Elapsed > PatternTimeout)
                {
                    break;
                }
                else if (!matcher.IsMatch(pattern!, mail.Trim()))
                {
                    return true;
                }
            }

            return false;
        }

        private static Boolean IsInvalidEmail(Boolean multiple, String value)
        {
            if (multiple)
            {
                var mails = value.Split(',');

                foreach (var mail in mails)
                {
                    if (!emailPattern.IsMatch(mail.Trim()))
                    {
                        return true;
                    }
                }

                return false;
            }

            return !emailPattern.IsMatch(value.Trim());
        }

        #endregion
    }
}
