using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace EkranCeviri;

/// <summary>
/// Runs Mozilla's small English-Turkish Marian model on the CPU:
/// 6 transformer encoder layers, 2 SSRU decoder layers, greedy search.
/// </summary>
public sealed partial class MarianTranslator
{
    private const int Dim = 256, Heads = 8, HeadDim = Dim / Heads, EncoderLayers = 6, DecoderLayers = 2;
    private const int MaxSourceTokens = 120;

    private sealed record Tensor(float[] Data, int Rows, int Cols);
    private readonly Dictionary<string, Tensor> _t = [];
    private readonly SentencePiece _vocab;

    public MarianTranslator(byte[] model, byte[] vocab)
    {
        _vocab = new SentencePiece(vocab);
        Load(model);
    }

    public string Translate(string text, CancellationToken ct = default)
    {
        var output = new List<string>();
        foreach (var sentence in SplitSentences(text))
        {
            var ids = _vocab.Encode(sentence);
            var parts = new List<string>();
            foreach (var chunk in ids.Chunk(MaxSourceTokens))
                parts.Add(_vocab.Decode(Run([.. chunk, _vocab.EndId], ct)));
            output.Add(string.Join(" ", parts));
        }
        return string.Join(" ", output);
    }

    public static IEnumerable<string> SplitSentences(string text) =>
        SentenceEnd().Split(text).Select(s => s.Trim()).Where(s => s.Length > 0);

    [GeneratedRegex(@"(?<=[.!?…][""”’')\]]*)(?<!\b(?:Mr|Mrs|Ms|Dr|St|Jr|Sr|vs|No)\.)\s+(?=[""“‘'(\[]*[\p{Lu}\p{N}])|\n+")]
    private static partial Regex SentenceEnd();

    private List<int> Run(int[] source, CancellationToken ct)
    {
        int n = source.Length;
        var x = new float[n * Dim];
        for (int i = 0; i < n; i++) Embed(source[i], i, x.AsSpan(i * Dim, Dim));
        for (int l = 1; l <= EncoderLayers; l++)
        {
            ct.ThrowIfCancellationRequested();
            string p = $"encoder_l{l}_";
            AddNorm(x, Attend(p + "self_", x, Project(x, p + "self_Wk", p + "self_bk"), Project(x, p + "self_Wv", p + "self_bv")), p + "self_Wo_ln");
            AddNorm(x, FeedForward(x, p), p + "ffn_ffn_ln");
        }

        var keys = new float[DecoderLayers + 1][];
        var values = new float[DecoderLayers + 1][];
        var state = new float[DecoderLayers + 1][];
        for (int l = 1; l <= DecoderLayers; l++)
        {
            keys[l] = Project(x, $"decoder_l{l}_context_Wk", $"decoder_l{l}_context_bk");
            values[l] = Project(x, $"decoder_l{l}_context_Wv", $"decoder_l{l}_context_bv");
            state[l] = new float[Dim];
        }

        var result = new List<int>();
        int previous = -1;
        for (int step = 0; step < n * 2 + 8; step++)
        {
            ct.ThrowIfCancellationRequested();
            var h = new float[Dim];
            Embed(previous, step, h);
            for (int l = 1; l <= DecoderLayers; l++)
            {
                string p = $"decoder_l{l}_";
                var forget = Project(h, p + "rnn_Wf", p + "rnn_bf");
                var input = Project(h, p + "rnn_W", null);
                var cell = state[l];
                var o = new float[Dim];
                for (int i = 0; i < Dim; i++)
                {
                    float f = 1 / (1 + MathF.Exp(-forget[i]));
                    cell[i] = f * cell[i] + (1 - f) * input[i];
                    o[i] = MathF.Max(0, cell[i]);
                }
                AddNorm(h, o, p + "rnn_ffn_ln");
                AddNorm(h, Attend(p + "context_", h, keys[l], values[l]), p + "context_Wo_ln");
                AddNorm(h, FeedForward(h, p), p + "ffn_ffn_ln");
            }
            previous = Best(h);
            if (previous == _vocab.EndId) break;
            result.Add(previous);
        }
        return result;
    }

    private int Best(float[] h)
    {
        var emb = _t["Wemb"]; var bias = _t["decoder_ff_logit_out_b"].Data;
        int best = 0; float top = float.NegativeInfinity;
        for (int i = 0; i < emb.Rows; i++)
        {
            if (i == _vocab.UnknownId) continue;
            float s = Dot(h, emb.Data.AsSpan(i * Dim, Dim)) + bias[i];
            if (s > top) (top, best) = (s, i);
        }
        return best;
    }

    private void Embed(int id, int position, Span<float> to)
    {
        const int half = Dim / 2;
        for (int i = 0; i < half; i++)
        {
            float v = position * MathF.Exp(-i * MathF.Log(10000f) / (half - 1));
            to[i] = MathF.Sin(v); to[half + i] = MathF.Cos(v);
        }
        if (id < 0) return;
        AddScaled(to, _t["Wemb"].Data.AsSpan(id * Dim, Dim), MathF.Sqrt(Dim));
    }

    private float[] Attend(string p, float[] query, float[] keys, float[] values)
    {
        var q = Project(query, p + "Wq", p + "bq");
        int nq = q.Length / Dim, nk = keys.Length / Dim;
        var mixed = new float[q.Length];
        var w = new float[nk];
        for (int i = 0; i < nq; i++)
            for (int head = 0; head < Heads; head++)
            {
                int o = head * HeadDim;
                var qv = q.AsSpan(i * Dim + o, HeadDim);
                float max = float.NegativeInfinity, sum = 0;
                for (int k = 0; k < nk; k++) max = MathF.Max(max, w[k] = Dot(qv, keys.AsSpan(k * Dim + o, HeadDim)) / MathF.Sqrt(HeadDim));
                for (int k = 0; k < nk; k++) sum += w[k] = MathF.Exp(w[k] - max);
                for (int k = 0; k < nk; k++) AddScaled(mixed.AsSpan(i * Dim + o, HeadDim), values.AsSpan(k * Dim + o, HeadDim), w[k] / sum);
            }
        return Project(mixed, p + "Wo", p + "bo");
    }

    private float[] FeedForward(float[] x, string p)
    {
        var h = Project(x, p + "ffn_W1", p + "ffn_b1");
        for (int i = 0; i < h.Length; i++) h[i] = MathF.Max(0, h[i]);
        return Project(h, p + "ffn_W2", p + "ffn_b2");
    }

    private float[] Project(float[] x, string weight, string? bias)
    {
        var w = _t[weight];
        int rows = x.Length / w.Rows;
        var y = new float[rows * w.Cols];
        for (int r = 0; r < rows; r++)
        {
            var to = y.AsSpan(r * w.Cols, w.Cols);
            if (bias != null) _t[bias].Data.CopyTo(to);
            for (int i = 0; i < w.Rows; i++)
            {
                float v = x[r * w.Rows + i];
                if (v != 0) AddScaled(to, w.Data.AsSpan(i * w.Cols, w.Cols), v);
            }
        }
        return y;
    }

    private void AddNorm(float[] x, float[] add, string p)
    {
        var scale = _t[p + "_scale"].Data; var bias = _t[p + "_bias"].Data;
        for (int r = 0; r < x.Length; r += Dim)
        {
            float mean = 0, variance = 0;
            for (int i = 0; i < Dim; i++) mean += x[r + i] += add[r + i];
            mean /= Dim;
            for (int i = 0; i < Dim; i++) variance += (x[r + i] - mean) * (x[r + i] - mean);
            float d = MathF.Sqrt(variance / Dim + 1e-6f);
            for (int i = 0; i < Dim; i++) x[r + i] = (x[r + i] - mean) / d * scale[i] + bias[i];
        }
    }

    private static float Dot(ReadOnlySpan<float> a, ReadOnlySpan<float> b)
    {
        var va = MemoryMarshal.Cast<float, Vector<float>>(a); var vb = MemoryMarshal.Cast<float, Vector<float>>(b);
        var sum = Vector<float>.Zero;
        for (int i = 0; i < va.Length; i++) sum += va[i] * vb[i];
        return Vector.Sum(sum);
    }

    private static void AddScaled(Span<float> to, ReadOnlySpan<float> x, float s)
    {
        var vt = MemoryMarshal.Cast<float, Vector<float>>(to); var vx = MemoryMarshal.Cast<float, Vector<float>>(x);
        var vs = new Vector<float>(s);
        for (int i = 0; i < vt.Length; i++) vt[i] += vx[i] * vs;
    }

    private void Load(byte[] d)
    {
        const long Float32 = 0x404, Int8 = 0x4101;
        int o = 0;
        long Next() { long v = BitConverter.ToInt64(d, o); o += 8; return v; }
        if (Next() != 1) throw new InvalidDataException("model");
        int count = (int)Next();
        var heads = new (int Name, long Type, int Shape, int Size)[count];
        for (int i = 0; i < count; i++) heads[i] = ((int)Next(), Next(), (int)Next(), (int)Next());
        var names = heads.Select(h => { var s = Encoding.UTF8.GetString(d, o, h.Name - 1); o += h.Name; return s; }).ToArray();
        var shapes = heads.Select(h => { var s = Enumerable.Range(0, h.Shape).Select(i => BitConverter.ToInt32(d, o + i * 4)).ToArray(); o += h.Shape * 4; return s; }).ToArray();
        int skip = (int)Next(); o += skip;
        for (int i = 0; i < count; i++)
        {
            var h = heads[i];
            if (shapes[i].Length == 2 && !names[i].EndsWith("QuantMultA"))
            {
                int rows = shapes[i][0], cols = shapes[i][1];
                var data = new float[rows * cols];
                if (h.Type == Float32) Buffer.BlockCopy(d, o, data, 0, data.Length * 4);
                else if (h.Type == Int8)
                {
                    float unit = 1 / BitConverter.ToSingle(d, o + data.Length);
                    // Every matrix except the embedding is stored transposed.
                    bool transposed = names[i] != "Wemb";
                    for (int r = 0; r < rows; r++)
                        for (int c = 0; c < cols; c++)
                            data[r * cols + c] = (sbyte)d[o + (transposed ? c * rows + r : r * cols + c)] * unit;
                }
                _t[names[i]] = new Tensor(data, rows, cols);
            }
            o += h.Size;
        }
    }
}
