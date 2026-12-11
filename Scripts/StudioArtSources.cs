using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using cn.efunstudio.psdreader.PsdParser;
using UnityEditor;
using UnityEngine;

namespace UIFormStudio.Editor
{
    internal sealed class StudioArtSources : IDisposable
    {
        internal sealed class Layer
        {
            internal int id;
            internal string path;
            internal PsdLayer source;
        }

        internal sealed class Part
        {
            internal int[] ids;
            internal int order;
            internal string name;
            internal Rect rect;
            internal Sprite sprite;
            internal Color32 color;
            internal bool solid, stretch;
        }

        internal readonly List<Layer> layers = new List<Layer>();
        internal readonly string guid;
        private readonly PsdDocument document;
        private readonly bool ownsDocument;
        private readonly string path;
        private readonly DateTime revision;
        private int firstOrder;
        private Dictionary<int, int> workingOrder;

        internal static StudioArtSources Open(PsdLayerNode node, Psd2UIFormConverter converter, string path)
            => OpenSelection(new[] { node }, converter, path);

        internal static StudioArtSources OpenSelection(PsdLayerNode[] nodes, Psd2UIFormConverter converter, string path)
        {
            var current = converter.PsdInstance;
            if (current == null) throw new InvalidOperationException("请先在编辑预制体中加载 PSD。");
            if (string.IsNullOrEmpty(path) || !File.Exists(path) || !path.StartsWith("Assets/", StringComparison.Ordinal))
                throw new InvalidOperationException("请从项目 Assets 中选择分层 PSD 或 PSB。");
            var result = new StudioArtSources(path, path == converter.PsdAssetName ? current : null);
            try
            {
                if (result.document.Width != current.Width || result.document.Height != current.Height)
                    throw new InvalidOperationException("原稿与工作 PSD 的画布尺寸不同。");
                var ids = new HashSet<int>();
                foreach (var node in nodes)
                {
                    var memberIds = new HashSet<int>();
                    Collect(node, memberIds, result.guid, current);
                    if (memberIds.Count == 0) throw new InvalidOperationException(node.name + " 没有可用的 PSD 源层。");
                    if (path != converter.PsdAssetName && result.guid != node.ArtSourceGuid) result.MatchOriginal(current, memberIds);
                    ids.UnionWith(memberIds);
                }
                result.workingOrder = current.GetLayerIndexByIdMap();
                result.firstOrder = ids.Where(result.workingOrder.ContainsKey).Select(id => result.workingOrder[id]).DefaultIfEmpty(nodes.Min(node => node.RenderOrderSourceIndex)).Min();
                var found = new HashSet<int>();
                result.Visit(result.document.Childs, "", ids, found, false);
                if (!ids.IsSubsetOf(found)) throw new InvalidOperationException("此文件缺少节点绑定的源图层 ID，请选择同一设计稿的分层版本。");
                if (result.layers.Count == 0) throw new InvalidOperationException("绑定范围内没有可见的源图层。");
                return result;
            }
            catch { result.Dispose(); throw; }
        }

        private StudioArtSources(string sourcePath, PsdDocument current)
        {
            path = sourcePath;
            revision = File.GetLastWriteTimeUtc(path);
            guid = AssetDatabase.AssetPathToGUID(path);
            document = current ?? PsdDocument.Create(path);
            ownsDocument = current == null;
        }

        private static void Collect(PsdLayerNode node, HashSet<int> ids, string targetGuid, PsdDocument working)
        {
            if (node.IsArtSplit)
            {
                foreach (Transform child in node.transform)
                    if (child.gameObject.activeSelf && child.TryGetComponent<PsdLayerNode>(out var piece) && (piece.IsArtPiece || piece.IsSelectionGroup))
                        Collect(piece, ids, targetGuid, working);
                return;
            }
            if (node.HasStudioArt)
            {
                if (targetGuid == node.ArtSourceGuid) ids.UnionWith(node.ArtIds);
                else
                {
                    var map = working.GetLayerIndexByIdMap();
                    ids.UnionWith(node.ArtIds.Where(map.ContainsKey));
                }
                return;
            }
            if (node.IsAiTarget) ids.UnionWith(node.AiSourceLayerIds);
            else if (node.LayerType != PsdLayerType.LayerGroup || node.transform.childCount == 0)
            {
                if (node.bindPsdLayerId > 0) ids.Add(node.bindPsdLayerId);
            }
            foreach (Transform child in node.transform)
                if (child.TryGetComponent<PsdLayerNode>(out var layer) && (child.gameObject.activeSelf || node.IncludesSliceClip(layer))) Collect(layer, ids, targetGuid, working);
            foreach (var clip in node.SliceClips)
                if (clip != null && clip.transform.parent == node.transform.parent) Collect(clip, ids, targetGuid, working);
        }

        private void MatchOriginal(PsdDocument working, HashSet<int> ids)
        {
            var workingMap = working.GetLayerIndexByIdMap();
            var originalMap = document.GetLayerIndexByIdMap();
            foreach (int id in ids)
            {
                if (!workingMap.TryGetValue(id, out int from) || !originalMap.TryGetValue(id, out int to)
                    || working.GetLayerByFlatIndex(from).Name != document.GetLayerByFlatIndex(to).Name)
                    throw new InvalidOperationException("原稿图层名称或 ID 与工作 PSD 不匹配（#" + id + "）。");
            }
            ExpandBakedClips(document.Childs, ids, workingMap);
        }

        private static void ExpandBakedClips(PsdLayer[] siblings, HashSet<int> ids, Dictionary<int, int> working)
        {
            bool selectedBase = false;
            foreach (var layer in siblings)
            {
                layer.TryGetLayerId(out int id);
                if (!layer.IsClipping) selectedBase = ids.Contains(id);
                else if (selectedBase && id > 0 && !working.ContainsKey(id) && layer.IsVisibleInHierarchy) ids.Add(id);
                if (layer.IsGroup) ExpandBakedClips(layer.Childs, ids, working);
            }
        }

        private void Visit(PsdLayer[] siblings, string parent, HashSet<int> ids, HashSet<int> found, bool inherited)
        {
            foreach (var layer in siblings)
            {
                layer.TryGetLayerId(out int id);
                bool selected = ids.Contains(id);
                if (selected) found.Add(id);
                string label = parent.Length == 0 ? layer.Name : parent + " / " + layer.Name;
                if (layer.IsGroup) Visit(layer.Childs, label, ids, found, inherited || selected);
                else if ((inherited || selected) && layer.IsVisibleInHierarchy)
                {
                    if (id <= 0) throw new InvalidOperationException("源图层缺少 PSD ID：" + label);
                    layers.Add(new Layer { id = id, path = label, source = layer });
                }
            }
        }

        internal Texture2D Preview(int index)
        {
            var tree = AiSourceRenderTree.Build(document, new HashSet<PsdLayer> { layers[index].source });
            var rendered = PsdLayerRenderer.RenderTree(tree, includeHiddenLayers: false, applyClippingMasks: true, isPreviewRender: true);
            return PsdLayerNode.CreateTextureFromRenderedImage(rendered, true);
        }

        internal Part RenderMerged(string output)
        {
            var starts = new bool[layers.Count];
            starts[0] = true;
            return Render(starts, false, output)[0];
        }

        internal Part[] Render(bool[] starts, bool stretchBase, string output)
        {
            if (File.GetLastWriteTimeUtc(path) != revision) throw new InvalidOperationException("PSD 已改变，请重新打开拆图窗口。");
            if (starts == null || starts.Length != layers.Count || !starts[0]) throw new ArgumentException("无效的源图层分组。");
            var groups = new List<List<Layer>>();
            for (int index = 0; index < layers.Count; index++)
            {
                if (starts[index]) groups.Add(new List<Layer>());
                groups[groups.Count - 1].Add(layers[index]);
            }
            var images = new List<PsdRenderedImage>();
            foreach (var group in groups)
            {
                var selected = new HashSet<PsdLayer>(group.Select(layer => layer.source));
                var image = PsdLayerRenderer.RenderTree(AiSourceRenderTree.Build(document, selected), includeHiddenLayers: false, applyClippingMasks: true, isPreviewRender: false);
                if (image == null || image.IsEmpty) throw new InvalidOperationException("此段没有可导出的像素：" + group[0].path);
                images.Add(image);
            }
            if (groups.Count > 1) VerifyComposition(images);
            var parts = new List<Part>();
            int order = firstOrder;
            for (int index = 0; index < groups.Count; index++)
            {
                var group = groups[index];
                order = group.Where(layer => workingOrder.ContainsKey(layer.id)).Select(layer => workingOrder[layer.id]).DefaultIfEmpty(order).Min();
                var part = new Part { ids = group.Select(layer => layer.id).ToArray(), name = group[0].source.Name,
                    order = order, stretch = groups.Count > 1 && index == 0 && stretchBase };
                Bake(images[index], part, output, groups.Count > 1);
                parts.Add(part);
            }
            return parts.ToArray();
        }

        private static byte[] Pixels(PsdRenderedImage image)
        {
            if (!image.IsHighBitDepth) return image.Rgba32;
            var high = image.Rgba64;
            var pixels = new byte[high.Length];
            for (int index = 0; index < high.Length; index++) pixels[index] = (byte)((high[index] + 128) / 257);
            return pixels;
        }

        private void VerifyComposition(List<PsdRenderedImage> images)
        {
            var all = new HashSet<PsdLayer>(layers.Select(layer => layer.source));
            var reference = PsdLayerRenderer.RenderTree(AiSourceRenderTree.Build(document, all), includeHiddenLayers: false, applyClippingMasks: true, isPreviewRender: false);
            const string mismatch = "这些图层的混合效果需要一起渲染。请把相互依赖的层归入同一张图。";
            if (reference == null || reference.IsEmpty) throw new InvalidOperationException(mismatch);
            var expected = Pixels(reference);
            var composite = new byte[expected.Length];
            foreach (var image in images)
            {
                var pixels = Pixels(image);
                for (int row = 0; row < image.Height; row++)
                {
                    int destRow = reference.Bottom - image.Bottom + row;
                    for (int col = 0; col < image.Width; col++)
                    {
                        int offset = (row * image.Width + col) * 4;
                        int alpha = pixels[offset + 3];
                        if (alpha == 0) continue;
                        int destCol = image.Left - reference.Left + col;
                        if (destRow < 0 || destRow >= reference.Height || destCol < 0 || destCol >= reference.Width) throw new InvalidOperationException(mismatch);
                        int dest = (destRow * reference.Width + destCol) * 4;
                        for (int channel = 0; channel < 3; channel++)
                            composite[dest + channel] = (byte)((pixels[offset + channel] * alpha + composite[dest + channel] * (255 - alpha) + 127) / 255);
                        composite[dest + 3] = (byte)(alpha + (composite[dest + 3] * (255 - alpha) + 127) / 255);
                    }
                }
            }
            for (int offset = 0; offset < expected.Length; offset += 4)
            {
                int alpha = expected[offset + 3];
                if (Math.Abs(composite[offset + 3] - alpha) > 2) throw new InvalidOperationException(mismatch);
                for (int channel = 0; channel < 3; channel++)
                    if (Math.Abs(composite[offset + channel] - (expected[offset + channel] * alpha + 127) / 255) > 2) throw new InvalidOperationException(mismatch);
            }
        }

        private void Bake(PsdRenderedImage image, Part part, string output, bool allowFill)
        {
            int width = image.Width, height = image.Height;
            var pixels = Pixels(image);
            int left = width, bottom = height, right = -1, top = -1;
            for (int row = 0; row < height; row++)
                for (int col = 0; col < width; col++)
                    if (pixels[(row * width + col) * 4 + 3] != 0)
                    {
                        left = Math.Min(left, col); right = Math.Max(right, col);
                        bottom = Math.Min(bottom, row); top = Math.Max(top, row);
                    }
            if (right < left) throw new InvalidOperationException("此段完全透明：" + part.name);
            int croppedWidth = right - left + 1, croppedHeight = top - bottom + 1;
            var cropped = new byte[croppedWidth * croppedHeight * 4];
            for (int row = 0; row < croppedHeight; row++)
                Buffer.BlockCopy(pixels, ((bottom + row) * width + left) * 4, cropped, row * croppedWidth * 4, croppedWidth * 4);
            part.rect = PsdParserExtensions.PsdRect2UnityRect(image.Left + left, image.Top + height - top - 1,
                image.Left + right + 1, image.Top + height - bottom, new Vector2Int(document.Width, document.Height));
            part.solid = allowFill && cropped[3] != 0;
            for (int index = 4; part.solid && index < cropped.Length; index++) part.solid = cropped[index] == cropped[index % 4];
            if (part.solid) { part.color = new Color32(cropped[0], cropped[1], cropped[2], cropped[3]); return; }
            var texture = new Texture2D(croppedWidth, croppedHeight, TextureFormat.RGBA32, false);
            try
            {
                texture.LoadRawTextureData(cropped);
                texture.Apply();
                var border = part.stretch ? StudioUGUIParser.CalculateTexture9SliceBorder(texture) : Vector4.zero;
                var png = texture.EncodeToPNG();
                string hash;
                using (var sha = SHA256.Create()) hash = BitConverter.ToString(sha.ComputeHash(png)).Replace("-", "");
                string folder = output + "/NodeArt/" + guid;
                string asset = folder + "/" + part.ids[0] + "_" + hash + (part.stretch ? "_base" : "") + ".png";
                if (!File.Exists(asset))
                {
                    Directory.CreateDirectory(folder);
                    File.WriteAllBytes(asset, png);
                }
                AssetDatabase.ImportAsset(asset, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(asset);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.maxTextureSize = Mathf.Clamp(Mathf.NextPowerOfTwo(Math.Max(croppedWidth, croppedHeight)), 32, 16384);
                importer.spriteBorder = border;
                importer.SaveAndReimport();
                part.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(asset);
                if (part.sprite == null) throw new IOException("Sprite 导入失败：" + asset);
            }
            finally { UnityEngine.Object.DestroyImmediate(texture); }
        }

        public void Dispose() { if (ownsDocument) document.Dispose(); }
    }
}
