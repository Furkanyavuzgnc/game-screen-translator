namespace EkranCeviri;

public sealed record Language(string Code, string Name)
{
    public override string ToString() => Name;
}

public static class Languages
{
    public const string Auto = "auto";

    /// <summary>Languages written in the Latin alphabet; the bundled reader can read these from the screen.</summary>
    private const string Latin = """
        en İngilizce;de Almanca;fr Fransızca;es İspanyolca;it İtalyanca;pt Portekizce;nl Felemenkçe;pl Lehçe;tr Türkçe;sv İsveççe;no Norveççe;da Danca;
        fi Fince;is İzlandaca;cs Çekçe;sk Slovakça;sl Slovence;hr Hırvatça;bs Boşnakça;ro Rumence;hu Macarca;sq Arnavutça;et Estonca;lv Letonca;lt Litvanca;
        ga İrlandaca;cy Galce;mt Maltaca;eu Baskça;ca Katalanca;gl Galiçyaca;af Afrikaanca;az Azerice;uz Özbekçe;ku Kürtçe;id Endonezce;ms Malayca;
        tl Filipince;sw Svahili;la Latince
        """;

    private const string Other = """
        ru Rusça;uk Ukraynaca;be Belarusça;bg Bulgarca;sr Sırpça;mk Makedonca;kk Kazakça;ky Kırgızca;tg Tacikçe;mn Moğolca;el Yunanca;ar Arapça;fa Farsça;
        ur Urduca;he İbranice;hy Ermenice;ka Gürcüce;hi Hintçe;bn Bengalce;pa Pencapça;gu Güceratça;ta Tamilce;te Teluguca;kn Kannadaca;ml Malayalamca;mr Marathi;
        ne Nepalce;si Seylanca;th Tayca;lo Laoca;km Kmerce;my Birmanca;vi Vietnamca;ja Japonca;ko Korece;zh-CN Çince (Basitleştirilmiş);zh-TW Çince (Geleneksel);
        am Amharca;ps Peştuca;so Somalice
        """;

    public static readonly Language[] Sources = [new(Auto, "Otomatik algıla"), .. Parse(Latin)];
    public static readonly Language[] Targets = [.. Parse(Latin).Concat(Parse(Other)).OrderBy(l => l.Name, StringComparer.Create(new("tr-TR"), true))];

    public static string NameOf(string code) =>
        Targets.FirstOrDefault(l => l.Code.Equals(code, StringComparison.OrdinalIgnoreCase) || code.StartsWith(l.Code + "-", StringComparison.OrdinalIgnoreCase))?.Name ?? code;

    private static IEnumerable<Language> Parse(string list) =>
        list.ReplaceLineEndings("").Split(';').Select(p => p.Trim().Split(' ', 2)).Select(p => new Language(p[0], p[1]));
}
