using System.Text.RegularExpressions;
using FMKokenEditoru.Models;

namespace FMKokenEditoru.Services;

public static class HeritageDetector
{
    private static readonly HashSet<string> TurkishFirst = new(StringComparer.Ordinal)
    {
        "ahmet", "mehmet", "mustafa", "emre", "kerem", "arda", "kenan", "hakan", "burak", "yusuf",
        "omer", "eren", "enes", "mert", "baris", "deniz", "kaan", "berkay", "yunus", "semih",
        "ferdi", "orkun", "salih", "berat", "umut", "furkan", "batuhan", "alper", "ozan", "melih",
        "tarik", "cengiz", "serdar", "volkan", "gokhan", "selcuk", "ismail", "ibrahim", "hasan",
        "huseyin", "murat", "kemal", "onur", "koray", "tolga", "ilkay", "mesut", "nuri", "hamit",
        "halil", "sinan", "yasin", "tuncay", "tayfun", "atakan", "metehan", "emirhan", "dogukan",
        "caglar", "zeki", "irfan", "abdulkadir", "oguz", "oguzhan", "ugur", "ugurcan", "altay",
        "berke", "emir", "efe", "yigit", "kagan", "taha", "bilal", "cem", "cemal", "cihan",
        "ercan", "erdal", "erkan", "fatih", "fethi", "gokdeniz", "gokturk", "harun", "ilhan",
        "ilker", "kadir", "levent", "mahmut", "metin", "muhammed", "muhammet", "necati", "nihat",
        "okan", "orhan", "osman", "ramazan", "recep", "ridvan", "sabri", "samet", "serhat",
        "serkan", "suat", "suleyman", "taner", "tunc", "turgay", "ufuk", "vedat", "veysel",
        "yakup", "yalcin", "yavuz", "yilmaz", "zafer", "eyup", "aykut", "alparslan", "goktug",
        "kubilay", "berkan", "taylan", "dorukhan", "efecan", "cengizhan", "sercan", "selim",
        "senol", "tugay", "tuna", "tunahan", "kutay", "mirac"
    };

    private static readonly HashSet<string> TurkishSurnames = new(StringComparer.Ordinal)
    {
        "aslan", "arslan", "yilmaz", "kaya", "demir", "celik", "sahin", "yildiz", "yildirim",
        "ozturk", "aydin", "ozdemir", "dogan", "kilic", "cetin", "kara", "koc", "kurt", "ozkan",
        "simsek", "polat", "korkmaz", "cakir", "erdogan", "gunes", "aksoy", "acar", "bulut",
        "keskin", "unal", "turan", "karaca", "kaplan", "bozkurt", "tas", "aktas", "turk",
        "karahan", "tekin", "guzel", "bayrak", "sari", "bilgin", "ucar", "guler", "kose", "yuksel",
        "avci", "albayrak", "caliskan", "kokcu", "kahveci", "calhanoglu", "gundogan", "kadioglu",
        "akturkoglu", "uzun", "akgun", "ozil", "altintop", "toprak", "soyuncu", "demiral", "kabak",
        "muldur", "ayhan", "karaman", "dervisoglu", "bozok", "yokuslu", "yazici", "under",
        "bardakci", "bayindir", "gunok", "turkmen", "ozcan", "ozbayrakli", "oztekin", "topal",
        "belozoglu", "senturk", "kahraman", "bayram", "ates", "ergun", "erkin", "cigerci",
        "malli", "mor", "tosun", "unver", "uysal", "durmaz", "aydemir", "korkut", "basturk",
        "akdag", "akpinar", "aksu", "altay", "altin", "aygun", "balkan", "bas", "baser", "bektas",
        "bilgic", "caglayan", "can", "candan", "cetinkaya", "coban", "coskun", "dag", "demircan",
        "demirci", "demirel", "demirtas", "dincer", "duman", "dursun", "ekinci", "elmas", "erdem",
        "ergin", "erol", "ersoy", "erturk", "esen", "genc", "gok", "gokce", "goktas", "gul",
        "gultekin", "gunduz", "gungor", "gurkan", "guven", "isik", "kalkan", "karabulut", "karadag",
        "karadeniz", "karakaya", "karakus", "keles", "kilinc", "kocak", "kocaman", "koseoglu",
        "koyuncu", "kucuk", "mutlu", "oktay", "okur", "oral", "oz", "ozbek", "ozcelik", "ozden",
        "ozer", "ozgur", "ozkaya", "ozkul", "ozmen", "ozsoy", "pehlivan", "saglam", "sancak",
        "sanli", "sarikaya", "savas", "saygin", "seker", "sen", "sezer", "sezgin", "soylu",
        "soysal", "tan", "taskin", "tatli", "temel", "tufan", "tuncer", "turkoglu", "turkyilmaz",
        "vural", "yaman", "yesil", "yuce", "yucel", "yurt"
    };

    private static readonly string[] TurkishSuffixes = ["oglu", "turk", "demir", "kaya", "tas", "dag", "kan", "han"];

    private static readonly HashSet<string> AlbanianFirst = new(StringComparer.Ordinal)
    {
        "granit", "xherdan", "mergim", "milot", "valon", "elseid", "taulant", "albian", "ardian",
        "besart", "lirim", "shkodran", "kastriot", "ylli", "arber", "bujar", "dardan", "edon",
        "florent", "ilir", "jetmir", "kreshnik", "labinot", "qazim", "rinor", "sokol", "visar",
        "ylber", "ermal", "klodian", "lorik", "nedim"
    };

    private static readonly HashSet<string> AlbanianSurnames = new(StringComparer.Ordinal)
    {
        "xhaka", "shaqiri", "berisha", "krasniqi", "gashi", "bytyqi", "hoxha", "rama", "broja",
        "asllani", "bajrami", "muci", "manaj", "hysaj", "djimsiti", "rrahmani", "muriqi",
        "rashica", "zhegrova", "vojvoda", "mustafi", "mehmedi", "dzemaili", "behrami", "cana",
        "mavraj", "abrashi", "kace", "sadiku", "cikalleshi", "uzuni", "seferi", "ramadani",
        "ismajli", "kumbulla", "mitaj", "strakosha", "zeneli", "celina", "halimi", "shabani"
    };

    private static readonly HashSet<string> BosnianFirst = new(StringComparer.Ordinal)
    {
        "edin", "miralem", "sead", "amar", "ermedin", "haris", "sanel", "senad", "vedad",
        "zvjezdan", "asmir", "jusuf", "muhamed", "samir", "eldar", "anel", "amer", "gojko",
        "esmir", "almedin", "bakir", "faruk", "mirza"
    };

    private static readonly HashSet<string> BosnianSurnames = new(StringComparer.Ordinal)
    {
        "dzeko", "pjanic", "kolasinac", "demirovic", "dedic", "ahmedhodzic", "hadzikadunic",
        "tahirovic", "gazibegovic", "bicakcic", "ibisevic", "salihovic", "lulic", "begovic",
        "spahic", "misimovic", "visca", "krunic", "cimirot", "gojak", "prevljak", "mujakic",
        "tabakovic", "bajraktarevic", "huseinbasic", "hasic", "hodzic"
    };

    private static readonly HashSet<string> CroatianSerbianSurnames = new(StringComparer.Ordinal)
    {
        "modric", "kovacic", "brozovic", "perisic", "gvardiol", "kramaric", "livakovic", "pasalic",
        "vlasic", "sucic", "stanisic", "rakitic", "mandzukic", "vlahovic", "mitrovic", "tadic",
        "milinkovic", "kostic", "pavlovic", "milenkovic", "jovic", "samardzic", "lukic", "gudelj",
        "zivkovic", "radonjic", "ilic", "babic", "petrovic", "markovic", "nikolic", "jovanovic",
        "stankovic", "novakovic", "kovacevic", "popovic", "horvat", "vidic", "ivanovic"
    };

    private static readonly HashSet<string> MaghrebiFirst = new(StringComparer.Ordinal)
    {
        "achraf", "hakim", "noussair", "sofyan", "youssef", "bilal", "amine", "riyad", "houssem",
        "nabil", "karim", "mehdi", "walid", "anass", "zakaria", "ilyas", "brahim", "ayoub",
        "soufiane", "azzedine", "munir", "chadi", "eliesse", "ismael", "rayan", "youcef", "ramy",
        "hicham", "yassine", "mohamed"
    };

    private static readonly HashSet<string> MoroccanSurnames = new(StringComparer.Ordinal)
    {
        "hakimi", "ziyech", "mazraoui", "amrabat", "ennesyri", "elkhannouss", "boufal", "ounahi",
        "aguerd", "saiss", "bounou", "ezalzouli", "aboukhlal", "sabiri", "chedira", "harit",
        "benseghir", "akhomach", "elkaabi", "rahimi", "taarabt", "benatia", "belhanda",
        "boussoufa", "elhamdaoui", "afellay", "boulahrouz", "labyad", "ihattaren"
    };

    private static readonly HashSet<string> AlgerianSurnames = new(StringComparer.Ordinal)
    {
        "mahrez", "bennacer", "benzema", "benrahma", "aouar", "fekir", "gouiri", "cherki",
        "bensebaini", "atal", "mandi", "slimani", "bounedjah", "feghouli", "brahimi", "bentaleb",
        "chaibi", "aitnouri", "boudaoui", "zerrouki", "tougai", "ghoulam", "taider", "nasri",
        "zidane", "benzia", "ounas", "delort", "belaili", "bouanani"
    };

    private static readonly HashSet<string> NigerianSurnames = new(StringComparer.Ordinal)
    {
        "osimhen", "lookman", "iwobi", "ndidi", "chukwueze", "boniface", "saka", "eze", "olise",
        "adebayo", "adeyemi", "akanji", "alaba", "udogie", "madueke", "chukwuemeka", "okoye",
        "bassey", "ajayi", "aina", "onyeka", "aribo", "iheanacho", "awoniyi", "moffi", "ekong",
        "balogun", "okocha", "kanu", "nwaneri"
    };

    private static readonly HashSet<string> GhanaianSurnames = new(StringComparer.Ordinal)
    {
        "partey", "kudus", "ayew", "sulemana", "salisu", "lamptey", "mensah", "boateng",
        "frimpong", "hudsonodoi", "nketiah", "mainoo", "welbeck", "semenyo", "amartey", "djiku",
        "bukari", "fatawu", "nuamah", "asamoah", "essien", "gyan", "appiah", "muntari", "opoku",
        "owusu", "boakye", "yeboah", "quansah", "acheampong"
    };

    private static readonly (string Country, HashSet<string> First, HashSet<string> Surnames, string[] Suffixes)[] Groups =
    [
        ("Türkiye", TurkishFirst, TurkishSurnames, TurkishSuffixes),
        ("Arnavutluk", AlbanianFirst, AlbanianSurnames, []),
        ("Bosna Hersek", BosnianFirst, BosnianSurnames, []),
        ("Fas", MaghrebiFirst, MoroccanSurnames, []),
        ("Cezayir", MaghrebiFirst, AlgerianSurnames, []),
        ("Nijerya", [], NigerianSurnames, []),
        ("Gana", [], GhanaianSurnames, [])
    ];

    private static readonly Regex TokenSplit = new(@"[\s\-']+", RegexOptions.Compiled);

    public static List<HeritageCandidate> Detect(string? fullName, IEnumerable<string> currentNations)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            return [];

        var tokens = TokenSplit.Split(fullName.Trim())
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .Select(p => (Raw: p, Norm: Countries.Normalize(p)))
            .Where(t => !string.IsNullOrEmpty(t.Norm))
            .ToList();

        if (tokens.Count == 0)
            return [];

        var existing = new HashSet<string>(
            currentNations.Where(n => !string.IsNullOrWhiteSpace(n)).Select(Countries.CountryKey),
            StringComparer.Ordinal);

        var (firstRaw, firstNorm) = tokens[0];
        var surnameTokens = tokens.Count > 1 ? tokens.Skip(1).ToList() : tokens;
        var joinedSurname = string.Concat(surnameTokens.Select(t => t.Norm));

        var candidates = new List<HeritageCandidate>();
        foreach (var (country, firstSet, surnameSet, suffixes) in Groups)
        {
            if (existing.Contains(Countries.CountryKey(country)))
                continue;

            var score = 0;
            var reasons = new List<string>();
            if (firstSet.Contains(firstNorm))
            {
                score += 2;
                reasons.Add($"ad ('{firstRaw}')");
            }

            var matchedSurname = surnameTokens.FirstOrDefault(t => surnameSet.Contains(t.Norm)).Raw;
            if (matchedSurname is null && surnameSet.Contains(joinedSurname))
                matchedSurname = string.Join(" ", surnameTokens.Select(t => t.Raw));

            if (matchedSurname is not null)
            {
                score += 3;
                reasons.Add($"soyadı ('{matchedSurname}')");
            }
            else if (suffixes.Length > 0)
            {
                foreach (var (raw, norm) in surnameTokens)
                {
                    if (norm.Length >= 6 && suffixes.Any(s => norm.EndsWith(s, StringComparison.Ordinal)))
                    {
                        score += 2;
                        reasons.Add($"soyadı eki ('{raw}')");
                        break;
                    }
                }
            }

            if (country == "Türkiye" && fullName.ToLowerInvariant().IndexOfAny(['ğ', 'ş', 'ı']) >= 0)
            {
                score += 1;
                reasons.Add("Türkçe karakter");
            }

            if (score >= 3)
            {
                var confidence = score >= 4 ? "Yüksek" : "Orta";
                candidates.Add(new HeritageCandidate(
                    country,
                    confidence,
                    score,
                    $"{country} köken adayı · {string.Join(" + ", reasons)}"));
            }
        }

        if (!existing.Contains(Countries.CountryKey("Hırvatistan")) &&
            !existing.Contains(Countries.CountryKey("Sırbistan")) &&
            !existing.Contains(Countries.CountryKey("Bosna Hersek")))
        {
            foreach (var (raw, norm) in surnameTokens)
            {
                if (CroatianSerbianSurnames.Contains(norm))
                {
                    candidates.Add(new HeritageCandidate(
                        "Hırvatistan",
                        "Orta",
                        3,
                        $"Balkan soyadı eşleşmesi ('{raw}')"));
                    break;
                }
            }
        }

        return candidates
            .OrderByDescending(c => c.Score)
            .ThenBy(c => c.Country, StringComparer.Ordinal)
            .DistinctBy(c => Countries.CountryKey(c.Country))
            .ToList();
    }

    public static string NationalTeamEligibility(IReadOnlyList<string> nations, string seniorTeam, int? seniorCaps)
    {
        if (!seniorCaps.HasValue)
            return "A millî maç sayısı bilinmiyor (kontrol gerekli)";
        if (seniorCaps.Value == 0)
            return "A millî maç yok · Millî takım seçimine açık";
        var teamText = string.IsNullOrWhiteSpace(seniorTeam) ? "" : $" ({seniorTeam})";
        if (seniorCaps.Value <= 3)
            return $"{seniorCaps.Value} A millî maç{teamText} · FIFA 3 maç kuralı incelenebilir";
        return $"{seniorCaps.Value} A millî maç{teamText} · Millî takım kilidi (FIFA istisnası gerekli)";
    }
}
