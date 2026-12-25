#nullable disable
using System;
using System.IO;

namespace AuroraDM
{
    // Program to run after a download completes (for example an antivirus scan).
    public static class PostDownload
    {
        public const int MaxProgramPathLength = 512;

        public static string NormalizeProgram(string path)
        {
            string p = (path ?? "").Trim().Trim('"').Trim();
            if (p.Length > MaxProgramPathLength) p = p.Substring(0, MaxProgramPathLength).Trim();
            return p;
        }

        // Return an error message, or null when the path is valid or empty.
        public static string ValidateProgram(string path)
        {
            string p = NormalizeProgram(path);
            if (p.Length == 0) return null;
            if (p.Length > MaxProgramPathLength)
                return "The program path must be " + MaxProgramPathLength + " characters or less.";
            if (!Path.IsPathRooted(p))
                return "Enter a full path to the program, for example C:\\Tools\\scan.exe.";
            if (!File.Exists(p))
                return "The program file was not found: " + p;
            return null;
        }

        public static void NormalizeState(AppState state)
        {
            if (state == null) return;
            string p = NormalizeProgram(state.AntivirusProgram);
            if (!string.Equals(state.AntivirusProgram ?? "", p, StringComparison.Ordinal))
                state.AntivirusProgram = p;
        }
    }
}
