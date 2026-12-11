using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace UIFormStudio.Editor
{
    internal static class StudioStyleBridge
    {
        internal static void Draw(Psd2UIFormConverter converter)
        {
            var method = Type.GetType("UIStyleStudio.Editor.StyleWindow, UIStyleStudio.Editor")
                ?.GetMethod("ShowForPrefab", BindingFlags.Static | BindingFlags.Public);
            if (method == null) return;
            string path = AssetDatabase.GUIDToAssetPath(converter.Document.uiFormGuid);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            using (new EditorGUI.DisabledScope(prefab == null))
                if (GUILayout.Button(new GUIContent("将生成结果转为手绘风格…", "打开独立转风格窗口；仅传入已生成的 UIForm，不修改 PSD 编辑预制体。"), GUILayout.Height(28)))
                    method.Invoke(null, new object[] { prefab });
        }
    }
}
