using System.IO;
using UnityEditor;
using UnityEngine;

namespace Uue.Editor
{
    /// <summary>Warns when a component UXML or USS uses a class that is neither BEM nor shared.</summary>
    sealed class UueBemCheckPostprocessor : AssetPostprocessor
    {
        static void OnPostprocessAllAssets(
            string[] importedAssets,
            string[] deletedAssets,
            string[] movedAssets,
            string[] movedFromAssetPaths)
        {
            foreach (string assetPath in importedAssets)
                CheckAsset(assetPath);
            foreach (string assetPath in movedAssets)
                CheckAsset(assetPath);
        }

        static void CheckAsset(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath))
                return;

            string extension = Path.GetExtension(assetPath);
            if (extension != ".uss" && extension != ".uxml")
                return;

            string directory = Path.GetDirectoryName(assetPath);
            string stem = Path.GetFileNameWithoutExtension(assetPath);
            if (string.IsNullOrEmpty(directory) || !UueBemCheck.IsComponentPair(directory, stem))
                return;

            string uxmlPath = Path.Combine(directory, stem + ".uxml");
            string ussPath = Path.Combine(directory, stem + ".uss");
            string uxmlText = File.ReadAllText(uxmlPath);
            string ussText = File.ReadAllText(ussPath);
            string block = UueElement.ToElementName(stem);
            var shared = UueBemCheck.CollectSharedClasses(ussPath, ussText);
            var violations = UueBemCheck.FindViolations(block, uxmlText, ussText, shared);
            foreach (string className in violations)
            {
                Debug.LogWarning(
                    $"[Uue] {stem}: class '{className}' is neither BEM for '{block}' nor a shared imported class.",
                    AssetDatabase.LoadAssetAtPath<Object>(assetPath.Replace('\\', '/')));
            }
        }
    }
}
