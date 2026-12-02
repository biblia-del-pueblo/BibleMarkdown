using System.Text.RegularExpressions;

namespace BibleMarkdown;

/// <summary>
/// Finds out the language of a Bible: from what the files declare (<see cref="Normalize"/>: a code, or a name in English or in the language itself), from its title
/// (<see cref="FromName"/>: "Spanish Reina-Valera ..."), and from its text (<see cref="FromText"/>). It knows the languages that the program has an interface for
/// (Resources/Strings.*.resx) and those that it hyphenates (<c>Hyphenation.Languages</c>); no library is needed, so it works in a native AOT build too.
/// <para>
/// The text is told by its script where the script is the language (Greek, Hebrew, Thai, the Indian scripts ...), by the letters that only one language has where scripts
/// are shared (Persian, Urdu and Pashto from Arabic; Russian, Bulgarian, Serbian and Mongolian from Cyrillic; Japanese from Chinese), and by the frequent little words
/// (the, de, und ...) where the script is Latin. Languages that are very close (Croatian and Serbian in Latin letters, Norwegian and Danish) can be mistaken for each
/// other on a short text; <see cref="FromText"/> says nothing when it is not sure.
/// </para>
/// </summary>
public static class LanguageDetector
{
    /// <summary>A language: the code that the program uses (what <c>InstallableBook.LanguageCode</c> gives), its English name, and its name in itself.</summary>
    public sealed record Language(string Code, string EnglishName, string NativeName);

    /// <summary>The languages that are known: English, the ones of the interface, and the ones that are hyphenated.</summary>
    public static readonly IReadOnlyList<Language> Languages =
    [
        new("en", "English", "English"), new("es", "Spanish", "Español"), new("de", "German", "Deutsch"), new("fr", "French", "Français"),
        new("it", "Italian", "Italiano"), new("pt", "Portuguese", "Português"), new("nl", "Dutch", "Nederlands"), new("da", "Danish", "Dansk"),
        new("sv", "Swedish", "Svenska"), new("nb", "Norwegian", "Norsk"), new("fi", "Finnish", "Suomi"), new("pl", "Polish", "Polski"),
        new("cs", "Czech", "Čeština"), new("sk", "Slovak", "Slovenčina"), new("hr", "Croatian", "Hrvatski"), new("sr", "Serbian", "Srpski"),
        new("sr-Cyrl", "Serbian (Cyrillic)", "Српски"), new("bg", "Bulgarian", "Български"), new("ru", "Russian", "Русский"), new("mn", "Mongolian", "Монгол"),
        new("el", "Greek", "Ελληνικά"), new("he", "Hebrew", "עברית"), new("ar", "Arabic", "العربية"), new("fa", "Persian", "فارسی"),
        new("ur", "Urdu", "اردو"), new("ps", "Pashto", "پښتو"), new("hi", "Hindi", "हिन्दी"), new("ne", "Nepali", "नेपाली"),
        new("mr", "Marathi", "मराठी"), new("bn", "Bengali", "বাংলা"), new("ta", "Tamil", "தமிழ்"), new("te", "Telugu", "తెలుగు"),
        new("kn", "Kannada", "ಕನ್ನಡ"), new("ml", "Malayalam", "മലയാളം"), new("gu", "Gujarati", "ગુજરાતી"), new("pa", "Punjabi", "ਪੰਜਾਬੀ"),
        new("or", "Odia", "ଓଡ଼ିଆ"), new("th", "Thai", "ไทย"), new("km", "Khmer", "ខ្មែរ"), new("si", "Sinhala", "සිංහල"),
        new("hy", "Armenian", "Հայերեն"), new("ja", "Japanese", "日本語"), new("ko", "Korean", "한국어"), new("zh-Hans", "Chinese (Simplified)", "简体中文"),
        new("zh-Hant", "Chinese (Traditional)", "繁體中文"), new("vi", "Vietnamese", "Tiếng Việt"), new("id", "Indonesian", "Bahasa Indonesia"),
        new("fil", "Filipino", "Filipino"), new("tr", "Turkish", "Türkçe"), new("hu", "Hungarian", "Magyar"), new("ro", "Romanian", "Română"),
        new("sq", "Albanian", "Shqip"), new("ka", "Georgian", "ქართული"), new("az", "Azerbaijani", "Azərbaycanca"), new("tk", "Turkmen", "Türkmençe"),
        new("uz", "Uzbek", "Oʻzbekcha"), new("kk", "Kazakh", "Қазақша"), new("tg", "Tajik", "Тоҷикӣ"), new("ky", "Kyrgyz", "Кыргызча"),
        new("sd", "Sindhi", "سنڌي"), new("lo", "Lao", "ລາວ"), new("my", "Burmese", "မြန်မာ"), new("ms", "Malay", "Bahasa Melayu"),
        new("tpi", "Tok Pisin", "Tok Pisin"), new("ho", "Hiri Motu", "Hiri Motu"), new("ti", "Tigrinya", "ትግርኛ"), new("am", "Amharic", "አማርኛ"),
        new("om", "Oromo", "Afaan Oromoo"), new("mk", "Macedonian", "Македонски"), new("sl", "Slovenian", "Slovenščina"),
        new("be", "Belarusian", "Беларуская"), new("uk", "Ukrainian", "Українська"),
        new("lt", "Lithuanian", "Lietuvių"), new("et", "Estonian", "Eesti"), new("lv", "Latvian", "Latviešu"),
        new("is", "Icelandic", "Íslenska"), new("kl", "Greenlandic", "Kalaallisut"),
    ];

    static readonly Dictionary<string, Language> ByCode = Languages.ToDictionary(l => l.Code, StringComparer.OrdinalIgnoreCase);

    // Other spellings of a language: its names, and the codes of three letters (and the ones of SWORD and eBible).
    static readonly (string Code, string[] Names)[] Aliases =
    [
        ("es", ["Castellano", "Español", "Spa", "Spanish"]), ("de", ["Ger", "Deu", "Allemand", "Deutsch"]), ("fr", ["Fre", "Fra", "Français", "Francais", "French"]),
        ("it", ["Ita"]), ("pt", ["Por", "Português", "Portugues"]), ("nl", ["Dut", "Nld", "Nederlands", "Flemish"]), ("da", ["Dan"]), ("sv", ["Swe"]),
        ("nb", ["Nor", "Nob", "Norwegian", "Norwegian Bokmål", "Bokmål", "Norsk", "nn", "no"]), ("fi", ["Fin"]), ("pl", ["Pol"]), ("cs", ["Cze", "Ces", "Česky", "Cesky"]),
        ("sk", ["Slo", "Slk", "Slovencina"]), ("hr", ["Hrv", "Srpskohrvatski"]), ("sr", ["Srp", "Srpski", "Serbo-Croatian"]), ("sr-Cyrl", ["Српски"]),
        ("bg", ["Bul"]), ("ru", ["Rus"]), ("mn", ["Mon", "Khalkha"]), ("el", ["Gre", "Ell", "Grc", "Ελληνικά", "Ancient Greek", "Koine Greek", "Modern Greek"]),
        ("he", ["Heb", "Iw", "Hebrew"]), ("ar", ["Ara"]), ("fa", ["Per", "Fas", "Farsi", "Dari"]), ("ur", ["Urd"]), ("ps", ["Pus", "Pushto"]), ("hi", ["Hin"]),
        ("ne", ["Nep"]), ("mr", ["Mar"]), ("bn", ["Ben", "Bangla"]), ("ta", ["Tam"]), ("te", ["Tel"]), ("kn", ["Kan"]), ("ml", ["Mal"]), ("gu", ["Guj"]),
        ("pa", ["Pan", "Panjabi"]), ("or", ["Ori", "Oriya"]), ("th", ["Tha"]), ("km", ["Khm", "Cambodian"]), ("si", ["Sin", "Sinhalese"]), ("hy", ["Hye", "Arm"]),
        ("ja", ["Jpn"]), ("ko", ["Kor"]), ("zh-Hans", ["Zh", "Zho", "Chi", "Chinese", "Mandarin", "中文", "简体", "zh-CN", "zh-SG"]), ("zh-Hant", ["繁體", "繁体", "zh-TW", "zh-HK", "Traditional Chinese"]),
        ("vi", ["Vie", "Tiếng Việt", "Tieng Viet"]), ("id", ["Ind", "Indonesia", "Bahasa"]), ("fil", ["Tgl", "Tagalog", "Pilipino"]), ("tr", ["Tur"]),
        ("hu", ["Hun"]), ("ro", ["Ron", "Rum", "Romanian", "Moldavian"]), ("sq", ["Sqi", "Alb", "Shqiptar"]), ("en", ["Eng"]),
        ("ka", ["Kat", "Geo", "Georgian"]), ("az", ["Aze", "Azeri", "Azərbaycan"]), ("tk", ["Tuk", "Türkmen"]), ("uz", ["Uzb", "Özbek", "Uzbek"]), ("kk", ["Kaz", "Qazaq"]),
        ("tg", ["Tgk", "Taj", "Tajiki"]), ("ky", ["Kir", "Kirghiz"]), ("sd", ["Snd"]), ("lo", ["Lao"]), ("my", ["Mya", "Bur", "Myanmar"]),
        ("ms", ["Msa", "May", "Bahasa Malaysia"]), ("ho", ["Hmo"]), ("ti", ["Tir", "Tigrigna"]), ("am", ["Amh"]), ("om", ["Orm", "Oromiffa"]),
        ("mk", ["Mkd", "Mac"]), ("sl", ["Slv", "Slovene", "Slovenski"]),
        ("be", ["Bel", "Bie", "Byelorussian", "Belarussian", "Belorussian"]), ("uk", ["Ukr", "Ukraine", "Ukrainian"]),
        ("lt", ["Lit", "Lith", "Lietuva", "Lithuania"]), ("et", ["Est", "Eesti", "Estonia"]), ("lv", ["Lav", "Lat", "Latvija", "Latvia", "Lettish"]),
        ("is", ["Isl", "Ice", "Icelandic", "Ísland"]), ("kl", ["Kal", "Kalaallisut", "Greenland", "Grønlandsk", "Greenlandic"]),
    ];

    static readonly Dictionary<string, Language> ByAlias = BuildAliases();

    static Dictionary<string, Language> BuildAliases()
    {
        var map = new Dictionary<string, Language>(StringComparer.OrdinalIgnoreCase);
        foreach (var language in Languages)
        {
            map[language.Code] = language;
            map[language.EnglishName] = language;
            map[language.NativeName] = language;
        }
        foreach (var (code, names) in Aliases)
            foreach (var name in names) map[name] = ByCode[code];
        return map;
    }

    /// <summary>The language that a declared value stands for: a code ("es", "es-ES", "spa", "zh-TW"), or a name in English or in the language ("Spanish", "Español"); null when it is not one of the known.</summary>
    public static Language? Normalize(string? declared)
    {
        if (string.IsNullOrWhiteSpace(declared)) return null;
        var value = declared.Trim().Replace('_', '-');
        if (ByAlias.TryGetValue(value, out var found)) return found;
        // "es-ES", "pt-BR": the language of the code; the scripts that make two languages (Serbian, Chinese) are kept
        var parts = value.Split('-');
        if (parts.Length > 1)
        {
            if (parts[0].Equals("zh", StringComparison.OrdinalIgnoreCase))
                return parts.Skip(1).Any(p => p.Equals("Hant", StringComparison.OrdinalIgnoreCase) || p is "TW" or "HK" or "MO") ? ByCode["zh-Hant"] : ByCode["zh-Hans"];
            if (parts[0].Equals("sr", StringComparison.OrdinalIgnoreCase))
                return parts.Skip(1).Any(p => p.Equals("Cyrl", StringComparison.OrdinalIgnoreCase)) ? ByCode["sr-Cyrl"] : ByCode["sr"];
            if (ByAlias.TryGetValue(parts[0], out found)) return found;
        }
        return null;
    }

    // ---- the title ---------------------------------------------------------------------------------------------

    static readonly Lazy<(Regex Pattern, Dictionary<string, Language> Names)> NamePattern = new(() =>
    {
        // The names of the languages, the longer first ("Norwegian Bokmål" before "Norwegian"), and not the short codes (they are words: "no", "or", "id", "si").
        var names = ByAlias.Keys.Where(k => k.Length > 3 || k.Any(c => c > 127)).OrderByDescending(k => k.Length).ToList();
        var pattern = new Regex(@"(?<![\p{L}\p{M}])(" + string.Join("|", names.Select(Regex.Escape)) + @")(?![\p{L}\p{M}])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return (pattern, new Dictionary<string, Language>(ByAlias, StringComparer.OrdinalIgnoreCase));
    });

    static readonly Regex NotABible = new(@"dictionary|lexicon|strong'?s|concordance|commentary|wörterbuch|diccionario|dictionnaire", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>
    /// The language that a title names ("Spanish Reina-Valera 1960", "Deutsch Luther"): the first language name in it. Null when there is none, and for the title of a
    /// dictionary or a commentary (the "Strong's Greek Dictionary" is not in Greek).
    /// </summary>
    public static Language? FromName(string? title)
    {
        if (string.IsNullOrWhiteSpace(title) || NotABible.IsMatch(title)) return null;
        var (pattern, names) = NamePattern.Value;
        var match = pattern.Match(title);
        if (!match.Success) return null;
        var language = names[match.Value];
        // Chinese by the names of the scripts
        if (language.Code == "zh-Hans" && Regex.IsMatch(title, "Traditional|繁", RegexOptions.IgnoreCase)) return ByCode["zh-Hant"];
        return language;
    }

    // ---- the text ----------------------------------------------------------------------------------------------

    // Single script languages.
    static readonly (Func<char, bool> Is, string Code)[] Scripts =
    [
        (c => c is >= 'Ͱ' and <= 'Ͽ' or >= 'ἀ' and <= '῿', "el"),
        (c => c is >= '֐' and <= '׿', "he"),
        (c => c is >= '԰' and <= '֏', "hy"),
        (c => c is >= '฀' and <= '๿', "th"),
        (c => c is >= 'ក' and <= '៿', "km"),
        (c => c is >= 'Ⴀ' and <= 'ჿ' or >= 'Ა' and <= 'Ჿ', "ka"),
        (c => c is >= '຀' and <= '໿', "lo"),
        (c => c is >= 'က' and <= '႟', "my"),
        (c => c is >= 'ሀ' and <= '፿', "am"),
        (c => c is >= '඀' and <= '෿', "si"),
        (c => c is >= 'ঀ' and <= '৿', "bn"),
        (c => c is >= '஀' and <= '௿', "ta"),
        (c => c is >= 'ఀ' and <= '౿', "te"),
        (c => c is >= 'ಀ' and <= '೿', "kn"),
        (c => c is >= 'ഀ' and <= 'ൿ', "ml"),
        (c => c is >= '઀' and <= '૿', "gu"),
        (c => c is >= '਀' and <= '੿', "pa"),
        (c => c is >= '଀' and <= '୿', "or"),
        (c => c is >= '가' and <= '힯' or >= 'ᄀ' and <= 'ᇿ', "ko"),
    ];

    // The signs that are part of a letter (the vowel signs of the Indian scripts, Hebrew and Arabic points) are counted with the letters.
    static bool IsMark(char c) => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) is System.Globalization.UnicodeCategory.NonSpacingMark or System.Globalization.UnicodeCategory.SpacingCombiningMark;

    static bool IsArabic(char c) => c is >= '؀' and <= 'ۿ' or >= 'ݐ' and <= 'ݿ';
    static bool IsCyrillic(char c) => c is >= 'Ѐ' and <= 'ӿ';
    static bool IsDevanagari(char c) => c is >= 'ऀ' and <= 'ॿ';
    static bool IsHan(char c) => c is >= '一' and <= '鿿' or >= '㐀' and <= '䶿';
    static bool IsKana(char c) => c is >= '぀' and <= 'ヿ';
    static bool IsLatin(char c) => c is (>= 'a' and <= 'z') or (>= 'A' and <= 'Z') or (>= 'À' and <= 'ɏ') or (>= 'Ḁ' and <= 'ỿ');

    // The frequent little words of the languages that are written with the Latin letters, and of the ones that share the Cyrillic and the Devanagari letters.
    static readonly Dictionary<string, HashSet<string>> StopWords = new()
    {
        ["en"] = Words("the and of to in that he his shall unto for is was not with they be him them it as by on all from ye lord thou thee hath"),
        ["es"] = Words("de la que el en y a los se del las por un para con no una su al lo como más pero sus le ya o fue este ha sí porque esta son entre cuando muy sin sobre"),
        ["pt"] = Words("de a o que e do da em um para é com não uma os no se na por mais as dos como mas foi ao ele das tem à seu sua ou ser quando muito há nos já está eu também só pelo pela"),
        ["fr"] = Words("de la le et les des en un du une que est pour qui dans a par plus pas au sur se ne il ce sont avec son ses mais comme tu vous nous dit leur été ont"),
        ["it"] = Words("di e il la che in a per un è non una si i le con sono da del lo ma al dei come più suo tu ha gli della ai nel se loro egli questo"),
        ["de"] = Words("und der die das den dem des ist nicht ein eine zu er sie es von mit sich auf für im aber auch dass wie wird sein hat ich du wir ihr als nach den bei aus wenn"),
        ["nl"] = Words("de het een en van in is dat op te zijn niet met voor die hij zij ze er aan maar om ook als bij uit door werd naar dan hun ik jij wij u"),
        ["da"] = Words("og i at det er en til på af for med han den ikke som de var har et se hans fra men om sig der blev skal så vil dig jeg du ham os"),
        ["sv"] = Words("och i att det är en som på för med han av inte den till de var har ett om han hans från men sig så skall dig jag du honom oss"),
        ["nb"] = Words("og i at det er en til på av for med han den ikke som de var har et seg hans fra men om så skal deg jeg du ham oss ble av"),
        ["fi"] = Words("ja on ei että hän se oli ovat mutta kuin niin hänen sinä minä te me sen jotka joka tämä kun jos vain myös oli ole sanoi"),
        ["hu"] = Words("a az és hogy nem is egy meg el de ő volt van azt ez mert minden én te ti mi vagy már csak még úgy akkor kell"),
        ["pl"] = Words("i w nie na się z do to że jest jak a o po co ale tak za od przez był jego jej dla go ich ty ja my wy który która które"),
        ["cs"] = Words("a v se na je že s z do to i o k ale jak pro po by byl jeho jí ho si ti já ty my vy který která které nebo"),
        ["sk"] = Words("a v sa na je že s z do to i o k ale ako pre po by bol jeho jej ho si ty ja my vy ktorý ktorá ktoré alebo"),
        ["hr"] = Words("i je u se na da su ne za s od koji koja koje što tko će kao ali biti bio sam si smo ste ga ih mu mi ti"),
        ["sr"] = Words("i je u se na da su ne za s od koji koja koje šta ko će kao ali biti bio sam si smo ste ga ih mu mi ti"),
        ["ro"] = Words("și de în a la cu nu să pe este un o care că se din mai pentru dar ca el ea ei eu tu noi voi lui sale lor fost"),
        ["sq"] = Words("e të dhe i në për që nuk se me një është ka u nga si ai ajo ata unë ti ne ju do por ishte kanë"),
        ["lt"] = Words("ir kad yra tai jis ji su kaip bet į iš ne taip savo jų mes jūs aš tu buvo būti nuo apie jo jos po kuris"),
        ["et"] = Words("ja on ei see et ta oli kui ka aga mis ma sa me te nad kes mida selle kõik oma siis nii või kuid ning ole"),
        ["lv"] = Words("un ir ka tas kas es tu mēs jūs viņš viņa bet kā no uz par ar bija nav arī lai tā savu tie"),
        ["is"] = Words("og að er í á ég það ekki sem en við hann hún þú til með var hafa þeir um var þá fyrir svo þessi"),
        ["kl"] = Words("aamma una taanna tassa ilaanni naak imaq uanga illit uagut ilissi taakku inuit"),
        ["tr"] = Words("ve bir bu da de için ile o ne ki ben sen biz siz çok daha gibi ama ya mi olarak var yok her kendi onun sonra"),
        ["id"] = Words("yang dan di dengan untuk dari pada itu ini dia akan tidak ke dalam adalah ada mereka kamu aku kami kita telah oleh juga atau karena"),
        ["fil"] = Words("ang ng sa na at ay mga ko mo siya ito niya kayo sila namin nila para si ni kay hindi ako ka isang"),
        ["vi"] = Words("và của là những có không một được trong cho các này người với đã để tôi ông anh chúng ta họ khi mà như"),
        // Cyrillic
        ["ru"] = Words("и в не на что он с как а то все она так его но да ты к у же вы за бы по только ее мне было вот от меня еще нет о из ему теперь когда"),
        ["uk"] = Words("і в не на що він з як а то все вона так його але так ти до у же ви за би по тільки її мені було ось від мене ще ні про із йому тепер коли та й є це"),
        ["be"] = Words("і ў не на што ён з як а то усё яна так яго але так ты да у жа вы за бы па толькі яе мне было вось ад мяне яшчэ не пра з яму цяпер калі ды гэта"),
        ["bg"] = Words("и на да се в че не от за с е той тя то ще са като но по му ги ми си тя при бе беше"),
        ["sr-Cyrl"] = Words("и је у се на да су не за с од који која које шта ће као али бити био сам си смо сте га их му ми ти"),
        ["mn"] = Words("ба нь нь бол болно юм байна нэг тэр энэ хүн бид та би өөр дээр гэж мөн"),
        // Devanagari
        ["hi"] = Words("है और के में की से का को पर यह था ने हैं थे नहीं तो भी एक जो कि इस"),
        ["ne"] = Words("छ र को मा लाई ले हो हरू यो त्यो पनि थियो गर्नु भने नै एक"),
        ["mr"] = Words("आहे आणि च्या मध्ये हा तो ती होता न हे ते या ला ने"),
    };

    static HashSet<string> Words(string list) => new(list.Split(' ', StringSplitOptions.RemoveEmptyEntries));

    static readonly string[] LatinLanguages = ["en", "es", "pt", "fr", "it", "de", "nl", "da", "sv", "nb", "fi", "hu", "pl", "cs", "sk", "hr", "sr", "ro", "sq", "tr", "id", "fil", "vi"];

    // Characters that only one of the languages that share a script has.
    const string Simplified = "们这说为与来时个国后对会发还当过见门长问间东车书买卖爱";
    const string Traditional = "們這說為與來時個國後對會發還當過見門長問間東車書買賣愛";

    static readonly Regex WordPattern = new(@"[\p{L}\p{M}]+", RegexOptions.Compiled);

    /// <summary>The fewest words that a text must have to be told from its words (the Latin and the Cyrillic scripts, where the words are what tells).</summary>
    const int MinimumWords = 40;

    /// <summary>
    /// The language of a text (some thousand words of the Bible are enough), or null when it cannot be said: too little text, no letters, or two languages that score alike.
    /// </summary>
    public static Language? FromText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;

        // Count the letters by script.
        int latin = 0, cyrillic = 0, arabic = 0, devanagari = 0, han = 0, kana = 0, total = 0;
        var scripts = new int[Scripts.Length];
        foreach (var c in text)
        {
            if (!char.IsLetter(c) && !IsMark(c)) continue;
            total++;
            if (IsLatin(c)) latin++;
            else if (IsCyrillic(c)) cyrillic++;
            else if (IsArabic(c)) arabic++;
            else if (IsDevanagari(c)) devanagari++;
            else if (IsKana(c)) kana++;
            else if (IsHan(c)) han++;
            else for (int i = 0; i < Scripts.Length; i++) if (Scripts[i].Is(c)) { scripts[i]++; break; }
        }
        if (total < 30) return null;

        // The script that most of the letters are in (the text of a Bible may have a few words of another: a name, a footnote in English).
        int best = Math.Max(latin, Math.Max(cyrillic, Math.Max(arabic, Math.Max(devanagari, Math.Max(han + kana, scripts.Max())))));
        if (best < total * 0.5) return null;

        if (best == han + kana)
            return kana > han * 0.05 ? ByCode["ja"] // the Japanese write kana between the Chinese characters
                : Count(text, Traditional) > Count(text, Simplified) ? ByCode["zh-Hant"] : ByCode["zh-Hans"];
        if (best == arabic) return Arabic(text);
        if (best == latin) return ByWords(text, LatinLanguages);
        if (best == cyrillic) return Cyrillic(text);
        if (best == devanagari) return ByWords(text, ["hi", "ne", "mr"]) ?? ByCode["hi"];
        for (int i = 0; i < Scripts.Length; i++)
            if (scripts[i] == best) return ByCode[Scripts[i].Code];
        return null;
    }

    static int Count(string text, string characters) => text.Count(c => characters.Contains(c));

    // Persian, Urdu and Pashto have letters that Arabic has not.
    static Language Arabic(string text)
    {
        int pashto = Count(text, "ټډړښږڼځڅۍ"), urdu = Count(text, "ٹڈڑںےھ"), persian = Count(text, "پچژگکی");
        if (pashto >= 5) return ByCode["ps"];
        if (urdu >= 5) return ByCode["ur"];
        // Persian writes the Arabic yeh and kaf in their own forms (ی ک); Arabic does not.
        if (persian >= 20 && persian > Count(text, "يك") ) return ByCode["fa"];
        return ByCode["ar"];
    }

    static Language? Cyrillic(string text)
    {
        // Letters of one language: ы э ё Russian; ђ ћ џ Serbian (љ њ also Macedonian); ө ү Mongolian.
        if (Count(text, "ђћџ") >= 3) return ByCode["sr-Cyrl"];
        if (Count(text, "өү") >= 5) return ByCode["mn"];
        if (Count(text, "іїєґ") >= 5 && Count(text, "ў") < 3) return Count(text, "їєґ") >= 2 ? ByCode["uk"] : ByWords(text, ["uk", "be"]);
        if (Count(text, "ў") >= 3) return ByCode["be"];
        if (Count(text, "ыэё") >= 5) return ByCode["ru"];
        return ByWords(text, ["ru", "uk", "be", "bg", "sr-Cyrl", "mn"]);
    }

    /// <summary>The language whose frequent words are the most of the words of the text; null when there are too few words, or the best is not clearly ahead.</summary>
    static Language? ByWords(string text, string[] candidates)
    {
        var words = WordPattern.Matches(text).Select(m => m.Value.ToLowerInvariant()).ToList();
        if (words.Count < MinimumWords) return null;
        var scores = candidates
            .Select(code => (Code: code, Score: words.Count(w => StopWords[code].Contains(w)) / (double)words.Count))
            .OrderByDescending(s => s.Score).ToList();
        // At least one word in twelve is a frequent word of the language, and it is ahead of the next one.
        if (scores[0].Score < 1.0 / 12) return null;
        if (scores.Count > 1 && scores[0].Score < scores[1].Score * 1.15)
        {
            // Croatian and Serbian in Latin letters are one language for the frequent words: Croatian is the one that is meant more often.
            if (scores[0].Code is "hr" or "sr" && scores[1].Code is "hr" or "sr") return ByCode["hr"];
            return null;
        }
        return ByCode[scores[0].Code];
    }
}
