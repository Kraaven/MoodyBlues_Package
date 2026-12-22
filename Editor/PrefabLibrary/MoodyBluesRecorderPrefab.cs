using System;
using System.Collections.Generic;
using MoodyBlues.EditorCore;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MoodyBlues.EditorTools
{
    /// <summary>
    /// Makes dragging the recorder prefab into a scene enough on its own: an instance added to a saved
    /// scene gets that scene's prefab library created and linked (an override on the instance, with
    /// Undo), and one added to an unsaved scene gets it on the first save. Without a library, spawned
    /// prefabs are not recorded. Prefab stages, preview scenes, Play mode and the prefab asset are
    /// never touched.
    /// </summary>
    [InitializeOnLoad]
    public static class MoodyBluesRecorderPrefab
    {
        public const string PrefabPath = "Packages/com.kraaven.moodyblues/Prefabs/MoodyBlues Recorder.prefab";

        private static readonly List<GameObject> Added = new();

        static MoodyBluesRecorderPrefab() => ObjectChangeEvents.changesPublished += OnChanges;

        public static GameObject Load() => AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);

        private static void OnChanges(ref ObjectChangeEventStream stream)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            for (int i = 0; i < stream.length; i++)
            {
                if (stream.GetEventType(i) != ObjectChangeKind.CreateGameObjectHierarchy) continue;

                stream.GetCreateGameObjectHierarchyEvent(i, out CreateGameObjectHierarchyEventArgs args);
                if (EditorUtility.EntityIdToObject(args.entityId) is GameObject go && go.GetComponentInChildren<MoodyBluesRuntimeManager>(true) != null)
                {
                    // Not from inside the event: linking a library changes objects and creates an asset.
                    if (Added.Count == 0) EditorApplication.delayCall += ProcessAdded;
                    Added.Add(go);
                }
            }
        }

        private static void ProcessAdded()
        {
            GameObject[] added = Added.ToArray();
            Added.Clear();
            foreach (GameObject go in added)
            {
                try
                {
                    OnAdded(go);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"MoodyBlues: could not set up the recorder prefab - {ex.Message}");
                }
            }
        }

        /// <summary>For an object just added to a scene; does nothing unless it holds a recorder prefab instance.</summary>
        internal static void OnAdded(GameObject added)
        {
            if (added == null || EditorApplication.isPlayingOrWillChangePlaymode) return;

            Scene scene = added.scene; // invalid for an asset; a prefab stage is a preview scene
            if (!scene.IsValid() || !scene.isLoaded || EditorSceneManager.IsPreviewScene(scene)) return;

            foreach (MoodyBluesRuntimeManager manager in added.GetComponentsInChildren<MoodyBluesRuntimeManager>(true))
            {
                if (!IsFromRecorderPrefab(manager)) continue;

                if (CountRecorders(scene) > 1)
                {
                    Debug.LogWarning(
                        $"MoodyBlues: scene '{scene.name}' now has more than one recorder. Only one of them records; delete the others.",
                        manager);
                    continue;
                }

                // An unsaved scene has no name for its library yet: see LinkOnFirstSave.
                if (!string.IsNullOrEmpty(scene.path) && manager.Library == null) MoodyBluesPrefabLibraryService.CollectNow(manager);
            }
        }

        /// <summary>Creates the library of a scene just saved for the first time. True if the scene changed.</summary>
        internal static bool LinkOnFirstSave(Scene scene)
        {
            if (string.IsNullOrEmpty(scene.path) || EditorSceneManager.IsPreviewScene(scene)) return false;

            MoodyBluesRuntimeManager manager = MoodyBluesPrefabLibraryService.FindManager(scene);
            if (manager == null || manager.Library != null || !IsFromRecorderPrefab(manager)) return false;
            if (!MoodyBluesPrefabLibraryService.HasRecorder(scene)) return false;

            return MoodyBluesPrefabLibraryService.CollectNow(manager) != null;
        }

        private static bool IsFromRecorderPrefab(Component component)
        {
            Component source = PrefabUtility.GetCorrespondingObjectFromOriginalSource(component);
            return source != null && source != component && AssetDatabase.GetAssetPath(source) == PrefabPath;
        }

        private static int CountRecorders(Scene scene)
        {
            int count = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                count += root.GetComponentsInChildren<MoodyBluesSessionManager>(true).Length;
            }
            return count;
        }

        /// <summary>A copied scene still points at the original's library; this says so as soon as the copy is imported.</summary>
        private sealed class SharedLibraryCheck : AssetPostprocessor
        {
            private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
            {
                List<string> scenes = null;
                foreach (string path in imported)
                {
                    if (path.StartsWith("Assets/", StringComparison.Ordinal) && path.EndsWith(".unity", StringComparison.Ordinal))
                    {
                        (scenes ??= new List<string>()).Add(path);
                    }
                }

                if (scenes != null) EditorApplication.delayCall += () => CheckScenes(scenes);
            }
        }

        /// <summary>Warns for each of these scenes' libraries that another recorded scene uses too.</summary>
        internal static void CheckScenes(IReadOnlyList<string> scenePaths)
        {
            foreach (string scenePath in scenePaths)
            {
                if (!MoodyBluesRecorderScenes.IsRecorderScene(scenePath)) continue;

                foreach (string path in AssetDatabase.GetDependencies(scenePath, recursive: true))
                {
                    if (AssetDatabase.GetMainAssetTypeAtPath(path) != typeof(MoodyBluesPrefabLibrary)) continue;
                    var library = AssetDatabase.LoadAssetAtPath<MoodyBluesPrefabLibrary>(path);
                    if (library != null) MoodyBluesPrefabLibraryService.WarnIfShared(library);
                }
            }
        }
    }
}
