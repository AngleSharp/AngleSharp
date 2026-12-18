namespace AngleSharp.Core.Tests.Urls
{
    using AngleSharp.Dom;
    using NUnit.Framework;
    using System;

    [TestFixture]
    public class UrlTests
    {
        [Test]
        public void UrlWithHttpAsResourceIsARelativeUrl()
        {
            var address = "http";
            var result = new Url(address);
            Assert.That(result.IsInvalid, Is.False);
            Assert.That(result.Href, Is.EqualTo("http"));
            Assert.That(result.IsRelative, Is.True);
        }

        [Test]
        public void UrlWithHttpAndColonIsAValidUrl()
        {
            var address = "http:";
            var result = new Url(address);
            Assert.That(result.IsInvalid, Is.False);
            Assert.That(result.Href, Is.EqualTo("http:///"));
            Assert.That(String.IsNullOrEmpty(result.Path), Is.True);
            Assert.That(String.IsNullOrEmpty(result.Query), Is.True);
        }

        [Test]
        public void UrlWithSchemeOnlyIsAnInvalidUrl()
        {
            var address = "http://";
            var result = new Url(address);
            Assert.That(result.IsInvalid, Is.True);
            Assert.That(result.Href, Is.EqualTo("http:///"));
            Assert.That(String.IsNullOrEmpty(result.Path), Is.True);
            Assert.That(String.IsNullOrEmpty(result.Query), Is.True);
        }

        [Test]
        public void ValidityOfValidGoogleHostnameAddress()
        {
            var address = "http://www.google.de";
            var result = new Url(address);
            Assert.IsFalse(result.IsInvalid);
        }

        [Test]
        public void ValidityOfValidGoogleHostnameAndPathEmptyAddress()
        {
            var address = "http://www.google.de/";
            var result = new Url(address);
            Assert.IsFalse(result.IsInvalid);
        }

        [Test]
        public void ValidityOfValidGoogleHostnameAndPathAddress()
        {
            var address = "http://www.google.de/some-path";
            var result = new Url(address);
            Assert.IsFalse(result.IsInvalid);
        }

        [Test]
        public void ValidityOfValidGoogleHostnameAndPathAndFragmentEmptyAddress()
        {
            var address = "http://www.google.de/some-path#";
            var result = new Url(address);
            Assert.IsFalse(result.IsInvalid);
        }

        [Test]
        public void ValidityOfValidGoogleHostnameAndPathAndQueryAndFragmentAddress()
        {
            var address = "http://www.google.de/some-path?a=b#header";
            var result = new Url(address);
            Assert.IsFalse(result.IsInvalid);
        }

        [Test]
        public void ValidityOfInvalidFragmentEmptyHostnameAddress()
        {
            var address = "http://#foo";
            var result = new Url(address);
            Assert.IsTrue(result.IsInvalid);
        }

        [Test]
        public void OriginOfGitHubAddressShouldBeGitHubCom()
        {
            var address = "https://github.com/FlorianRappl/AngleSharp";
            var result = new Url(address);
            Assert.IsFalse(result.IsInvalid);
            Assert.AreEqual("https://github.com", result.Origin);
        }

        [Test]
        public void UrlWithSpecialCharacterDash()
        {
            var address = "http://example-domain.com/image.jpg";
            var result = new Url(address);
            Assert.IsFalse(result.IsInvalid);
            Assert.AreEqual(address, result.Href);
            Assert.AreEqual("example-domain.com", result.HostName);
        }

        [Test]
        public void UrlQueryWithEmDashCharacter()
        {
            var address = "http://test/?hi—there";
            var result = new Url(address);
            Assert.IsFalse(result.IsInvalid);
            Assert.AreEqual("http://test/?hi%E2%80%94there", result.Href);
            Assert.AreEqual("hi%E2%80%94there", result.Query);
        }

        [Test]
        public void UrlWithSpecialCharacterUnderscoreDomain()
        {
            var address = "http://example_domain.com/image.jpg";
            var result = new Url(address);
            Assert.IsFalse(result.IsInvalid);
            Assert.AreEqual(address, result.Href);
            Assert.AreEqual("example_domain.com", result.HostName);
        }

        [Test]
        public void UrlWithSpecialCharacterUnderscoreSubDomain()
        {
            var address = "https://loony_picture.dirty.ru/";
            var result = new Url(address);
            Assert.IsFalse(result.IsInvalid);
            Assert.AreEqual(address, result.Href);
            Assert.AreEqual("loony_picture.dirty.ru", result.HostName);
        }

        [Test]
        public void ExtendUrlWithPortWithAbsoluteUrlWithoutPortShouldHaveStandardPort()
        {
            var baseAddress = new Url("https://localhost:5000/foo");
            var newAddress = "http://example.com/bar";
            var result = new Url(baseAddress, newAddress);
            Assert.AreEqual("", result.Port);
            Assert.AreEqual(newAddress, result.Href);
        }

        [Test]
        public void ExtendUrlWithPortWithRelativeUrlWithoutSchemeAndPortShouldHaveStandardPort()
        {
            var baseAddress = new Url("https://localhost:5000/foo");
            var newAddress = "//example.com/bar";
            var result = new Url(baseAddress, newAddress);
            Assert.AreEqual("", result.Port);
            Assert.AreEqual("https:" + newAddress, result.Href);
        }

        [Test]
        public void ExtendUrlWithPortWithRelativeUrlShouldHaveThatPort()
        {
            var baseAddress = new Url("https://localhost:5000/foo");
            var newAddress = "/bar";
            var result = new Url(baseAddress, newAddress);
            Assert.AreEqual("5000", result.Port);
            Assert.AreEqual("https://localhost:5000" + newAddress, result.Href);
        }

        [Test]
        public void RelativeUrlWithBaseUrlOverridesPortWhenHostIsSpecified()
        {
            var baseUrl = new Url("http://localhost:12345/account/login");
            var relative = "https://hosted-domain.com/signin";
            var url = new Url(baseUrl, relative);
            Assert.AreEqual("https://hosted-domain.com/signin", url.ToString());
        }

        [Test]
        public void RelativeUrlWithBaseUrlDoesNotOverridePortIfNoHostIsSpecified()
        {
            var baseUrl = new Url("http://localhost:12345/account/login");
            var relative = "/signin";
            var url = new Url(baseUrl, relative);
            Assert.AreEqual("http://localhost:12345/signin", url.ToString());
        }

        [Test]
        public void NoIndexOutOfRangeExceptionParseSchemeIssue711()
        {
            var baseUrl = new Url("http://some.domain.com");
            var relative = "http:";
            var url = new Url(baseUrl, relative);
            Assert.IsTrue(url.IsInvalid);
            Assert.AreEqual("http://some.domain.com/", url.ToString());
        }

        [Test]
        public void PunycodeSquareReplacement_Issue797_Valid()
        {
            var url = new Url("http://ec².com");
            Assert.IsFalse(url.IsInvalid);
            Assert.AreEqual("http://ec2.com/", url.ToString());
        }

        [Test]
        public void PunycodeSquareReplacement_Issue797_Invalid()
        {
            var url = new Url("http://www.example.c؀om/");
            Assert.IsTrue(url.IsInvalid);
        }

        [Test]
        public void PunycodeSquareReplacement_Issue797_InvalidAfterMapping()
        {
            var url = new Url("http://www.examp？le.com/");
            Assert.IsTrue(url.IsInvalid);
        }

        [TestCase("http://2130706433/", "http://127.0.0.1/")]
        [TestCase("http://0177.0.0.1/", "http://127.0.0.1/")]
        [TestCase("http://0x7f.0.0.1/", "http://127.0.0.1/")]
        [TestCase("http://127.1/", "http://127.0.0.1/")]
        [TestCase("http://0xc0.0250.01/", "http://192.168.0.1/")]
        public void NumericIpv4RepresentationsAreNormalized(String input, String expected)
        {
            var url = new Url(input);
            Assert.IsFalse(url.IsInvalid);
            Assert.AreEqual(expected, url.Href);
        }

        [TestCase("http://09/")]
        [TestCase("http://1.2.3.0x100/")]
        [TestCase("http://999999999999/")]
        [TestCase("http://256.256.256.256/")]
        public void InvalidNumericIpv4RepresentationsAreRejected(String input)
        {
            var url = new Url(input);
            Assert.IsTrue(url.IsInvalid);
        }

        [TestCase("http://[2001:0DB8:0000:0000:0000:FF00:0042:8329]/", "http://[2001:db8::ff00:42:8329]/")]
        [TestCase("http://[::1]/", "http://[::1]/")]
        public void Ipv6LiteralsAreValidatedAndNormalized(String input, String expected)
        {
            var url = new Url(input);
            Assert.IsFalse(url.IsInvalid);
            Assert.AreEqual(expected, url.Href);
        }

        [TestCase("http://[2001:::1]/")]
        [TestCase("http://[2001::1::1]/")]
        [TestCase("http://[2001:db8]/")]
        [TestCase("http://[%5D]/")]
        [TestCase("http://[fe80::1%25eth0]/")]
        public void InvalidIpv6LiteralsAreRejected(String input)
        {
            var url = new Url(input);
            Assert.IsTrue(url.IsInvalid);
        }

        [Test]
        public void InvalidRelativeUrlAsDifferentProtocolScheme()
        {
            var baseUrl = new Url("http://some.domain.com");
            var relative = "https:";
            var url = new Url(baseUrl, relative);
            Assert.IsFalse(url.IsInvalid);
            Assert.AreEqual("https:///", url.ToString());
        }

        [TestCase("http://localhost:12345/signin")]
        [TestCase("https://loony_picture.dirty.ru/")]
        [TestCase("http://www.google.de/some-path?a=b#header")]
        public void SameUrlsHaveSameHashCode(string url)
        {
            var url1 = new Url(url);
            var url2 = new Url(url);
            Assert.AreEqual(url1.GetHashCode(), url2.GetHashCode());
        }

        [Test]
        public void ExtendFragmentUrlWithBaseQueryParameters_Issue1037()
        {
            var baseAddress = new Url("https://localhost:8080/?foo=bar");
            var newAddress = "#section1";
            var result = new Url(baseAddress, newAddress);
            Assert.AreEqual("https://localhost:8080/?foo=bar#section1", result.Href);
        }

        [Test]
        public void NotExtendQueryUrlWithBaseQueryParameters_Issue1037()
        {
            var baseAddress = new Url("https://localhost:8080/?foo=bar");
            var newAddress = "?section=2";
            var result = new Url(baseAddress, newAddress);
            Assert.AreEqual("https://localhost:8080/?section=2", result.Href);
        }

        [Test]
        public void NotExtendRelativePathUrlWithBaseQueryParameters_Issue1037()
        {
            var baseAddress = new Url("https://localhost:8080/?foo=bar");
            var newAddress = "section/3";
            var result = new Url(baseAddress, newAddress);
            Assert.AreEqual("https://localhost:8080/section/3", result.Href);
        }

        [Test]
        public void NotExtendAbsolutePathUrlWithBaseQueryParameters_Issue1037()
        {
            var baseAddress = new Url("https://localhost:8080/?foo=bar");
            var newAddress = "/section/4";
            var result = new Url(baseAddress, newAddress);
            Assert.AreEqual("https://localhost:8080/section/4", result.Href);
        }

        [Test]
        public void NonSpecialSchemeWithAuthorityHasHostAndPath()
        {
            var result = new Url("app://localhost/css/app.css");
            Assert.That(result.IsInvalid, Is.False);
            Assert.That(result.HostName, Is.EqualTo("localhost"));
            Assert.That(result.PathName, Is.EqualTo("/css/app.css"));
            Assert.That(result.Href, Is.EqualTo("app://localhost/css/app.css"));
        }

        [TestCase("app://localhost/", "gallery", "app://localhost/gallery")]
        [TestCase("app://localhost/", "images/logo.png", "app://localhost/images/logo.png")]
        [TestCase("app://localhost/css/app.css", "../images/pattern.png", "app://localhost/images/pattern.png")]
        [TestCase("app://localhost/css/app.css", "/settings?tab=1#top", "app://localhost/settings?tab=1#top")]
        [TestCase("app://localhost/css/app.css", "//other/x", "app://other/x")]
        public void RelativeReferenceResolvesAgainstNonSpecialBase(String baseHref, String relative, String expected)
        {
            var baseAddress = new Url(baseHref);
            var result = new Url(baseAddress, relative);
            Assert.That(result.IsInvalid, Is.False);
            Assert.That(result.Href, Is.EqualTo(expected));
        }

        [Test]
        public void RelativeReferenceResolvesAgainstNonSpecialBaseWithoutAuthority()
        {
            var result = new Url(new Url("foo:/a/b"), "c");
            Assert.That(result.Href, Is.EqualTo("foo:/a/c"));
            Assert.That(result.HostName, Is.EqualTo(String.Empty));
        }

        [Test]
        public void NonSpecialSchemeWithoutPathKeepsItsForm()
        {
            var result = new Url("sc://host");
            Assert.That(result.Href, Is.EqualTo("sc://host"));
            Assert.That(result.PathName, Is.EqualTo(String.Empty));
            Assert.That(new Url(result, "x").Href, Is.EqualTo("sc://host/x"));
        }

        [Test]
        public void NonSpecialHierarchicalUrlKeepsItsData()
        {
            var result = new Url("javascript://comment%0Aalert(1)");
            Assert.That(result.Data, Is.EqualTo("//comment%0Aalert(1)"));
            Assert.That(result.Href, Is.EqualTo("javascript://comment%0Aalert(1)"));
        }

        [Test]
        public void OpaqueUrlIsUnchanged()
        {
            var result = new Url("mailto:someone@example.com?subject=hi");
            Assert.That(result.Data, Is.EqualTo("someone@example.com"));
            Assert.That(result.Href, Is.EqualTo("mailto:someone@example.com?subject=hi"));
        }

        [TestCase("/some/path", "http://user:pass@example.org:21/some/path")]
        [TestCase("other", "http://user:pass@example.org:21/dir/other")]
        [TestCase("", "http://user:pass@example.org:21/dir/smth")]
        [TestCase("?q", "http://user:pass@example.org:21/dir/smth?q")]
        [TestCase("#f", "http://user:pass@example.org:21/dir/smth#f")]
        [TestCase("http:other", "http://user:pass@example.org:21/dir/other")]
        public void RelativeReferenceKeepsTheCredentialsOfTheBase(String relative, String expected)
        {
            var baseUrl = new Url("http://user:pass@example.org:21/dir/smth");
            var result = new Url(baseUrl, relative);
            Assert.That(result.Href, Is.EqualTo(expected));
            Assert.That(result.UserName, Is.EqualTo("user"));
            Assert.That(result.Password, Is.EqualTo("pass"));
        }

        [TestCase("//example.com/x", "http://example.com/x")]
        [TestCase("https://example.com/x", "https://example.com/x")]
        [TestCase("mailto:someone@example.com", "mailto:someone@example.com")]
        [TestCase("sc://host/x", "sc://host/x")]
        public void ReferenceWithItsOwnAuthorityDropsTheCredentialsOfTheBase(String relative, String expected)
        {
            var baseUrl = new Url("http://user:pass@example.org:21/dir/smth");
            var result = new Url(baseUrl, relative);
            Assert.That(result.Href, Is.EqualTo(expected));
            Assert.That(result.UserName, Is.EqualTo(String.Empty));
            Assert.That(result.Password, Is.EqualTo(String.Empty));
        }

        [TestCase("http://h/#a b", "#a%20b")]
        [TestCase("http://h/#a\"b<c>d`e", "#a%22b%3Cc%3Ed%60e")]
        [TestCase("http://h/#\u0000\u0001\u001f\u007f", "#%00%01%1F%7F")]
        [TestCase("http://h/#é", "#%C3%A9")]
        [TestCase("http://h/#\U0001F525", "#%F0%9F%94%A5")]
        [TestCase("http://h/#\uffff", "#%EF%BF%BF")]
        [TestCase("http://h/#!$%&'()*+,-./:;=?@[\\]^_{|}~#", "#!$%&'()*+,-./:;=?@[\\]^_{|}~#")]
        [TestCase("http://h/#%20%zz", "#%20%zz")]
        public void FragmentIsPercentEncoded(String address, String hash)
        {
            var result = new Url(address);
            Assert.That(result.Fragment, Is.EqualTo(hash.Substring(1)));
            Assert.That(result.Href, Is.EqualTo("http://h/" + hash));
        }

        [TestCase("http://a<b/")]
        [TestCase("http://a>b/")]
        [TestCase("http://a^b/")]
        [TestCase("http://a|b/")]
        [TestCase("http://ho%3Cst/")]
        [TestCase("http://ho%7Cst/")]
        [TestCase("sc://a<b/")]
        [TestCase("sc://a|b/")]
        [TestCase("file://C%7C/")]
        public void HostWithForbiddenCodePointIsInvalid(String address)
        {
            var result = new Url(address);
            Assert.That(result.IsInvalid, Is.True);
        }

        [TestCase("http://a_b~c/", "a_b~c")]
        [TestCase("http://a-b.c/", "a-b.c")]
        public void HostWithAllowedSymbolsIsValid(String address, String host)
        {
            var result = new Url(address);
            Assert.That(result.IsInvalid, Is.False);
            Assert.That(result.HostName, Is.EqualTo(host));
        }

        [TestCase("http://f:65536/c")]
        [TestCase("http://f:999999/c")]
        [TestCase("http://f:4294967377/c")]
        [TestCase("http://f:18446744073709551697/c")]
        [TestCase("sc://f:65536/c")]
        public void PortAbove65535IsInvalid(String address)
        {
            var result = new Url(address);
            Assert.That(result.IsInvalid, Is.True);
        }

        [TestCase("http://f:65535/c", "65535")]
        [TestCase("http://f:000000000065535/c", "65535")]
        [TestCase("http://f:0/c", "0")]
        [TestCase("http://f:00080/c", "")]
        public void PortUpTo65535IsValid(String address, String port)
        {
            var result = new Url(address);
            Assert.That(result.IsInvalid, Is.False);
            Assert.That(result.Port, Is.EqualTo(port));
        }

        [TestCase("http://[::127.0.0.1]/", "[::7f00:1]")]
        [TestCase("http://[0:0:0:0:0:0:13.1.68.3]/", "[::d01:4403]")]
        [TestCase("http://[::ffff:1.2.3.4]/", "[::ffff:102:304]")]
        [TestCase("http://[1:0:0:2:0:0:0:3]/", "[1:0:0:2::3]")]
        [TestCase("http://[1:0:2:0:0:3:0:4]/", "[1:0:2::3:0:4]")]
        [TestCase("http://[1:0:0:0:0:0:0:0]/", "[1::]")]
        [TestCase("http://[0:0:0:0:0:0:0:0]/", "[::]")]
        [TestCase("http://[1:2:3:4:5:6:7:8]/", "[1:2:3:4:5:6:7:8]")]
        [TestCase("http://[1:0:3:4:5:6:7:8]/", "[1:0:3:4:5:6:7:8]")]
        [TestCase("http://[ABCD::EF]/", "[abcd::ef]")]
        public void Ipv6HostIsSerializedWithHexadecimalPieces(String address, String host)
        {
            var result = new Url(address);
            Assert.That(result.IsInvalid, Is.False);
            Assert.That(result.HostName, Is.EqualTo(host));
        }

        [TestCase("file://localhost/etc/hosts", "file:///etc/hosts")]
        [TestCase("file://LOCALHOST/etc/hosts", "file:///etc/hosts")]
        [TestCase("file://localhost", "file:///")]
        [TestCase("file:\\\\localhost\\etc", "file:///etc")]
        public void FileUrlOnLocalhostHasNoHost(String address, String href)
        {
            var result = new Url(address);
            Assert.That(result.HostName, Is.EqualTo(String.Empty));
            Assert.That(result.Href, Is.EqualTo(href));
        }

        [TestCase("file://localhost.example/etc", "localhost.example")]
        [TestCase("file://server/share", "server")]
        [TestCase("http://localhost/", "localhost")]
        public void OtherHostsAreKept(String address, String host)
        {
            var result = new Url(address);
            Assert.That(result.HostName, Is.EqualTo(host));
        }

        [TestCase("http://a\u0001b/")]
        [TestCase("http://a%1Fb/")]
        [TestCase("http://a%7Fb/")]
        public void HostWithControlCharacterIsInvalid(String address)
        {
            var result = new Url(address);
            Assert.That(result.IsInvalid, Is.True);
        }

        [Test]
        public void SettingAnOutOfRangePortKeepsThePort()
        {
            var result = new Url("http://example.org:81/") { Port = "65536" };
            Assert.That(result.Port, Is.EqualTo("81"));
            Assert.That(result.Href, Is.EqualTo("http://example.org:81/"));
        }

        [Test]
        public void SettingTheHostNameOfAFileUrlToLocalhostEmptiesIt()
        {
            var result = new Url("file://server/share") { HostName = "localhost" };
            Assert.That(result.Href, Is.EqualTo("file:///share"));
        }

        [Test]
        public void SettingTheHashEncodesItAndDropsTabsAndNewlines()
        {
            var result = new Url("http://example.org/") { Hash = "#a\t \r\n\u00e9" };
            Assert.That(result.Hash, Is.EqualTo("#a%20%C3%A9"));
        }

        [TestCase("\u00e9t\u00e9", "#\u00e9t\u00e9")]
        [TestCase("\u00e9t\u00e9", "#%C3%A9t%C3%A9")]
        [TestCase("a b", "#a b")]
        [TestCase("a%20b", "#a%20b")]
        [TestCase("plain", "#plain")]
        public void TargetIsFoundByAnEncodedFragment(String id, String hash)
        {
            var document = $"<p id='{id}'></p><p id='other'></p><p></p>".ToHtmlDocument();
            Assert.That(document.QuerySelectorAll(":target").Length, Is.EqualTo(0));
            document.Location.Hash = hash;
            var targets = document.QuerySelectorAll(":target");
            Assert.That(targets.Length, Is.EqualTo(1));
            Assert.That(targets[0].Id, Is.EqualTo(id));
        }

        [Test]
        public void SettingTheSameHashAgainIsNoChange()
        {
            var location = new Location("http://example.org/");
            var changes = 0;
            location.Changed += (_, _) => changes++;
            location.Hash = "#\u00e9";
            location.Hash = "#\u00e9";
            location.Hash = "#%C3%A9";
            Assert.That(changes, Is.EqualTo(1));
        }
    }
}
