using System;
using UnityEngine;

namespace MoodyBlues
{
    /// <summary>
    /// The record key, as Player builds carry it. In the Editor the key is read from the project's .env
    /// file (<see cref="MoodyBluesEnvFile.RecordKeyName"/>) and this asset is not used. Before a Player build
    /// the build step writes this asset into <see cref="GeneratedFolder"/> with the record key and nothing
    /// else, and deletes it again when the build ends, so it is never committed. The upload key is not
    /// part of it and is never part of a build.
    /// </summary>
    public sealed class MoodyBluesProjectSettings : ScriptableObject
    {
        /// <summary>Name under Resources, for Resources.Load.</summary>
        public const string ResourceName = "MoodyBluesProjectSettings";

        /// <summary>Where the build step creates the asset. The folder exists only during a build.</summary>
        public const string GeneratedFolder = "Assets/MoodyBluesGenerated_DoNotCommit";

        public const string AssetPath = GeneratedFolder + "/Resources/" + ResourceName + ".asset";

        public const string NotSetMessage =
            "MoodyBlues is not connected to a project. Copy the record key from your project's page in the " +
            "MoodyBlues dashboard and paste it into MoodyBlues > Settings. It is saved in a .env file as " +
            "MOODYBLUES_RECORD_KEY, and builds made afterwards carry it.";

        [SerializeField] private string recordConnectionString = "";

        public string RecordConnectionString => recordConnectionString ?? "";

#if UNITY_EDITOR
        /// <summary>Editor only: for the build step that writes the asset.</summary>
        public void SetRecordConnectionString(string value) => recordConnectionString = value ?? "";
#endif

        private static MoodyBluesProjectSettings _cached;

        /// <summary>The generated settings asset of a Player build, or null.</summary>
        public static MoodyBluesProjectSettings Load()
        {
            if (_cached == null) _cached = Resources.Load<MoodyBluesProjectSettings>(ResourceName);
            return _cached;
        }

        /// <summary>The project's record connection. False (with a message saying what to fix) if none is set or it does not parse.</summary>
        public static bool TryGetRecordConnection(out MoodyBluesConnection connection, out string error)
        {
#if UNITY_EDITOR
            string text = MoodyBluesEnvFile.Read(MoodyBluesEnvFile.RecordKeyName);
#else
            MoodyBluesProjectSettings settings = Load();
            string text = settings != null ? settings.recordConnectionString : "";
#endif
            if (string.IsNullOrWhiteSpace(text))
            {
                connection = default;
                error = NotSetMessage;
                return false;
            }
            return MoodyBluesConnection.TryParse(text, MoodyBluesConnection.RecordKeyPrefix, out connection, out error);
        }
    }

    /// <summary>
    /// A parsed connection string: the backend's base URL and one project key (record or upload).
    /// The key is sent in the X-MoodyBlues-Ingest-Key header; the URL with the key in it is never
    /// requested. The key may only be sent to the server in <see cref="BaseUrl"/>; see
    /// <see cref="TryValidateServerUrl"/> for URLs the server hands back.
    /// </summary>
    public readonly struct MoodyBluesConnection
    {
        /// <summary>Prefix of record keys, which start recordings. They ship in builds.</summary>
        public const string RecordKeyPrefix = "mbr_";

        /// <summary>Prefix of upload keys, which upload scene exports. Editor only; never ships or gets committed.</summary>
        public const string UploadKeyPrefix = "mbu_";

        /// <summary>Scheme, host, port and path, with no trailing slash, e.g. https://moodyblues.example.com.</summary>
        public readonly string BaseUrl;

        public readonly string Key;

        public MoodyBluesConnection(string baseUrl, string key)
        {
            BaseUrl = baseUrl;
            Key = key;
        }

        /// <summary>Host (and port), for messages. Never includes the key.</summary>
        public string DisplayHost => Uri.TryCreate(BaseUrl, UriKind.Absolute, out Uri uri) ? uri.Authority : BaseUrl;

        /// <summary>The key's kind as the dashboard names it, for messages.</summary>
        public static string KindName(string keyPrefix) => keyPrefix == UploadKeyPrefix ? "upload" : "record";

        /// <summary>
        /// Parses <c>https://mbr_...@host[:port][/path]</c> (or <c>mbu_</c>), where
        /// <paramref name="expectedPrefix"/> is the kind of key the caller needs. Plain http is
        /// accepted only for localhost, 127.0.0.1 and ::1, since the key would otherwise cross
        /// the network in the clear.
        /// </summary>
        public static bool TryParse(string text, string expectedPrefix, out MoodyBluesConnection connection, out string error)
        {
            connection = default;
            string kind = KindName(expectedPrefix);
            string trimmed = text?.Trim() ?? "";

            if (trimmed.Length == 0)
            {
                error = MoodyBluesProjectSettings.NotSetMessage;
                return false;
            }

            if (!Uri.TryCreate(trimmed, UriKind.Absolute, out Uri uri) ||
                (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
            {
                error = $"The {kind} key should look like https://{expectedPrefix}...@your-server. Copy it again from the project page of the dashboard.";
                return false;
            }

            string key = Uri.UnescapeDataString(uri.UserInfo);
            string actualPrefix = key.StartsWith(RecordKeyPrefix, StringComparison.Ordinal) ? RecordKeyPrefix
                : key.StartsWith(UploadKeyPrefix, StringComparison.Ordinal) ? UploadKeyPrefix
                : null;
            if (actualPrefix != null && actualPrefix != expectedPrefix)
            {
                error = $"This is the {KindName(actualPrefix)} key ({actualPrefix}...), but the {kind} key " +
                        $"({expectedPrefix}...) is needed here. Copy the {kind} key from the project page of the dashboard.";
                return false;
            }

            if (!key.StartsWith(expectedPrefix, StringComparison.Ordinal) || key.Contains(":"))
            {
                error = $"The {kind} key is missing its {expectedPrefix}... part before the @. Copy it again from the project page of the dashboard.";
                return false;
            }

            if (!string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))
            {
                error = "The key should not contain ? or #. Copy it again from the project page of the dashboard.";
                return false;
            }

            if (uri.Scheme == Uri.UriSchemeHttp && !IsLocalHost(uri))
            {
                error = $"The key uses plain http:// to {uri.Host}, which would send it unencrypted. " +
                        "Use an https:// server. (http:// is only accepted for localhost, 127.0.0.1 and ::1.)";
                return false;
            }

            connection = new MoodyBluesConnection($"{uri.Scheme}://{uri.Authority}{uri.AbsolutePath.TrimEnd('/')}", key);
            error = null;
            return true;
        }

        /// <summary>
        /// Checks a URL the server returned (the WebSocket URL, a scene upload URL) before a key or
        /// stream token is sent to it: same host and port as this connection, and the secure scheme
        /// that matches it (https/wss, or http/ws for the localhost-only plain case). Returns false,
        /// with a message saying what was wrong, otherwise.
        /// </summary>
        /// <param name="webSocket">True for ws/wss URLs, false for http/https ones.</param>
        public bool TryValidateServerUrl(string url, bool webSocket, out Uri parsed, out string error)
        {
            parsed = null;
            if (!Uri.TryCreate(BaseUrl, UriKind.Absolute, out Uri baseUri))
            {
                error = "the key is not a valid URL";
                return false;
            }

            if (!Uri.TryCreate(url, UriKind.Absolute, out Uri uri))
            {
                error = $"'{url}' is not a valid URL";
                return false;
            }

            bool secure = baseUri.Scheme == Uri.UriSchemeHttps;
            string expectedScheme = webSocket ? (secure ? "wss" : "ws") : (secure ? Uri.UriSchemeHttps : Uri.UriSchemeHttp);
            if (!string.Equals(uri.Scheme, expectedScheme, StringComparison.Ordinal))
            {
                error = $"'{uri.Scheme}://' is not the expected '{expectedScheme}://' for a server at {baseUri.Authority}";
                return false;
            }

            if (!string.Equals(uri.Host, baseUri.Host, StringComparison.OrdinalIgnoreCase) || uri.Port != baseUri.Port)
            {
                error = $"the server named {uri.Authority}, which is not the key's server ({baseUri.Authority})";
                return false;
            }

            if (!string.IsNullOrEmpty(uri.UserInfo))
            {
                error = "the URL contains credentials";
                return false;
            }

            parsed = uri;
            error = null;
            return true;
        }

        private static bool IsLocalHost(Uri uri)
        {
            string host = uri.Host;
            return string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase) ||
                   host == "127.0.0.1" || host == "[::1]" || host == "::1";
        }
    }
}
