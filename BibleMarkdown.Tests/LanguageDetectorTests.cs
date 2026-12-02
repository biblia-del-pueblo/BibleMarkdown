using System.Text.Json.Nodes;
using Xunit;

namespace BibleMarkdown.Tests;

/// <summary>The language of a Bible: declared (codes and names), named by its title, or told from its text (see LanguageDetector).</summary>
public sealed class LanguageDetectorTests
{
    // ---- the languages that are known ----------------------------------------------------------------------------

    // The languages that the interface is translated into (Resources/Strings.*.resx), and the ones that are hyphenated (Hyphenation.Languages): all of them are known.
    [Theory]
    [InlineData("en"), InlineData("ar"), InlineData("bg"), InlineData("cs"), InlineData("da"), InlineData("de"), InlineData("el"), InlineData("es"), InlineData("fa"), InlineData("fi")]
    [InlineData("fil"), InlineData("fr"), InlineData("he"), InlineData("hi"), InlineData("hr"), InlineData("hu"), InlineData("hy"), InlineData("id"), InlineData("it"), InlineData("ja")]
    [InlineData("km"), InlineData("ko"), InlineData("mn"), InlineData("nb"), InlineData("ne"), InlineData("nl"), InlineData("pl"), InlineData("ps"), InlineData("pt"), InlineData("ro")]
    [InlineData("ru"), InlineData("si"), InlineData("sk"), InlineData("sq"), InlineData("sr"), InlineData("sr-Cyrl"), InlineData("sv"), InlineData("th"), InlineData("tr"), InlineData("ur")]
    [InlineData("vi"), InlineData("zh-Hans"), InlineData("zh-Hant")]
    [InlineData("bn"), InlineData("ta"), InlineData("te"), InlineData("mr"), InlineData("gu"), InlineData("kn"), InlineData("ml"), InlineData("pa"), InlineData("or")]
    [InlineData("ka"), InlineData("az"), InlineData("tk"), InlineData("uz"), InlineData("kk"), InlineData("tg"), InlineData("ky"), InlineData("sd"), InlineData("lo"), InlineData("my")]
    [InlineData("ms"), InlineData("tpi"), InlineData("ho"), InlineData("ti"), InlineData("am"), InlineData("om"), InlineData("mk"), InlineData("sl"), InlineData("be"), InlineData("uk"), InlineData("lt"), InlineData("et"), InlineData("lv"), InlineData("is"), InlineData("kl")]
    public void EveryLanguageOfTheInterfaceAndTheHyphenationIsKnown(string code)
    {
        var language = LanguageDetector.Normalize(code);
        Assert.NotNull(language);
        Assert.Equal(code, language!.Code, ignoreCase: true);
        Assert.False(string.IsNullOrEmpty(language.EnglishName));
        Assert.False(string.IsNullOrEmpty(language.NativeName));
    }

    // ---- what the files declare ---------------------------------------------------------------------------------

    [Theory]
    [InlineData("es", "es"), InlineData("es-ES", "es"), InlineData("pt_BR", "pt"), InlineData("spa", "es"), InlineData("Spanish", "es"), InlineData("Español", "es"), InlineData("deutsch", "de")]
    [InlineData("zh-TW", "zh-Hant"), InlineData("zh-Hant", "zh-Hans" == "x" ? "" : "zh-Hant"), InlineData("zh", "zh-Hans"), InlineData("sr-Cyrl-RS", "sr-Cyrl"), InlineData("sr-Latn", "sr")]
    [InlineData("grc", "el"), InlineData("no", "nb"), InlineData("Heb", "he"), InlineData("tgl", "fil")]
    public void ADeclaredCodeOrNameIsTheLanguage(string declared, string code) => Assert.Equal(code, LanguageDetector.Normalize(declared)?.Code);

    [Theory]
    [InlineData(null), InlineData(""), InlineData("  "), InlineData("Klingon"), InlineData("la")]
    public void ALanguageThatIsNotKnownIsNull(string? declared) => Assert.Null(LanguageDetector.Normalize(declared));

    // ---- the title ---------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("Spanish Reina-Valera RVR 1960 (Revised Reina Valera 1960)", "es")]
    [InlineData("German Luther Bible 1912", "de")]
    [InlineData("Open English Bible", "en")]
    [InlineData("WBTC Arabic Bible", "ar")]
    [InlineData("Hebrew Modern", "he")]
    [InlineData("Norwegian Bokmål Bible", "nb")]
    [InlineData("Biblia Reina Valera Español", "es")]
    [InlineData("Chinese Union Version Traditional", "zh-Hant")]
    [InlineData("Chinese Union Version", "zh-Hans")]
    public void ATitleThatNamesALanguage(string title, string code) => Assert.Equal(code, LanguageDetector.FromName(title)?.Code);

    [Theory]
    [InlineData("RVR1960"), InlineData("Free Bible Version"), InlineData(null), InlineData("")]
    [InlineData("Strong's Greek Bible Dictionary")]   // a dictionary of Greek words, in English
    [InlineData("Spanish Amplified Strong's Dictionary")]
    public void ATitleWithoutALanguageOfABible_IsNull(string? title) => Assert.Null(LanguageDetector.FromName(title));

    [Fact]
    public void ThePartOfAWordIsNotALanguage() => Assert.Null(LanguageDetector.FromName("Germanic Studies and Engler"));

    // ---- the text ---------------------------------------------------------------------------------------------

    // Genesis 1:1-5 (and the like) in a language each.
    [Theory]
    [InlineData("en", "In the beginning God created the heaven and the earth. And the earth was without form, and void; and darkness was upon the face of the deep. And the Spirit of God moved upon the face of the waters. And God said, Let there be light: and there was light. And God saw the light, that it was good: and God divided the light from the darkness. And God called the light Day, and the darkness he called Night. And the evening and the morning were the first day.")]
    [InlineData("es", "En el principio creó Dios los cielos y la tierra. Y la tierra estaba desordenada y vacía, y las tinieblas estaban sobre la faz del abismo, y el Espíritu de Dios se movía sobre la faz de las aguas. Y dijo Dios: Sea la luz; y fue la luz. Y vio Dios que la luz era buena; y separó Dios la luz de las tinieblas. Y llamó Dios a la luz Día, y a las tinieblas llamó Noche. Y fue la tarde y la mañana un día.")]
    [InlineData("de", "Am Anfang schuf Gott Himmel und Erde. Und die Erde war wüst und leer, und es war finster auf der Tiefe; und der Geist Gottes schwebte auf dem Wasser. Und Gott sprach: Es werde Licht! Und es ward Licht. Und Gott sah, dass das Licht gut war. Da schied Gott das Licht von der Finsternis und nannte das Licht Tag und die Finsternis Nacht. Da ward aus Abend und Morgen der erste Tag.")]
    [InlineData("fr", "Au commencement, Dieu créa les cieux et la terre. La terre était informe et vide: il y avait des ténèbres à la surface de l'abîme, et l'esprit de Dieu se mouvait au-dessus des eaux. Dieu dit: Que la lumière soit! Et la lumière fut. Dieu vit que la lumière était bonne; et Dieu sépara la lumière d'avec les ténèbres. Dieu appela la lumière jour, et il appela les ténèbres nuit. Ainsi, il y eut un soir, et il y eut un matin: ce fut le premier jour.")]
    [InlineData("it", "In principio Dio creò i cieli e la terra. La terra era informe e vuota e le tenebre coprivano l'abisso e lo spirito di Dio aleggiava sulle acque. Dio disse: Sia la luce! E la luce fu. Dio vide che la luce era cosa buona e separò la luce dalle tenebre. Dio chiamò la luce giorno e le tenebre notte. Fu sera e fu mattina: primo giorno. Dio disse: Sia un firmamento in mezzo alle acque, che separi le acque dalle acque.")]
    [InlineData("pt", "No princípio, Deus criou os céus e a terra. A terra era sem forma e vazia; e havia trevas sobre a face do abismo, e o Espírito de Deus se movia sobre a face das águas. Disse Deus: Haja luz; e houve luz. Viu Deus que a luz era boa; e fez separação entre a luz e as trevas. Chamou Deus à luz Dia e às trevas chamou Noite. Houve tarde e manhã, o primeiro dia. Disse também Deus: Haja firmamento no meio das águas.")]
    [InlineData("nl", "In het begin schiep God de hemel en de aarde. De aarde nu was woest en leeg, duisternis lag over de diepte, en de Geest van God zweefde over het water. God zei: Er moet licht komen! En er was licht. God zag dat het licht goed was, en God scheidde het licht van de duisternis. God noemde het licht dag en de duisternis noemde hij nacht. Het werd avond en het werd morgen: de eerste dag.")]
    [InlineData("ru", "В начале сотворил Бог небо и землю. Земля же была безвидна и пуста, и тьма над бездною, и Дух Божий носился над водою. И сказал Бог: да будет свет. И стал свет. И увидел Бог свет, что он хорош, и отделил Бог свет от тьмы. И назвал Бог свет днем, а тьму ночью. И был вечер, и было утро: день один. И сказал Бог: да будет твердь посреди воды, и да отделяет она воду от воды.")]
    [InlineData("el", "Στην αρχή ο Θεός δημιούργησε τον ουρανό και τη γη. Η γη ήταν άμορφη και έρημη, και σκοτάδι ήταν επάνω στην άβυσσο, και το Πνεύμα του Θεού κινούνταν επάνω στα νερά.")]
    [InlineData("he", "בראשית ברא אלהים את השמים ואת הארץ והארץ היתה תהו ובהו וחשך על פני תהום ורוח אלהים מרחפת על פני המים ויאמר אלהים יהי אור ויהי אור וירא אלהים את האור כי טוב")]
    [InlineData("ar", "في البدء خلق الله السماوات والأرض وكانت الأرض خربة وخالية وعلى وجه الغمر ظلمة وروح الله يرف على وجه المياه وقال الله ليكن نور فكان نور ورأى الله النور أنه حسن")]
    [InlineData("fa", "در ابتدا خدا آسمانها و زمین را آفرید و زمین خالی و بایر بود و تاریکی بر روی لجه بود و روح خدا بر روی آبها در حرکت بود و خدا گفت روشنایی بشود و روشنایی شد و خدا روشنایی را دید که نیکوست")]
    [InlineData("hi", "आदि में परमेश्वर ने आकाश और पृथ्वी की सृष्टि की। पृथ्वी बेडौल और सुनसान पड़ी थी, और गहरे जल के ऊपर अन्धियारा था, तथा परमेश्वर का आत्मा जल के ऊपर मण्डलाता था। तब परमेश्वर ने कहा, उजियाला हो, और उजियाला हो गया। और परमेश्वर ने उजियाले को देखा कि अच्छा है।")]
    [InlineData("th", "ในปฐมกาลพระเจ้าทรงสร้างฟ้าสวรรค์และแผ่นดินโลก แผ่นดินโลกเวิ้งว้างว่างเปล่า และความมืดอยู่เหนือผิวน้ำลึก พระวิญญาณของพระเจ้าเคลื่อนไหวอยู่เหนือพื้นน้ำ")]
    [InlineData("ja", "初めに、神は天地を創造された。地は混沌であって、闇が深淵の面にあり、神の霊が水の面を動いていた。神は言われた。「光あれ。」こうして、光があった。神は光を見て、良しとされた。")]
    [InlineData("ko", "태초에 하나님이 천지를 창조하시니라 땅이 혼돈하고 공허하며 흑암이 깊음 위에 있고 하나님의 영은 수면 위에 운행하시니라 하나님이 이르시되 빛이 있으라 하시니 빛이 있었고")]
    [InlineData("zh-Hans", "起初，神创造天地。地是空虚混沌，渊面黑暗；神的灵运行在水面上。神说：要有光，就有了光。神看光是好的，就把光暗分开了。神称光为昼，称暗为夜。有晚上，有早晨，这是头一日。")]
    [InlineData("zh-Hant", "起初，神創造天地。地是空虛混沌，淵面黑暗；神的靈運行在水面上。神說：要有光，就有了光。神看光是好的，就把光暗分開了。神稱光為晝，稱暗為夜。有晚上，有早晨，這是頭一日。")]
    [InlineData("ta", "ஆதியிலே தேவன் வானத்தையும் பூமியையும் சிருஷ்டித்தார். பூமி ஒழுங்கின்மையும் வெறுமையுமாயிருந்தது; ஆழத்தின்மேல் இருள் இருந்தது.")]
    [InlineData("hy", "Սկզբում Աստված ստեղծեց երկինքն ու երկիրը։ Երկիրը անձև ու դատարկ էր, և խավար էր անդունդի վրա, և Աստծու Հոգին շարժվում էր ջրերի վրա։")]
    public void ATextIsToldByItsScriptAndItsWords(string code, string text) => Assert.Equal(code, LanguageDetector.FromText(text)?.Code);

    [Fact]
    public void ATextWithTheVerseNumbersAndTheMarkupLeftIn_IsToldAsWell()
    {
        var text = string.Concat(Enumerable.Repeat("^1^ En el principio creó Dios los cielos y la tierra. [nota]{.note} ^2^ Y la tierra estaba desordenada y vacía, y las tinieblas estaban sobre la faz del abismo. ", 2));
        Assert.Equal("es", LanguageDetector.FromText(text)?.Code);
    }

    [Theory]
    [InlineData(null), InlineData(""), InlineData("   "), InlineData("In the beginning"), InlineData("1234 5678 9012 3456 7890 1234 5678 9012 3456 7890")]
    public void TooLittleToTell_IsNull(string? text) => Assert.Null(LanguageDetector.FromText(text));

    [Fact]
    public void ATextWithAFewWordsOfAnotherLanguage_IsToldByMostOfIt()
    {
        var text = "En el principio creó Dios los cielos y la tierra. Y la tierra estaba desordenada y vacía, y las tinieblas estaban sobre la faz del abismo, y el Espíritu de Dios se movía sobre la faz de las aguas. See the notes of the English edition.";
        Assert.Equal("es", LanguageDetector.FromText(text)?.Code);
    }

    // ---- the import ------------------------------------------------------------------------------------------

    sealed class Project : IDisposable
    {
        public readonly string Folder = Directory.CreateTempSubdirectory("bibmark-lang-").FullName;
        public Project(string? info = null, string? text = null)
        {
            if (info != null) File.WriteAllText(InfoPath, info);
            if (text != null) File.WriteAllText(Path.Combine(Folder, "01-Genesis.md"), "# 1\n" + text);
        }
        public string InfoPath => Path.Combine(Folder, Importer.InfoFileName);
        public Importer Importer { get; } = null!;
        public JsonObject? Info => File.Exists(InfoPath) ? (JsonObject)JsonNode.Parse(File.ReadAllText(InfoPath))! : null;
        public Importer Run(string? declared = null)
        {
            var import = new Transform(Folder).Import;
            import.DeclaredLanguage = declared;
            return import.DetectLanguage();
        }
        public void Dispose() => Directory.Delete(Folder, recursive: true);
    }

    const string Spanish = "@1 En el principio creó Dios los cielos y la tierra.\n@2 Y la tierra estaba desordenada y vacía, y las tinieblas estaban sobre la faz del abismo, y el Espíritu de Dios se movía sobre la faz de las aguas.\n@3 Y dijo Dios: Sea la luz; y fue la luz.\n@4 Y vio Dios que la luz era buena; y separó Dios la luz de las tinieblas.\n@5 Y llamó Dios a la luz Día, y a las tinieblas llamó Noche. Y fue la tarde y la mañana un día.\n";

    [Fact]
    public void TheTitleNamesTheLanguage_ItIsWrittenToInfoJson()
    {
        using var project = new Project("""{ "Name": "Spanish Reina-Valera 1960", "Class": "Bible" }""", Spanish);
        project.Run();
        var info = project.Info!;
        Assert.Equal("Español", (string?)info["Language"]);
        Assert.Equal("Spanish", (string?)info["LanguageEnglishName"]);
        Assert.Equal("es", (string?)info["LanguageCode"]);
        Assert.Equal("Spanish Reina-Valera 1960", (string?)info["Name"]); // the rest is kept
    }

    [Fact]
    public void NoTitleLanguage_TheTextTellsIt()
    {
        using var project = new Project("""{ "Name": "RVR1960" }""", Spanish);
        project.Run();
        Assert.Equal("es", (string?)project.Info!["LanguageCode"]);
    }

    [Fact]
    public void NoInfoJson_ANewOneHasTheLanguage()
    {
        using var project = new Project(null, Spanish);
        project.Run();
        Assert.Equal("es", (string?)project.Info!["LanguageCode"]);
    }

    [Fact]
    public void TheDeclaredLanguageComesFirst()
    {
        using var project = new Project("""{ "Name": "Spanish Reina-Valera 1960" }""", Spanish);
        project.Run(declared: "de");
        Assert.Equal("de", (string?)project.Info!["LanguageCode"]);
        Assert.Equal("Deutsch", (string?)project.Info!["Language"]);
    }

    [Fact]
    public void ADeclaredLanguageThatIsNotKnown_IsKeptAsItIs()
    {
        using var project = new Project("""{ "Name": "RVR1960" }""", Spanish);
        project.Run(declared: "Klingon");
        Assert.Equal("Klingon", (string?)project.Info!["Language"]);
        Assert.Null(project.Info["LanguageCode"]);
    }

    [Fact]
    public void ALanguageThatInfoJsonHasIsNotChanged()
    {
        var original = """{ "Name": "RVR1960", "Language": "Castellano", "LanguageCode": "es-419" }""";
        using var project = new Project(original, Spanish);
        project.Run(declared: "de");
        Assert.Equal(original, File.ReadAllText(project.InfoPath));
    }

    [Fact]
    public void NothingToGoBy_NothingIsWritten()
    {
        using var project = new Project(null, "@1 In the beginning\n");
        project.Run();
        Assert.Null(project.Info);
    }

    [Fact]
    public void NoBooks_NothingIsWritten()
    {
        using var project = new Project("""{ "Name": "Spanish Reina-Valera 1960" }""");
        project.Run();
        Assert.DoesNotContain("LanguageCode", File.ReadAllText(project.InfoPath));
    }

    [Fact]
    public void AnInfoJsonThatIsNotValid_IsLeftAsItIs()
    {
        using var project = new Project("{ not json", Spanish);
        project.Run();
        Assert.Equal("{ not json", File.ReadAllText(project.InfoPath));
    }
}
