using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using Raw = UIFormStudio.ThirdParty.Ntreev;

namespace UIFormStudio.Psd
{
    public sealed class PsdDocument : IDisposable
    {
        internal readonly Raw.PsdDocument Source;
        internal readonly string SourcePath;
        public int Width => Source.Width;
        public int Height => Source.Height;
        public int Depth => Source.Depth;
        public PsdLayer[] Childs { get; }
        public string[] CompatibilityWarnings { get; }

        private PsdDocument(Raw.PsdDocument source, string path)
        {
            Source = source;
            SourcePath = path;
            if (source.FileHeaderSection.ColorMode != Raw.ColorMode.RGB
                && source.FileHeaderSection.ColorMode != Raw.ColorMode.GrayScale)
                throw new NotSupportedException("PSD 色彩模式需要转换为 RGB 或灰度后再导入。");
            if (Depth != 8 && Depth != 16 && Depth != 32)
                throw new NotSupportedException("PSD 需要使用 8、16 或 32 位通道。");
            Childs = source.Childs.Cast<Raw.PsdLayer>().Select(layer => new PsdLayer(this, null, layer)).ToArray();
            var warnings = new List<string>();
            foreach (var layer in Enumerate(Childs))
            {
                if (PsdValue.Get(layer.Source.Resources, "lfx2") != null || PsdValue.Get(layer.Source.Resources, "lrFX") != null)
                    warnings.Add(layer.Name + " 包含 Photoshop 图层效果。保真切图请使用 Photoshop 局部切图。");
                if (!PsdLayerRenderer.SupportsBlendMode(layer.Source.BlendMode))
                    warnings.Add(layer.Name + " 使用尚未实现的混合模式 " + layer.Source.BlendMode + "，预览按普通模式合成。请使用 Photoshop 局部切图。");
            }
            CompatibilityWarnings = warnings.ToArray();
        }

        private static IEnumerable<PsdLayer> Enumerate(PsdLayer[] layers)
        {
            foreach (var layer in layers)
            {
                yield return layer;
                foreach (var child in Enumerate(layer.Childs)) yield return child;
            }
        }

        public static PsdDocument Create(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("PSD 路径为空。", nameof(path));
            var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            return Open(stream, Path.GetFullPath(path));
        }

        public static PsdDocument Create(Stream stream)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));
            return Open(stream, string.Empty);
        }

        private static PsdDocument Open(Stream stream, string path)
        {
            Raw.PsdDocument source = null;
            try
            {
                source = Raw.PsdDocument.Create(stream);
                return new PsdDocument(source, path);
            }
            catch
            {
                if (source != null) source.Dispose();
                else stream.Dispose();
                throw;
            }
        }

        public void Dispose() => Source.Dispose();
    }

    public sealed class PsdLayer
    {
        internal readonly Raw.PsdLayer Source;
        internal PsdLayer Parent { get; }
        public PsdDocument Document { get; }
        public string Name => Source.Name;
        public bool IsGroup => Source.SectionType == Raw.SectionType.Opend || Source.SectionType == Raw.SectionType.Closed;
        public bool IsVisible => Source.IsVisible;
        public bool IsVisibleInHierarchy => IsVisible && (Parent == null || Parent.IsVisibleInHierarchy);
        public float Opacity => Source.Opacity;
        public float AncestorOpacity => Parent == null ? 1f : Parent.Opacity * Parent.AncestorOpacity;
        public int Left => Source.Left;
        public int Top => Source.Top;
        public int Right => Source.Right;
        public int Bottom => Source.Bottom;
        public int Width => Source.Width;
        public int Height => Source.Height;
        public bool IsClipping => Source.IsClipping;
        public bool RequiresBackdropComposition => Source.BlendMode != Raw.BlendMode.Normal
            && Source.BlendMode != Raw.BlendMode.PassThrough;
        public PsdLayer[] Childs { get; }

        internal PsdLayer(PsdDocument document, PsdLayer parent, Raw.PsdLayer source)
        {
            Document = document;
            Parent = parent;
            Source = source;
            Childs = source.Childs.Select(child => new PsdLayer(document, this, child)).ToArray();
        }

        public bool TryGetLayerId(out int id)
        {
            object value = PsdValue.Get(Source.Resources, "lyid.ID");
            id = PsdValue.Int(value, -1);
            return id > 0;
        }

        public bool TryGetTextTransform(out double[] transform)
        {
            transform = PsdValue.Get(Source.Resources, "TySh.Transforms") as double[];
            return transform != null && transform.Length == 6;
        }

        public bool TryGetPlacementTransform(out double[] transform)
        {
            transform = PsdValue.Get(Source.Resources, "PlLd.Transformation") as double[]
                ?? PsdValue.Get(Source.Resources, "SoLd.Trnf") as double[];
            return transform != null && transform.Length == 8;
        }

        public bool TryGetTextLayoutBounds(out double centerX, out double centerY, out double width, out double height)
        {
            centerX = centerY = width = height = 0;
            var bounds = PsdValue.Get(Source.Resources, "TySh.Text.bounds");
            if (bounds == null || !TryGetTextTransform(out var transform)) return false;
            double left = PsdValue.Number(PsdValue.Get(bounds, "Left"));
            double top = PsdValue.Number(PsdValue.Get(bounds, "Top"));
            double right = PsdValue.Number(PsdValue.Get(bounds, "Rght"));
            double bottom = PsdValue.Number(PsdValue.Get(bounds, "Btom"));
            double localX = (left + right) * 0.5d;
            double localY = (top + bottom) * 0.5d;
            centerX = transform[0] * localX + transform[2] * localY + transform[4];
            centerY = transform[1] * localX + transform[3] * localY + transform[5];
            width = Math.Abs(right - left) * Math.Sqrt(transform[0] * transform[0] + transform[1] * transform[1]);
            height = Math.Abs(bottom - top) * Math.Sqrt(transform[2] * transform[2] + transform[3] * transform[3]);
            return width > 0 && height > 0;
        }

        public bool IsTextLayer() => PsdValue.Get(Source.Resources, "TySh") != null;
        public bool IsSolidFillLayer() => PsdValue.Get(Source.Resources, "SoCo") != null;
        public bool TryGetTextLayerInfo(out PsdTextLayerInfo info) => PsdTextReader.TryRead(this, out info);
        public bool CanRegroupChildren() => IsPreviewPassthroughGroup() && Opacity >= 1f
            && !Source.HasMask && PsdValue.Get(Source.Resources, "lfx2") == null;
        public bool CanRemoveLayoutWrapper() => CanRegroupChildren();
        public bool IsPreviewPassthroughGroup() => IsGroup && Source.BlendMode == Raw.BlendMode.PassThrough;
        public string GetPreviewProtectionFingerprint() => "studio-reader-2";

        public bool TryGetStructuralLayerColor(out Color color)
        {
            color = Color.clear;
            var descriptor = PsdValue.Get(Source.Resources, "SoCo.Clr");
            if (descriptor == null || Source.HasMask || IsClipping || RequiresBackdropComposition
                || PsdValue.Get(Source.Resources, "lfx2") != null) return false;
            var alpha = Source.Channels.FirstOrDefault(channel => channel.Type == Raw.ChannelType.Alpha);
            if (alpha != null && alpha.Data.Any(value => value != 255)) return false;
            var rgb = PsdTextReader.ReadColor(descriptor, new PsdColor(0, 0, 0));
            color = new Color(rgb.R / 255f, rgb.G / 255f, rgb.B / 255f, Opacity);
            return true;
        }

        public PsdRenderedImage Render() => PsdLayerRenderer.Render(this);
        public PsdRenderedImage RenderPreview() => PsdLayerRenderer.RenderPreview(this);
    }

    internal static class PsdValue
    {
        internal static object Get(object root, string path)
        {
            foreach (string part in path.Split('.'))
            {
                object value = null;
                if (root is Raw.IProperties properties)
                {
                    foreach (var pair in properties)
                        if (pair.Key == part) { value = pair.Value; break; }
                }
                else if (root is IList list && int.TryParse(part, out int index) && index >= 0 && index < list.Count)
                    value = list[index];
                root = value;
                if (root == null) return null;
            }
            return root;
        }

        internal static double Number(object value, double fallback = 0)
        {
            if (value is Raw.IProperties) value = Get(value, "Value");
            return value != null && double.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture),
                NumberStyles.Float, CultureInfo.InvariantCulture, out double result) && !double.IsNaN(result)
                && !double.IsInfinity(result) ? result : fallback;
        }

        internal static int Int(object value, int fallback = 0) => (int)Number(value, fallback);
        internal static float Float(object value, float fallback = 0) => (float)Number(value, fallback);
        internal static bool Bool(object value, bool fallback = false) => value is bool result ? result : fallback;
        internal static string Text(object value, string fallback = "")
            => value is Raw.IProperties ? Text(Get(value, "Value"), fallback) : value as string ?? fallback;
    }
}
