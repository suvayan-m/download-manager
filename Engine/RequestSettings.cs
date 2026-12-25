#nullable disable
using System;
using System.Collections.Generic;
using System.Net;
using System.Text.RegularExpressions;

namespace LocalIDM
{
    public sealed class UserAgentPreset
    {
        public string Name;
        public string Value;
    }

    // IWebProxy wrapper that bypasses hosts matching the proxy exception patterns.
    public sealed class ExceptionBypassProxy : IWebProxy
    {
        private readonly IWebProxy inner;
        private readonly string[] exceptions;

        public ExceptionBypassProxy(IWebProxy inner, string[] exceptions)
        {
            this.inner = inner;
            this.exceptions = exceptions ?? new string[0];
        }

        public ICredentials Credentials
        {
            get => inner.Credentials;
            set => inner.Credentials = value;
        }

        public Uri GetProxy(Uri destination) => inner.GetProxy(destination);

        public bool IsBypassed(Uri host)
        {
            if (host == null) return true;
            if (RequestSettings.MatchesProxyException(host, exceptions)) return true;
            return inner.IsBypassed(host);
        }
    }

    // Rules for request settings: User-Agent, timeouts and proxy exceptions.
    public static class RequestSettings
    {
        public const string ChromeUserAgent =
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0 Safari/537.36";
        public const string EdgeUserAgent =
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36 Edg/120.0.0.0";
        public const string FirefoxUserAgent =
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64; rv:121.0) Gecko/20100101 Firefox/121.0";
        public const string DefaultUserAgent = ChromeUserAgent;
        public const int MaxUserAgentLength = 512;

        public const int MinTimeoutSeconds = 1;
        public const int MaxTimeoutSeconds = 600;
        public const int DefaultConnectTimeoutSeconds = 30;
        public const int DefaultReadTimeoutSeconds = 60;

        public const int MaxRefererLength = 2048;

        public const int MaxProxyExceptionLines = 100;
        public const int MaxProxyExceptionLength = 256;

        public static UserAgentPreset[] Presets()
        {
            return new[]
            {
                new UserAgentPreset { Name = "Chrome on Windows", Value = ChromeUserAgent },
                new UserAgentPreset { Name = "Microsoft Edge on Windows", Value = EdgeUserAgent },
                new UserAgentPreset { Name = "Firefox on Windows", Value = FirefoxUserAgent },
            };
        }

        public static void Normalize(AppState state)
        {
            if (state == null) return;
            state.UserAgent = NormalizeUserAgent(state.UserAgent);
            state.ConnectTimeoutSeconds = NormalizeTimeout(state.ConnectTimeoutSeconds, DefaultConnectTimeoutSeconds);
            state.ReadTimeoutSeconds = NormalizeTimeout(state.ReadTimeoutSeconds, DefaultReadTimeoutSeconds);
            state.ProxyExceptions = NormalizeProxyExceptions(state.ProxyExceptions);
        }

        // Keep the User-Agent on one line and fall back to the default when empty.
        public static string NormalizeUserAgent(string value)
        {
            string text = (value ?? "").Trim();
            if (text.Length == 0) return DefaultUserAgent;
            text = Regex.Replace(text, @"[\r\n\t]+", " ").Trim();
            if (text.Length == 0) return DefaultUserAgent;
            if (text.Length > MaxUserAgentLength) text = text.Substring(0, MaxUserAgentLength).Trim();
            return text;
        }

        public static string ResolveUserAgent(string value) => NormalizeUserAgent(value);

        // Referer (parent web page): one line, http/https only, empty when not set.
        public static string NormalizeReferer(string value)
        {
            string text = (value ?? "").Trim();
            text = Regex.Replace(text, @"[\r\n\t]+", " ").Trim();
            if (text.Length > MaxRefererLength) text = text.Substring(0, MaxRefererLength).Trim();
            return text;
        }

        // Return an error message, or null; normalized receives the cleaned text.
        public static string ValidateReferer(string value, out string normalized)
        {
            normalized = NormalizeReferer(value);
            if (normalized.Length == 0) return null;
            if (!normalized.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                !normalized.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                return "The referer must start with http:// or https://, or be empty.";
            if (!Uri.TryCreate(normalized, UriKind.Absolute, out Uri _))
                return "Enter a valid web address for the referer, or leave it empty.";
            return null;
        }

        private static int NormalizeTimeout(int seconds, int fallback)
        {
            if (seconds < MinTimeoutSeconds || seconds > MaxTimeoutSeconds) return fallback;
            return seconds;
        }

        public static int ConnectTimeoutMs(AppState state)
        {
            return NormalizeTimeout(state?.ConnectTimeoutSeconds ?? 0, DefaultConnectTimeoutSeconds) * 1000;
        }

        public static int ReadTimeoutMs(AppState state)
        {
            return NormalizeTimeout(state?.ReadTimeoutSeconds ?? 0, DefaultReadTimeoutSeconds) * 1000;
        }

        // Normalize proxy exceptions to LF-separated, trimmed, non-empty lines.
        public static string NormalizeProxyExceptions(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            List<string> lines = new List<string>();
            foreach (string raw in value.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0) continue;
                if (line.Length > MaxProxyExceptionLength) line = line.Substring(0, MaxProxyExceptionLength).Trim();
                lines.Add(line);
                if (lines.Count >= MaxProxyExceptionLines) break;
            }
            return string.Join("\n", lines);
        }

        // Return an error message, or null; normalized receives the cleaned text.
        public static string ValidateProxyExceptions(string value, out string normalized)
        {
            normalized = "";
            if (string.IsNullOrEmpty(value)) return null;
            List<string> lines = new List<string>();
            foreach (string raw in value.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0) continue;
                if (line.Length > MaxProxyExceptionLength)
                    return "Each proxy exception must be " + MaxProxyExceptionLength + " characters or less.";
                if (lines.Count >= MaxProxyExceptionLines)
                    return "Use " + MaxProxyExceptionLines + " proxy exceptions or less.";
                lines.Add(line);
            }
            normalized = string.Join("\n", lines);
            return null;
        }

        public static string[] ParseProxyExceptions(string value)
        {
            string normalized = NormalizeProxyExceptions(value);
            if (normalized.Length == 0) return new string[0];
            return normalized.Split('\n');
        }

        private static bool WildcardMatch(string text, string pattern)
        {
            string regex = "^" + Regex.Escape(pattern).Replace(@"\*", ".*") + "$";
            return Regex.IsMatch(text ?? "", regex, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }

        // Host patterns match the host name. Patterns with "://" or "/" match the full URL.
        public static bool MatchesProxyException(Uri uri, string[] patterns)
        {
            if (uri == null || patterns == null || patterns.Length == 0) return false;
            string host = uri.Host ?? "";
            string full = uri.AbsoluteUri ?? "";
            foreach (string raw in patterns)
            {
                string pattern = (raw ?? "").Trim();
                if (pattern.Length == 0) continue;
                if (pattern.Contains("://") || pattern.Contains("/"))
                {
                    if (WildcardMatch(full, pattern)) return true;
                }
                else
                {
                    if (WildcardMatch(host, pattern)) return true;
                }
            }
            return false;
        }
    }
}
