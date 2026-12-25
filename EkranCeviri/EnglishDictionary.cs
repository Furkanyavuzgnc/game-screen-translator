using System.IO.Compression;
using System.Text.RegularExpressions;

namespace EkranCeviri;

public sealed record WordMeaning(string Word, string Meaning);

/// <summary>Offline English-Turkish dictionary that also understands inflected forms.</summary>
public sealed partial class EnglishDictionary
{
    private readonly Dictionary<string, string[][]> _entries = [];
    private readonly Dictionary<string, string> _irregular = [];

    public EnglishDictionary(Stream gzip)
    {
        using var reader = new StreamReader(new GZipStream(gzip, CompressionMode.Decompress));
        while (reader.ReadLine() is { } line)
        {
            var p = line.Split('\t');
            _entries[p[0]] = p.Skip(1).Select(s => s.Split('|')).ToArray();
        }
        foreach (var group in Irregular.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            var w = group.Split(' ');
            foreach (var form in w.Skip(1)) _irregular.TryAdd(form, w[0]);
        }
    }

    [GeneratedRegex(@"\p{L}[\p{L}\p{M}]*(?:['’\-][\p{L}\p{M}]+)*")]
    private static partial Regex WordPattern();

    public static List<string> Words(string text) =>
        WordPattern().Matches(text).Select(m => m.Value.Replace('’', '\'')).DistinctBy(w => w.ToLowerInvariant()).ToList();

    public static bool IsCommon(string word) => Common.ContainsKey(word.ToLowerInvariant());
    public bool Knows(string word) => Find(word, "") != null;

    /// <summary>Meanings of a word; those that occur in the sentence's translation come first.</summary>
    public WordMeaning? Find(string word, string translation)
    {
        var w = word.ToLowerInvariant();
        if (Common.TryGetValue(w, out var common)) return new(word, common);
        if (w.EndsWith("'s") || w.EndsWith("s'")) w = w[..^(w.EndsWith("'s") ? 2 : 1)];
        if (Common.TryGetValue(w, out common)) return new(word, common);

        var sources = new List<string>();
        if (_irregular.TryGetValue(w, out var root)) sources.Add(root);
        else if (Lemma(w) is { } lemma && (!_entries.ContainsKey(w) || w.EndsWith("ing") || w.EndsWith("ed"))) sources.Add(lemma);
        if (_entries.ContainsKey(w)) sources.Add(w);
        sources.RemoveAll(s => !_entries.ContainsKey(s));
        if (sources.Count == 0) return null;

        // Take the first meaning of every homograph, then the second ones, and so on.
        var homographs = sources.SelectMany(s => _entries[s]).ToList();
        var ordered = Enumerable.Range(0, homographs.Max(h => h.Length))
            .SelectMany(i => homographs.Where(h => i < h.Length).Select(h => h[i])).Distinct().Where(m => m != w && m != sources[0]).ToList();
        if (ordered.Count == 0) return null;
        var spoken = Spoken(translation);
        // Long definitions are usually rare senses, so short ones go first.
        var best = ordered.OrderByDescending(m => Fits(m, spoken)).ThenBy(m => m.Count(c => c == ' ') > 1).Take(4);
        return new(sources[0] == w ? word : $"{word} ({sources[0]})", string.Join(", ", best));
    }

    private static readonly System.Globalization.CultureInfo Turkish = new("tr-TR");

    /// <summary>Words of a translation plus joined neighbours, so that "terk etti" matches "terketmek".</summary>
    public static List<string> Spoken(string translation)
    {
        var words = WordPattern().Matches(translation).Select(m => m.Value.ToLower(Turkish)).ToList();
        return [.. words, .. words.Zip(words.Skip(1), (a, b) => a + b)];
    }

    public static bool Fits(string meaning, List<string> spoken)
    {
        var first = meaning.ToLower(Turkish).Split(' ');
        if (first.Length > 2) return false;
        return first.All(part =>
        {
            var stem = part.Length > 5 && (part.EndsWith("mek") || part.EndsWith("mak")) ? part[..^3] : part;
            if (stem.Length > 5) stem = stem[..^1];
            if (stem.EndsWith("et") && stem.Length > 4) stem = stem[..^1]; // etmek, etti, ediyor
            return stem.Length >= 3 ? spoken.Any(s => s.StartsWith(stem)) : spoken.Contains(stem);
        });
    }

    private string? Lemma(string w)
    {
        IEnumerable<string> Guesses()
        {
            if (w.EndsWith("ler") || w.EndsWith("lers")) yield return w.TrimEnd('s')[..^3] + "ller"; // traveler, traveller
            if (w.EndsWith("ies") || w.EndsWith("ied")) yield return w[..^3] + "y";
            if (w.EndsWith("ves")) { yield return w[..^3] + "f"; yield return w[..^3] + "fe"; }
            if (w.EndsWith("ier")) yield return w[..^3] + "y";
            if (w.EndsWith("iest")) yield return w[..^4] + "y";
            if (w.EndsWith("ily")) yield return w[..^3] + "y";
            foreach (var end in (string[])["ing", "ed", "er", "est"])
            {
                if (!w.EndsWith(end) || w.Length < end.Length + 2) continue;
                var s = w[..^end.Length];
                if (s.Length > 2 && s[^1] == s[^2] && !"lsz".Contains(s[^1])) yield return s[..^1];
                yield return s + "e" is var e && _entries.ContainsKey(e) && !_entries.ContainsKey(s) ? e : s;
                yield return e;
                if (s.Length > 2 && s[^1] == s[^2]) yield return s[..^1];
            }
            if (w.EndsWith("es")) yield return w[..^2];
            if (w.EndsWith('s') && !w.EndsWith("ss")) yield return w[..^1];
            if (w.EndsWith("ly")) yield return w[..^2];
        }
        return Guesses().FirstOrDefault(g => g.Length > 1 && _entries.ContainsKey(g));
    }

    private const string Irregular = """
        be was were been; go went gone; leave left; come came; see saw seen; take took taken; give gave given; get got gotten;
        make made; say said; know knew known; think thought; find found; tell told; become became; feel felt; bring brought;
        begin began begun; keep kept; hold held; write wrote written; stand stood; hear heard; mean meant; meet met; run ran;
        pay paid; sit sat; speak spoke spoken; lie lay lain lies lying; lead led; grow grew grown; lose lost; fall fell fallen;
        send sent; build built; understand understood; draw drew drawn; break broke broken; spend spent; rise rose risen;
        drive drove driven; buy bought; wear wore worn; choose chose chosen; fight fought; throw threw thrown; catch caught;
        deal dealt; win won; forget forgot forgotten; sell sold; sleep slept; steal stole stolen; strike struck stricken;
        swear swore sworn; tear tore torn; teach taught; wake woke woken; bear bore borne; beat beaten; bite bit bitten;
        bleed bled; blow blew blown; breed bred; burn burnt; dig dug; dream dreamt; drink drank drunk; eat ate eaten;
        feed fed; flee fled; fly flew flown; forbid forbade forbidden; forgive forgave forgiven; freeze froze frozen;
        hang hung; hide hid hidden; kneel knelt; lay laid; learn learnt; lend lent; light lit; ride rode ridden; ring rang rung;
        seek sought; shake shook shaken; shine shone; shoot shot; show shown; sing sang sung; sink sank sunk; slay slew slain;
        slide slid; spin spun; spring sprang sprung; stick stuck; sting stung; swim swam swum; swing swung; weave wove woven;
        weep wept; wind wound; betray betrayed; awake awoke awoken; bind bound; cling clung; creep crept; foresee foresaw foreseen;
        man men; woman women; child children; foot feet; tooth teeth; mouse mice; goose geese; person people; wolf wolves;
        knife knives; life lives; wife wives; thief thieves; leaf leaves; good better best; bad worse worst; far farther further;
        die dying died; tie tying
        """;

    /// <summary>Very frequent words, for which a paper dictionary lists rare meanings first.</summary>
    private static readonly Dictionary<string, string> Common = """
        the=belirli tanımlık (o, bu);a=bir;an=bir;and=ve;or=veya, ya da;but=ama, fakat;if=eğer, -se;then=sonra, o zaman;than=-den daha;
        i=ben;you=sen, siz;he=o (erkek);she=o (kadın);it=o (nesne);we=biz;they=onlar;me=beni, bana;him=onu, ona (erkek);her=onu, ona, onun (kadın);
        us=bizi, bize;them=onları, onlara;my=benim;your=senin, sizin;his=onun (erkek);its=onun (nesne);our=bizim;their=onların;
        mine=benimki;yours=seninki, sizinki;hers=onunki;ours=bizimki;theirs=onlarınki;myself=kendim;yourself=kendin;himself=kendisi;herself=kendisi;
        itself=kendisi;ourselves=kendimiz;themselves=kendileri;this=bu;that=şu, o, ki;these=bunlar, bu;those=şunlar, o;who=kim, ki o;whom=kimi;
        whose=kimin;which=hangi, ki o;what=ne;where=nerede, nereye;when=ne zaman, -dığında;why=neden;how=nasıl;
        be=olmak;am=-im (olmak);is=-dir (olmak);are=-sin, -dirler (olmak);was=idi (olmak);were=idi, idiler (olmak);been=olmuş (olmak);being=olma, varlık;
        have=sahip olmak; yardımcı fiil (-miş);has=sahip olmak; yardımcı fiil (-miş);had=sahipti; yardımcı fiil (-mişti);
        do=yapmak; yardımcı fiil;does=yapmak; yardımcı fiil;did=yaptı; yardımcı fiil;done=yapılmış, bitmiş;will=-ecek (gelecek zaman);would=-ecekti, -erdi;
        shall=-ecek, -meli;should=-meli, -malı;can=-ebilmek;could=-ebilirdi;may=-ebilir;might=-ebilir (olasılık);must=-meli, zorunda;
        not=değil, -me;no=hayır, hiç;yes=evet;to=-e, -mek;of=-in, -nın;in=içinde, -de;on=üzerinde, -de;at=-de;by=tarafından, yanında;for=için;
        from=-den;with=ile;without=-sız, olmadan;into=içine;onto=üzerine;out=dışarı;up=yukarı;down=aşağı;off=kapalı, -den uzağa;over=üzerinde, bitmiş;
        under=altında;about=hakkında, yaklaşık;after=sonra;before=önce;between=arasında;through=içinden;against=karşı;until=-e kadar;since=-den beri, çünkü;
        while=iken, süre;because=çünkü;as=gibi, olarak, -iken;so=bu yüzden, öyle;too=de, fazla;also=ayrıca, de;very=çok;just=sadece, az önce;only=sadece;
        even=bile;still=hâlâ;already=çoktan, zaten;yet=henüz, yine de;again=tekrar;ever=hiç, herhangi bir zamanda;never=asla;always=her zaman;here=burada, buraya;
        there=orada, oraya;now=şimdi;all=hepsi, bütün;any=herhangi, hiç;some=biraz, bazı;every=her;each=her biri;both=her ikisi;other=diğer;another=başka bir;
        more=daha fazla;most=en, çoğu;much=çok;many=çok, birçok;such=böyle;one=bir, biri;anyone=herhangi biri, hiç kimse;someone=biri;everyone=herkes;nobody=hiç kimse;
        anything=herhangi bir şey, hiçbir şey;something=bir şey;everything=her şey;nothing=hiçbir şey;let=izin vermek, bırakmak;let's=hadi (yapalım);
        there's=var;that's=bu, şu ...dir;it's=o ...dir;what's=nedir;who's=kimdir;he's=o ...dir (erkek);she's=o ...dir (kadın);here's=işte burada;
        i'm=ben ...im;you're=sen ...sin;we're=biz ...iz;they're=onlar ...dir;i've=ben ...dim (have);you've=sen ...din (have);we've=biz ...dik (have);
        they've=onlar ...diler (have);i'll=ben ...eceğim;you'll=sen ...eceksin;he'll=o ...ecek;she'll=o ...ecek;it'll=o ...ecek;we'll=biz ...eceğiz;they'll=onlar ...ecek;
        i'd=ben ...erdim, ...miştim;you'd=sen ...erdin, ...miştin;he'd=o ...erdi, ...mişti;she'd=o ...erdi, ...mişti;we'd=biz ...erdik, ...miştik;they'd=onlar ...erdi, ...mişti;
        don't=yapma, -me (olumsuz);doesn't=-mez (olumsuz);didn't=-medi (olumsuz);isn't=değil;aren't=değil;wasn't=değildi;weren't=değildi;
        haven't=-medi (olumsuz);hasn't=-medi (olumsuz);hadn't=-memişti (olumsuz);won't=-meyecek;wouldn't=-mezdi;can't=-emez, yapamamak;cannot=-emez, yapamamak;
        couldn't=-emedi, -emezdi;shouldn't=-memeli;mustn't=-memeli (yasak);gonna=-ecek (going to);wanna=istemek (want to);gotta=zorunda (have to);ain't=değil
        """.ReplaceLineEndings("").Split([";"], StringSplitOptions.None)
        .Aggregate(new List<string>(), (list, part) => { if (part.Contains('=')) list.Add(part.Trim()); else list[^1] += ";" + part; return list; })
        .Select(p => p.Split('=', 2)).ToDictionary(p => p[0], p => p[1]);
}
