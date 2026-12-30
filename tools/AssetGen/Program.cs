// Generates the prayer icons used by the widget cards.
// Static PNGs for each theme, plus accent-coloured versions for the highlighted "next prayer".
// Shapes are drawn with signed distance functions on a 24-unit grid for clean anti-aliasing.
using System.IO.Compression;
using System.Numerics;

var outDir = args.Length > 0 ? args[0] : Path.Combine("src", "PrayerCore", "Icons");
Directory.CreateDirectory(outDir);

const int Px = 64;           // output size in pixels (displayed at 20-32 px, so 2x+ for crispness)
const int FrameMs = 50;      // 1.5 s loop

var palette = new Dictionary<string, (byte R, byte G, byte B)>
{
    ["light"] = (0x5C, 0x5C, 0x5C),
    ["dark"] = (0xD6, 0xD6, 0xD6),
    ["accent-light"] = (0x00, 0x5F, 0xB8),
    ["accent-dark"] = (0x60, 0xCD, 0xFF),
};

foreach (var icon in new[] { "fajr", "sunrise", "dhuhr", "asr", "maghrib", "isha", "midnight", "lastthird", "refresh" })
{
    foreach (var (variant, color) in palette)
    {
        List<byte[]> frames = [Render(icon, 0.25f, color)]; // t = 0.25 => sin peak => full rays, full halo
        File.WriteAllBytes(Path.Combine(outDir, $"{icon}-{variant}.png"), Png.Encode(Px, Px, frames, FrameMs));
    }
}
Console.WriteLine($"Wrote icons to {Path.GetFullPath(outDir)}");

static byte[] Render(string icon, float t, (byte R, byte G, byte B) c)
{
    float k = 0.5f + 0.5f * MathF.Sin(2 * MathF.PI * t);        // 0..1 pulse
    float k2 = 0.5f + 0.5f * MathF.Sin(2 * MathF.PI * t + MathF.PI); // opposite phase
    var (glyph, halo) = Glyph(icon, k, k2);
    var px = new byte[Px * Px * 4];
    float scale = Px / 24f;
    for (int y = 0; y < Px; y++)
    for (int x = 0; x < Px; x++)
    {
        var p = new Vector2((x + 0.5f) / scale, (y + 0.5f) / scale);
        float g = Math.Clamp(0.5f - glyph(p) * scale, 0, 1);
        float h = halo is null ? 0 : Math.Clamp(0.5f - halo(p) * scale, 0, 1) * 0f; // halos disabled: cleaner flat Fluent look
        float a = g + h * (1 - g);
        int i = (y * Px + x) * 4;
        px[i] = c.R; px[i + 1] = c.G; px[i + 2] = c.B; px[i + 3] = (byte)MathF.Round(a * 255);
    }
    return px;
}

static (Func<Vector2, float> Glyph, Func<Vector2, float>? Halo) Glyph(string icon, float k, float k2)
{
    const float W = 1.9f; // stroke width
    switch (icon)
    {
        case "dhuhr":
        {
            var c = new Vector2(12, 12);
            return (p => Min(Ring(p, c, 4.2f, W), Rays(p, c, 7f, 7f + 2.6f * (0.55f + 0.45f * k), W, 8, 0)), p => Disc(p, c, 6.2f + 1.2f * k));
        }
        case "asr":
        {
            var c = new Vector2(12, 9.5f);
            return (p => Min(Ring(p, c, 3.6f, W), Rays(p, c, 6.2f, 6.2f + 2.2f * (0.55f + 0.45f * k), W, 8, 22.5f), Seg(p, new(4, 21), new(20, 21), W)),
                    p => Disc(p, c, 5.4f + k));
        }
        case "sunrise":
        {
            var c = new Vector2(12, 16.5f);
            return (p => Min(HalfRing(p, c, 4.6f, W), Seg(p, new(2.8f, 16.5f), new(21.2f, 16.5f), W), UpperRays(p, c, 7.4f, 7.4f + 2.4f * (0.5f + 0.5f * k), W)),
                    p => MathF.Max(Disc(p, c, 6.8f + 1.2f * k), p.Y - c.Y));
        }
        case "maghrib":
        {
            var c = new Vector2(12, 14.5f + 0.8f * k); // gently sinking
            return (p => Min(MathF.Max(Ring(p, c, 4.6f, W), p.Y - 14.5f), Seg(p, new(2.8f, 14.5f), new(21.2f, 14.5f), W),
                        Seg(p, new(12, 18), new(12, 21.6f), W), Seg(p, new(9.8f, 19.6f), new(12, 21.6f), W), Seg(p, new(14.2f, 19.6f), new(12, 21.6f), W)),
                    p => MathF.Max(Disc(p, new(12, 14.5f), 6.8f), p.Y - 14.5f));
        }
        case "fajr":
        {
            var c = new Vector2(12, 18f - 0.8f * k); // gently rising
            return (p => Min(MathF.Max(Ring(p, c, 4f, W), p.Y - 18f), Seg(p, new(2.8f, 18), new(21.2f, 18), W),
                        Sparkle(p, new(6.2f, 7), 2.6f * (0.55f + 0.45f * k), 1.3f), Sparkle(p, new(17.6f, 5.4f), 2.0f * (0.55f + 0.45f * k2), 1.2f)),
                    null);
        }
        case "isha":
        {
            Func<Vector2, float> moon = p => MathF.Max(Disc(p, new(10.5f, 12.5f), 7.6f), -Disc(p, new(15f, 9f), 6.4f));
            return (p => Min(moon(p), Sparkle(p, new(18.6f, 15.6f), 2.6f * (0.5f + 0.5f * k), 1.3f), Sparkle(p, new(19f, 4.8f), 1.9f * (0.5f + 0.5f * k2), 1.1f)),
                    p => Disc(p, new(10.5f, 12.5f), 9f + 0.8f * k));
        }
        case "midnight":
        {
            // Moon with a clock hand pointing straight up (12 o'clock).
            var c = new Vector2(12, 12);
            return (p => Min(Ring(p, c, 8.2f, W), Seg(p, c, new(12, 6.2f), W), Disc(p, c, 1.4f)), null);
        }
        case "lastthird":
        {
            // Crescent above three dots; the last dot is filled to mark the final third.
            Func<Vector2, float> moon = p => MathF.Max(Disc(p, new(11, 9.5f), 6.2f), -Disc(p, new(14.6f, 6.8f), 5.2f));
            return (p => Min(moon(p), Ring(p, new(5.5f, 20), 1.6f, 1.3f), Ring(p, new(12, 20), 1.6f, 1.3f), Disc(p, new(18.5f, 20), 2.3f),
                        Sparkle(p, new(18.4f, 5f), 1.9f, 1.1f)), null);
        }
        case "refresh":
        {
            // Clockwise arrow: an open circle with the gap at the top right and an arrowhead pointing into it.
            var c = new Vector2(12, 12.6f);
            var tip = new Vector2(14.4f, 5.6f);
            return (p => Min(Arc(p, c, 7f, W, -90f, -38f), Seg(p, tip, tip + new Vector2(-3f, -3f), W), Seg(p, tip, tip + new Vector2(-3f, 3f), W)), null);
        }        case "settings":
        {
            // Gear: hub ring, body ring and eight rounded teeth.
            var c = new Vector2(12, 12);
            return (p => Min(Ring(p, c, 2.4f, W), Ring(p, c, 5.8f, W), Rays(p, c, 7.0f, 8.4f, 3.0f, 8, 22.5f)), null);
        }
        default: throw new ArgumentException(icon);
    }
}

static float Min(params float[] d) => d.Min();
static float Disc(Vector2 p, Vector2 c, float r) => Vector2.Distance(p, c) - r;
static float Ring(Vector2 p, Vector2 c, float r, float w) => MathF.Abs(Vector2.Distance(p, c) - r) - w / 2;
// A ring with a gap between two angles (degrees, screen coordinates: -90 is straight up), with round ends.
static float Arc(Vector2 p, Vector2 c, float r, float w, float gapFromDeg, float gapToDeg)
{
    var v = p - c;
    float a = MathF.Atan2(v.Y, v.X) * 180 / MathF.PI;
    if (a <= gapFromDeg || a >= gapToDeg) return Ring(p, c, r, w);
    Vector2 End(float deg) => c + r * new Vector2(MathF.Cos(deg * MathF.PI / 180), MathF.Sin(deg * MathF.PI / 180));
    return MathF.Min(Vector2.Distance(p, End(gapFromDeg)), Vector2.Distance(p, End(gapToDeg))) - w / 2;
}static float HalfRing(Vector2 p, Vector2 c, float r, float w) => MathF.Max(Ring(p, c, r, w), p.Y - c.Y);

static float Seg(Vector2 p, Vector2 a, Vector2 b, float w)
{
    var ab = b - a;
    float h = Math.Clamp(Vector2.Dot(p - a, ab) / ab.LengthSquared(), 0, 1);
    return Vector2.Distance(p, a + h * ab) - w / 2;
}

static float Rays(Vector2 p, Vector2 c, float r0, float r1, float w, int n, float startDeg)
{
    float d = float.MaxValue;
    for (int i = 0; i < n; i++)
    {
        float a = (startDeg + 360f / n * i) * MathF.PI / 180;
        var dir = new Vector2(MathF.Cos(a), MathF.Sin(a));
        d = MathF.Min(d, Seg(p, c + dir * r0, c + dir * r1, w));
    }
    return d;
}

static float UpperRays(Vector2 p, Vector2 c, float r0, float r1, float w)
{
    float d = float.MaxValue;
    foreach (var deg in new[] { -90f, -45f, -135f, -12f, -168f })
    {
        float a = deg * MathF.PI / 180;
        var dir = new Vector2(MathF.Cos(a), MathF.Sin(a));
        d = MathF.Min(d, Seg(p, c + dir * r0, c + dir * r1, w));
    }
    return d;
}

static float Sparkle(Vector2 p, Vector2 c, float r, float w) =>
    MathF.Min(Seg(p, c - new Vector2(r, 0), c + new Vector2(r, 0), w), Seg(p, c - new Vector2(0, r), c + new Vector2(0, r), w));

/// <summary>Minimal PNG / APNG encoder (RGBA8).</summary>
static class Png
{
    static readonly uint[] CrcTable = Enumerable.Range(0, 256).Select(n =>
    {
        uint c = (uint)n;
        for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
        return c;
    }).ToArray();

    public static byte[] Encode(int w, int h, List<byte[]> frames, int frameMs)
    {
        using var ms = new MemoryStream();
        ms.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        Chunk(ms, "IHDR", [.. Be(w), .. Be(h), 8, 6, 0, 0, 0]);
        uint seq = 0;
        bool anim = frames.Count > 1;
        if (anim) Chunk(ms, "acTL", [.. Be(frames.Count), .. Be(0)]); // 0 = loop forever
        for (int f = 0; f < frames.Count; f++)
        {
            if (anim)
                Chunk(ms, "fcTL", [.. Be((int)seq++), .. Be(w), .. Be(h), .. Be(0), .. Be(0),
                    (byte)(frameMs >> 8), (byte)frameMs, 0x03, 0xE8, 1 /*dispose: background*/, 0 /*blend: source*/]);
            var data = Deflate(frames[f], w, h);
            if (f == 0) Chunk(ms, "IDAT", data);
            else Chunk(ms, "fdAT", [.. Be((int)seq++), .. data]);
        }
        Chunk(ms, "IEND", []);
        return ms.ToArray();
    }

    static byte[] Deflate(byte[] rgba, int w, int h)
    {
        using var raw = new MemoryStream();
        for (int y = 0; y < h; y++) { raw.WriteByte(0); raw.Write(rgba, y * w * 4, w * 4); }
        using var outMs = new MemoryStream();
        using (var z = new ZLibStream(outMs, CompressionLevel.SmallestSize, leaveOpen: true)) raw.WriteTo(z);
        return outMs.ToArray();
    }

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

    static byte[] Be(int v) => [(byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v];
}
