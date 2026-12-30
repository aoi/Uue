using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Uue.Editor
{
    /// <summary>Resolves Uue asset and filesystem paths for both Assets/ and Packages/ installs.</summary>
    public static class UuePackagePaths
    {
        const string AsmdefGuid = "312378f19d3a8c343a44318661faf164";

        public static string AssetRoot
        {
            get
            {
                string asmdefPath = AssetDatabase.GUIDToAssetPath(AsmdefGuid);
                if (string.IsNullOrEmpty(asmdefPath))
                    throw new InvalidOperationException("Uue.asmdef was not found.");

                return Path.GetDirectoryName(asmdefPath).Replace('\\', '/');
            }
        }

        public static string AssetPath(string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath))
                return AssetRoot;

            return AssetRoot + "/" + relativePath.Replace('\\', '/').TrimStart('/');
        }

        public static string ToFullPath(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath))
                throw new ArgumentException("Asset path is empty.", nameof(assetPath));

            string normalized = assetPath.Replace('\\', '/');
            UnityEditor.PackageManager.PackageInfo info = UnityEditor.PackageManager.PackageInfo.FindForAssetPath(normalized);
            if (info != null && normalized.StartsWith("Packages/", StringComparison.Ordinal))
            {
                string relative = normalized.Substring(info.assetPath.Length).TrimStart('/');
                return Path.GetFullPath(Path.Combine(info.resolvedPath, relative));
            }

            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            return Path.GetFullPath(Path.Combine(projectRoot ?? "", normalized));
        }
    }
}
