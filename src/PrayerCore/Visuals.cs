using System.Collections.Concurrent;
using System.Globalization;
using System.IO.Compression;

namespace PrayerCore;

public readonly record struct Rgb(byte R, byte G, byte B)
{
    public static Rgb Parse(string hex) =>
        new(byte.Parse(hex.AsSpan(1, 2), NumberStyles.HexNumber), byte.Parse(hex.AsSpan(3, 2), NumberStyles.HexNumber), byte.Parse(hex.AsSpan(5, 2), NumberStyles.HexNumber));

    public override string ToString() => $"#{R:X2}{G:X2}{B:X2}";
}

/// <summary>The Colour setting. Card text can only use the board's named colours, so each choice is one of them.</summary>
public enum CardColour { Accent, Neutral, Green, Amber, Red }

/// <summary>The accent shade used on a light board and on a dark board (Windows' AccentDark1 and AccentLight2).</summary>
public sealed record AccentColors(Rgb Light, Rgb Dark)
{
    /// <summary>Windows' default blue, used until the Windows accent is known.</summary>
    public static readonly AccentColors Default = new(Rgb.Parse("#005FB8"), Rgb.Parse("#60CDFF"));
    /// <summary>No colour: the board's text colours.</summary>
    public static readonly AccentColors Neutral = new(Rgb.Parse("#1A1A1A"), Rgb.Parse("#FFFFFF"));
    // Windows' success, caution and critical colours, which the board uses for Good, Warning and Attention text.
    public static readonly AccentColors Green = new(Rgb.Parse("#0F7B0F"), Rgb.Parse("#6CCB5F"));
    public static readonly AccentColors Amber = new(Rgb.Parse("#9D5D00"), Rgb.Parse("#FCE100"));
    public static readonly AccentColors Red = new(Rgb.Parse("#C42B1C"), Rgb.Parse("#FF99A4"));

    /// <summary>The shades for the drawings, matching the text colour of the same choice.</summary>
    public static AccentColors For(CardColour colour, AccentColors? windowsAccent) => colour switch
    {
        CardColour.Neutral => Neutral,
        CardColour.Green => Green,
        CardColour.Amber => Amber,
        CardColour.Red => Red,
        _ => windowsAccent ?? Default,
    };

    /// <summary>The board's named text colour for a choice.</summary>
    public static string TextColour(CardColour colour) => colour switch
    {
        CardColour.Neutral => "Default",
        CardColour.Green => "Good",
        CardColour.Amber => "Warning",
        CardColour.Red => "Attention",
        _ => "Accent",
    };
}

/// <summary>
/// Pictures drawn at runtime in any colour: the progress bar, the pill marking the next prayer, and tinted
/// icons. Card text can only use the host's named colours, so the Windows accent reaches the card this way.
/// </summary>
public static class Visuals
{
    public const int BarWidth = 600, BarHeight = 10;   // shown stretched to the card width (about 4 px tall)
    const int PillWidth = 8, PillHeight = 40;          // shown at 4 x 16-20 px
    static readonly ConcurrentDictionary<string, string> Cache = new();

    public static string Bar(double progress, Rgb fill, bool light, bool rtl)
    {
        int step = (int)Math.Round(Math.Clamp(progress, 0, 1) * 200); // half-percent steps keep the cache small
        return Cache.GetOrAdd($"bar:{step}:{fill}:{light}:{rtl}", _ => DataUri(BarWidth, BarHeight, BarPixels(step / 200.0, fill, light, rtl)));
    }

    /// <summary>A rounded track the full width with the passed part filled, from the right for right-to-left.</summary>
    public static byte[] BarPixels(double progress, Rgb fill, bool light, bool rtl)
    {
        var track = light ? (R: 0, G: 0, B: 0, A: 0.10) : (R: 255, G: 255, B: 255, A: 0.16);
        float r = BarHeight / 2f;
        float fillLen = Math.Max(BarHeight, (float)(Math.Clamp(progress, 0, 1) * BarWidth));
        float f0 = rtl ? BarWidth - fillLen : 0, f1 = rtl ? BarWidth : fillLen;
        var px = new byte[BarWidth * BarHeight * 4];
        for (int y = 0; y < BarHeight; y++)
            for (int x = 0; x < BarWidth; x++)
            {
                float cx = x + 0.5f, cy = y + 0.5f;
                double t = Coverage(Capsule(cx, cy, 0, BarWidth, r)) * track.A;
                double f = Coverage(Capsule(cx, cy, f0, f1, r));
                // fill over track
                double a = f + t * (1 - f);
                int i = (y * BarWidth + x) * 4;
                if (a <= 0) continue;
                px[i] = (byte)Math.Round((fill.R * f + track.R * t * (1 - f)) / a);
                px[i + 1] = (byte)Math.Round((fill.G * f + track.G * t * (1 - f)) / a);
                px[i + 2] = (byte)Math.Round((fill.B * f + track.B * t * (1 - f)) / a);
                px[i + 3] = (byte)Math.Round(a * 255);
            }
        return px;
    }

    public static string Pill(Rgb fill) => Cache.GetOrAdd($"pill:{fill}", _ =>
    {
        var px = new byte[PillWidth * PillHeight * 4];
        float r = PillWidth / 2f;
        for (int y = 0; y < PillHeight; y++)
            for (int x = 0; x < PillWidth; x++)
            {
                // vertical capsule
                float cx = x + 0.5f, cy = y + 0.5f;
                double a = Coverage(Capsule(cy, cx, 0, PillHeight, r));
                int i = (y * PillWidth + x) * 4;
                (px[i], px[i + 1], px[i + 2], px[i + 3]) = (fill.R, fill.G, fill.B, (byte)Math.Round(a * 255));
            }
        return DataUri(PillWidth, PillHeight, px);
    });

    /// <summary>A prayer icon in any colour: the shape (alpha) of the built-in icon, filled with the colour.</summary>
    public static string TintedIcon(string icon, Rgb color) => Cache.GetOrAdd($"icon:{icon}:{color}", _ =>
    {
        var (w, h, rgba) = DecodePng(Convert.FromBase64String(Icons.DataUri(icon, false, true)["data:image/png;base64,".Length..]));
        for (int i = 0; i < rgba.Length; i += 4) (rgba[i], rgba[i + 1], rgba[i + 2]) = (color.R, color.G, color.B);
        return DataUri(w, h, rgba);
    });

    // Signed distance to a horizontal capsule from x0 to x1 (ends rounded), centred on the bar's middle line.
    static float Capsule(float x, float y, float x0, float x1, float r)
    {
        float cx = Math.Clamp(x, x0 + r, Math.Max(x0 + r, x1 - r));
        float dx = x - cx, dy = y - r;
        return MathF.Sqrt(dx * dx + dy * dy) - r;
    }

    static double Coverage(float d) => Math.Clamp(0.5 - d, 0, 1);

    static string DataUri(int w, int h, byte[] rgba) => "data:image/png;base64," + Convert.ToBase64String(EncodePng(w, h, rgba));

    // ---- Minimal PNG (RGBA8, no interlace) ----

    static readonly uint[] CrcTable = Enumerable.Range(0, 256).Select(n =>
    {
        uint c = (uint)n;
        for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
        return c;
    }).ToArray();

    public static byte[] EncodePng(int w, int h, byte[] rgba)
    {
        using var raw = new MemoryStream();
        for (int y = 0; y < h; y++) { raw.WriteByte(0); raw.Write(rgba, y * w * 4, w * 4); }
        using var z = new MemoryStream();
        using (var zs = new ZLibStream(z, CompressionLevel.Optimal, leaveOpen: true)) raw.WriteTo(zs);
        using var ms = new MemoryStream();
        ms.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        Chunk(ms, "IHDR", [.. Be(w), .. Be(h), 8, 6, 0, 0, 0]);
        Chunk(ms, "IDAT", z.ToArray());
        Chunk(ms, "IEND", []);
        return ms.ToArray();
    }

    /// <summary>Reads an RGBA8 PNG (the built-in icons; any row filter).</summary>
    public static (int W, int H, byte[] Rgba) DecodePng(byte[] png)
    {
        int pos = 8, w = 0, h = 0;
        using var idat = new MemoryStream();
        while (pos + 8 <= png.Length)
        {
            int len = (png[pos] << 24) | (png[pos + 1] << 16) | (png[pos + 2] << 8) | png[pos + 3];
            string type = System.Text.Encoding.ASCII.GetString(png, pos + 4, 4);
            if (type == "IHDR")
            {
                w = (png[pos + 8] << 24) | (png[pos + 9] << 16) | (png[pos + 10] << 8) | png[pos + 11];
                h = (png[pos + 12] << 24) | (png[pos + 13] << 16) | (png[pos + 14] << 8) | png[pos + 15];
                if (png[pos + 16] != 8 || png[pos + 17] != 6) throw new NotSupportedException("Only RGBA8 PNGs");
            }
            else if (type == "IDAT") idat.Write(png, pos + 8, len);
            else if (type == "IEND") break;
            pos += 12 + len;
        }
        idat.Position = 0;
        using var zs = new ZLibStream(idat, CompressionMode.Decompress);
        using var raw = new MemoryStream();
        zs.CopyTo(raw);
        var data = raw.ToArray();
        int stride = w * 4;
        var outPx = new byte[h * stride];
        for (int y = 0; y < h; y++)
        {
            int filter = data[y * (stride + 1)];
            for (int x = 0; x < stride; x++)
            {
                byte cur = data[y * (stride + 1) + 1 + x];
                int a = x >= 4 ? outPx[y * stride + x - 4] : 0;
                int b = y > 0 ? outPx[(y - 1) * stride + x] : 0;
                int c = x >= 4 && y > 0 ? outPx[(y - 1) * stride + x - 4] : 0;
                int pred = filter switch
                {
                    1 => a, 2 => b, 3 => (a + b) / 2,
                    4 => Paeth(a, b, c),
                    _ => 0,
                };
                outPx[y * stride + x] = (byte)(cur + pred);
            }
        }
        return (w, h, outPx);
    }

    static int Paeth(int a, int b, int c)
    {
        int p = a + b - c, pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
        return pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
    }

    static byte[] Be(int v) => [(byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v];

    static void Chunk(Stream s, string type, byte[] data)
    {
        var t = System.Text.Encoding.ASCII.GetBytes(type);
        s.Write(Be(data.Length));
        s.Write(t);
        s.Write(data);
        uint c = 0xFFFFFFFF;
        foreach (var b in t.Concat(data)) c = CrcTable[(c ^ b) & 0xFF] ^ (c >> 8);
        s.Write(Be((int)(c ^ 0xFFFFFFFF)));
    }
}
