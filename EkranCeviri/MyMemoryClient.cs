using System.Net;
using System.Text;
using System.Text.Json;

namespace EkranCeviri;

public sealed class TranslationException(string message) : Exception(message);

/// <summary>Free public MyMemory service, used for everything except English to Turkish.</summary>
public sealed class MyMemoryClient
{
    private const int MaxBytes = 480; // the service accepts 500 bytes per request
    private readonly HttpClient _http = new(new HttpClientHandler { UseCookies = false }) { Timeout = TimeSpan.FromSeconds(15) };

    public async Task<(string Text, string Source)> TranslateAsync(string text, string source, string target, CancellationToken ct)
    {
        var lines = new List<string>();
        foreach (var line in text.Split('\n'))
        {
            var parts = new List<string>();
            foreach (var chunk in Chunks(line))
            {
                using var json = await AskAsync(chunk, source, target, ct);
                var data = json.RootElement.GetProperty("responseData");
                if (source == Languages.Auto && data.TryGetProperty("detectedLanguage", out var d) && d.ValueKind == JsonValueKind.String)
                    source = d.GetString()!;
                parts.Add(WebUtility.HtmlDecode(data.GetProperty("translatedText").GetString() ?? ""));
            }
            lines.Add(string.Join(" ", parts));
        }
        return (string.Join("\n", lines).Trim(), source);
    }

    public async Task<string> MeaningsAsync(string word, string source, string target, string translation, CancellationToken ct)
    {
        using var json = await AskAsync(word, source, target, ct);
        var found = new List<(string Text, int Quality)> { (json.RootElement.GetProperty("responseData").GetProperty("translatedText").GetString() ?? "", 0) };
        foreach (var m in json.RootElement.GetProperty("matches").EnumerateArray())
            if (string.Equals(m.GetProperty("segment").GetString()?.Trim(), word, StringComparison.OrdinalIgnoreCase))
                found.Add((m.GetProperty("translation").GetString() ?? "", int.TryParse(m.GetProperty("quality").ToString(), out int q) ? q : 0));

        // Entries come from volunteers and vary in quality: trust those that occur in the sentence, then the best rated.
        var spoken = EnglishDictionary.Spoken(translation);
        var clean = found.Select(f => (Text: WebUtility.HtmlDecode(f.Text).Trim(' ', '.', ',', ';').ToLower(new System.Globalization.CultureInfo(target)), f.Quality))
            .Where(f => f.Text.Length is > 0 and < 40).ToList();
        var other = clean.Where(f => !f.Text.Equals(word, StringComparison.OrdinalIgnoreCase)).ToList();
        if (other.Count > 0) clean = other;
        var ranked = clean.OrderByDescending(f => EnglishDictionary.Fits(f.Text, spoken)).ThenByDescending(f => f.Quality).ToList();
        return string.Join(", ", ranked.Where((f, i) => i == 0 || f.Quality >= 70 || EnglishDictionary.Fits(f.Text, spoken)).Select(f => f.Text).Distinct().Take(3));
    }

    private async Task<JsonDocument> AskAsync(string text, string source, string target, CancellationToken ct)
    {
        var url = "https://api.mymemory.translated.net/get?q=" + Uri.EscapeDataString(text)
            + "&langpair=" + Uri.EscapeDataString($"{(source == Languages.Auto ? "Autodetect" : source)}|{target}");
        JsonDocument json;
        try
        {
            using var response = await _http.GetAsync(url, ct);
            if (response.StatusCode == HttpStatusCode.TooManyRequests) throw QuotaFinished();
            json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { throw new TranslationException("Çeviri servisi cevap vermedi. Biraz sonra tekrar dene."); }
        catch (HttpRequestException) { throw new TranslationException("Çeviri servisine ulaşılamadı. İnternet bağlantını kontrol et."); }
        catch (JsonException) { throw new TranslationException("Çeviri servisi beklenmeyen bir cevap verdi."); }

        var root = json.RootElement;
        var status = root.TryGetProperty("responseStatus", out var s) ? s.ToString() : "";
        var answer = root.TryGetProperty("responseData", out var data) && data.ValueKind == JsonValueKind.Object
            && data.TryGetProperty("translatedText", out var t) && t.ValueKind == JsonValueKind.String ? t.GetString()! : "";
        bool finished = root.TryGetProperty("quotaFinished", out var q) && q.ValueKind == JsonValueKind.True;
        if (status == "200" && !finished && answer.Length > 0 && !answer.StartsWith("MYMEMORY WARNING")) return json;
        json.Dispose();
        if (finished || status == "429" || answer.StartsWith("MYMEMORY WARNING")) throw QuotaFinished();
        if (answer.Contains("DISTINCT LANGUAGES")) throw new TranslationException("Metin zaten seçtiğin dilde.");
        throw new TranslationException("Servis bu metni çeviremedi. Ayarlardan oyunun dilini elle seçmeyi dene.");
    }

    private static TranslationException QuotaFinished() =>
        new("İnternet çevirisinin günlük ücretsiz sınırı doldu, yarın yenilenir. İngilizceden Türkçeye çeviri çalışmaya devam eder.");

    private static IEnumerable<string> Chunks(string line)
    {
        var current = "";
        foreach (var word in line.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var next = current.Length == 0 ? word : current + " " + word;
            if (Encoding.UTF8.GetByteCount(next) > MaxBytes && current.Length > 0) { yield return current; next = word; }
            current = next;
        }
        if (current.Length > 0) yield return current;
    }
}
