using System;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace MoodyBlues.Installer
{
    /// <summary>
    /// Installs UnityGLTF, which MoodyBlues needs to export scenes. UnityGLTF is not on the Unity registry, and a
    /// package.json cannot depend on a git URL, so this asks once per Editor session and adds it by git URL.
    /// This assembly has no reference to UnityGLTF or to the rest of the MoodyBlues Editor tools, and it is
    /// compiled only while UnityGLTF (at least <see cref="MinimumVersion"/>) is missing: once it is installed
    /// this assembly disappears.
    /// </summary>
    [InitializeOnLoad]
    public static class UnityGltfInstaller
    {
        public const string PackageName = "org.khronos.unitygltf";
        public const string MinimumVersion = "2.25.1";
        public const string GitUrl = "https://github.com/KhronosGroup/UnityGLTF.git#release/" + MinimumVersion;

        private const string Title = "MoodyBlues";
        private const string AskedKey = "MoodyBlues.Installer.AskedThisSession";

        private static AddRequest _request;

        static UnityGltfInstaller()
        {
            // SessionState survives script reloads but not an Editor restart: once per Editor session.
            if (SessionState.GetBool(AskedKey, false)) return;
            SessionState.SetBool(AskedKey, true);
            EditorApplication.delayCall += AskOnce;
        }

        private static void AskOnce()
        {
            if (Application.isBatchMode)
            {
                Debug.LogWarning($"MoodyBlues: UnityGLTF {MinimumVersion} or newer is missing, so scenes cannot be exported. " +
                                 $"Add \"{PackageName}\": \"{GitUrl}\" to Packages/manifest.json, or use MoodyBlues > Install UnityGLTF.");
                return;
            }

            if (EditorUtility.DisplayDialog(Title, "MoodyBlues needs UnityGLTF to export scenes. Install it now?", "Install", "Not now"))
            {
                Install();
            }
        }

        [MenuItem("MoodyBlues/Install UnityGLTF", priority = 60)]
        public static void Install()
        {
            if (_request != null && !_request.IsCompleted) return;

            Debug.Log($"MoodyBlues: installing UnityGLTF from {GitUrl} ...");
            _request = Client.Add(GitUrl);
            EditorApplication.update += Poll;
        }

        private static void Poll()
        {
            if (_request == null) { EditorApplication.update -= Poll; return; }

            if (!_request.IsCompleted)
            {
                if (!Application.isBatchMode) EditorUtility.DisplayProgressBar(Title, "Installing UnityGLTF...", 0.5f);
                return;
            }

            EditorApplication.update -= Poll;
            EditorUtility.ClearProgressBar();

            if (_request.Status == StatusCode.Success)
            {
                Debug.Log($"MoodyBlues: installed {_request.Result.displayName} {_request.Result.version}. Unity will recompile.");
            }
            else
            {
                string error = _request.Error?.message ?? "unknown error";
                string advice = "UnityGLTF is installed from GitHub with Git. Check that Git is installed and on your PATH, and that you are online.";
                Debug.LogError($"MoodyBlues: could not install UnityGLTF - {error}\n{advice}");
                if (!Application.isBatchMode)
                {
                    EditorUtility.DisplayDialog(Title, $"UnityGLTF could not be installed.\n\n{error}\n\n{advice}", "OK");
                }
            }
            _request = null;
        }
    }
}
