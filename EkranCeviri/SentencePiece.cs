using System.Text;

namespace EkranCeviri;

/// <summary>Reads a unigram SentencePiece vocabulary and splits text into its pieces.</summary>
public sealed class SentencePiece
{
    private const char Space = '\u2581';
    private readonly List<string> _pieces = [];
    private readonly List<int> _types = [];
    private readonly Dictionary<string, (int Id, float Score)> _lookup = [];
    private readonly int _maxLength;
    private readonly float _unknownScore;

    public int EndId { get; }
    public int UnknownId { get; }
    public int ModelType { get; } = 1;

    public SentencePiece(byte[] file)
    {
        var scores = new List<float>();
        foreach (var (field, body) in Fields(file))
        {
            if (field == 2)
            {
                foreach (var (f, b) in Fields(body))
                    if (f == 3) ModelType = b[0];
            }
            if (field != 1) continue;
            string text = ""; float score = 0; int type = 1;
            foreach (var (f, b) in Fields(body))
            {
                if (f == 1) text = Encoding.UTF8.GetString(b);
                else if (f == 2) score = BitConverter.ToSingle(b);
                else if (f == 3) type = b[0];
            }
            int id = _pieces.Count;
            _pieces.Add(text); _types.Add(type); scores.Add(score);
            if (type is 1 or 4) _lookup[text] = (id, score);
            if (type == 2) UnknownId = id;
            if (text == "</s>") EndId = id;
        }
        _maxLength = _lookup.Keys.Max(k => k.Length);
        _unknownScore = scores.Min() - 10;
    }

    public List<int> Encode(string text)
    {
        var words = text.Normalize(NormalizationForm.FormKC).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var s = string.Concat(words.Select(w => Space + w));
        var best = new float[s.Length + 1];
        var from = new int[s.Length + 1];
        var ids = new int[s.Length + 1];
        Array.Fill(best, float.NegativeInfinity);
        best[0] = 0;
        for (int i = 0; i < s.Length; i++)
        {
            if (float.IsNegativeInfinity(best[i])) continue;
            for (int len = 1; len <= _maxLength && i + len <= s.Length; len++)
                if (_lookup.TryGetValue(s.Substring(i, len), out var p) && best[i] + p.Score > best[i + len])
                    (best[i + len], from[i + len], ids[i + len]) = (best[i] + p.Score, i, p.Id);
            int step = char.IsSurrogatePair(s, i) ? 2 : 1;
            if (best[i] + _unknownScore > best[i + step])
                (best[i + step], from[i + step], ids[i + step]) = (best[i] + _unknownScore, i, UnknownId);
        }
        var result = new List<int>();
        for (int i = s.Length; i > 0; i = from[i]) result.Add(ids[i]);
        result.Reverse();
        return result;
    }

    public string Decode(IEnumerable<int> ids) =>
        string.Concat(ids.Where(i => _types[i] is 1 or 4).Select(i => _pieces[i])).Replace(Space, ' ').Trim();

    /// <summary>Minimal protobuf walker: yields every field with its raw bytes.</summary>
    private static IEnumerable<(int Field, byte[] Body)> Fields(byte[] d)
    {
        int o = 0;
        while (o < d.Length)
        {
            ulong tag = VarInt(d, ref o);
            int start = o, length;
            switch (tag & 7)
            {
                case 0: VarInt(d, ref o); length = o - start; break;
                case 1: length = 8; break;
                case 2: length = (int)VarInt(d, ref o); start = o; break;
                case 5: length = 4; break;
                default: throw new InvalidDataException("vocabulary");
            }
            o = start + length;
            yield return ((int)(tag >> 3), d[start..o]);
        }
    }

    private static ulong VarInt(byte[] d, ref int o)
    {
        ulong v = 0; int shift = 0; byte b;
        do { b = d[o++]; v |= (ulong)(b & 127) << shift; shift += 7; } while (b > 127);
        return v;
    }
}
