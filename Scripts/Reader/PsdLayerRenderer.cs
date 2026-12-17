using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Raw = UIFormStudio.ThirdParty.Ntreev;

namespace UIFormStudio.Psd
{
    public sealed class PsdRenderedImage
    {
        public int Left { get; internal set; }
        public int Top { get; internal set; }
        public int Width { get; internal set; }
        public int Height { get; internal set; }
        public int Right => Left + Width;
        public int Bottom => Top + Height;
        public int BitDepth { get; internal set; }
        public bool IsHighBitDepth => BitDepth > 8;
        public byte[] Rgba32 { get; internal set; }
        public ushort[] Rgba64 { get; internal set; }
        public bool IsEmpty => Width <= 0 || Height <= 0 || (Rgba32 == null && Rgba64 == null);
        public byte[] CreateAlphaMask()
        {
            var alpha = new byte[checked(Width * Height)];
            for (int i = 0; i < alpha.Length; i++) alpha[i] = IsHighBitDepth
                ? (byte)((Rgba64[i * 4 + 3] + 128) / 257) : Rgba32[i * 4 + 3];
            return alpha;
        }
    }

    public sealed class PsdLayerRenderNode
    {
        public PsdLayer Layer { get; }
        public PsdLayerRenderNode[] Children { get; }
        public PsdLayer ClippingBase { get; set; }
        public bool UseSelectedBounds { get; set; }
        public PsdLayerRenderNode(PsdLayer layer)
            : this(layer, layer == null ? Array.Empty<PsdLayerRenderNode>()
                : layer.Childs.Select(child => new PsdLayerRenderNode(child)).ToArray()) { }
        public PsdLayerRenderNode(PsdLayer layer, PsdLayerRenderNode[] children)
        {
            Layer = layer;
            Children = children ?? Array.Empty<PsdLayerRenderNode>();
        }
    }

    public static class PsdLayerRenderer
    {
        private sealed class Surface
        {
            internal readonly int Left, Top, Width, Height;
            internal readonly float[] Pixels;
            internal int Right => Left + Width;
            internal int Bottom => Top + Height;
            internal Surface(int left, int top, int width, int height)
            {
                Left = left; Top = top; Width = Math.Max(0, width); Height = Math.Max(0, height);
                Pixels = new float[checked(Width * Height * 4)];
            }
        }

        public static PsdRenderedImage Render(PsdDocument document, bool includeHiddenLayers = false, bool applyClippingMasks = true)
        {
            if (document == null) throw new ArgumentNullException(nameof(document));
            var surface = new Surface(0, 0, document.Width, document.Height);
            if (document.Childs.Length == 0)
                ReadChannels(surface, ((Raw.IImageSource)document.Source).Channels.Cast<Raw.Channel>().ToArray(), document.Depth,
                    document.Source.FileHeaderSection.ColorMode == Raw.ColorMode.GrayScale);
            else PaintChildren(surface, document.Childs.Select(layer => new PsdLayerRenderNode(layer)).ToArray(), includeHiddenLayers, applyClippingMasks);
            return Export(surface, document.Depth);
        }

        public static PsdRenderedImage RenderPreview(PsdDocument document, bool includeHiddenLayers = false, bool applyClippingMasks = true)
            => Render(document, includeHiddenLayers, applyClippingMasks);
        public static PsdRenderedImage Render(PsdLayer layer, bool includeHiddenLayers = false, bool applyClippingMasks = true)
            => RenderTree(new PsdLayerRenderNode(layer), includeHiddenLayers, applyClippingMasks);
        public static PsdRenderedImage RenderPreview(PsdLayer layer, bool includeHiddenLayers = false, bool applyClippingMasks = true)
            => Render(layer, includeHiddenLayers, applyClippingMasks);
        public static PsdRenderedImage MergeLayers(IEnumerable<PsdLayer> layers, bool includeHiddenLayers = false,
            bool applyClippingMasks = true, bool isPreviewRender = false)
            => RenderTree(new PsdLayerRenderNode(null, layers.Select(layer => new PsdLayerRenderNode(layer)).ToArray()), includeHiddenLayers, applyClippingMasks, isPreviewRender);

        public static PsdRenderedImage RenderTree(PsdLayerRenderNode node, bool includeHiddenLayers = false,
            bool applyClippingMasks = true, bool isPreviewRender = false)
        {
            if (node == null) return null;
            var surface = RenderSurface(node, includeHiddenLayers, applyClippingMasks);
            int depth = FindDepth(node);
            return Export(surface, depth);
        }

        private static int FindDepth(PsdLayerRenderNode node) => node.Layer != null ? node.Layer.Document.Depth
            : node.Children.Select(FindDepth).DefaultIfEmpty(8).Max();

        private static RectInt Bounds(PsdLayerRenderNode node)
        {
            if (node.Layer != null && !node.UseSelectedBounds)
                return new RectInt(node.Layer.Left, node.Layer.Top, node.Layer.Width, node.Layer.Height);
            var children = node.Children.Select(Bounds).Where(rect => rect.width > 0 && rect.height > 0).ToArray();
            if (children.Length == 0) return default;
            int left = children.Min(rect => rect.xMin), top = children.Min(rect => rect.yMin);
            return new RectInt(left, top, children.Max(rect => rect.xMax) - left, children.Max(rect => rect.yMax) - top);
        }

        private static Surface RenderSurface(PsdLayerRenderNode node, bool hidden, bool clipping)
        {
            var bounds = Bounds(node);
            var output = new Surface(bounds.x, bounds.y, bounds.width, bounds.height);
            var layer = node.Layer;
            if (layer != null && !hidden && !layer.IsVisible) return output;
            if (layer == null || layer.IsGroup) PaintChildren(output, node.Children, hidden, clipping);
            else ReadChannels(output, layer.Source.Channels, layer.Document.Depth,
                layer.Document.Source.FileHeaderSection.ColorMode == Raw.ColorMode.GrayScale);
            if (layer != null)
            {
                ApplyMask(output, layer);
                float fill = layer.IsGroup ? 1 : PsdValue.Float(PsdValue.Get(layer.Source.Resources, "iOpa.Opacity"), 255) / 255f;
                for (int i = 3; i < output.Pixels.Length; i += 4) output.Pixels[i] *= layer.Opacity * fill;
            }
            return output;
        }

        private static void PaintChildren(Surface destination, PsdLayerRenderNode[] children, bool hidden, bool clipping)
        {
            Surface clippingBase = null;
            for (int index = 0; index < children.Length; index++)
            {
                var node = children[index];
                var layer = node.Layer;
                if (layer != null && !hidden && !layer.IsVisible)
                {
                    if (!layer.IsClipping) clippingBase = null;
                    continue;
                }
                bool hasClippedFollowers = index + 1 < children.Length && children[index + 1].Layer != null
                    && children[index + 1].Layer.IsClipping;
                if (layer != null && layer.IsPreviewPassthroughGroup() && !layer.IsClipping
                    && node.ClippingBase == null && !hasClippedFollowers)
                {
                    float[] before = layer.Opacity < 1 || layer.Source.HasMask ? (float[])destination.Pixels.Clone() : null;
                    PaintChildren(destination, node.Children, hidden, clipping);
                    if (before != null)
                    {
                        var mask = new Surface(destination.Left, destination.Top, destination.Width, destination.Height);
                        for (int i = 3; i < mask.Pixels.Length; i += 4) mask.Pixels[i] = layer.Opacity;
                        ApplyMask(mask, layer);
                        for (int i = 0; i < before.Length; i += 4)
                        {
                            float amount = mask.Pixels[i + 3];
                            float alpha = Mathf.Lerp(before[i + 3], destination.Pixels[i + 3], amount);
                            for (int c = 0; c < 3; c++) destination.Pixels[i + c] = alpha > 0
                                ? Mathf.Lerp(before[i + c] * before[i + 3], destination.Pixels[i + c] * destination.Pixels[i + 3], amount) / alpha : 0;
                            destination.Pixels[i + 3] = alpha;
                        }
                    }
                    clippingBase = RenderSurface(node, hidden, clipping);
                    continue;
                }
                var source = RenderSurface(node, hidden, clipping);
                if (clipping && layer != null && !layer.IsClipping && hasClippedFollowers)
                {
                    while (index + 1 < children.Length && children[index + 1].Layer != null && children[index + 1].Layer.IsClipping)
                    {
                        var follower = children[++index];
                        if (!hidden && !follower.Layer.IsVisible) continue;
                        var clipped = RenderSurface(follower, hidden, clipping);
                        CompositeClipped(source, clipped, follower.Layer.Source.BlendMode);
                    }
                }
                if (clipping && (node.ClippingBase != null || (layer != null && layer.IsClipping)))
                {
                    var mask = node.ClippingBase == null ? clippingBase : RenderSurface(new PsdLayerRenderNode(node.ClippingBase), true, false);
                    Clip(source, mask);
                }
                if (layer == null || !layer.IsClipping) clippingBase = source;
                Composite(destination, source, layer == null ? Raw.BlendMode.Normal : layer.Source.BlendMode);
            }
        }

        private static void CompositeClipped(Surface destination, Surface source, Raw.BlendMode mode)
        {
            int left = Math.Max(destination.Left, source.Left), right = Math.Min(destination.Right, source.Right);
            int top = Math.Max(destination.Top, source.Top), bottom = Math.Min(destination.Bottom, source.Bottom);
            for (int y = top; y < bottom; y++)
                for (int x = left; x < right; x++)
                {
                    int src = ((y - source.Top) * source.Width + x - source.Left) * 4;
                    int dst = ((y - destination.Top) * destination.Width + x - destination.Left) * 4;
                    for (int c = 0; c < 3; c++) destination.Pixels[dst + c] = Mathf.Lerp(destination.Pixels[dst + c],
                        Blend(destination.Pixels[dst + c], source.Pixels[src + c], mode), source.Pixels[src + 3]);
                }
        }

        private static void ReadChannels(Surface target, Raw.Channel[] channels, int depth, bool gray)
        {
            var red = channels.FirstOrDefault(channel => channel.Type == Raw.ChannelType.Red);
            var green = gray ? red : channels.FirstOrDefault(channel => channel.Type == Raw.ChannelType.Green);
            var blue = gray ? red : channels.FirstOrDefault(channel => channel.Type == Raw.ChannelType.Blue);
            var alpha = channels.FirstOrDefault(channel => channel.Type == Raw.ChannelType.Alpha);
            if (red == null || green == null || blue == null) return;
            for (int i = 0; i < target.Width * target.Height; i++)
            {
                target.Pixels[i * 4] = Sample(red, i, depth, 0);
                target.Pixels[i * 4 + 1] = Sample(green, i, depth, 0);
                target.Pixels[i * 4 + 2] = Sample(blue, i, depth, 0);
                target.Pixels[i * 4 + 3] = Sample(alpha, i, depth, 1);
            }
        }

        private static float Sample(Raw.Channel channel, int index, int depth, float fallback)
        {
            if (channel == null) return fallback;
            byte[] data = channel.Data;
            int offset = checked(index * (depth / 8));
            if (offset < 0 || offset + depth / 8 > data.Length) return fallback;
            if (depth == 8) return data[offset] / 255f;
            if (depth == 16) return ((data[offset] << 8) | data[offset + 1]) / 65535f;
            int bits = (data[offset] << 24) | (data[offset + 1] << 16) | (data[offset + 2] << 8) | data[offset + 3];
            float value = BitConverter.Int32BitsToSingle(bits);
            return float.IsNaN(value) ? 0 : Mathf.Clamp01(value);
        }

        private static void ApplyMask(Surface surface, PsdLayer layer)
        {
            var mask = layer.Source.Records.Mask;
            var channel = layer.Source.Channels.FirstOrDefault(item => item.Type == Raw.ChannelType.Mask);
            if (mask == null || channel == null || (mask.Flag & 2) != 0) return;
            int left = mask.Left + ((mask.Flag & 1) != 0 ? layer.Left : 0);
            int top = mask.Top + ((mask.Flag & 1) != 0 ? layer.Top : 0);
            for (int y = 0; y < surface.Height; y++)
                for (int x = 0; x < surface.Width; x++)
                {
                    int mx = surface.Left + x - left, my = surface.Top + y - top;
                    float alpha = mx >= 0 && my >= 0 && mx < mask.Width && my < mask.Height
                        ? Sample(channel, my * mask.Width + mx, layer.Document.Depth, mask.Color / 255f) : mask.Color / 255f;
                    if ((mask.Flag & 4) != 0) alpha = 1 - alpha;
                    surface.Pixels[(y * surface.Width + x) * 4 + 3] *= alpha;
                }
        }

        private static void Clip(Surface surface, Surface mask)
        {
            for (int y = 0; y < surface.Height; y++)
                for (int x = 0; x < surface.Width; x++)
                {
                    int mx = surface.Left + x - (mask?.Left ?? 0), my = surface.Top + y - (mask?.Top ?? 0);
                    float alpha = mask != null && mx >= 0 && my >= 0 && mx < mask.Width && my < mask.Height
                        ? mask.Pixels[(my * mask.Width + mx) * 4 + 3] : 0;
                    surface.Pixels[(y * surface.Width + x) * 4 + 3] *= alpha;
                }
        }

        private static void Composite(Surface destination, Surface source, Raw.BlendMode mode)
        {
            int left = Math.Max(destination.Left, source.Left), right = Math.Min(destination.Right, source.Right);
            int top = Math.Max(destination.Top, source.Top), bottom = Math.Min(destination.Bottom, source.Bottom);
            for (int y = top; y < bottom; y++)
                for (int x = left; x < right; x++)
                {
                    int src = ((y - source.Top) * source.Width + x - source.Left) * 4;
                    int dst = ((y - destination.Top) * destination.Width + x - destination.Left) * 4;
                    float sa = source.Pixels[src + 3], da = destination.Pixels[dst + 3];
                    float alpha = sa + da * (1 - sa);
                    if (alpha <= 0) continue;
                    for (int c = 0; c < 3; c++)
                    {
                        float s = source.Pixels[src + c], d = destination.Pixels[dst + c];
                        float blend = Blend(d, s, mode);
                        destination.Pixels[dst + c] = ((1 - sa) * da * d + (1 - da) * sa * s + sa * da * blend) / alpha;
                    }
                    destination.Pixels[dst + 3] = alpha;
                }
        }

        internal static bool SupportsBlendMode(Raw.BlendMode mode)
        {
            switch (mode)
            {
                case Raw.BlendMode.Dissolve:
                case Raw.BlendMode.DarkerColor:
                case Raw.BlendMode.LighterColor:
                case Raw.BlendMode.Hue:
                case Raw.BlendMode.Saturation:
                case Raw.BlendMode.Color:
                case Raw.BlendMode.Luminosity:
                    return false;
                default:
                    return true;
            }
        }

        private static float Blend(float backdrop, float source, Raw.BlendMode mode)
        {
            switch (mode)
            {
                case Raw.BlendMode.Multiply: return backdrop * source;
                case Raw.BlendMode.Screen: return 1 - (1 - backdrop) * (1 - source);
                case Raw.BlendMode.Darken: return Math.Min(backdrop, source);
                case Raw.BlendMode.Lighten: return Math.Max(backdrop, source);
                case Raw.BlendMode.LinearDodge: return Math.Min(1, backdrop + source);
                case Raw.BlendMode.LinearBurn: return Math.Max(0, backdrop + source - 1);
                case Raw.BlendMode.ColorDodge: return source >= 1 ? 1 : Math.Min(1, backdrop / (1 - source));
                case Raw.BlendMode.ColorBurn: return source <= 0 ? 0 : 1 - Math.Min(1, (1 - backdrop) / source);
                case Raw.BlendMode.Overlay: return backdrop <= .5f ? 2 * backdrop * source : 1 - 2 * (1 - backdrop) * (1 - source);
                case Raw.BlendMode.HardLight: return source <= .5f ? 2 * backdrop * source : 1 - 2 * (1 - backdrop) * (1 - source);
                case Raw.BlendMode.SoftLight: return source <= .5f ? backdrop - (1 - 2 * source) * backdrop * (1 - backdrop)
                    : backdrop + (2 * source - 1) * ((backdrop <= .25f ? ((16 * backdrop - 12) * backdrop + 4) * backdrop : Mathf.Sqrt(backdrop)) - backdrop);
                case Raw.BlendMode.Difference: return Math.Abs(backdrop - source);
                case Raw.BlendMode.Exclusion: return backdrop + source - 2 * backdrop * source;
                case Raw.BlendMode.Subtract: return Math.Max(0, backdrop - source);
                case Raw.BlendMode.Divide: return source <= 0 ? 1 : Math.Min(1, backdrop / source);
                case Raw.BlendMode.LinearLight: return Mathf.Clamp01(backdrop + 2 * source - 1);
                case Raw.BlendMode.PinLight: return source <= .5f ? Math.Min(backdrop, 2 * source) : Math.Max(backdrop, 2 * source - 1);
                case Raw.BlendMode.VividLight: return source <= .5f
                    ? Blend(backdrop, 2 * source, Raw.BlendMode.ColorBurn)
                    : Blend(backdrop, 2 * source - 1, Raw.BlendMode.ColorDodge);
                case Raw.BlendMode.HardMix: return Blend(backdrop, source, Raw.BlendMode.VividLight) < .5f ? 0 : 1;
                default: return source;
            }
        }

        private static PsdRenderedImage Export(Surface surface, int depth)
        {
            var output = new PsdRenderedImage { Left = surface.Left, Top = surface.Top, Width = surface.Width, Height = surface.Height, BitDepth = depth > 8 ? 16 : 8 };
            if (depth > 8) output.Rgba64 = new ushort[surface.Pixels.Length];
            else output.Rgba32 = new byte[surface.Pixels.Length];
            // PSD rows start at the top. Unity raw textures and PNG encoding start at the bottom.
            int stride = surface.Width * 4;
            for (int y = 0; y < surface.Height; y++)
                for (int x = 0; x < stride; x++)
                {
                    float value = Mathf.Clamp01(surface.Pixels[(surface.Height - 1 - y) * stride + x]);
                    int index = y * stride + x;
                    if (depth > 8) output.Rgba64[index] = (ushort)Mathf.RoundToInt(value * 65535);
                    else output.Rgba32[index] = (byte)Mathf.RoundToInt(value * 255);
                }
            return output;
        }

        public static bool HasOverlappingDirectChildren(PsdLayerRenderNode node, bool includeHiddenLayers = false, bool applyClippingMasks = true)
        {
            if (node == null) return false;
            var images = node.Children.Where(child => includeHiddenLayers || child.Layer == null || child.Layer.IsVisible)
                .Select(child => RenderSurface(child, includeHiddenLayers, applyClippingMasks)).ToArray();
            for (int i = 0; i < images.Length; i++)
                for (int j = i + 1; j < images.Length; j++)
                {
                    var a = images[i]; var b = images[j];
                    for (int y = Math.Max(a.Top, b.Top); y < Math.Min(a.Bottom, b.Bottom); y++)
                        for (int x = Math.Max(a.Left, b.Left); x < Math.Min(a.Right, b.Right); x++)
                            if (a.Pixels[((y - a.Top) * a.Width + x - a.Left) * 4 + 3] > 0
                                && b.Pixels[((y - b.Top) * b.Width + x - b.Left) * 4 + 3] > 0) return true;
                }
            return false;
        }

        public static byte MultiplyAlpha(byte alpha, float opacity) => (byte)Mathf.RoundToInt(alpha * Mathf.Clamp01(opacity));
        public static ushort MultiplyAlpha(ushort alpha, float opacity) => (ushort)Mathf.RoundToInt(alpha * Mathf.Clamp01(opacity));
        public static byte MultiplyAlpha(byte alpha, byte mask) => (byte)((alpha * mask + 127) / 255);
        public static ushort MultiplyAlpha(ushort alpha, ushort mask) => (ushort)(((long)alpha * mask + 32767) / 65535);
    }
}
