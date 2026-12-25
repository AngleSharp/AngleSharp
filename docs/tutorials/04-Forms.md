---
title: "Forms"
section: "AngleSharp.Core"
---
# Form Submission by Example

## Standard Forms

One of the most needed functionalities of a dynamic DOM is the possibility to submit forms. Submitting a form with AngleSharp can be as simple as:

```cs
IBrowsingContext context = BrowsingContext.New(Configuration.Default.WithDefaultLoader());
IDocument queryDocument = await context.OpenAsync("https://google.com");
IHtmlFormElement form = queryDocument.QuerySelector<IHtmlFormElement>("form");
IDocument resultDocument = await form.SubmitAsync(new { q = "anglesharp" });
// e.g., resultDocument.QuerySelectorAll<IHtmlAnchorElement>("#ires .g h3.r a").Select(m => m.Href).Dump();
```

The shown example uses a special overload of the `SubmitAsync` method of an `IHtmlFormElement`, which allows us to pass in an anonymous object that consists of the names of the form fields with their desired values. Alternatively, we could have written code like

```cs
// ...
var queryInput = form.Elements["q"] as IHtmlInputElement;

if (queryInput != null)
{
    queryInput.Value = "anglesharp";
}
```

The latter version is much more verbose and requires additional checking on our side. The upside of this version is that we can also treat the error case (i.e., the expected field with the name `q` is not found or is not an `IHtmlInputElement`), which is completely ignored in the former version.

Some webpages will not handle the form submission correctly unless it is triggered from a specific control on the page. This can be done like:

``` cs
// first research how to identify the submit element on the page you're working with, then...
IHtmlInputElement submitButton = queryDocument.QuerySelection<IHtmlInputElement>("#submitbutton");
IDocument resultDocument = await form.SubmitAsync(submitButton);
```
Note that the above scenario requires setting the form values via the more verbose mechanism.

For behavior equivalent to activating a submit button, use `RequestSubmit`. It validates the form, dispatches a cancelable `SubmitEvent`, and exposes the button through `SubmitEvent.Submitter`. The no-argument `SubmitAsync()` method remains the direct submission path and does not dispatch a submit event.

``` cs
form.AddEventListener("submit", (_, ev) =>
{
    var submitter = ((SubmitEvent)ev).Submitter;
    ev.Cancel();
});
form.RequestSubmit(submitButton);
```

An important aspect of submitting forms is that we require at least a default loader. Forms usually require making an HTTP request for loading a new document (mostly using the POST verb), which yields the demand for having a requester configured upfront. Note that sometimes forms even come with stronger requirements, especially if they are properly secured. In such cases the use of `WithCookies()` to configure a cookie container could be mandatory.

The code for using a cookie container looks almost identical:

```cs
Iconfiguration config = Configuration.Default
    .WithDefaultLoader()
    .WithCookies();
IBrowsingContext context = BrowsingContext.New(config);
// ...
```

## Validating Patterns

The `pattern` attribute of an input is a regular expression that comes from the page, so it is as trustworthy as the page. It is evaluated by the `IPatternMatcher` service when the validity of the input is checked. The default one, `DefaultPatternMatcher`, uses the regular expressions of .NET and ignores patterns that are invalid, longer than 4096 characters, or take longer than 100 ms to match. As in a browser, the pattern has to match the whole value.

The limit of 100 ms applies to a single input (one second to an `email` input with `multiple`), so a page with many inputs may still take a while. If you do not need patterns to be checked, turn them off:

```cs
IConfiguration config = Configuration.Default.Without<IPatternMatcher>();
```

You can also use another regular expression engine:

```cs
class MyPatternMatcher : IPatternMatcher
{
    // true if the pattern matches the whole value, or if it cannot be evaluated
    public Boolean IsMatch(String pattern, String value) => /* ... */;
}

IConfiguration config = Configuration.Default.WithOnly<IPatternMatcher>(new MyPatternMatcher());
```

## AJAX / JavaScript Powered Forms

AngleSharp itself does not provide a JavaScript parser or engine. Some libraries exist or try to solve this problem, however, at the moment no library is mature or powerful enough to cope with JavaScript powered forms in general.

Once a form is no longer a real form, but relies on JavaScript manipulation (or just uses a bunch of input fields to form a set of data that is ultimately transferred to a server via a constructed XHR / `fetch` call) AngleSharp is essentially out of the game. At this point one may try to reverse engineer the logic of the JavaScript to perform the same steps and submit the same data. AngleSharp may assist here, but is certainly not the greatest help, if any.
