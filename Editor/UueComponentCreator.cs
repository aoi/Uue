using System.IO;
using UnityEditor;
using UnityEditor.ProjectWindowCallback;
using UnityEngine;

namespace Uue.Editor
{
    /// <summary>Creates a Uue component folder with matching C#, UXML, and USS files.</summary>
    static class UueComponentCreator
    {
        [MenuItem("Assets/Create/Uue Component", false, 81)]
        static void BeginCreate()
        {
            var action = ScriptableObject.CreateInstance<CreateUueComponentAction>();
            ProjectWindowUtil.StartNameEditingIfProjectWindowExists(
#if UNITY_6000_4_OR_NEWER
                EntityId.None,
#else
                0,
#endif
                action,
                "NewComponent",
                null,
                null);
        }

        internal static bool TryCreate(string parentDirectory, string rawName, out string componentDirectory, out string error)
        {
            componentDirectory = null;
            error = null;

            string componentName = UueComponentTemplate.NormalizeComponentName(rawName);
            if (!UueComponentTemplate.IsValidComponentName(componentName))
            {
                error = "Component name must be a PascalCase identifier, such as TodoItem.";
                return false;
            }

            if (string.IsNullOrEmpty(parentDirectory) || !Directory.Exists(parentDirectory))
            {
                error = "Select a folder in the Project window before creating a Uue component.";
                return false;
            }

            componentDirectory = Path.Combine(parentDirectory, componentName);
            string scriptPath = Path.Combine(componentDirectory, componentName + ".cs");
            string uxmlPath = Path.Combine(componentDirectory, componentName + ".uxml");
            string ussPath = Path.Combine(componentDirectory, componentName + ".uss");
            if (Directory.Exists(componentDirectory) || File.Exists(scriptPath) || File.Exists(uxmlPath) || File.Exists(ussPath))
            {
                error = componentName + " already exists in the selected folder.";
                return false;
            }

            string ns = UueComponentTemplate.FindNamespace(parentDirectory);
            if (!UueComponentTemplate.IsValidNamespace(ns))
                ns = string.Empty;

            Directory.CreateDirectory(componentDirectory);
            File.WriteAllText(scriptPath, UueComponentTemplate.BuildScript(componentName, ns));
            File.WriteAllText(uxmlPath, UueComponentTemplate.BuildUxml(componentName, ns));
            File.WriteAllText(ussPath, UueComponentTemplate.BuildUss(componentName));
            return true;
        }

#if UNITY_6000_4_OR_NEWER
        sealed class CreateUueComponentAction : AssetCreationEndAction
        {
            public override void Action(EntityId entityId, string pathName, string resourceFile)
            {
#else
        sealed class CreateUueComponentAction : EndNameEditAction
        {
            public override void Action(int instanceId, string pathName, string resourceFile)
            {
#endif
                string parentDirectory = Path.GetDirectoryName(pathName);
                string rawName = Path.GetFileName(pathName);
                if (!TryCreate(parentDirectory, rawName, out string componentDirectory, out string error))
                {
                    EditorUtility.DisplayDialog("Uue Component", error, "OK");
                    return;
                }

                AssetDatabase.Refresh();
                string assetPath = componentDirectory.Replace('\\', '/');
                Object folder = AssetDatabase.LoadAssetAtPath<Object>(assetPath);
                if (folder != null)
                {
                    Selection.activeObject = folder;
                    EditorGUIUtility.PingObject(folder);
                }
            }
        }
    }
}
