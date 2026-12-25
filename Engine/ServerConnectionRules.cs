#nullable disable
using System;
using System.Collections.Generic;

namespace AuroraDM
{
    public sealed class ServerConnectionRule
    {
        public string Host;
        public int Connections;
    }

    // Per-server connection limits: lines like "example.com=2" or "*.example.com=1".
    public static class ServerConnectionRules
    {
        public const int MaxLines = 100;
        public const int MaxLineLength = 256;
        public const int MinConnections = 1;
        public const int MaxConnections = 16;

        public static List<ServerConnectionRule> Parse(string text)
        {
            List<ServerConnectionRule> rules = new List<ServerConnectionRule>();
            if (string.IsNullOrEmpty(text)) return rules;
            foreach (string raw in text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0) continue;
                int eq = line.LastIndexOf('=');
                if (eq <= 0 || eq >= line.Length - 1) continue;
                string host = line.Substring(0, eq).Trim().ToLowerInvariant();
                int n;
                if (host.Length == 0 || !int.TryParse(line.Substring(eq + 1).Trim(), out n)) continue;
                if (n < MinConnections || n > MaxConnections) continue;
                rules.Add(new ServerConnectionRule { Host = host, Connections = n });
            }
            return rules;
        }

        // Return an error message, or null when valid. normalized has one rule per line.
        public static string Validate(string text, out string normalized)
        {
            normalized = "";
            List<string> lines = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (!string.IsNullOrEmpty(text))
            {
                foreach (string raw in text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
                {
                    string line = raw.Trim();
                    if (line.Length == 0) continue;
                    if (line.Length > MaxLineLength)
                        return "Each server exception must be " + MaxLineLength + " characters or less.";
                    int eq = line.LastIndexOf('=');
                    if (eq <= 0 || eq >= line.Length - 1)
                        return "Each server exception must be host=connections, for example example.com=2.";
                    string host = line.Substring(0, eq).Trim().ToLowerInvariant();
                    if (host.Length == 0 || host.Contains("/") || host.Contains("://") || host.Contains(" "))
                        return "Enter a host name or *.host pattern before =.";
                    int n;
                    if (!int.TryParse(line.Substring(eq + 1).Trim(), out n) || n < MinConnections || n > MaxConnections)
                        return "Connections must be a number from 1 to " + MaxConnections + ".";
                    if (!seen.Add(host))
                        return "Duplicate server exception for " + host + ".";
                    if (lines.Count >= MaxLines)
                        return "Use " + MaxLines + " server exceptions or less.";
                    lines.Add(host + "=" + n);
                }
            }
            normalized = string.Join("\n", lines);
            return null;
        }

        // Keep the stored list valid after load or save.
        public static void NormalizeState(AppState state)
        {
            if (state == null) return;
            string err = Validate(state.ServerConnectionExceptions, out string normalized);
            if (err != null || !string.Equals(state.ServerConnectionExceptions ?? "", normalized, StringComparison.Ordinal))
                state.ServerConnectionExceptions = normalized;
        }

        public static bool HostMatches(string pattern, string host)
        {
            if (string.IsNullOrEmpty(pattern) || string.IsNullOrEmpty(host)) return false;
            string p = pattern.Trim().ToLowerInvariant();
            string h = host.Trim().ToLowerInvariant();
            if (p.StartsWith("*."))
            {
                string suffix = p.Substring(1);
                return h.Length > suffix.Length && h.EndsWith(suffix, StringComparison.Ordinal);
            }
            return string.Equals(p, h, StringComparison.OrdinalIgnoreCase);
        }

        // The connection limit for a URL: the lowest matching rule, at most requested.
        public static int Apply(string exceptions, string url, int requested)
        {
            int best = Math.Max(1, Math.Min(MaxConnections, requested));
            if (string.IsNullOrEmpty(exceptions)) return best;
            string host;
            try { host = new Uri(url ?? "").Host; } catch { return best; }
            foreach (ServerConnectionRule rule in Parse(exceptions))
            {
                if (HostMatches(rule.Host, host))
                    best = Math.Min(best, rule.Connections);
            }
            return best;
        }
    }
}
