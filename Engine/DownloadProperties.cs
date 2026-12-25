#nullable disable
using System;

namespace LocalIDM
{
    // Rules for the editable download description.
    public static class DownloadProperties
    {
        public const int MaxDescriptionLength = 1000;

        // Normalize text for saving: LF line endings, no outer white space, length limit.
        public static string NormalizeDescription(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            string t = text.Replace("\r\n", "\n").Replace('\r', '\n').Trim();
            if (t.Length > MaxDescriptionLength) t = t.Substring(0, MaxDescriptionLength).TrimEnd();
            return t;
        }

        // Return an error message, or null when the description is valid.
        public static string ValidateDescription(string text, out string normalized)
        {
            normalized = "";
            string t = (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Trim();
            if (t.Length > MaxDescriptionLength)
                return "The description must be " + MaxDescriptionLength + " characters or less.";
            normalized = t;
            return null;
        }

        // One-line text for the download list and the details window.
        public static string ShortText(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            string t = text.Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ');
            while (t.Contains("  ")) t = t.Replace("  ", " ");
            return t.Trim();
        }

        // Keep saved descriptions valid after load or save.
        public static void NormalizeState(AppState state)
        {
            if (state == null || state.Items == null) return;
            foreach (DownloadItem it in state.Items)
            {
                if (it == null) continue;
                string d = NormalizeDescription(it.Description);
                if (!string.Equals(it.Description ?? "", d, StringComparison.Ordinal)) it.Description = d;
            }
        }
    }
}
