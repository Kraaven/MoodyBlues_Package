using System;
using System.IO;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace MoodyBlues.EditorCore
{
    /// <summary>
    /// The "Focus" tag: objects that have it can be followed in the web viewer. The tag is added to the
    /// project when the Editor loads; a project that already has it is not written to.
    /// </summary>
    [InitializeOnLoad]
    public static class MoodyBluesFocusTag
    {
        public const string Name = "Focus";

        private const string TagManagerPath = "ProjectSettings/TagManager.asset";

        static MoodyBluesFocusTag()
        {
            EditorApplication.delayCall += EnsureWhenReady;
        }

        private static void EnsureWhenReady()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += EnsureWhenReady;
                return;
            }

            Ensure(Name);
        }

        /// <summary>
        /// Appends <paramref name="tag"/> to the project's tags if it is not there; the other tags stay as
        /// they are. Returns false, with a warning, if it could not be added.
        /// </summary>
        public static bool Ensure(string tag)
        {
            if (Array.IndexOf(InternalEditorUtility.tags, tag) >= 0) return true;

            string problem;
            try
            {
                var file = new FileInfo(TagManagerPath);
                if (file.Exists && file.IsReadOnly) problem = TagManagerPath + " is read-only";
                else
                {
                    InternalEditorUtility.AddTag(tag);
                    if (Array.IndexOf(InternalEditorUtility.tags, tag) >= 0) return true;
                    problem = "Unity did not accept it";
                }
            }
            catch (Exception e)
            {
                problem = e.Message;
            }

            Debug.LogWarning($"MoodyBlues: could not add the \"{tag}\" tag ({problem}). Add it in Project Settings > Tags and Layers.");
            return false;
        }
    }
}
