using System;
using System.Collections.Generic;
using UnityEditor;

namespace MoodyBlues.EditorCore
{
    /// <summary>
    /// Which scenes have a recorder, read from asset dependencies without opening them. Here rather than with
    /// the export tools so the build's key step works without UnityGLTF.
    /// </summary>
    public static class MoodyBluesRecorderScenes
    {
        private static string _sessionManagerScriptPath;

        /// <summary>Path of the MoodyBluesSessionManager script, which every recorded scene depends on.</summary>
        private static string SessionManagerScriptPath
        {
            get
            {
                if (_sessionManagerScriptPath != null) return _sessionManagerScriptPath;

                foreach (string guid in AssetDatabase.FindAssets($"t:MonoScript {nameof(MoodyBluesSessionManager)}"))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    var script = AssetDatabase.LoadAssetAtPath<MonoScript>(path);
                    if (script != null && script.GetClass() == typeof(MoodyBluesSessionManager))
                    {
                        _sessionManagerScriptPath = path;
                        break;
                    }
                }

                return _sessionManagerScriptPath ?? string.Empty;
            }
        }

        /// <summary>True if the asset (a scene or a prefab) contains a MoodyBluesSessionManager, directly or through a prefab.</summary>
        public static bool IsRecorderScene(string scenePath)
        {
            string script = SessionManagerScriptPath;
            if (string.IsNullOrEmpty(script) || string.IsNullOrEmpty(scenePath)) return false;
            return Array.IndexOf(AssetDatabase.GetDependencies(scenePath, recursive: true), script) >= 0;
        }

        /// <summary>
        /// The config a scene uses, read from its dependencies without opening it. Null if the scene
        /// references none; the first one if it references several.
        /// </summary>
        public static MoodyBluesClientConfig PeekConfig(string scenePath)
        {
            foreach (string path in AssetDatabase.GetDependencies(scenePath, recursive: true))
            {
                if (AssetDatabase.GetMainAssetTypeAtPath(path) == typeof(MoodyBluesClientConfig))
                {
                    return AssetDatabase.LoadAssetAtPath<MoodyBluesClientConfig>(path);
                }
            }
            return null;
        }

        /// <summary>
        /// True if a build of these scenes can record: one of them, or a prefab under a Resources folder (which
        /// the game may instantiate), has a recorder whose recording is not switched off.
        /// </summary>
        public static bool AnyRecords(IEnumerable<string> scenePaths)
        {
            foreach (string path in scenePaths)
            {
                if (Records(path)) return true;
            }

            foreach (string guid in AssetDatabase.FindAssets("t:Prefab"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.Contains("/Resources/") && Records(path)) return true;
            }

            return false;
        }

        private static bool Records(string path)
        {
            if (!IsRecorderScene(path)) return false;
            MoodyBluesClientConfig config = PeekConfig(path);
            return config == null || config.RecordingEnabled;
        }
    }
}
