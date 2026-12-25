using System.Collections.Concurrent;

namespace EkranCeviri;

public sealed record Translation(string Text, string Source, bool Online);

/// <summary>Chooses between the offline English-Turkish engine and the online service. Keeps nothing on disk.</summary>
public sealed class TranslationService(MarianTranslator marian, EnglishDictionary dictionary, MyMemoryClient online)
{
    private static readonly HashSet<string> Foreign = [.. """
        der die das und ist nicht ein eine ich du sie wir ihr mit auf für von den dem zu im auch wie aber wenn nur noch war sind hat haben
        le la les et est une un des du je tu il elle nous vous pas que qui dans pour avec sur mais ce cette
        el los las y es una no de en que por con para pero como más yo tú está
        il lo gli e è di che non per con sono questo o os as um uma não em com para het een van niet ik je dat zijn
        bir ve bu için değil ben sen ne çok i w nie na się jest to och att det som är inte
        """.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)];

    private readonly ConcurrentDictionary<string, string> _onlineWords = new(); // memory only, spares the daily limit

    public async Task<Translation> TranslateAsync(string text, string source, string target, CancellationToken ct)
    {
        if (source == Languages.Auto && IsEnglish(text)) source = "en";
        if (source == target) throw new TranslationException("Metin zaten seçtiğin dilde.");
        if (source == "en" && target == "tr")
            return new(await Task.Run(() => string.Join("\n", text.Split('\n').Select(l => marian.Translate(CalmCapitals(l), ct))), ct), "en", false);
        var (result, detected) = await online.TranslateAsync(text, source, target, ct);
        return new(result, detected, true);
    }

    /// <summary>Yields one meaning per distinct word, in the order of the text.</summary>
    public async IAsyncEnumerable<WordMeaning> WordsAsync(string text, Translation t, string target,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct)
    {
        foreach (var word in EnglishDictionary.Words(text))
        {
            ct.ThrowIfCancellationRequested();
            if (!t.Online)
            {
                yield return dictionary.Find(word, t.Text) ?? new(word, await Task.Run(() => marian.Translate(word.ToLowerInvariant(), ct).Trim('.', ' '), ct));
                continue;
            }
            var key = $"{t.Source}|{target}|{word.ToLowerInvariant()}";
            if (!_onlineWords.TryGetValue(key, out var meaning))
                _onlineWords[key] = meaning = await online.MeaningsAsync(word, t.Source, target, t.Text, ct);
            yield return new(word, meaning);
        }
    }

    public bool IsEnglish(string text)
    {
        var words = EnglishDictionary.Words(text);
        if (words.Count == 0) return false;
        int known = words.Count(dictionary.Knows);
        int common = words.Count(EnglishDictionary.IsCommon), foreign = words.Count(w => w.Length > 1 && !EnglishDictionary.IsCommon(w) && Foreign.Contains(w.ToLowerInvariant()));
        return common >= foreign && known >= words.Count * (foreign == 0 && common > 0 ? 0.4 : 0.6);
    }

    /// <summary>The model was trained on normal sentences, so "OPEN THE GATE" is read as "Open the gate".</summary>
    private static string CalmCapitals(string line)
    {
        if (line.Count(char.IsLetter) < 4 || line.Any(char.IsLower)) return line;
        var s = line.ToLowerInvariant();
        return char.ToUpperInvariant(s[0]) + s[1..];
    }
}
