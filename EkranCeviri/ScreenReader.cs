using System.Drawing.Imaging;
using System.Text;
using RapidOcrNet;
using SkiaSharp;

namespace EkranCeviri;

/// <summary>Reads text from a picture on this computer.</summary>
public sealed class ScreenReader : IDisposable
{
    private readonly RapidOcr _ocr = new();
    private readonly SemaphoreSlim _gate = new(1, 1);

    public ScreenReader()
    {
        // The library only opens model files by path, so they are unpacked briefly and removed once loaded.
        var dir = Directory.CreateTempSubdirectory("EkranCeviri").FullName;
        try
        {
            string Unpack(string name) { var path = Path.Combine(dir, name); File.WriteAllBytes(path, Resources.Read(name)); return path; }
            _ocr.InitModels(Unpack("ch_PP-OCRv5_mobile_det.onnx"), Unpack("ch_PP-LCNet_x0_25_textline_ori_cls_mobile.onnx"),
                Unpack("latin_PP-OCRv5_rec_mobile_infer.onnx"), Unpack("ppocrv5_latin_dict.txt"), Math.Max(1, Environment.ProcessorCount / 2));
        }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
    }

    public async Task<string> ReadAsync(Bitmap picture, CancellationToken ct)
    {
        await _gate.WaitAsync(ct);
        try
        {
            using var image = ToSkia(picture);
            var options = RapidOcrOptions.Default with { DoAngle = false, ImgResize = Math.Clamp(Math.Max(image.Width, image.Height), 1024, 2048) };
            var result = await _ocr.DetectAsync(image, options, null, ct);
            return Join(result.TextBlocks.Select(b => (b.Text.Trim(), Rectangle.FromLTRB(
                (int)b.BoxPoints.Min(p => p.X), (int)b.BoxPoints.Min(p => p.Y), (int)b.BoxPoints.Max(p => p.X), (int)b.BoxPoints.Max(p => p.Y)))));
        }
        finally { _gate.Release(); }
    }

    /// <summary>Joins wrapped lines into sentences but keeps separate items, such as dialogue choices, apart.</summary>
    public static string Join(IEnumerable<(string Text, Rectangle Box)> blocks)
    {
        var rows = new List<(string Text, Rectangle Box)>();
        foreach (var b in blocks.Where(b => b.Text.Length > 0).OrderBy(b => b.Box.Top + b.Box.Height / 2))
        {
            int i = rows.FindLastIndex(r => Math.Abs(r.Box.Top + r.Box.Height / 2 - b.Box.Top - b.Box.Height / 2) < Math.Min(r.Box.Height, b.Box.Height) / 2);
            if (i < 0) rows.Add(b);
            else rows[i] = (b.Box.Left < rows[i].Box.Left ? $"{b.Text} {rows[i].Text}" : $"{rows[i].Text} {b.Text}", Rectangle.Union(rows[i].Box, b.Box));
        }
        if (rows.Count == 0) return "";
        int widest = rows.Max(r => r.Box.Width);
        var s = new StringBuilder(rows[0].Text);
        for (int i = 1; i < rows.Count; i++)
        {
            var (a, b) = (rows[i - 1], rows[i]);
            bool gap = b.Box.Top - a.Box.Bottom > a.Box.Height;
            bool item = a.Box.Width < widest * 0.75 && !char.IsLower(b.Text[0]) || char.IsDigit(b.Text[0]) || "•-–>".Contains(b.Text[0]);
            s.Append(gap || item ? '\n' : ' ').Append(b.Text);
        }
        return s.ToString();
    }

    private static SKBitmap ToSkia(Bitmap b)
    {
        var sk = new SKBitmap(new SKImageInfo(b.Width, b.Height, SKColorType.Bgra8888, SKAlphaType.Opaque));
        var data = b.LockBits(new(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
        try
        {
            unsafe
            {
                for (int y = 0; y < b.Height; y++)
                    Buffer.MemoryCopy((byte*)data.Scan0 + y * data.Stride, (byte*)sk.GetPixels() + y * sk.RowBytes, sk.RowBytes, b.Width * 4);
            }
        }
        finally { b.UnlockBits(data); }
        return sk;
    }

    public void Dispose() => _ocr.Dispose();
}

public static class Resources
{
    public static Stream Open(string name) => typeof(Resources).Assembly.GetManifestResourceStream(name) ?? throw new FileNotFoundException(name);
    public static byte[] Read(string name)
    {
        using var s = Open(name);
        var bytes = new byte[s.Length];
        s.ReadExactly(bytes);
        return bytes;
    }
}
