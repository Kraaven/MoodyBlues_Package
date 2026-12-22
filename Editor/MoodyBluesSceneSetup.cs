using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MoodyBlues.EditorTools
{
    /// <summary>
    /// MoodyBlues > Set Up This Scene: puts a MoodyBluesSessionManager and a MoodyBluesRuntimeManager into the
    /// scene if it lacks them, on one object as in the sample scenes, and collects the scene's prefab library.
    /// A scene with neither gets an instance of the recorder prefab (see <see cref="MoodyBluesRecorderPrefab"/>).
    /// Running it again changes nothing.
    /// </summary>
    public static class MoodyBluesSceneSetup
    {
        public const string HostName = "MoodyBluesSessionRecorder";

        /// <summary>Sets up the scene and returns a sentence saying what was done (also logged by the menu item).</summary>
        public static string SetUp(Scene scene)
        {
            var done = new List<string>();
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Set Up MoodyBlues Scene");
            int group = Undo.GetCurrentGroup();

            MoodyBluesSessionManager session = Find<MoodyBluesSessionManager>(scene);
            MoodyBluesRuntimeManager runtime = Find<MoodyBluesRuntimeManager>(scene);

            GameObject host = session != null ? session.gameObject : runtime != null ? runtime.gameObject : null;
            if (host == null && MoodyBluesRecorderPrefab.Load() is GameObject prefab && prefab != null)
            {
                host = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                host.name = HostName;
                PrefabUtility.RecordPrefabInstancePropertyModifications(host);
                Undo.RegisterCreatedObjectUndo(host, "Create " + HostName);
                session = host.GetComponent<MoodyBluesSessionManager>();
                runtime = host.GetComponent<MoodyBluesRuntimeManager>();
                done.Add($"created '{HostName}' from the recorder prefab");
                done.Add("added MoodyBluesSessionManager");
                done.Add("added MoodyBluesRuntimeManager");
            }

            if (host == null)
            {
                host = new GameObject(HostName);
                SceneManager.MoveGameObjectToScene(host, scene);
                Undo.RegisterCreatedObjectUndo(host, "Create " + HostName);
                done.Add($"created '{HostName}'");
            }

            if (session == null)
            {
                session = Undo.AddComponent<MoodyBluesSessionManager>(host);
                done.Add("added MoodyBluesSessionManager");
            }

            if (runtime == null)
            {
                runtime = Undo.AddComponent<MoodyBluesRuntimeManager>(host);
                done.Add("added MoodyBluesRuntimeManager");
            }

            if (done.Count > 0) EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = host;

            string library;
            bool createdLibrary = false;
            if (string.IsNullOrEmpty(scene.path))
            {
                library = "the prefab library was not collected because the scene is not saved yet (save it, then use MoodyBlues > Collect Prefabs; with the recorder prefab, the first save does it)";
            }
            else
            {
                bool hadLibrary = runtime.Library != null;
                MoodyBluesPrefabLibraryService.CollectNow(runtime);
                createdLibrary = !hadLibrary;
                library = hadLibrary ? "refreshed the prefab library" : "created and filled the prefab library";
            }

            Undo.CollapseUndoOperations(group);

            var sb = new StringBuilder($"Scene '{scene.name}': ");
            sb.Append(done.Count == 0 ? "already set up; " : string.Join(", ", done) + "; ");
            sb.Append(library).Append('.');
            if (done.Count > 0 || createdLibrary) sb.Append(" Save the scene to keep the changes.");
            return sb.ToString();
        }

        /// <summary>True if the open scene has a MoodyBluesSessionManager (the recorder).</summary>
        public static bool HasRecorder(Scene scene) => Find<MoodyBluesSessionManager>(scene) != null;

        /// <summary>The scene's MoodyBluesSessionManager, or null.</summary>
        public static MoodyBluesSessionManager FindRecorder(Scene scene) => Find<MoodyBluesSessionManager>(scene);

        private static T Find<T>(Scene scene) where T : Component
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                T found = root.GetComponentInChildren<T>(includeInactive: true);
                if (found != null) return found;
            }
            return null;
        }
    }
}
