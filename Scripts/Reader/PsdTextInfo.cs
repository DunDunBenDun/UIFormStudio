namespace UIFormStudio.Psd
{
    public enum PsdTextCapitalization { Normal, SmallCaps, AllCaps }
    public enum PsdTextJustification { Left, Right, Center, JustifyLastLeft, JustifyLastRight, JustifyLastCenter, JustifyAll }
    public enum PsdTextType { Point, Paragraph }
    public enum PsdTextStrokePosition { Unknown, Outside, Inside, Center }

    public struct PsdColor
    {
        public byte R, G, B, A;
        public PsdColor(byte red, byte green, byte blue, byte alpha = 255) { R = red; G = green; B = blue; A = alpha; }
        public PsdColor WithAlpha(byte alpha) => new PsdColor(R, G, B, alpha);
    }

    public sealed class PsdTextStyleInfo
    {
        public int FontIndex;
        public string FontName;
        public float FontSize = 12;
        public PsdColor Color = new PsdColor(0, 0, 0);
        public bool FauxBold, FauxItalic, Underline, Strikethrough;
        public PsdTextCapitalization Capitalization;
        public float Tracking, Leading, BaselineShift, Kerning;
        public float HorizontalScale = 1, VerticalScale = 1;
        public bool AutoLeading = true, AutoKerning = true, Ligatures = true, NoBreak;
    }

    public sealed class PsdTextStyleRun { public int Start, Length; public PsdTextStyleInfo Style; }
    public sealed class PsdTextParagraphRun { public int Start, Length; public PsdTextParagraphInfo Paragraph; }
    public sealed class PsdTextParagraphInfo
    {
        public PsdTextJustification Justification;
        public float FirstLineIndent, StartIndent, EndIndent, SpaceBefore, SpaceAfter;
        public bool AutoHyphenate;
    }
    public sealed class PsdTextContourPoint { public float Input, Output; }
    public sealed class PsdTextGradientStop { public float Location; public PsdColor Color; }
    public sealed class PsdTextShadowInfo
    {
        public bool Enabled, UseGlobalAngle, AntiAlias;
        public float Opacity, Angle, Distance, Spread, Blur, Noise;
        public PsdColor Color;
        public string BlendModeKey;
        public PsdTextContourPoint[] Contour;
    }
    public sealed class PsdTextStrokeInfo
    {
        public bool Enabled;
        public float Size, Opacity;
        public PsdColor Color;
        public PsdTextStrokePosition Position;
        public string BlendModeKey, PaintTypeKey;
    }
    public sealed class PsdTextGradientInfo
    {
        public bool Enabled, Reverse, AlignWithLayer, Dither;
        public float Angle, Opacity, Scale, OffsetX, OffsetY;
        public string StyleKey, BlendModeKey, InterpolationKey;
        public PsdTextGradientStop[] Stops;
    }
    public sealed class PsdTextGlowInfo
    {
        public bool Enabled, Inner, AntiAlias;
        public float Opacity, Size, Spread, Noise, Jitter, Range;
        public PsdColor Color;
        public string BlendModeKey, TechniqueKey, SourceKey;
        public PsdTextContourPoint[] Contour;
    }
    public sealed class PsdTextBevelInfo
    {
        public bool Enabled, Inner, UseGlobalAngle, GlossAntiAlias;
        public float Depth, Size, Soften, Angle, Altitude, HighlightOpacity, ShadowOpacity;
        public string StyleKey, TechniqueKey, DirectionKey, HighlightBlendModeKey, ShadowBlendModeKey;
        public PsdColor HighlightColor, ShadowColor;
        public PsdTextContourPoint[] GlossContour;
    }
    public sealed class PsdTextLayerInfo
    {
        public string Text;
        public PsdTextType TextType;
        public float LayerOpacity = 1, FillOpacity = 1;
        public PsdTextStyleRun[] StyleRuns;
        public PsdTextParagraphRun[] ParagraphRuns;
        public PsdTextStyleInfo PrimaryStyle => StyleRuns != null && StyleRuns.Length > 0 ? StyleRuns[0].Style : null;
        public PsdTextStrokeInfo Stroke;
        public PsdTextShadowInfo Shadow, InnerShadow;
        public PsdTextGradientInfo Gradient;
        public PsdTextGlowInfo OuterGlow, InnerGlow;
        public PsdTextBevelInfo Bevel;
    }
}
