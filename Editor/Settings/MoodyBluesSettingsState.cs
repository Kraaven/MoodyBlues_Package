namespace MoodyBlues.EditorTools
{
    public enum KeyTestStatus
    {
        NotTested,
        Testing,
        Works,
        Rejected,
        Unreachable,
    }

    public enum SceneUploadState
    {
        /// <summary>Not asked yet, or not possible to ask (the page shows a Check button).</summary>
        NotChecked,
        Checking,
        Uploaded,
        NotUploaded,
        /// <summary>The open scene has unsaved changes, so it no longer matches what an upload would send.</summary>
        ChangedSinceSave,
    }

    /// <summary>Whether git ignores the .env file, from the last check.</summary>
    public enum GitIgnoreState
    {
        Unknown,
        NotARepository,
        Ignored,
        NotIgnored,
        Tracked,
    }

    /// <summary>What the settings page knows about one key. Plain data: never holds the key itself.</summary>
    public sealed class KeyState
    {
        /// <summary>"mbr_" or "mbu_".</summary>
        public string Prefix;

        public bool IsSet;

        /// <summary>The value comes from an environment variable, which the page cannot change.</summary>
        public bool FromEnvironment;

        /// <summary>Why a set value does not parse, or null.</summary>
        public string ParseError;

        /// <summary>The server's host (and port), or null if the key does not parse.</summary>
        public string Host;

        /// <summary>The server URL, used to tell whether two keys point to the same server.</summary>
        public string ServerUrl;

        public KeyTestStatus Test;

        /// <summary>The dashboard project, once the key has been tested and works.</summary>
        public string ProjectName;

        /// <summary>What to fix, when the test failed.</summary>
        public string Reason;

        public bool IsValid => IsSet && ParseError == null;
        public bool IsRecord => Prefix == MoodyBluesConnection.RecordKeyPrefix;
        public string Kind => MoodyBluesConnection.KindName(Prefix);
    }

    /// <summary>Everything the Project Settings > MoodyBlues page shows, as plain data.</summary>
    public sealed class SettingsState
    {
        public KeyState Record = new KeyState { Prefix = MoodyBluesConnection.RecordKeyPrefix };
        public KeyState Upload = new KeyState { Prefix = MoodyBluesConnection.UploadKeyPrefix };

        /// <summary>The .env file in use, or null if there is none yet.</summary>
        public string EnvFilePath;

        /// <summary>The Unity project folder.</summary>
        public string ProjectRoot;

        public GitIgnoreState Git;

        /// <summary>The active scene's name; empty if there is none.</summary>
        public string SceneName = "";

        /// <summary>The active scene is saved as an asset, so it has a scene ID.</summary>
        public bool SceneSaved;

        public bool HasRecorder;
        public SceneUploadState SceneUpload;
    }
}
