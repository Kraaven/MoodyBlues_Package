using UnityEditor;
using UnityEngine;

namespace MoodyBlues.EditorTools
{
    /// <summary>The MoodyBlues mark as Editor textures, picked for the current Editor theme.</summary>
    internal static class MoodyBluesIcons
    {
        private const string Folder = "Packages/com.kraaven.moodyblues/Editor/Icons/";

        /// <summary>The 64px mark, for headers. Null if the asset is missing.</summary>
        internal static Texture2D Mark => Load("mark");

        /// <summary>The small-size drawing, for window tabs. Null if the asset is missing.</summary>
        internal static Texture2D Tab => Load("tab");

        private static Texture2D Load(string name)
        {
            string theme = EditorGUIUtility.isProSkin ? "dark" : "light";
            return AssetDatabase.LoadAssetAtPath<Texture2D>($"{Folder}MoodyBlues-{name}-{theme}.png");
        }
    }
}
