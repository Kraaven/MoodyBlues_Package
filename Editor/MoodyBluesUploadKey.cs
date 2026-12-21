namespace MoodyBlues.EditorTools
{
    /// <summary>
    /// Where the Editor finds the upload connection string (<c>https://mbu_...@host</c>): the
    /// <c>MOODYBLUES_UPLOAD_KEY</c> environment variable if set, otherwise the project's .env file (see
    /// <see cref="MoodyBluesEnvFile"/>). The upload key can replace the scene a project's recordings replay
    /// against, so it is never copied into a build or into Assets/.
    /// </summary>
    public static class MoodyBluesUploadKey
    {
        public const string EnvironmentVariable = MoodyBluesEnvFile.UploadKeyName;

        public const string NotSetMessage =
            "No upload key is set, so scenes cannot be uploaded. Copy the upload key from your project's " +
            "page in the MoodyBlues dashboard into MoodyBlues > Settings (it is saved in a .env file, which is kept out of " +
            "version control), or set the " + EnvironmentVariable + " environment variable.";

        /// <summary>True if the environment variable is set, and so overrides the file.</summary>
        public static bool IsFromEnvironment => MoodyBluesEnvFile.IsFromEnvironment(EnvironmentVariable);

        /// <summary>The raw upload connection string from the environment or the .env file, or an empty string.</summary>
        public static string Read() => MoodyBluesEnvFile.Read(EnvironmentVariable);

        /// <summary>Saves the upload connection string in the .env file; an empty string removes it.</summary>
        public static void Write(string connectionString) => MoodyBluesEnvFile.Write(EnvironmentVariable, connectionString);

        /// <summary>The upload connection. False (with a message saying what to fix) if none is set or it does not parse.</summary>
        public static bool TryGetConnection(out MoodyBluesConnection connection, out string error)
        {
            string text = Read();
            if (string.IsNullOrWhiteSpace(text))
            {
                connection = default;
                error = NotSetMessage;
                return false;
            }
            return MoodyBluesConnection.TryParse(text, MoodyBluesConnection.UploadKeyPrefix, out connection, out error);
        }
    }
}
