/*
 * Copyright (c) 2023-2026 Beijing Yiqu Technology Co., Ltd.
 *
 * All Rights Reserved.
 *
 * The software and associated documentation (including but not limited to source code,
 * object code, documents, images, audio, and video files) are the intellectual property
 * of Beijing Yiqu Technology Co., Ltd.
 *
 * For commercial use or licensing inquiries, please contact:
 * Email: efunstudio@gmail.com
 * Website: https://efunstudio.cn
 */

#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace UIFormStudio.Editor
{
    internal static class Psd2UIFormPluginPathUtility
    {
        internal const string PluginAssemblyName = "UIFormStudio.Editor";

        private const string RuntimeDllFileName = "UIFormStudio.Editor.dll";
        private const string ScriptsFolderToken = "/Scripts/";
        private static string cachedPluginRootAssetPath;
        private static string cachedProjectRoot;

        internal static bool IsPackageInstallation => GetPluginRootAssetPath().StartsWith("Packages/", StringComparison.OrdinalIgnoreCase);

        internal static string GetPluginRootAssetPath()
        {
            if (!string.IsNullOrWhiteSpace(cachedPluginRootAssetPath))
            {
                return cachedPluginRootAssetPath;
            }

            if (string.Equals(typeof(StudioUGUIParser).Assembly.GetName().Name, PluginAssemblyName, StringComparison.Ordinal)
                && TryResolvePluginRootFromScriptAsset(out cachedPluginRootAssetPath))
            {
                return cachedPluginRootAssetPath;
            }

            if (TryResolvePluginRootFromRuntimeDll(out cachedPluginRootAssetPath))
            {
                return cachedPluginRootAssetPath;
            }

            return string.Empty;
        }

        private static bool TryResolvePluginRootFromScriptAsset(out string pluginRootAssetPath)
        {
            pluginRootAssetPath = string.Empty;

            var temp = ScriptableObject.CreateInstance<StudioUGUIParser>();
            try
            {
                var script = MonoScript.FromScriptableObject(temp);
                string scriptPath = script != null ? NormalizeAssetPath(AssetDatabase.GetAssetPath(script)) : string.Empty;
                int scriptsIndex = scriptPath.IndexOf(ScriptsFolderToken, StringComparison.OrdinalIgnoreCase);
                if (scriptsIndex <= 0)
                {
                    return false;
                }

                string candidate = scriptPath.Substring(0, scriptsIndex);
                if (!IsValidPluginRootAssetPath(candidate))
                {
                    return false;
                }

                pluginRootAssetPath = candidate;
                return true;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(temp);
            }
        }

        private static bool TryResolvePluginRootFromRuntimeDll(out string pluginRootAssetPath)
        {
            pluginRootAssetPath = string.Empty;

            string[] guids = AssetDatabase.FindAssets(Path.GetFileNameWithoutExtension(RuntimeDllFileName));
            for (int i = 0; i < guids.Length; i++)
            {
                string assetPath = NormalizeAssetPath(AssetDatabase.GUIDToAssetPath(guids[i]));
                if (!string.Equals(Path.GetFileName(assetPath), RuntimeDllFileName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string libsDirectory = NormalizeAssetPath(Path.GetDirectoryName(assetPath));
                string candidate = NormalizeAssetPath(Path.GetDirectoryName(libsDirectory));
                if (IsValidPluginRootAssetPath(candidate))
                {
                    pluginRootAssetPath = candidate;
                    return true;
                }
            }

            return false;
        }

        private static bool IsValidPluginRootAssetPath(string assetPath)
        {
            string normalizedPath = NormalizeAssetPath(assetPath);
            if (string.IsNullOrWhiteSpace(normalizedPath))
            {
                return false;
            }

            return AssetDatabase.IsValidFolder(normalizedPath + "/AIPrompts")
                || AssetDatabase.IsValidFolder(normalizedPath + "/Scripts")
                || AssetDatabase.IsValidFolder(normalizedPath + "/PSDReader");
        }

        private static string NormalizeAssetPath(string path)
        {
            return string.IsNullOrWhiteSpace(path)
                ? string.Empty
                : path.Replace("\\", "/").Trim();
        }

        internal static string GetPluginAssetPath(string pluginRelativePath)
        {
            string root = GetPluginRootAssetPath();
            if (string.IsNullOrWhiteSpace(root))
            {
                return string.Empty;
            }

            if (string.IsNullOrWhiteSpace(pluginRelativePath))
            {
                return root;
            }

            return root.TrimEnd('/', '\\') + "/" + pluginRelativePath.Replace("\\", "/").TrimStart('/');
        }

        internal static string GetPluginAbsolutePath(string pluginRelativePath)
        {
            return AssetPathToAbsolutePath(GetPluginAssetPath(pluginRelativePath));
        }

        internal static string GetWritablePluginAssetPath(string pluginRelativePath)
        {
            return IsPackageInstallation
                ? "Assets/UIFormStudio/" + pluginRelativePath.Replace('\\', '/').TrimStart('/')
                : GetPluginAssetPath(pluginRelativePath);
        }

        internal static string EnsureWritablePluginAssetCopy(string pluginRelativePath)
        {
            string source = GetPluginAssetPath(pluginRelativePath);
            string destination = GetWritablePluginAssetPath(pluginRelativePath);
            if (!IsPackageInstallation || File.Exists(AssetPathToAbsolutePath(destination)))
            {
                return destination;
            }

            if (!File.Exists(AssetPathToAbsolutePath(source)))
            {
                throw new FileNotFoundException("UIForm Studio package asset is missing.", source);
            }

            string directory = Path.GetDirectoryName(destination).Replace('\\', '/');
            string current = "Assets";
            foreach (string folder in directory.Substring("Assets/".Length).Split('/'))
            {
                string next = current + "/" + folder;
                if (!AssetDatabase.IsValidFolder(next) && string.IsNullOrEmpty(AssetDatabase.CreateFolder(current, folder)))
                {
                    throw new IOException("Unable to create UIForm Studio folder: " + next);
                }
                current = next;
            }

            if (!AssetDatabase.CopyAsset(source, destination))
            {
                throw new IOException("Unable to copy UIForm Studio asset to " + destination);
            }
            AssetDatabase.ImportAsset(destination, ImportAssetOptions.ForceSynchronousImport);
            return destination;
        }

        internal static string AssetPathToAbsolutePath(string assetPath)
        {
            if (string.IsNullOrWhiteSpace(assetPath))
            {
                return string.Empty;
            }

            string normalizedPath = assetPath.Replace('\\', '/');
            if (normalizedPath.StartsWith("Packages/", StringComparison.OrdinalIgnoreCase))
            {
                var package = UnityEditor.PackageManager.PackageInfo.FindForAssetPath(normalizedPath);
                if (package == null)
                {
                    throw new DirectoryNotFoundException("Unable to resolve Unity package: " + normalizedPath);
                }

                string relativePath = normalizedPath.Substring(package.assetPath.Length).TrimStart('/');
                return Path.GetFullPath(Path.Combine(package.resolvedPath, relativePath));
            }

            string projectRoot = GetProjectRoot();
            if (string.IsNullOrWhiteSpace(projectRoot))
            {
                return assetPath;
            }

            return Path.GetFullPath(Path.Combine(projectRoot, assetPath.Replace('/', Path.DirectorySeparatorChar)));
        }

        internal static string GetProjectRoot()
        {
            if (!string.IsNullOrWhiteSpace(cachedProjectRoot))
            {
                return cachedProjectRoot;
            }

            cachedProjectRoot = Directory.GetParent(Application.dataPath)?.FullName ?? string.Empty;
            return cachedProjectRoot;
        }
    }
}
#endif
