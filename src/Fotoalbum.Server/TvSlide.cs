using Fotoalbum.Core;
using SkiaSharp;

namespace Fotoalbum.Server;

/// <summary>Snímek 1920×1080 pro televizi: fotka, nahoře datum, dole popisek (stejný vzhled jako „Pustit na televizi“).</summary>
internal static class TvSlide
{
    public const int Width = 1920, Height = 1080;

    public static byte[] Render(string fullPath, int rotation, string? heading, string caption)
    {
        using var source = SKBitmap.Decode(Thumbnails.Render(fullPath, 2200)) ?? throw new InvalidDataException("Fotku se nepodařilo načíst.");
        using var surface = SKSurface.Create(new SKImageInfo(Width, Height));
        var c = surface.Canvas;
        c.Clear(SKColors.Black);
        var angle = ((rotation % 360) + 360) % 360;
        var scale = angle % 180 != 0 ? Math.Min((float)Height / source.Width, (float)Width / source.Height)
            : Math.Min((float)Width / source.Width, (float)Height / source.Height);
        c.Save();
        c.Translate(Width / 2f, Height / 2f);
        c.RotateDegrees(angle);
        c.Scale(scale);
        using (var image = SKImage.FromBitmap(source))
            c.DrawImage(image, -source.Width / 2f, -source.Height / 2f, new SKSamplingOptions(SKCubicResampler.Mitchell));
        c.Restore();

        using var white = new SKPaint { Color = SKColors.White, IsAntialias = true };
        if (!string.IsNullOrWhiteSpace(heading))
        {
            using var font = new SKFont(SKTypeface.FromFamilyName("Segoe UI") ?? SKTypeface.Default, 36);
            var w = Math.Min(1700f, font.MeasureText(heading) + 60);
            using var back = new SKPaint { Color = new SKColor(0, 0, 0, 174) };
            c.DrawRect(Width / 2f - w / 2, 36, w, 64, back);
            c.DrawText(heading, Width / 2f, 80, SKTextAlign.Center, font, white);
        }
        if (!string.IsNullOrWhiteSpace(caption))
        {
            using var font = new SKFont(SKTypeface.FromFamilyName("Georgia") ?? SKTypeface.Default, 48);
            var lines = Wrap(font, caption);
            var y = 1010 - lines.Count * 60;
            using var back = new SKPaint { Color = new SKColor(0, 0, 0, 184) };
            c.DrawRect(90, y - 18, 1740, lines.Count * 60 + 36, back);
            for (var i = 0; i < lines.Count; i++) c.DrawText(lines[i], Width / 2f, y + 46 + i * 60, SKTextAlign.Center, font, white);
        }
        using var snapshot = surface.Snapshot();
        using var data = snapshot.Encode(SKEncodedImageFormat.Jpeg, 90);
        return data.ToArray();
    }

    internal static List<string> Wrap(SKFont font, string text, float max = 1640, int maxLines = 6)
    {
        var lines = new List<string>();
        var line = "";
        foreach (var word in text.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            if (line != "" && font.MeasureText(line + " " + word) > max)
            {
                lines.Add(line);
                line = "";
                if (lines.Count == maxLines) { lines[^1] += "…"; return lines; }
            }
            line += (line == "" ? "" : " ") + word;
        }
        if (line != "") lines.Add(line);
        return lines;
    }
}
