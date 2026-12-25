#nullable disable
using System;
using System.Collections.Generic;
using System.Net;

namespace LocalIDM
{
    // Stored site login rules: URL prefix, credentials, validation and matching.
    // Passwords are kept in the local state.xml file, like the proxy password.
    public sealed class SiteLoginService
    {
        public const int MaxUrlLength = 2048;
        public const int MaxUserLength = 256;
        public const int MaxPasswordLength = 4096;

        private readonly DownloadEngine engine;

        public SiteLoginService(DownloadEngine engine)
        {
            this.engine = engine;
        }

        // ---------- state rules ----------

        public static void Normalize(AppState state)
        {
            if (state == null) return;
            List<SiteLogin> source = state.SiteLogins ?? new List<SiteLogin>();
            List<SiteLogin> cleaned = new List<SiteLogin>();
            HashSet<string> prefixes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (SiteLogin login in source)
            {
                if (login == null) continue;
                string prefix = NormalizePrefix(login.UrlPrefix, out string _);
                if (prefix == null) continue;
                string user = (login.User ?? "").Trim();
                if (user.Length == 0) continue;
                if (!prefixes.Add(prefix)) continue;
                login.Id = string.IsNullOrEmpty(login.Id)
                    ? "login-" + Guid.NewGuid().ToString("N").Substring(0, 12)
                    : login.Id.Trim();
                login.UrlPrefix = prefix;
                login.User = user;
                login.Password = login.Password ?? "";
                cleaned.Add(login);
            }
            state.SiteLogins = cleaned;
        }

        private static string AuthorityAndPath(Uri uri)
        {
            string authority = uri.GetLeftPart(UriPartial.Authority).ToLowerInvariant();
            string path = uri.AbsolutePath ?? "/";
            return authority + path;
        }

        // Return a normalized prefix with a trailing slash, or null with an error message.
        public static string NormalizePrefix(string text, out string error)
        {
            error = null;
            string value = (text ?? "").Trim();
            if (value.Length == 0)
            {
                error = "Enter the site address, for example https://example.com/files/.";
                return null;
            }
            if (value.Length > MaxUrlLength)
            {
                error = "Use " + MaxUrlLength + " characters or less.";
                return null;
            }
            if (!Uri.TryCreate(value, UriKind.Absolute, out Uri uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                error = "Enter an http:// or https:// site address.";
                return null;
            }
            if (!string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))
            {
                error = "Do not include a query string or # fragment.";
                return null;
            }
            string prefix = AuthorityAndPath(uri);
            if (!prefix.EndsWith("/", StringComparison.Ordinal)) prefix += "/";
            return prefix;
        }

        // Longest matching site address wins. Returns null when no login matches.
        public static NetworkCredential FindCredentialLocked(AppState state, string url)
        {
            if (state == null || state.SiteLogins == null || string.IsNullOrEmpty(url)) return null;
            if (!Uri.TryCreate(url, UriKind.Absolute, out Uri uri)) return null;
            string target = AuthorityAndPath(uri);
            SiteLogin best = null;
            foreach (SiteLogin login in state.SiteLogins)
            {
                if (login == null || string.IsNullOrEmpty(login.UrlPrefix)) continue;
                if (target.Length < login.UrlPrefix.Length) continue;
                if (!target.StartsWith(login.UrlPrefix, StringComparison.OrdinalIgnoreCase)) continue;
                if (best == null || login.UrlPrefix.Length > best.UrlPrefix.Length) best = login;
            }
            if (best == null) return null;
            return new NetworkCredential(best.User ?? "", best.Password ?? "");
        }

        // ---------- reads ----------

        public List<SiteLogin> All()
        {
            List<SiteLogin> result = new List<SiteLogin>();
            lock (engine.Sync)
            {
                foreach (SiteLogin login in engine.State.SiteLogins)
                {
                    result.Add(new SiteLogin
                    {
                        Id = login.Id,
                        UrlPrefix = login.UrlPrefix,
                        User = login.User,
                        Password = login.Password,
                    });
                }
            }
            return result;
        }

        public SiteLogin Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            lock (engine.Sync)
            {
                foreach (SiteLogin login in engine.State.SiteLogins)
                {
                    if (login != null && login.Id == id)
                    {
                        return new SiteLogin
                        {
                            Id = login.Id,
                            UrlPrefix = login.UrlPrefix,
                            User = login.User,
                            Password = login.Password,
                        };
                    }
                }
            }
            return null;
        }

        // Return an error message, or null when the login is valid.
        public string Validate(string urlText, string user, string password, string exceptId = null)
        {
            string prefix = NormalizePrefix(urlText, out string error);
            if (error != null) return error;
            string name = (user ?? "").Trim();
            if (name.Length == 0) return "Enter a user name.";
            if (name.Length > MaxUserLength) return "Use " + MaxUserLength + " characters or less for the user name.";
            if ((password ?? "").Length > MaxPasswordLength) return "Use " + MaxPasswordLength + " characters or less for the password.";
            lock (engine.Sync)
            {
                foreach (SiteLogin login in engine.State.SiteLogins)
                {
                    if (login == null) continue;
                    if (!string.IsNullOrEmpty(exceptId) && login.Id == exceptId) continue;
                    if (string.Equals(login.UrlPrefix, prefix, StringComparison.OrdinalIgnoreCase))
                        return "A login for this site address already exists.";
                }
            }
            return null;
        }

        // ---------- edits ----------

        // Returns the new login id, or null when the input is not valid.
        public string Add(string urlText, string user, string password)
        {
            if (Validate(urlText, user, password, null) != null) return null;
            string prefix = NormalizePrefix(urlText, out string _);
            if (prefix == null) return null;
            string id = "login-" + Guid.NewGuid().ToString("N").Substring(0, 12);
            lock (engine.Sync)
            {
                engine.State.SiteLogins.Add(new SiteLogin
                {
                    Id = id,
                    UrlPrefix = prefix,
                    User = (user ?? "").Trim(),
                    Password = password ?? "",
                });
            }
            engine.Save();
            return id;
        }

        public bool Update(string id, string urlText, string user, string password)
        {
            if (string.IsNullOrEmpty(id)) return false;
            if (Validate(urlText, user, password, id) != null) return false;
            string prefix = NormalizePrefix(urlText, out string _);
            if (prefix == null) return false;
            bool updated = false;
            lock (engine.Sync)
            {
                foreach (SiteLogin login in engine.State.SiteLogins)
                {
                    if (login == null || login.Id != id) continue;
                    login.UrlPrefix = prefix;
                    login.User = (user ?? "").Trim();
                    login.Password = password ?? "";
                    updated = true;
                    break;
                }
            }
            if (updated) engine.Save();
            return updated;
        }

        public bool Delete(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            bool removed = false;
            lock (engine.Sync)
            {
                for (int i = engine.State.SiteLogins.Count - 1; i >= 0; i--)
                {
                    SiteLogin login = engine.State.SiteLogins[i];
                    if (login != null && login.Id == id)
                    {
                        engine.State.SiteLogins.RemoveAt(i);
                        removed = true;
                        break;
                    }
                }
            }
            if (removed) engine.Save();
            return removed;
        }
    }
}
