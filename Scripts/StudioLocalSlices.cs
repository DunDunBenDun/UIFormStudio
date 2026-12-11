using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using cn.efunstudio.psdreader.PsdParser;

namespace UIFormStudio.Editor
{
    public sealed partial class PsdLayerNode
    {
        [SerializeField, HideInInspector] private Sprite studioSlice;
        [SerializeField, HideInInspector] private Rect studioSliceRect;
        [SerializeField, HideInInspector] private PsdLayerNode[] studioHiddenClips;
        internal bool UsesStudioSlice => studioSlice != null && StudioLocalSlices.IsGraphic(this);
        internal Sprite StudioSlice => UsesStudioSlice ? studioSlice : null;
        internal PsdLayerNode[] SliceClips => UsesStudioSlice && studioHiddenClips != null ? studioHiddenClips : Array.Empty<PsdLayerNode>();
        internal bool IncludesSliceClip(PsdLayerNode layer) => Array.IndexOf(SliceClips, layer) >= 0;
        internal string SliceSelectionKey(Transform root) => string.IsNullOrEmpty(persistentId)
            ? AnimationUtility.CalculateTransformPath(transform, root) : persistentId;

        internal void SetStudioSlice(Sprite sprite, Rect rect, PsdLayerNode[] clips)
        {
            Undo.RecordObject(this, "设置 Photoshop 切图");
            var previouslyHidden = studioHiddenClips ?? Array.Empty<PsdLayerNode>();
            foreach (var old in previouslyHidden)
                if (old != null && !clips.Contains(old)) SetClipActive(old, true);
            studioHiddenClips = clips.Where(clip => clip.gameObject.activeSelf || previouslyHidden.Contains(clip)).ToArray();
            foreach (var clip in studioHiddenClips) SetClipActive(clip, false);
            studioSlice = sprite;
            studioSliceRect = rect;
            EditorUtility.SetDirty(this);
            EditorSceneManager.MarkSceneDirty(gameObject.scene);
        }

        private static void SetClipActive(PsdLayerNode node, bool active)
        {
            Undo.RecordObject(node.gameObject, "设置剪贴层显示");
            node.gameObject.SetActive(active);
        }
    }

    internal static class StudioLocalSlices
    {
        [Serializable] internal class Unit { public string k, owner; public int[] ids; public bool sourceTree; }
        [Serializable] internal class Request { public string job, source, guid, hash, output; public Unit[] units; }
        [Serializable] private class Row { public string key, file; public int[] bounds; public bool empty; }
        [Serializable] private class Receipt
        {
            public string job, fatal; public string[] errors; public bool success, documents_preserved, source_saved;
            public int width, height, requested_slices; public Row[] slices;
        }
        private static string JobFolder(string job) => Path.GetFullPath(Path.Combine("Library/UIFormStudio/Photoshop", Guid.ParseExact(job, "N").ToString("N")));
        private static string Pending(string guid) => "UIFormStudio.Photoshop." + guid;
        private static bool IsGraphicType(GUIType type) => type == GUIType.Image || type == GUIType.RawImage ||
            ((int)type >= 101 && !AiUiContract.IsText(type) && type != GUIType.ScrollView_Viewport);
        internal static bool IsGraphic(PsdLayerNode node) => !node.HasStudioArt && IsGraphicType(node.UIType) && !node.HasReuseReference && !node.HasReusePrefabReference &&
            (!node.IsAiAuthoritative || node.IsAiTarget && node.HasAiSources);

        internal static void Draw(PsdLayerNode[] nodes)
        {
            if (nodes.Length == 0 || nodes.Any(node => node.HasStudioArt)) return;
            const string button = "Photoshop 局部切图（所选图片层）";
            var converter = nodes[0].GetComponentInParent<Psd2UIFormConverter>(true);
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (converter == null || nodes.Any(node => !node.transform.IsChildOf(converter.transform))) return;
            if (stage == null || stage.prefabContentsRoot != converter.gameObject || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                if (!nodes.All(IsGraphic)) return;
                using (new EditorGUI.DisabledScope(true)) GUILayout.Button(button);
                EditorGUILayout.HelpBox("请在编辑模式打开 _StudioEditor.prefab 后切图。Project 中展开的层级和场景实例只能预览。", MessageType.Info);
                string path = EditorUtility.IsPersistent(converter) ? AssetDatabase.GetAssetPath(converter) : PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(converter);
                if (!EditorApplication.isPlayingOrWillChangePlaymode && !string.IsNullOrEmpty(path) && GUILayout.Button("在图层编辑 Prefab 中打开所选层"))
                {
                    var selectedIds = new HashSet<string>(nodes.Select(node => node.SliceSelectionKey(converter.transform)));
                    Psd2UIFormConverter.OpenPsdLayerEditor(path);
                    var opened = PrefabStageUtility.GetCurrentPrefabStage();
                    if (opened != null && opened.assetPath == path)
                        Selection.objects = opened.prefabContentsRoot.GetComponentsInChildren<PsdLayerNode>(true)
                            .Where(node => selectedIds.Contains(node.SliceSelectionKey(opened.prefabContentsRoot.transform))).Select(node => node.gameObject).ToArray();
                    GUIUtility.ExitGUI();
                }
                return;
            }
            string guid = AssetDatabase.AssetPathToGUID(converter.PsdAssetName);
            string pending = SessionState.GetString(Pending(guid), "");
            try
            {
                if (!string.IsNullOrEmpty(pending))
                {
                    EditorGUILayout.HelpBox("Photoshop 局部切图任务已准备。脚本运行结束后可应用结果。", MessageType.Info);
                    string launchError = Path.Combine(JobFolder(pending), "launch-error.txt");
                    if (File.Exists(launchError)) EditorGUILayout.HelpBox(File.ReadAllText(launchError) + "\n可在 Photoshop 中通过 文件 → 脚本 → 浏览 运行本次 export.jsx。", MessageType.Warning);
                    if (GUILayout.Button("定位本次 Photoshop 脚本")) EditorUtility.RevealInFinder(Path.Combine(JobFolder(pending), "export.jsx"));
                    using (new EditorGUI.DisabledScope(!File.Exists(Path.Combine(JobFolder(pending), "receipt.json"))))
                        if (GUILayout.Button("应用切图和坐标")) { Apply(converter, pending); SessionState.EraseString(Pending(guid)); }
                    if (GUILayout.Button("解除任务关联")) SessionState.EraseString(Pending(guid));
                }
                else if (nodes.All(node => IsGraphicType(node.UIType)))
                {
                    bool eligible = nodes.All(IsGraphic);
                    using (new EditorGUI.DisabledScope(!eligible))
                        if (GUILayout.Button(button))
                        {
                            string job = Prepare(converter, nodes);
                            SessionState.SetString(Pending(guid), job);
                            Launch(job);
                        }
                    if (!eligible) EditorGUILayout.HelpBox("请选择绑定了 PSD 源图层的图片。复用图片请在其来源节点切图。", MessageType.Info);
                }
                if (nodes.Any(node => node.UsesStudioSlice) && GUILayout.Button("恢复 PSD 图层渲染"))
                    foreach (var node in nodes.Where(node => node.UsesStudioSlice)) node.SetStudioSlice(null, default, Array.Empty<PsdLayerNode>());
            }
            catch (Exception error) { UnityEngine.Debug.LogError("UIForm Studio 局部切图：" + error.Message); }
        }

        internal static string Prepare(Psd2UIFormConverter converter, PsdLayerNode[] nodes)
        {
            if (nodes.Length == 0) throw new InvalidOperationException("请选择图片层。");
            string source = Path.GetFullPath(converter.PsdAssetName);
            var request = new Request { job = Guid.NewGuid().ToString("N"), source = source, guid = AssetDatabase.AssetPathToGUID(converter.PsdAssetName), hash = Hash(source) };
            request.output = JobFolder(request.job).Replace('\\', '/');
            request.units = nodes.Distinct().Select(node => MakeUnit(converter, node)).ToArray();
            if (request.units.SelectMany(unit => unit.ids).Distinct().Count() != request.units.Sum(unit => unit.ids.Length) ||
                nodes.Any(node => nodes.Any(other => other != node && node.transform.IsChildOf(other.transform))))
                throw new InvalidOperationException("请分别选择独立图片，勿同时导出父组、子层或同一剪贴链。");
            var script = File.ReadAllText(Psd2UIFormPluginPathUtility.GetPluginAbsolutePath("PSScript/StudioSliceTemplate.jsx.txt"));
            string json = JsonUtility.ToJson(request).Replace("\u2028", "\\u2028").Replace("\u2029", "\\u2029");
            Directory.CreateDirectory(Path.Combine(request.output, "slices"));
            File.WriteAllText(Path.Combine(request.output, "request.json"), json);
            File.WriteAllText(Path.Combine(request.output, "export.jsx"), script.Replace("@@REQUEST@@", json), new UTF8Encoding(true));
            return request.job;
        }

        private static Unit MakeUnit(Psd2UIFormConverter converter, PsdLayerNode node)
        {
            if (node.GetComponentInParent<Psd2UIFormConverter>(true) != converter || !IsGraphic(node))
                throw new InvalidOperationException("请选择当前编辑预制体中的图片节点：" + node.name);
            if (node.IsAiTarget)
            {
                var document = converter.PsdInstance;
                var indices = node.AiSourceIndices;
                var sourceIds = node.AiSourceLayerIds;
                if (document == null || indices.Length != sourceIds.Length || indices.Length == 0)
                    throw new InvalidOperationException("请先同步此节点的 PSD 源图层：" + node.name);
                for (int index = 0; index < indices.Length; index++)
                {
                    var layer = indices[index] < 0 ? null : document.GetLayerByFlatIndex(indices[index]);
                    if (layer == null || !layer.TryGetLayerId(out int id) || id <= 0 || id != sourceIds[index])
                        throw new InvalidOperationException("PSD 源图层已改变，请重新同步：" + node.name);
                    if (!layer.IsClipping) continue;
                    var sourceSiblings = FindSiblings(document.Childs, layer);
                    var clipBase = sourceSiblings?.TakeWhile(sibling => sibling != layer).LastOrDefault(sibling => !sibling.IsClipping);
                    if (clipBase == null || !clipBase.TryGetLayerId(out int baseId) || !sourceIds.Contains(baseId))
                        throw new InvalidOperationException("所选图片缺少剪贴基底：" + node.name);
                }
                return new Unit { k = "u" + sourceIds[0], owner = node.PersistentId, ids = sourceIds, sourceTree = true };
            }
            if (node.bindPsdLayerId <= 0 || node.BindPsdLayer == null || node.BindPsdLayer.IsClipping)
                throw new InvalidOperationException("请选择带原始 PSD ID 的图片层或剪贴链的基底：" + node.name);
            if (node.LayerType == PsdLayerType.LayerGroup && node.GetComponentsInChildren<PsdLayerNode>(true).Any(child => child != node && (child.LayerType == PsdLayerType.TextLayer || child.HasReuseReference || child.HasReusePrefabReference || child.IsAiAuthoritative || (child.UIType != GUIType.Null && child.UIType != GUIType.Panel && child.UIType != GUIType.FillColor && !IsGraphic(child)))))
                throw new InvalidOperationException("组中包含独立控件或文本，请选择其中的装饰图层：" + node.name);
            var siblings = FindSiblings(node.BindPsdLayer.Document.Childs, node.BindPsdLayer);
            if (siblings == null) throw new InvalidOperationException("PSD 图层关系已改变，请同步 PSD。");
            var ids = new List<int> { node.bindPsdLayerId };
            foreach (var layer in siblings.Skip(Array.IndexOf(siblings, node.BindPsdLayer) + 1).TakeWhile(layer => layer.IsClipping).Where(layer => layer.IsVisible))
            {
                if (!layer.TryGetLayerId(out int id) || id <= 0) throw new InvalidOperationException("剪贴层缺少 PSD ID。");
                ids.Add(id);
            }
            ResolveClips(converter, ids.Skip(1));
            return new Unit { k = "u" + ids[0], ids = ids.ToArray() };
        }

        private static PsdLayer[] FindSiblings(PsdLayer[] siblings, PsdLayer target)
        {
            if (siblings == null) return null;
            if (Array.IndexOf(siblings, target) >= 0) return siblings;
            foreach (var group in siblings.Where(layer => layer.IsGroup))
            {
                var found = FindSiblings(group.Childs, target);
                if (found != null) return found;
            }
            return null;
        }

        private static PsdLayerNode[] ResolveClips(Psd2UIFormConverter converter, IEnumerable<int> ids)
        {
            var nodes = converter.GetComponentsInChildren<PsdLayerNode>(true);
            return ids.Select(id => {
                var node = nodes.SingleOrDefault(candidate => candidate.bindPsdLayerId == id);
                if (node == null || node.LayerType == PsdLayerType.TextLayer || (!IsGraphic(node) && node.UIType != GUIType.Null && node.UIType != GUIType.FillColor))
                    throw new InvalidOperationException("剪贴链含独立控件或图层映射不唯一：" + id);
                return node;
            }).ToArray();
        }

        private static string Hash(string path)
        {
            using (var stream = File.OpenRead(path)) using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
        }

        internal static void Launch(string job)
        {
            string jsx = Path.Combine(JobFolder(job), "export.jsx");
            if (Application.platform != RuntimePlatform.WindowsEditor) { EditorUtility.RevealInFinder(jsx); return; }
            var start = new ProcessStartInfo("powershell.exe", "-NoLogo -NoProfile -NonInteractive -Command \"$ErrorActionPreference='Stop'; try { $ps=New-Object -ComObject Photoshop.Application; $null=$ps.DoJavaScriptFile($env:UIFORM_SLICE_SCRIPT) } catch { [IO.File]::WriteAllText($env:UIFORM_SLICE_ERROR,$_.Exception.Message); exit 1 }\"") { UseShellExecute = false, CreateNoWindow = true };
            start.EnvironmentVariables["UIFORM_SLICE_SCRIPT"] = jsx;
            start.EnvironmentVariables["UIFORM_SLICE_ERROR"] = Path.Combine(JobFolder(job), "launch-error.txt");
            using (Process.Start(start)) { }
        }

        internal static void Apply(Psd2UIFormConverter converter, string job)
        {
            var folder = JobFolder(job);
            var request = JsonUtility.FromJson<Request>(File.ReadAllText(Path.Combine(folder, "request.json")));
            var receipt = JsonUtility.FromJson<Receipt>(File.ReadAllText(Path.Combine(folder, "receipt.json")));
            if (request.job != job || receipt.job != job || request.guid != AssetDatabase.AssetPathToGUID(converter.PsdAssetName) || request.hash != Hash(converter.PsdAssetName)) throw new InvalidDataException("PSD 或任务已改变，请重新切图。");
            if (!receipt.success || !receipt.documents_preserved || receipt.source_saved || receipt.requested_slices != request.units.Length || receipt.slices?.Length != request.units.Length)
                throw new InvalidDataException(receipt.fatal + " " + string.Join("；", receipt.errors ?? Array.Empty<string>()));
            var all = converter.GetComponentsInChildren<PsdLayerNode>(true);
            var pending = request.units.Select(unit => {
                var node = all.Single(item => unit.sourceTree ? item.IsAiTarget && item.PersistentId == unit.owner : item.bindPsdLayerId == unit.ids[0]);
                var current = MakeUnit(converter, node);
                if (current.k != unit.k || !current.ids.SequenceEqual(unit.ids)) throw new InvalidDataException("图层映射发生变化。");
                var row = receipt.slices.Single(slice => slice.key == unit.k);
                var bounds = row.bounds;
                if (row.empty || row.file != "slices/" + unit.k + ".png" || bounds?.Length != 4 || bounds[0] < 0 || bounds[1] < 0 || bounds[2] > receipt.width || bounds[3] > receipt.height || bounds[2] <= bounds[0] || bounds[3] <= bounds[1] || converter.PsdInstance.Width != receipt.width || converter.PsdInstance.Height != receipt.height)
                    throw new InvalidDataException("空图层或坐标不匹配：" + node.name);
                var rect = PsdParserExtensions.PsdRect2UnityRect(bounds[0], bounds[1], bounds[2], bounds[3], new Vector2Int(receipt.width, receipt.height));
                var png = Path.Combine(folder, row.file);
                using (var input = new BinaryReader(File.OpenRead(png)))
                {
                    var header = input.ReadBytes(24);
                    if (header.Length != 24 || BitConverter.ToString(header, 0, 8) != "89-50-4E-47-0D-0A-1A-0A" || BigEndian(header, 16) != rect.width || BigEndian(header, 20) != rect.height) throw new InvalidDataException("PNG 与坐标不匹配：" + node.name);
                }
                var clips = unit.sourceTree ? Array.Empty<PsdLayerNode>() : ResolveClips(converter, unit.ids.Skip(1));
                if (!unit.sourceTree && node.LayerType == PsdLayerType.LayerGroup)
                    clips = clips.Concat(node.transform.Cast<Transform>().Select(child => child.GetComponent<PsdLayerNode>()).Where(child => child != null)).ToArray();
                return new { node, rect, png, clips, unit.k };
            }).ToArray();
            var output = converter.GetUIFormImagesOutputDir();
            if (string.IsNullOrEmpty(output)) throw new InvalidOperationException("请先设置有效的图片输出目录。");
            string directory = output + "/Photoshop/" + request.guid;
            Directory.CreateDirectory(directory);
            var ready = pending.Select(item => {
                string asset = directory + "/" + item.k + "_" + Hash(item.png) + ".png";
                if (!File.Exists(asset)) File.Copy(item.png, asset);
                else if (Hash(asset) != Hash(item.png)) throw new IOException("已有图片内容已变更：" + asset);
                AssetDatabase.ImportAsset(asset, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(asset);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.SaveAndReimport();
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(asset);
                if (!sprite) throw new IOException("Sprite 导入失败：" + asset);
                return new { item, sprite };
            }).ToArray();
            foreach (var entry in ready) entry.item.node.SetStudioSlice(entry.sprite, entry.item.rect, entry.item.clips);
        }

        private static int BigEndian(byte[] bytes, int index) => (bytes[index] << 24) | (bytes[index + 1] << 16) | (bytes[index + 2] << 8) | bytes[index + 3];
    }
}
