using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace UIFormStudio.Editor
{
    internal static class StudioPackage
    {
        [MenuItem("Tools/UIForm Studio/导出安装包")]
        private static void ChoosePath()
        {
            var path = EditorUtility.SaveFilePanel("导出 UIForm Studio", "", "UIFormStudio", "unitypackage");
            if (!string.IsNullOrEmpty(path)) Export(path);
        }

        internal static void Export(string path)
        {
            AssetDatabase.ExportPackage(GetPackageFiles(), path, ExportPackageOptions.Default);
            Debug.Log("已导出 UIForm Studio：" + path);
        }

        internal static string[] GetPackageFiles()
        {
            var root = Psd2UIFormPluginPathUtility.GetPluginRootAssetPath();

            if (string.IsNullOrEmpty(root))
                throw new InvalidOperationException("未找到 UIForm Studio。");
            var files = AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith(root + "/", StringComparison.Ordinal) && !AssetDatabase.IsValidFolder(p) && !p.EndsWith(".project-license", StringComparison.OrdinalIgnoreCase));
            return files.ToArray();
        }
    }
}
