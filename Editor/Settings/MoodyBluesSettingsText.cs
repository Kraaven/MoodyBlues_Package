using System;
using System.IO;

namespace MoodyBlues.EditorTools
{
    public enum StatusLevel
    {
        /// <summary>Everything needed to record is in place.</summary>
        Ready,
        /// <summary>Something is pending or unfinished, nothing is broken.</summary>
        Attention,
        /// <summary>A key or the server needs fixing.</summary>
        Problem,
    }

    public readonly struct StatusLine
    {
        public readonly StatusLevel Level;
        public readonly string Text;

        public StatusLine(StatusLevel level, string text)
        {
            Level = level;
            Text = text;
        }
    }

    /// <summary>
    /// The words on the MoodyBlues settings page, decided from a <see cref="SettingsState"/>. No UI, no
    /// Editor calls, no network: everything here is testable.
    /// </summary>
    public static class MoodyBluesSettingsText
    {
        public const string MaskDots = "\u2022\u2022\u2022\u2022\u2022\u2022";
        public const string Tick = "\u2713";
        public const string Cross = "\u2717";

        /// <summary>The one-line overall status. The first problem wins.</summary>
        public static StatusLine Header(SettingsState s)
        {
            KeyState record = s.Record, upload = s.Upload;

            if (!record.IsSet && !upload.IsSet) return Problem("Add your keys to start recording");
            if (!record.IsSet) return Problem("Record key missing: nothing is recorded");

            if (record.ParseError != null) return Problem("Record key is not valid");
            if (upload.IsSet && upload.ParseError != null) return Problem("Upload key is not valid");
            if (record.Test == KeyTestStatus.Rejected) return Problem("Record key rejected");
            if (upload.IsSet && upload.Test == KeyTestStatus.Rejected) return Problem("Upload key rejected");
            if (upload.IsSet && record.ServerUrl != upload.ServerUrl) return Problem("The keys point to different servers");
            if (record.Test == KeyTestStatus.Unreachable || (upload.IsSet && upload.Test == KeyTestStatus.Unreachable))
            {
                return Problem("Server not reachable");
            }
            if (DifferentProjects(s)) return Problem("The keys belong to different projects");

            if (record.Test == KeyTestStatus.Testing || record.Test == KeyTestStatus.NotTested ||
                (upload.IsSet && (upload.Test == KeyTestStatus.Testing || upload.Test == KeyTestStatus.NotTested)))
            {
                return new StatusLine(StatusLevel.Attention, "Testing keys...");
            }

            if (!upload.IsSet) return new StatusLine(StatusLevel.Attention, "Can record. Scenes cannot be uploaded yet.");
            if (!s.HasRecorder) return new StatusLine(StatusLevel.Attention, "This scene has no recorder");
            if (!s.SceneSaved) return new StatusLine(StatusLevel.Attention, "Save this scene to upload it");
            if (s.SceneUpload == SceneUploadState.ChangedSinceSave) return new StatusLine(StatusLevel.Attention, "This scene changed since it was saved");
            if (s.SceneUpload == SceneUploadState.NotUploaded) return new StatusLine(StatusLevel.Attention, "This scene is not uploaded");
            return new StatusLine(StatusLevel.Ready, "Ready to record");
        }

        private static StatusLine Problem(string text) => new StatusLine(StatusLevel.Problem, text);

        /// <summary>Both keys work, but for different dashboard projects.</summary>
        public static bool DifferentProjects(SettingsState s) =>
            s.Record.Test == KeyTestStatus.Works && s.Upload.IsSet && s.Upload.Test == KeyTestStatus.Works &&
            !string.Equals(s.Record.ProjectName, s.Upload.ProjectName, StringComparison.Ordinal);

        /// <summary>The project name for the page header: the record key's, else the upload key's, else empty.</summary>
        public static string ProjectName(SettingsState s)
        {
            if (s.Record.Test == KeyTestStatus.Works && !string.IsNullOrEmpty(s.Record.ProjectName)) return s.Record.ProjectName;
            if (s.Upload.Test == KeyTestStatus.Works && !string.IsNullOrEmpty(s.Upload.ProjectName)) return s.Upload.ProjectName;
            return "";
        }

        /// <summary>The server's host for the page header, or empty.</summary>
        public static string Server(SettingsState s) => s.Record.Host ?? s.Upload.Host ?? "";

        /// <summary>
        /// The key as the page shows it: the prefix and dots for a key that parses, never a character of the key
        /// beyond its fixed prefix. The text depends only on the key's kind and whether it parses, not on its value.
        /// </summary>
        public static string Mask(KeyState key)
        {
            if (!key.IsSet) return "Not set";
            return key.ParseError == null ? key.Prefix + MaskDots : MaskDots;
        }

        /// <summary>The test result next to a key: a symbol and a few words.</summary>
        public static string KeyStatus(KeyState key, SettingsState s)
        {
            if (!key.IsSet) return key.IsRecord ? "Needed to record" : "Needed to upload scenes";
            if (key.ParseError != null) return Cross + " Not a valid " + key.Kind + " key";

            switch (key.Test)
            {
                case KeyTestStatus.Testing: return "Testing...";
                case KeyTestStatus.Works:
                    return Tick + " Works" + (string.IsNullOrEmpty(key.ProjectName) ? "" : " for " + key.ProjectName);
                case KeyTestStatus.Rejected: return Cross + " Rejected";
                case KeyTestStatus.Unreachable: return Cross + " Server not reachable";
                default: return "Not tested";
            }
        }

        /// <summary>The longer explanation under a key that failed (empty if there is nothing to add).</summary>
        public static string KeyDetail(KeyState key, SettingsState s)
        {
            if (key.IsSet && key.ParseError != null) return key.ParseError;
            if (key.Test == KeyTestStatus.Rejected || key.Test == KeyTestStatus.Unreachable) return key.Reason ?? "";
            if (key.IsSet && key.Test == KeyTestStatus.Works && DifferentProjects(s))
            {
                return $"The record key is for \"{s.Record.ProjectName}\" but the upload key is for \"{s.Upload.ProjectName}\". Copy both from the same project.";
            }
            if (key.IsSet && s.Record.IsValid && s.Upload.IsValid && s.Record.ServerUrl != s.Upload.ServerUrl)
            {
                return $"The keys point to different servers ({s.Record.Host} and {s.Upload.Host}). Copy both from the same project.";
            }
            return "";
        }

        public static string ReplaceLabel(KeyState key) => key.IsSet ? "Replace" : "Add";

        /// <summary>Why the Replace/Add button is disabled, or null if it is not.</summary>
        public static string ReplaceDisabledReason(KeyState key, string environmentVariable) =>
            key.FromEnvironment ? $"Set by the {environmentVariable} environment variable. Change or unset that instead." : null;

        // ---- Saved in -----------------------------------------------------------------------------

        /// <summary>The .env path as the page shows it: ./.env inside the project, the full path in a parent folder.</summary>
        public static string DisplayPath(string envPath, string projectRoot)
        {
            string full = Path.GetFullPath(envPath);
            string root = Path.GetFullPath(projectRoot).TrimEnd('/', '\\');
            if (full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal) ||
                full.StartsWith(root + Path.AltDirectorySeparatorChar, StringComparison.Ordinal))
            {
                return "./" + full.Substring(root.Length + 1).Replace('\\', '/');
            }
            return full;
        }

        /// <summary>"Saved in ./.env", or "Will be saved in ./.env" before the file exists.</summary>
        public static string SavedIn(SettingsState s)
        {
            if (s.Record.FromEnvironment && s.Upload.FromEnvironment) return "Both keys come from environment variables.";
            if (s.EnvFilePath == null) return "Will be saved in ./" + MoodyBluesEnvFile.FileName;
            return "Saved in " + DisplayPath(s.EnvFilePath, s.ProjectRoot);
        }

        /// <summary>What git does with the file, in words and a symbol. Empty before the file exists or while unknown.</summary>
        public static string GitStatus(SettingsState s)
        {
            if (s.EnvFilePath == null || (s.Record.FromEnvironment && s.Upload.FromEnvironment)) return "";
            switch (s.Git)
            {
                case GitIgnoreState.Ignored: return Tick + " ignored by git";
                case GitIgnoreState.NotIgnored: return Cross + " not ignored by git: add .env to your .gitignore";
                case GitIgnoreState.Tracked: return Cross + " tracked by git, so the keys are in your repository (run: git rm --cached .env)";
                case GitIgnoreState.NotARepository: return "not in a git repository";
                default: return "";
            }
        }

        public static bool GitIsProblem(SettingsState s) => s.Git == GitIgnoreState.NotIgnored || s.Git == GitIgnoreState.Tracked;

        // ---- This scene ---------------------------------------------------------------------------

        public static string RecorderStatus(SettingsState s)
        {
            if (string.IsNullOrEmpty(s.SceneName)) return "No scene is open";
            return s.HasRecorder ? Tick + " Recorder added" : Cross + " No recorder in this scene";
        }

        public static string UploadStatus(SettingsState s)
        {
            if (!s.HasRecorder || string.IsNullOrEmpty(s.SceneName)) return "Nothing to upload";
            if (!s.SceneSaved) return "Not saved yet";
            switch (s.SceneUpload)
            {
                case SceneUploadState.Checking: return "Checking...";
                case SceneUploadState.Uploaded: return Tick + " Uploaded";
                case SceneUploadState.NotUploaded: return Cross + " Not uploaded";
                case SceneUploadState.ChangedSinceSave: return Cross + " Changed since the last save";
                default: return "Not checked";
            }
        }

        /// <summary>Why [Set up scene] is disabled, or null.</summary>
        public static string SetUpDisabledReason(SettingsState s)
        {
            if (string.IsNullOrEmpty(s.SceneName)) return "Open a scene first.";
            return null;
        }

        /// <summary>Why [Upload scene] is disabled, or null.</summary>
        public static string UploadDisabledReason(SettingsState s)
        {
            if (string.IsNullOrEmpty(s.SceneName)) return "Open a scene first.";
            if (!s.HasRecorder) return "Set up the scene first: it has no recorder.";
            if (!s.SceneSaved) return "Save the scene first: only saved scenes can be uploaded.";
            if (!s.Upload.IsSet) return "Add an upload key first.";
            if (!s.Upload.IsValid) return "Fix the upload key first.";
            if (s.Upload.Test == KeyTestStatus.Rejected) return "The server rejected the upload key. Replace it first.";
            return null;
        }

        /// <summary>Whether the [Check] button is offered: the state is not known and could be asked.</summary>
        public static bool CanCheck(SettingsState s) =>
            s.HasRecorder && s.SceneSaved && s.Upload.IsValid && s.Upload.Test == KeyTestStatus.Works &&
            (s.SceneUpload == SceneUploadState.NotChecked || s.SceneUpload == SceneUploadState.ChangedSinceSave);

        /// <summary>One line of help under the scene rows.</summary>
        public static string SceneHelp(SettingsState s)
        {
            if (s.SceneUpload == SceneUploadState.ChangedSinceSave) return "The scene has unsaved changes. Save it, then check or upload again.";
            if (!s.Upload.IsValid) return "Add an upload key to see whether this scene is on the server.";
            if (s.Upload.Test != KeyTestStatus.Works && s.Upload.Test != KeyTestStatus.Testing) return "The upload key has to work before the scene can be checked.";
            if (s.SceneUpload == SceneUploadState.NotChecked && s.HasRecorder && s.SceneSaved) return "Check asks the server whether it already has this version of the scene.";
            return "Upload again after you change the scene: replays only match the version that was uploaded.";
        }
    }
}
