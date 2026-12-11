using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace UIFormStudio.Editor
{
    internal sealed class StudioGroupImages : EditorWindow
    {
        private PsdLayerNode node;
        private Psd2UIFormConverter converter;
        private StudioArtSources sources;
        private string sourcePath, error;
        private bool[] starts;
        private bool stretch;
        private Vector2 scroll;
        private Texture2D preview;

        internal static PsdLayerNode FindMergedParent(PsdLayerNode node)
        {
            for (var current = node.transform.parent; current != null; current = current.parent)
                if (current.TryGetComponent<PsdLayerNode>(out var parent) && (parent.IsMergedPsdGroup || parent.IsArtMerged)) return parent;
            return null;
        }

        private static bool Editable(PsdLayerNode node, Psd2UIFormConverter converter)
        {
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            return node != null && converter != null && stage != null && stage.prefabContentsRoot == converter.gameObject &&
                node.transform.IsChildOf(converter.transform) && !EditorApplication.isPlayingOrWillChangePlaymode;
        }

        private static string SelectionProblem(PsdLayerNode[] nodes, Psd2UIFormConverter converter)
        {
            if (nodes.Length < 2 || nodes.Any(node => !Editable(node, converter))) return "请在同一个 _StudioEditor.prefab 的编辑模式中选择至少两个节点。";
            if (nodes.Any(node => node.transform.parent != nodes[0].transform.parent)) return "请选择同一父节点下的图层；不同容器不能合为一张 Image。";
            foreach (var node in nodes)
            {
                if (!node.gameObject.activeInHierarchy || FindMergedParent(node) != null) return node.name + " 未显示或已并入父组。请选择可见的节点。";
                if (node.HasReuseReference || node.HasReusePrefabReference || node.HasMissingSource || node.IsUnassignedSource)
                    return node.name + " 缺少独立的 PSD 图层绑定。请选择来源节点。";
            }
            return null;
        }

        internal static void DrawSelection(PsdLayerNode[] nodes)
        {
            var converter = nodes[0].GetComponentInParent<Psd2UIFormConverter>(true);
            EditorGUILayout.LabelField("PSD 节点合图 / 拆图", EditorStyles.boldLabel);
            var reason = SelectionProblem(nodes, converter);
            if (reason != null) EditorGUILayout.HelpBox(reason, MessageType.Info);
            else if (nodes.Max(node => node.transform.GetSiblingIndex()) - nodes.Min(node => node.transform.GetSiblingIndex()) + 1 > nodes.Length)
                EditorGUILayout.HelpBox("中间未选的图层不会合入。合图按所选源层的最底层位置绘制，重叠处的遮挡关系可能改变。", MessageType.Warning);
            using (new EditorGUI.DisabledScope(reason != null))
                if (GUILayout.Button("将选中的 " + nodes.Length + " 个节点合为一张 Image"))
                {
                    try { Selection.activeGameObject = MergeSelection(nodes, converter).gameObject; }
                    catch (Exception ex) { EditorUtility.DisplayDialog("PSD 多选合图", ex.Message, "确定"); return; }
                    GUIUtility.ExitGUI();
                }
        }

        internal static PsdLayerNode MergeSelection(PsdLayerNode[] nodes, Psd2UIFormConverter converter)
        {
            string reason = SelectionProblem(nodes, converter);
            if (reason != null) throw new InvalidOperationException(reason);
            var workPath = converter.PsdAssetName;
            var originals = nodes.Select(node => SourcePath(node, converter)).Where(path => path != workPath).Distinct().ToArray();
            if (originals.Length > 1) throw new InvalidOperationException("所选节点绑定了不同的分层原稿，无法保证图层和坐标一致。");
            string output = converter.GetUIFormImagesOutputDir();
            if (string.IsNullOrEmpty(output)) throw new InvalidOperationException("请先设置图片输出目录。");
            using (var source = StudioArtSources.OpenSelection(nodes, converter, originals.FirstOrDefault() ?? workPath))
            {
                var part = source.RenderMerged(output);
                PsdLayerNode group = null;
                WithUndo("合并所选 PSD 节点", () => group = PsdLayerNode.GroupSelection(nodes, source.guid, part));
                return group;
            }
        }

        internal static void DrawSelectedGroup(PsdLayerNode node)
        {
            var converter = node.GetComponentInParent<Psd2UIFormConverter>(true);
            if (converter == null) return;
            EditorGUILayout.LabelField("PSD 节点合图 / 拆图", EditorStyles.boldLabel);
            bool editable = Editable(node, converter);
            var parent = FindMergedParent(node);
            string reason = !editable ? "请在编辑模式打开此 PSD 的 _StudioEditor.prefab。" :
                !node.gameObject.activeInHierarchy ? "请选中可见的节点或其合图父组。" : parent != null ? "此层已并入父组 " + parent.name :
                node.HasReuseReference || node.HasReusePrefabReference ? "此节点复用了其他资源，请选中来源节点。" : null;
            using (new EditorGUI.DisabledScope(reason != null))
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("合图为一张 Image"))
                {
                    try
                    {
                        using (var source = StudioArtSources.Open(node, converter, SourcePath(node, converter)))
                        {
                            var starts = new bool[source.layers.Count];
                            starts[0] = true;
                            Apply(node, converter, source, starts, false);
                        }
                    }
                    catch (Exception ex) { EditorUtility.DisplayDialog("PSD 合图", ex.Message, "确定"); }
                }
                if (GUILayout.Button("按 PSD 源层拆图…"))
                {
                    var window = CreateInstance<StudioGroupImages>();
                    window.titleContent = new GUIContent("按 PSD 源层拆图");
                    window.minSize = new Vector2(520, 330);
                    window.node = node;
                    window.converter = converter;
                    window.stretch = node.UIType == GUIType.Background || node.name.IndexOf("Background", StringComparison.OrdinalIgnoreCase) >= 0;
                    window.Load(SourcePath(node, converter));
                    window.ShowUtility();
                }
            }
            if (reason != null) EditorGUILayout.HelpBox(reason, MessageType.Info);
            if (node.IsSelectionGroup)
            {
                using (new EditorGUI.DisabledScope(reason != null))
                    if (GUILayout.Button("还原合图前的节点"))
                    {
                        try { WithUndo("还原合图前的节点", () => Selection.objects = node.RestoreSelectionGroup()); }
                        catch (Exception ex) { EditorUtility.DisplayDialog("PSD 多选合图", ex.Message, "确定"); return; }
                        GUIUtility.ExitGUI();
                    }
            }
            else if (editable && (node.HasArtOverride || node.IsMergedPsdGroup) && GUILayout.Button("恢复节点原设置"))
                WithUndo("恢复节点原设置", () => {
                    if (node.HasArtOverride) node.RestoreArtOutput();
                    else { node.SetGroupImage(false); converter.ApplyGroupDerivedStates(); node.RefreshUIHelper(true); }
                });
        }

        private static string SourcePath(PsdLayerNode node, Psd2UIFormConverter converter)
            => node.HasStudioArt ? AssetDatabase.GUIDToAssetPath(node.ArtSourceGuid) : converter.PsdAssetName;

        internal static void Apply(PsdLayerNode node, Psd2UIFormConverter converter, StudioArtSources source, bool[] starts, bool stretch)
        {
            if (!Editable(node, converter) || !node.gameObject.activeInHierarchy || FindMergedParent(node) != null)
                throw new InvalidOperationException("请重新选中编辑预制体中的可见节点。");
            string output = converter.GetUIFormImagesOutputDir();
            if (string.IsNullOrEmpty(output)) throw new InvalidOperationException("请先设置图片输出目录。");
            var parts = source.Render(starts, stretch, output);
            WithUndo("设置 PSD 节点出图", () => node.SetArtOutput(source.guid, parts));
        }

        private static void WithUndo(string label, Action action)
        {
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(label);
            try { action(); Undo.CollapseUndoOperations(group); }
            catch { Undo.RevertAllDownToGroup(group); throw; }
        }

        private void Load(string path)
        {
            ClearPreview();
            sources?.Dispose();
            sources = null;
            sourcePath = path;
            error = null;
            try
            {
                sources = StudioArtSources.Open(node, converter, path);
                starts = new bool[sources.layers.Count];
                starts[0] = true;
                if (starts.Length > 1) starts[1] = true;
            }
            catch (Exception ex) { error = ex.Message; }
        }

        private void ClearPreview()
        {
            if (preview != null) DestroyImmediate(preview);
            preview = null;
        }

        private void OnDisable() { ClearPreview(); sources?.Dispose(); sources = null; }

        private void OnGUI()
        {
            if (!Editable(node, converter)) { Close(); return; }
            EditorGUILayout.LabelField(node.name, EditorStyles.boldLabel);
            EditorGUILayout.LabelField("图层来源", Path.GetFileName(sourcePath));
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("工作 PSD")) Load(converter.PsdAssetName);
                string work = converter.PsdAssetName;
                string stem = Path.ChangeExtension(work, null);
                if (stem.EndsWith("_UGUI", StringComparison.OrdinalIgnoreCase))
                {
                    var original = new[] { ".psd", ".psb" }.Select(ext => stem.Substring(0, stem.Length - 5) + ext).FirstOrDefault(File.Exists);
                    if (original != null && GUILayout.Button("读取同名分层原稿")) Load(original);
                }
                if (GUILayout.Button("选择分层 PSD / PSB…"))
                {
                    var file = EditorUtility.OpenFilePanelWithFilters("选择项目中的分层原稿", Path.GetDirectoryName(work), new[] { "Photoshop", "psd,psb" });
                    if (!string.IsNullOrEmpty(file)) Load(FileUtil.GetProjectRelativePath(file));
                }
            }
            if (!string.IsNullOrEmpty(error)) EditorGUILayout.HelpBox(error, MessageType.Warning);
            if (sources == null) return;
            if (sources.layers.Count == 1)
                EditorGUILayout.HelpBox("当前文件只保留一个可见源层。可以读取压平前的分层原稿，或在 Photoshop 中将智能对象展开成图层后保存工作副本。", MessageType.Info);
            EditorGUILayout.LabelField("源层从底到顶排列。勾选一行，从这一层开始另出一张图。", EditorStyles.wordWrappedLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("每层一张")) for (int index = 0; index < starts.Length; index++) starts[index] = true;
                if (GUILayout.Button("底层 + 其余合图")) for (int index = 0; index < starts.Length; index++) starts[index] = index < 2;
            }
            scroll = EditorGUILayout.BeginScrollView(scroll);
            int number = 0;
            for (int index = 0; index < starts.Length; index++)
            {
                var layer = sources.layers[index];
                using (new EditorGUILayout.HorizontalScope())
                {
                    using (new EditorGUI.DisabledScope(index == 0))
                        starts[index] = EditorGUILayout.Toggle(starts[index], GUILayout.Width(18));
                    if (starts[index]) number++;
                    GUILayout.Label("图 " + number, GUILayout.Width(42));
                    GUILayout.Label(new GUIContent(layer.path, "PSD #" + layer.id), EditorStyles.wordWrappedLabel);
                    if (GUILayout.Button("预览", GUILayout.Width(42)))
                    {
                        ClearPreview();
                        try { preview = sources.Preview(index); }
                        catch (Exception ex) { error = ex.Message; }
                    }
                }
            }
            EditorGUILayout.EndScrollView();
            if (preview != null) EditorGUI.DrawPreviewTexture(GUILayoutUtility.GetRect(100, 110, GUILayout.ExpandWidth(true)), preview, null, ScaleMode.ScaleToFit);
            stretch = EditorGUILayout.ToggleLeft("把第一张作为可拉伸底板（保留圆角和透明边）", stretch);
            using (new EditorGUI.DisabledScope(number < 2))
                if (GUILayout.Button("拆为 " + number + " 个子节点"))
                {
                    try { Apply(node, converter, sources, starts, stretch); Close(); }
                    catch (Exception ex) { error = ex.Message; }
                }
        }
    }
}
