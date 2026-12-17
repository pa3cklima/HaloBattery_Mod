using SkiaSharp;

namespace HaloBattery.Core.Rendering;

public sealed partial class IconRenderer
{
    // All geometry is expressed on a 16x16 grid and scaled to the icon size.
    private void DrawBattery(SKCanvas canvas, IconRenderOptions o, SKColor fg, bool active)
    {
        float s = o.Size / 16f;
        SKColor outline = fg.WithAlpha(active ? (byte)200 : (byte)90);
        using var line = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = s, Color = outline };
        using var solid = new SKPaint { IsAntialias = true, Color = outline };

        canvas.DrawRoundRect(new SKRect(.5f * s, 9.5f * s, 14.5f * s, 15.5f * s), 1.5f * s, 1.5f * s, line);
        canvas.DrawRect(new SKRect(15 * s, 11.25f * s, 16 * s, 13.75f * s), solid);
        if (!active) return;

        float left = 1.5f * s, width = 12 * s, top = 10.5f * s, bottom = 14.5f * s;
        SKColor color = ArcColor(o.Level, o.Charging, o.LowThreshold, fg);
        if (o.Level is int level)
        {
            // Keep at least one visible pixel so that 0% still shows red.
            float filled = Math.Max(1, width * level / 100f);
            if (o.Charging) color = color.WithAlpha((byte)(255 * BreathLevel(o.AnimationPhase)));
            using var fill = new SKPaint { IsAntialias = true, Color = color };
            canvas.DrawRect(new SKRect(left, top, left + filled, bottom), fill);
        }
        else if (o.Charging)
        {
            // Unknown level while charging: a segment travels across the battery.
            double phase = (o.AnimationPhase % 1 + 1) % 1;
            float segment = width / 3, start = left + (float)phase * (width - segment);
            using var fill = new SKPaint { IsAntialias = true, Color = color };
            canvas.DrawRect(new SKRect(start, top, start + segment, bottom), fill);
        }
    }

    private static void DrawDevice(SKCanvas canvas, IconRenderOptions o, SKColor color)
    {
        int height = (int)Math.Round(o.Size * 9 / 16f);
        string svg = o.CustomSvg ?? DeviceSvg(o.Kind, o.Filled);
        canvas.Save();
        canvas.Translate((o.Size - height) / 2f, 0);
        DrawSvg(canvas, o with { Size = height, CustomSvg = svg }, color, fullSize: true);
        canvas.Restore();
    }

    private static string DeviceSvg(string kind, bool filled)
    {
        string name = kind switch {
            "M" => "mouse", "K" => "keyboard", "H" or "headset" => "headphones", "B" => "bluetooth",
            "microphone" or "C" => "mic", "health" => "heart-pulse", "smart_home" => "house",
            "phone" => "smartphone", "display" => "tv-minimal", "tracker" => "radar",
            "G" or "gamepad" or "xbox" or "playstation" or "nintendo" or "dualshock" or "dualsense" or "ps4" or "ps5" => "gamepad-2",
            _ => kind };
        var assembly = typeof(IconRenderer).Assembly;
        using var source = (filled ? assembly.GetManifestResourceStream($"HaloBattery.GlyphVectors.Filled.lucide-{name}.svg") : null)
            ?? assembly.GetManifestResourceStream($"HaloBattery.GlyphVectors.lucide-{name}.svg")
            ?? assembly.GetManifestResourceStream("HaloBattery.GlyphVectors.lucide-bluetooth.svg")
            ?? throw new InvalidOperationException("Missing repository device vector.");
        using var reader = new StreamReader(source);
        return reader.ReadToEnd();
    }
}
