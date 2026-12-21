#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace MoodyBlues
{
    /// <summary>
    /// Reads and writes the project's two keys in a <c>.env</c> file. Editor only: the file is not part of
    /// a Player build, which gets the record key from a generated asset instead (see MoodyBluesBuildKey).
    ///
    /// Lookup: from the Unity project folder (the one holding Assets/) up through its parents, nearest
    /// first, stopping before the user's home folder and the filesystem root, which are never read or
    /// written. The first <c>.env</c> found is used for reading and writing. With none, saving a key
    /// creates one in the project folder. A real environment variable of the same name wins over the
    /// file, for CI.
    ///
    /// Writing changes only our own line: every other line, comment, the order and the newline style stay
    /// as they were. The file is replaced atomically, and a <c>.env</c> line is added to a .gitignore that
    /// does not ignore it yet.
    /// </summary>
    public static class MoodyBluesEnvFile
    {
        public const string FileName = ".env";
        public const string RecordKeyName = "MOODYBLUES_RECORD_KEY";
        public const string UploadKeyName = "MOODYBLUES_UPLOAD_KEY";

        /// <summary>What a write did and anything the user should know about it. Never contains a key.</summary>
        public sealed class WriteResult
        {
            public string Path;
            public bool Created;
            public bool Changed;
            public bool GitignoreUpdated;
            public readonly List<string> Warnings = new List<string>();
        }

        private static readonly HashSet<string> LoggedWarnings = new HashSet<string>();

        /// <summary>The folder holding Assets/.</summary>
        public static string ProjectRoot => Path.GetDirectoryName(Application.dataPath);

        public static string HomeFolder => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        // ---- Project-level API --------------------------------------------------------------------

        /// <summary>The key's value: the environment variable if set, otherwise the .env file's. Empty if neither.</summary>
        public static string Read(string name) => Read(name, ProjectRoot, HomeFolder, Environment.GetEnvironmentVariable);

        public static bool IsFromEnvironment(string name) => !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(name));

        /// <summary>The .env file in use, or null if there is none.</summary>
        public static string FindProjectFile() => Find(ProjectRoot, HomeFolder);

        /// <summary>Saves the key (an empty value removes our line) and logs any warnings once.</summary>
        public static WriteResult Write(string name, string value)
        {
            WriteResult result = Write(name, value, ProjectRoot, HomeFolder);
            foreach (string warning in result.Warnings)
            {
                if (LoggedWarnings.Add(warning)) Debug.LogWarning("MoodyBlues: " + warning);
            }
            return result;
        }

        // ---- Lookup -------------------------------------------------------------------------------

        public static string Read(string name, string startFolder, string homeFolder, Func<string, string> getEnvironmentVariable)
        {
            string fromEnvironment = getEnvironmentVariable?.Invoke(name);
            if (!string.IsNullOrWhiteSpace(fromEnvironment)) return fromEnvironment.Trim();

            string file = Find(startFolder, homeFolder);
            if (file == null) return "";
            try
            {
                return ParseValue(File.ReadAllText(file), name) ?? "";
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"MoodyBlues: could not read {file} - {ex.Message}");
                return "";
            }
        }

        /// <summary>The nearest .env from <paramref name="startFolder"/> upwards, never in the home folder or the filesystem root.</summary>
        public static string Find(string startFolder, string homeFolder)
        {
            string home = Normalize(homeFolder);
            for (string folder = Normalize(startFolder); folder != null; folder = Parent(folder))
            {
                if (IsStopFolder(folder, home)) return null;
                string candidate = System.IO.Path.Combine(folder, FileName);
                if (File.Exists(candidate)) return candidate;
            }
            return null;
        }

        private static bool IsStopFolder(string folder, string home) =>
            folder == home || Parent(folder) == null;

        private static string Parent(string folder)
        {
            string parent = System.IO.Path.GetDirectoryName(folder);
            return string.IsNullOrEmpty(parent) || parent == folder ? null : parent;
        }

        private static string Normalize(string folder)
        {
            if (string.IsNullOrEmpty(folder)) return null;
            string full = System.IO.Path.GetFullPath(folder);
            string root = System.IO.Path.GetPathRoot(full);
            return full.Length > root.Length ? full.TrimEnd('/', '\\') : full;
        }

        // ---- Parsing ------------------------------------------------------------------------------

        /// <summary>The value of the last <c>NAME=value</c> line for <paramref name="name"/>, or null if there is none.</summary>
        public static string ParseValue(string text, string name)
        {
            string found = null;
            foreach (Line line in Split(text))
            {
                if (TryParseLine(line.Content, out string key, out string value, out _) && key == name) found = value;
            }
            return found;
        }

        private readonly struct Line
        {
            public readonly string Content;
            public readonly string Ending;
            public Line(string content, string ending) { Content = content; Ending = ending; }
        }

        private static List<Line> Split(string text)
        {
            var lines = new List<Line>();
            int start = 0;
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] != '\n' && text[i] != '\r') continue;
                int length = text[i] == '\r' && i + 1 < text.Length && text[i + 1] == '\n' ? 2 : 1;
                lines.Add(new Line(text.Substring(start, i - start), text.Substring(i, length)));
                i += length - 1;
                start = i + 1;
            }
            if (start < text.Length) lines.Add(new Line(text.Substring(start), ""));
            return lines;
        }

        /// <summary>Accepts <c>KEY=value</c>, <c>export KEY = value</c>, quoted values and trailing # comments.</summary>
        private static bool TryParseLine(string line, out string key, out string value, out bool exported)
        {
            key = value = null;
            exported = false;
            string trimmed = line.Trim();
            if (trimmed.Length == 0 || trimmed[0] == '#') return false;

            if (trimmed.StartsWith("export", StringComparison.Ordinal) && trimmed.Length > 6 && char.IsWhiteSpace(trimmed[6]))
            {
                exported = true;
                trimmed = trimmed.Substring(7).TrimStart();
            }

            int equals = trimmed.IndexOf('=');
            if (equals <= 0) return false;
            key = trimmed.Substring(0, equals).Trim();
            if (key.Length == 0 || key.IndexOfAny(new[] { ' ', '\t' }) >= 0) return false;

            string raw = trimmed.Substring(equals + 1).Trim();
            if (raw.Length > 0 && (raw[0] == '"' || raw[0] == '\''))
            {
                char quote = raw[0];
                var sb = new StringBuilder();
                int i = 1;
                for (; i < raw.Length && raw[i] != quote; i++)
                {
                    if (quote == '"' && raw[i] == '\\' && i + 1 < raw.Length && (raw[i + 1] == '"' || raw[i + 1] == '\\')) i++;
                    sb.Append(raw[i]);
                }
                value = sb.ToString();
                return true;
            }

            int comment = -1;
            for (int i = 0; i < raw.Length; i++)
            {
                if (raw[i] == '#' && (i == 0 || char.IsWhiteSpace(raw[i - 1]))) { comment = i; break; }
            }
            value = (comment >= 0 ? raw.Substring(0, comment) : raw).Trim();
            return true;
        }

        private static string FormatValue(string value)
        {
            bool plain = value.IndexOfAny(new[] { ' ', '\t', '#', '"', '\'', '\\' }) < 0;
            return plain ? value : "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
        }

        // ---- Writing ------------------------------------------------------------------------------

        public static WriteResult Write(string name, string value, string startFolder, string homeFolder)
        {
            var result = new WriteResult();
            value = value?.Trim() ?? "";
            string path = Find(startFolder, homeFolder);
            string text = "";

            if (path != null)
            {
                text = File.ReadAllText(path);
            }
            else
            {
                if (value.Length == 0) return result;

                string folder = Normalize(startFolder);
                if (folder == null || IsStopFolder(folder, Normalize(homeFolder)))
                {
                    result.Warnings.Add("The keys were not saved: the project folder is the home folder or the filesystem root, " +
                                        "and a .env file is never written there. Set the " + name + " environment variable instead.");
                    return result;
                }
                path = System.IO.Path.Combine(folder, FileName);
                result.Created = true;
            }

            result.Path = path;
            string updated = Apply(text, name, value);
            if (updated != text || result.Created)
            {
                WriteAtomically(path, updated);
                result.Changed = true;
            }

            if (value.Length > 0) CheckVersionControl(path, result);
            return result;
        }

        /// <summary>Returns <paramref name="text"/> with our line set to <paramref name="value"/> (removed if empty), changing nothing else.</summary>
        public static string Apply(string text, string name, string value)
        {
            List<Line> lines = Split(text);
            string newline = text.Contains("\r\n") ? "\r\n" : "\n";
            int last = -1;
            for (int i = 0; i < lines.Count; i++)
            {
                if (TryParseLine(lines[i].Content, out string key, out _, out _) && key == name) last = i;
            }

            if (value.Length == 0)
            {
                var kept = new StringBuilder();
                foreach (Line line in lines)
                {
                    if (TryParseLine(line.Content, out string key, out _, out _) && key == name) continue;
                    kept.Append(line.Content).Append(line.Ending);
                }
                return kept.ToString();
            }

            var sb = new StringBuilder();
            for (int i = 0; i < lines.Count; i++)
            {
                if (i == last)
                {
                    TryParseLine(lines[i].Content, out _, out _, out bool exported);
                    sb.Append(exported ? "export " : "").Append(name).Append('=').Append(FormatValue(value)).Append(lines[i].Ending);
                }
                else
                {
                    sb.Append(lines[i].Content).Append(lines[i].Ending);
                }
            }

            if (last < 0)
            {
                if (lines.Count > 0 && lines[lines.Count - 1].Ending.Length == 0) sb.Append(newline);
                sb.Append(name).Append('=').Append(FormatValue(value)).Append(newline);
            }
            return sb.ToString();
        }

        private static void WriteAtomically(string path, string text)
        {
            string temp = path + ".moodyblues-tmp";
            File.WriteAllText(temp, text, new UTF8Encoding(false));
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }

        // ---- Version control ----------------------------------------------------------------------

        private static void CheckVersionControl(string envPath, WriteResult result)
        {
            string folder = System.IO.Path.GetDirectoryName(envPath);
            string repoRoot = FindRepositoryRoot(folder);

            string gitignore = System.IO.Path.Combine(folder, ".gitignore");
            if (!File.Exists(gitignore) && repoRoot != null) gitignore = System.IO.Path.Combine(repoRoot, ".gitignore");

            if (!File.Exists(gitignore))
            {
                result.Warnings.Add($"There is no .gitignore for {envPath}, so it is not kept out of version control. " +
                                    "It holds your keys: add a .env line to your .gitignore before you commit.");
            }
            else
            {
                string existing = File.ReadAllText(gitignore);
                if (!IgnoresEnvFile(existing, System.IO.Path.GetDirectoryName(gitignore), envPath))
                {
                    string newline = existing.Contains("\r\n") ? "\r\n" : "\n";
                    string separator = existing.Length == 0 || existing.EndsWith("\n", StringComparison.Ordinal) ? "" : newline;
                    WriteAtomically(gitignore, existing + separator + FileName + newline);
                    result.GitignoreUpdated = true;
                    result.Warnings.Add($"Added .env to {gitignore}, because the file holds your keys.");
                }
            }

            if (repoRoot != null && IsTrackedByGit(folder))
            {
                result.Warnings.Add($"{envPath} is already tracked by git, so its keys are in your repository. Run 'git rm --cached .env', " +
                                    "commit that, and rotate the keys in the dashboard if the repository is shared.");
            }
        }

        private static string FindRepositoryRoot(string folder)
        {
            for (string current = Normalize(folder); current != null; current = Parent(current))
            {
                string dotGit = System.IO.Path.Combine(current, ".git");
                if (Directory.Exists(dotGit) || File.Exists(dotGit)) return current;
            }
            return null;
        }

        private static bool IsTrackedByGit(string folder)
        {
            try
            {
                var info = new ProcessStartInfo("git", "ls-files --error-unmatch -- " + FileName)
                {
                    WorkingDirectory = folder,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                };
                using (Process process = Process.Start(info))
                {
                    if (process == null) return false;
                    if (!process.WaitForExit(5000)) { process.Kill(); return false; }
                    return process.ExitCode == 0;
                }
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// True if the .gitignore text (which sits in <paramref name="gitignoreFolder"/>) ignores the file at
        /// <paramref name="envPath"/>. Handles the usual patterns (names, globs, leading slash, **, negation);
        /// the last matching line wins, as in git.
        /// </summary>
        public static bool IgnoresEnvFile(string gitignoreText, string gitignoreFolder, string envPath)
        {
            string relative = System.IO.Path.GetFullPath(envPath).Substring(System.IO.Path.GetFullPath(gitignoreFolder).TrimEnd('/', '\\').Length)
                .TrimStart('/', '\\').Replace('\\', '/');
            bool ignored = false;
            foreach (Line raw in Split(gitignoreText))
            {
                string pattern = raw.Content.TrimEnd();
                if (pattern.Length == 0 || pattern[0] == '#') continue;

                bool negate = pattern[0] == '!';
                if (negate) pattern = pattern.Substring(1);
                if (pattern.EndsWith("/", StringComparison.Ordinal)) continue; // directories only

                bool anchored = pattern.IndexOf('/') >= 0;
                pattern = pattern.TrimStart('/');
                string regex = GlobToRegex(pattern);
                string subject = anchored ? relative : relative.Substring(relative.LastIndexOf('/') + 1);
                if (Regex.IsMatch(subject, "^" + regex + "$")) ignored = !negate;
            }
            return ignored;
        }

        private static string GlobToRegex(string glob)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < glob.Length; i++)
            {
                char c = glob[i];
                if (c == '*' && i + 1 < glob.Length && glob[i + 1] == '*')
                {
                    bool slashAfter = i + 2 < glob.Length && glob[i + 2] == '/';
                    sb.Append(slashAfter ? "(?:.*/)?" : ".*");
                    i += slashAfter ? 2 : 1;
                }
                else if (c == '*') sb.Append("[^/]*");
                else if (c == '?') sb.Append("[^/]");
                else sb.Append(Regex.Escape(c.ToString()));
            }
            return sb.ToString();
        }
    }
}
#endif
