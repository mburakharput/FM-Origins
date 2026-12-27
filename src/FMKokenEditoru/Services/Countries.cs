using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace FMKokenEditoru.Services;

public static class Countries
{
    private static readonly (string Canonical, string[] Aliases, string[] Demonyms)[] Nations =
    [
        ("Türkiye", ["Turkey", "Turkiye", "TUR", "TR"], ["türk", "türkiyeli", "turkish", "turkey", "türkiye"]),
        ("Almanya", ["Germany", "Deutschland", "GER", "DEU", "DE"], ["alman", "german", "germany", "almanya"]),
        ("Avusturya", ["Austria", "Österreich", "AUT", "AT"], ["avusturyalı", "austrian", "austria", "avusturya"]),
        ("İsviçre", ["Switzerland", "Schweiz", "Suisse", "SUI", "CHE", "CH"], ["isviçreli", "swiss", "switzerland", "isviçre"]),
        ("Hollanda", ["Netherlands", "The Netherlands", "Holland", "NED", "NLD", "NL"], ["hollandalı", "dutch", "netherlands", "hollanda"]),
        ("Belçika", ["Belgium", "Belgique", "BEL", "BE"], ["belçikalı", "belgian", "belgium", "belçika"]),
        ("Fransa", ["France", "FRA", "FR"], ["fransız", "french", "france", "fransa"]),
        ("İngiltere", ["England", "ENG"], ["ingiliz", "english", "england", "ingiltere"]),
        ("İskoçya", ["Scotland", "SCO"], ["iskoç", "scottish", "scotland", "iskoçya"]),
        ("Galler", ["Wales", "WAL"], ["galli", "welsh", "wales", "galler"]),
        ("Kuzey İrlanda", ["Northern Ireland", "NIR"], ["kuzey irlandalı", "northern irish", "northern ireland", "kuzey irlanda"]),
        ("İrlanda", ["Republic of Ireland", "Ireland", "IRL", "IE"], ["irlandalı", "irish", "ireland", "irlanda"]),
        ("İspanya", ["Spain", "España", "ESP", "ES"], ["ispanyol", "spanish", "spain", "ispanya"]),
        ("Portekiz", ["Portugal", "POR", "PRT", "PT"], ["portekizli", "portuguese", "portugal", "portekiz"]),
        ("İtalya", ["Italy", "Italia", "ITA", "IT"], ["italyan", "italian", "italy", "italya"]),
        ("Bosna Hersek", ["Bosnia and Herzegovina", "Bosnia-Herzegovina", "Bosnia", "BIH", "BA"], ["boşnak", "bosnalı", "bosnian", "bosnia", "bosna"]),
        ("Hırvatistan", ["Croatia", "Hrvatska", "CRO", "HRV", "HR"], ["hırvat", "croatian", "croatia", "hırvatistan"]),
        ("Sırbistan", ["Serbia", "Srbija", "SRB", "RS"], ["sırp", "serbian", "serbia", "sırbistan"]),
        ("Karadağ", ["Montenegro", "MNE", "ME"], ["karadağlı", "montenegrin", "montenegro", "karadağ"]),
        ("Kuzey Makedonya", ["North Macedonia", "Macedonia", "MKD", "MK"], ["makedon", "macedonian", "macedonia", "makedonya"]),
        ("Slovenya", ["Slovenia", "SVN", "SLO", "SI"], ["sloven", "slovenian", "slovenia", "slovenya"]),
        ("Arnavutluk", ["Albania", "Shqipëria", "ALB", "AL"], ["arnavut", "albanian", "albania", "arnavutluk"]),
        ("Kosova", ["Kosovo", "KOS", "KVX", "XK"], ["kosovalı", "kosovar", "kosovan", "kosovo", "kosova"]),
        ("Yunanistan", ["Greece", "Ellada", "GRE", "GRC", "GR"], ["yunan", "greek", "greece", "yunanistan"]),
        ("Bulgaristan", ["Bulgaria", "BUL", "BGR", "BG"], ["bulgar", "bulgarian", "bulgaria", "bulgaristan"]),
        ("Romanya", ["Romania", "ROU", "ROM", "RO"], ["romen", "rumen", "romanian", "romania", "romanya"]),
        ("Macaristan", ["Hungary", "HUN", "HU"], ["macar", "hungarian", "hungary", "macaristan"]),
        ("Polonya", ["Poland", "Polska", "POL", "PL"], ["polonyalı", "polish", "poland", "polonya"]),
        ("Çekya", ["Czech Republic", "Czechia", "CZE", "CZ"], ["çek", "czech", "czechia", "çekya"]),
        ("Slovakya", ["Slovakia", "SVK", "SK"], ["slovak", "slovakian", "slovakia", "slovakya"]),
        ("Ukrayna", ["Ukraine", "UKR", "UA"], ["ukraynalı", "ukrainian", "ukraine", "ukrayna"]),
        ("Rusya", ["Russia", "RUS", "RU"], ["rus", "russian", "russia", "rusya"]),
        ("Danimarka", ["Denmark", "Danmark", "DEN", "DNK", "DK"], ["danimarkalı", "danish", "denmark", "danimarka"]),
        ("İsveç", ["Sweden", "Sverige", "SWE", "SE"], ["isveçli", "swedish", "sweden", "isveç"]),
        ("Norveç", ["Norway", "Norge", "NOR", "NO"], ["norveçli", "norwegian", "norway", "norveç"]),
        ("Finlandiya", ["Finland", "FIN", "FI"], ["finli", "finnish", "finland", "finlandiya"]),
        ("İzlanda", ["Iceland", "ISL", "IS"], ["izlandalı", "icelandic", "iceland", "izlanda"]),
        ("Azerbaycan", ["Azerbaijan", "AZE", "AZ"], ["azerbaycanlı", "azeri", "azerbaijani", "azerbaijan", "azerbaycan"]),
        ("Gürcistan", ["Georgia", "GEO", "GE"], ["gürcü", "georgian", "georgia", "gürcistan"]),
        ("Ermenistan", ["Armenia", "ARM", "AM"], ["ermeni", "armenian", "armenia", "ermenistan"]),
        ("Kazakistan", ["Kazakhstan", "KAZ", "KZ"], ["kazak", "kazakh", "kazakhstan", "kazakistan"]),
        ("Özbekistan", ["Uzbekistan", "UZB", "UZ"], ["özbek", "uzbek", "uzbekistan", "özbekistan"]),
        ("Kıbrıs", ["Cyprus", "CYP", "CY"], ["kıbrıslı", "cypriot", "cyprus", "kıbrıs"]),
        ("Fas", ["Morocco", "Maroc", "MAR", "MA"], ["faslı", "moroccan", "morocco", "fas"]),
        ("Cezayir", ["Algeria", "Algérie", "ALG", "DZA", "DZ"], ["cezayirli", "algerian", "algeria", "cezayir"]),
        ("Tunus", ["Tunisia", "Tunisie", "TUN", "TN"], ["tunuslu", "tunisian", "tunisia", "tunus"]),
        ("Mısır", ["Egypt", "EGY", "EG"], ["mısırlı", "egyptian", "egypt", "mısır"]),
        ("Nijerya", ["Nigeria", "NGA", "NGR", "NG"], ["nijeryalı", "nigerian", "nigeria", "nijerya"]),
        ("Gana", ["Ghana", "GHA", "GH"], ["ganalı", "ghanaian", "ghana", "gana"]),
        ("Senegal", ["Senegal", "SEN", "SN"], ["senegalli", "senegalese", "senegal"]),
        ("Fildişi Sahili", ["Ivory Coast", "Côte d'Ivoire", "Cote d'Ivoire", "CIV", "CI"], ["fildişili", "ivorian", "ivory coast", "fildişi sahili"]),
        ("Kamerun", ["Cameroon", "Cameroun", "CMR", "CM"], ["kamerunlu", "cameroonian", "cameroon", "kamerun"]),
        ("Kongo DC", ["DR Congo", "Democratic Republic of the Congo", "Congo DR", "COD", "CD"], ["kongolu", "congolese", "dr congo", "kongo"]),
        ("Mali", ["Mali", "MLI", "ML"], ["malili", "malian", "mali"]),
        ("Gine", ["Guinea", "Guinée", "GUI", "GIN", "GN"], ["gineli", "guinean", "guinea", "gine"]),
        ("Angola", ["Angola", "ANG", "AGO", "AO"], ["angolalı", "angolan", "angola"]),
        ("Yeşil Burun Adaları", ["Cape Verde", "Cabo Verde", "CPV", "CV"], ["cape verdean", "cape verde", "yeşil burun"]),
        ("Güney Afrika", ["South Africa", "RSA", "ZAF", "ZA"], ["güney afrikalı", "south african", "south africa"]),
        ("Brezilya", ["Brazil", "Brasil", "BRA", "BR"], ["brezilyalı", "brazilian", "brazil", "brezilya"]),
        ("Arjantin", ["Argentina", "ARG", "AR"], ["arjantinli", "argentine", "argentinian", "argentina", "arjantin"]),
        ("Uruguay", ["Uruguay", "URU", "URY", "UY"], ["uruguaylı", "uruguayan", "uruguay"]),
        ("Kolombiya", ["Colombia", "COL", "CO"], ["kolombiyalı", "colombian", "colombia", "kolombiya"]),
        ("Şili", ["Chile", "CHI", "CHL", "CL"], ["şilili", "chilean", "chile", "şili"]),
        ("Ekvador", ["Ecuador", "ECU", "EC"], ["ekvadorlu", "ecuadorian", "ecuador", "ekvador"]),
        ("Paraguay", ["Paraguay", "PAR", "PRY", "PY"], ["paraguaylı", "paraguayan", "paraguay"]),
        ("Peru", ["Peru", "PER", "PE"], ["perulu", "peruvian", "peru"]),
        ("Venezuela", ["Venezuela", "VEN", "VE"], ["venezuelalı", "venezuelan", "venezuela"]),
        ("Meksika", ["Mexico", "México", "MEX", "MX"], ["meksikalı", "mexican", "mexico", "meksika"]),
        ("ABD", ["United States", "USA", "United States of America", "US"], ["amerikalı", "american", "united states", "abd"]),
        ("Kanada", ["Canada", "CAN", "CA"], ["kanadalı", "canadian", "canada", "kanada"]),
        ("Jamaika", ["Jamaica", "JAM", "JM"], ["jamaikalı", "jamaican", "jamaica", "jamaika"]),
        ("Surinam", ["Suriname", "SUR", "SR"], ["surinamlı", "surinamese", "suriname", "surinam"]),
        ("Curaçao", ["Curacao", "CUW", "CW"], ["curacaoan", "curaçao", "curacao"]),
        ("Japonya", ["Japan", "JPN", "JP"], ["japon", "japanese", "japan", "japonya"]),
        ("Güney Kore", ["South Korea", "Korea Republic", "KOR", "KR"], ["koreli", "south korean", "korean", "south korea", "güney kore"]),
        ("Avustralya", ["Australia", "AUS", "AU"], ["avustralyalı", "australian", "australia", "avustralya"]),
        ("Yeni Zelanda", ["New Zealand", "NZL", "NZ"], ["yeni zelandalı", "new zealander", "new zealand", "yeni zelanda"]),
        ("İran", ["Iran", "IRN", "IR"], ["iranlı", "iranian", "iran"]),
        ("Irak", ["Iraq", "IRQ", "IQ"], ["ıraklı", "iraqi", "iraq", "ırak"]),
        ("Suriye", ["Syria", "SYR", "SY"], ["suriyeli", "syrian", "syria", "suriye"]),
        ("Lübnan", ["Lebanon", "LBN", "LB"], ["lübnanlı", "lebanese", "lebanon", "lübnan"]),
        ("Suudi Arabistan", ["Saudi Arabia", "KSA", "SAU", "SA"], ["suudi", "saudi", "saudi arabia"]),
        ("İsrail", ["Israel", "ISR", "IL"], ["israilli", "israeli", "israel", "israil"]),
        ("Filistin", ["Palestine", "PLE", "PSE", "PS"], ["filistinli", "palestinian", "palestine", "filistin"]),
        ("Endonezya", ["Indonesia", "IDN", "ID"], ["endonezyalı", "indonesian", "indonesia", "endonezya"]),
        ("Çin", ["China", "China PR", "CHN", "CN"], ["çinli", "chinese", "china"]),
        ("Hindistan", ["India", "IND", "IN"], ["hintli", "indian", "india", "hindistan"]),
        ("Pakistan", ["Pakistan", "PAK", "PK"], ["pakistanlı", "pakistani", "pakistan"]),
        ("Lüksemburg", ["Luxembourg", "LUX", "LU"], ["lüksemburglu", "luxembourgish", "luxembourg", "lüksemburg"]),
    ];

    private static readonly Dictionary<string, string> CountryKeys = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, string> CanonicalByKey = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, string> IsoByKey = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, string> Iso2ByKey = new(StringComparer.Ordinal);
    private static readonly List<(string Canonical, Regex Pattern)> DemonymPatterns = [];

    private static readonly Dictionary<string, string> UkFlagOverrides = new(StringComparer.Ordinal)
    {
        ["ingiltere"] = "gb-eng",
        ["iskocya"] = "gb-sct",
        ["galler"] = "gb-wls",
        ["kuzeyirlanda"] = "gb-nir",
        ["kosova"] = "xk",
        // Full coverage of remaining FIFA / ISO nations & territories (TR + EN normalized keys)
        ["afganistan"] = "af", ["afghanistan"] = "af",
        ["amerikansamoasi"] = "as", ["americansamoa"] = "as",
        ["andorra"] = "ad",
        ["antiguavebarbuda"] = "ag", ["antiguaandbarbuda"] = "ag",
        ["aruba"] = "aw",
        ["bahamalar"] = "bs", ["bahamas"] = "bs",
        ["bahreyn"] = "bh", ["bahrain"] = "bh",
        ["banglades"] = "bd", ["bangladesh"] = "bd",
        ["barbados"] = "bb",
        ["belarus"] = "by", ["beyazrusya"] = "by",
        ["belize"] = "bz",
        ["benin"] = "bj",
        ["bermuda"] = "bm",
        ["bhutan"] = "bt",
        ["birlesikarapemirlikleri"] = "ae", ["bae"] = "ae", ["uae"] = "ae", ["unitedarabemirates"] = "ae",
        ["bolivya"] = "bo", ["bolivia"] = "bo",
        ["botsvana"] = "bw", ["botswana"] = "bw",
        ["brunei"] = "bn",
        ["burkinafaso"] = "bf",
        ["burundi"] = "bi",
        ["cad"] = "td", ["chad"] = "td",
        ["caymanadalari"] = "ky", ["caymanislands"] = "ky",
        ["cebelitarik"] = "gi", ["gibraltar"] = "gi",
        ["cibuti"] = "dj", ["djibouti"] = "dj",
        ["cookadalari"] = "ck", ["cookislands"] = "ck",
        ["dominik"] = "dm", ["dominika"] = "dm", ["dominica"] = "dm",
        ["dominikcumhuriyeti"] = "do", ["dominicanrepublic"] = "do",
        ["ekvatorginesi"] = "gq", ["equatorialguinea"] = "gq",
        ["elsalvador"] = "sv",
        ["eritre"] = "er", ["eritrea"] = "er",
        ["estonya"] = "ee", ["estonia"] = "ee",
        ["esvatini"] = "sz", ["eswatini"] = "sz", ["svaziland"] = "sz", ["swaziland"] = "sz",
        ["etiyopya"] = "et", ["ethiopia"] = "et",
        ["faroeadalari"] = "fo", ["faroeislands"] = "fo",
        ["fiji"] = "fj",
        ["filipinler"] = "ph", ["philippines"] = "ph",
        ["fransizguyanasi"] = "gf", ["frenchguiana"] = "gf",
        ["gabon"] = "ga",
        ["gambiya"] = "gm", ["gambia"] = "gm",
        ["ginebissau"] = "gw", ["guineabissau"] = "gw",
        ["grenada"] = "gd",
        ["guadeloupe"] = "gp",
        ["guam"] = "gu",
        ["guatemala"] = "gt",
        ["guneysudan"] = "ss", ["southsudan"] = "ss",
        ["guyana"] = "gy",
        ["haiti"] = "ht",
        ["honduras"] = "hn",
        ["hongkong"] = "hk",
        ["kambocya"] = "kh", ["cambodia"] = "kh",
        ["katar"] = "qa", ["qatar"] = "qa",
        ["kenya"] = "ke",
        ["kirgizistan"] = "kg", ["kyrgyzstan"] = "kg",
        ["komorlar"] = "km", ["comoros"] = "km",
        ["kongo"] = "cg", ["congo"] = "cg", ["congobrazzaville"] = "cg",
        ["kostarika"] = "cr", ["costarica"] = "cr",
        ["kuba"] = "cu", ["cuba"] = "cu",
        ["kuveyt"] = "kw", ["kuwait"] = "kw",
        ["kuzeykore"] = "kp", ["northkorea"] = "kp", ["koreadpr"] = "kp",
        ["laos"] = "la",
        ["lesotho"] = "ls",
        ["letonya"] = "lv", ["latvia"] = "lv",
        ["liberya"] = "lr", ["liberia"] = "lr",
        ["libya"] = "ly",
        ["liechtenstein"] = "li",
        ["litvanya"] = "lt", ["lithuania"] = "lt",
        ["madagaskar"] = "mg", ["madagascar"] = "mg",
        ["makao"] = "mo", ["macau"] = "mo", ["macao"] = "mo",
        ["malavi"] = "mw", ["malawi"] = "mw",
        ["maldivler"] = "mv", ["maldives"] = "mv",
        ["malezya"] = "my", ["malaysia"] = "my",
        ["malta"] = "mt",
        ["martinik"] = "mq", ["martinique"] = "mq",
        ["mauritius"] = "mu",
        ["mogolistan"] = "mn", ["mongolia"] = "mn",
        ["moldova"] = "md",
        ["monako"] = "mc", ["monaco"] = "mc",
        ["montserrat"] = "ms",
        ["moritanya"] = "mr", ["mauritania"] = "mr",
        ["mozambik"] = "mz", ["mozambique"] = "mz",
        ["myanmar"] = "mm", ["burma"] = "mm",
        ["namibya"] = "na", ["namibia"] = "na",
        ["nepal"] = "np",
        ["nijer"] = "ne", ["niger"] = "ne",
        ["nikaragua"] = "ni", ["nicaragua"] = "ni",
        ["ortaafrikacumhuriyeti"] = "cf", ["centralafricanrepublic"] = "cf",
        ["panama"] = "pa",
        ["papuayenigine"] = "pg", ["papuanewguinea"] = "pg",
        ["portoriko"] = "pr", ["puertorico"] = "pr",
        ["ruanda"] = "rw", ["rwanda"] = "rw",
        ["saintkittsvenevis"] = "kn", ["saintkittsandnevis"] = "kn",
        ["saintlucia"] = "lc",
        ["saintvincentvegrenadinler"] = "vc", ["saintvincentandthegrenadines"] = "vc",
        ["samoa"] = "ws",
        ["sanmarino"] = "sm",
        ["saotomeveprincipe"] = "st", ["saotomeandprincipe"] = "st",
        ["seyseller"] = "sc", ["seychelles"] = "sc",
        ["sierraleone"] = "sl",
        ["singapur"] = "sg", ["singapore"] = "sg",
        ["solomonadalari"] = "sb", ["solomonislands"] = "sb",
        ["somali"] = "so", ["somalia"] = "so",
        ["srilanka"] = "lk",
        ["sudan"] = "sd",
        ["tacikistan"] = "tj", ["tajikistan"] = "tj",
        ["tahiti"] = "pf", ["fransizpolinezyasi"] = "pf", ["frenchpolynesia"] = "pf",
        ["tanzanya"] = "tz", ["tanzania"] = "tz",
        ["tayland"] = "th", ["thailand"] = "th",
        ["tayvan"] = "tw", ["taiwan"] = "tw", ["chinesetaipei"] = "tw",
        ["togo"] = "tg",
        ["tonga"] = "to",
        ["trinidadvetobago"] = "tt", ["trinidadandtobago"] = "tt",
        ["turkmenistan"] = "tm",
        ["turksvecaicos"] = "tc", ["turksandcaicos"] = "tc",
        ["uganda"] = "ug",
        ["umman"] = "om", ["oman"] = "om",
        ["urdun"] = "jo", ["jordan"] = "jo",
        ["vanuatu"] = "vu",
        ["vietnam"] = "vn",
        ["yemen"] = "ye",
        ["yenikaledonya"] = "nc", ["newcaledonia"] = "nc",
        ["zambiya"] = "zm", ["zambia"] = "zm",
        ["zimbabve"] = "zw", ["zimbabwe"] = "zw",
        ["zanzibar"] = "tz",
        ["reunion"] = "re",
        ["mayotte"] = "yt",
        ["turkcumhuriyeti"] = "tr",
        ["kuzeykibris"] = "tr",
        ["ingilizvirginadalari"] = "vg", ["britishvirginislands"] = "vg",
        ["abdvirginadalari"] = "vi", ["usvirginislands"] = "vi",
        ["anguilla"] = "ai",
        ["stmartin"] = "mf", ["saintmartin"] = "mf",
        ["sintmaarten"] = "sx",
        ["bonaire"] = "bq"
    };

    static Countries()
    {
        foreach (var (canonical, aliases, demonyms) in Nations)
        {
            var canonKey = Normalize(canonical);
            CanonicalByKey[canonKey] = canonical;
            CountryKeys[canonKey] = canonKey;
            var iso = aliases.FirstOrDefault(a => a.Length == 3 && a.All(char.IsAsciiLetterUpper))
                ?? aliases.FirstOrDefault(a => a.Length == 2 && a.All(char.IsAsciiLetterUpper))
                ?? (canonKey.Length >= 3 ? canonKey[..3].ToUpperInvariant() : canonKey.ToUpperInvariant());
            IsoByKey[canonKey] = iso;

            var iso2 = UkFlagOverrides.TryGetValue(canonKey, out var ukCode)
                ? ukCode
                : aliases.FirstOrDefault(a => a.Length == 2 && a.All(char.IsAsciiLetterUpper))?.ToLowerInvariant() ?? "";
            if (!string.IsNullOrEmpty(iso2))
                Iso2ByKey[canonKey] = iso2;

            foreach (var alias in aliases)
            {
                var k = Normalize(alias);
                if (!string.IsNullOrEmpty(k))
                    CountryKeys[k] = canonKey;
            }
            var terms = demonyms.Where(t => t.Length >= 3).Select(t => Regex.Escape(t.ToLowerInvariant())).ToArray();
            if (terms.Length > 0)
            {
                DemonymPatterns.Add((
                    canonical,
                    new Regex(@"(?<!\w)(?:" + string.Join("|", terms) + @")(?!\w)", RegexOptions.IgnoreCase | RegexOptions.Compiled)
                ));
            }
        }
    }

    public static string Iso2Code(string? value)
    {
        var key = CountryKey(value);
        if (Iso2ByKey.TryGetValue(key, out var code))
            return code;
        return UkFlagOverrides.TryGetValue(key, out var extra) ? extra : "";
    }

    public static string IsoCode(string? value)
    {
        var key = CountryKey(value);
        if (IsoByKey.TryGetValue(key, out var code))
            return code;
        var clean = Normalize(value);
        return clean.Length >= 3 ? clean[..3].ToUpperInvariant() : clean.ToUpperInvariant();
    }

    public static string Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return "";
        var sb = new StringBuilder(text.Length);
        foreach (var ch in text)
        {
            sb.Append(ch switch
            {
                'İ' or 'I' or 'ı' => 'i',
                'Ğ' or 'ğ' => 'g',
                'Ş' or 'ş' => 's',
                'Ö' or 'ö' => 'o',
                'Ü' or 'ü' => 'u',
                'Ç' or 'ç' => 'c',
                _ => char.ToLowerInvariant(ch)
            });
        }
        var decomposed = sb.ToString().Normalize(NormalizationForm.FormKD);
        var result = new StringBuilder(decomposed.Length);
        foreach (var ch in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark && char.IsLetterOrDigit(ch))
                result.Append(ch);
        }
        return result.ToString();
    }

    public static string CountryKey(string? value)
    {
        var key = Normalize(value);
        return CountryKeys.TryGetValue(key, out var mapped) ? mapped : key;
    }

    public static string CanonicalCountry(string? value)
    {
        var raw = (value ?? "").Trim();
        if (string.IsNullOrEmpty(raw))
            return "";
        var key = CountryKey(raw);
        return CanonicalByKey.TryGetValue(key, out var canonical) ? canonical : raw;
    }

    public static List<string> ExtractCountriesFromText(string? text, IEnumerable<string>? excludeNations = null)
    {
        if (string.IsNullOrWhiteSpace(text))
            return [];
        var excluded = new HashSet<string>(
            (excludeNations ?? []).Where(n => !string.IsNullOrWhiteSpace(n)).Select(CountryKey),
            StringComparer.Ordinal);
        var lowered = text.ToLower(new CultureInfo("tr-TR"));
        var found = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (canonical, pattern) in DemonymPatterns)
        {
            var ck = CountryKey(canonical);
            if (excluded.Contains(ck) || seen.Contains(ck))
                continue;
            if (pattern.IsMatch(lowered) || pattern.IsMatch(text))
            {
                found.Add(canonical);
                seen.Add(ck);
            }
        }
        return found;
    }
}
