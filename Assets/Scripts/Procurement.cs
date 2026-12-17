using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

public sealed class ProjectDefinition
{
    public string Id { get; }
    public string Place { get; }
    public string Title { get; }
    public string ShortName { get; }
    public int Cost { get; }
    public string Issue { get; }
    public string Effect { get; }
    public string ConstructionIssue { get; }
    public int Delay { get; }

    public ProjectDefinition(string id, string place, string shortName, int cost, string issue,
        string effect, string constructionIssue, int delay)
    {
        Id = id;
        Place = place;
        Title = $"{place} · {shortName}";
        ShortName = shortName;
        Cost = cost;
        Issue = issue;
        Effect = effect;
        ConstructionIssue = constructionIssue;
        Delay = delay;
    }
}

public sealed class OfferDefinition
{
    public string Id { get; }
    public string Title { get; }
    public int Percent { get; }
    public int Duration { get; }
    public string Note { get; }

    public OfferDefinition(string id, string title, int percent, int duration, string note)
    {
        Id = id;
        Title = title;
        Percent = percent;
        Duration = duration;
        Note = note;
    }
}

public sealed class PersonDefinition
{
    public string Name { get; }
    public string Journey { get; }
    public string Context { get; }
    public IReadOnlyList<string> Needs { get; }

    public PersonDefinition(string name, string journey, string context, params string[] needs)
    {
        Name = name;
        Journey = journey;
        Context = context;
        Needs = Array.AsReadOnly(needs);
    }
}

public sealed class JourneyImpact
{
    public string Level { get; }
    public IReadOnlyList<string> Completed { get; }
    public IReadOnlyList<string> Remaining { get; }

    public JourneyImpact(List<string> completed, List<string> remaining)
    {
        Completed = completed;
        Remaining = remaining;
        Level = remaining.Count == 0 ? "DESTEKLENİYOR" : completed.Count == 0 ? "BEKLİYOR" : "KISMİ";
    }
}

public sealed class PlanReport
{
    public IReadOnlyList<string> Completed { get; internal set; }
    public IReadOnlyList<string> Remaining { get; internal set; }
    public int Earned { get; internal set; }
    public int Spent { get; internal set; }
    public int Estimated { get; internal set; }
    public int Difference => Estimated - Spent;
    public int Budget { get; internal set; }
    public int Supported { get; internal set; }
    public int Partial { get; internal set; }
    public int Waiting { get; internal set; }
}

[JsonObject(MemberSerialization.OptIn)]
public sealed partial class ProgressState
{
    [JsonProperty("version")] public int Version => ProgressStore.Version;
    [JsonProperty("budget")] public int Budget { get; internal set; } = Procurement.InitialBudget;
    [JsonProperty("position")] public float[] Position { get; set; } = new[] { -11f, .06f, -4.75f };
    [JsonProperty("position_origin")] public string PositionOrigin => ProgressStore.UnityPositionOrigin;
    [JsonProperty("map_layout")] public int MapLayout { get; internal set; } = ProgressStore.CurrentMapLayout;
    [JsonProperty("view_yaw")] public float? ViewYaw { get; internal set; }
    [JsonProperty("view_pitch")] public float? ViewPitch { get; internal set; }
    [JsonProperty("inspections")] public List<string> Inspections { get; } = new List<string>();
    [JsonProperty("improvements")] public List<string> Improvements { get; } = new List<string>();
    [JsonProperty("legacy_grant_units", DefaultValueHandling = DefaultValueHandling.Ignore)]
    internal int LegacyGrantUnits { get; set; }
    [JsonProperty("municipal_finance")] public MunicipalFinance Finance { get; } = new MunicipalFinance();
    [JsonProperty("city_minutes")] public double CityMinutes { get; internal set; } = NeighborhoodCalendar.StartMinutes;
    [JsonProperty("renewal_plan")] internal RenewalPlan Renewal { get; set; } = new();
    [JsonProperty("municipality")] internal Municipality City { get; set; }
    [JsonProperty("municipal_visit")] internal MunicipalVisit Visit { get; set; } = new();
    [JsonProperty("contracts")]
    public Dictionary<string, ActiveContract> Contracts { get; } = new Dictionary<string, ActiveContract>();
    [JsonProperty("contract_history")]
    public Dictionary<string, CompletedContract> ContractHistory { get; } = new Dictionary<string, CompletedContract>();
}

[JsonObject(MemberSerialization.OptIn)]
public sealed class ActiveContract
{
    [JsonProperty("stage")] public string Stage { get; internal set; }
    [JsonProperty("remaining")] public float Remaining { get; internal set; }
    [JsonProperty("total")] public float Total { get; internal set; }
    [JsonProperty("offer")] public string Offer { get; internal set; }
    [JsonProperty("cost")] public int Cost { get; internal set; }
    [JsonProperty("issue_triggered")] public bool IssueTriggered { get; internal set; }
    [JsonProperty("issue")] public string Issue { get; internal set; }
}

[JsonObject(MemberSerialization.OptIn)]
public sealed class CompletedContract
{
    [JsonProperty("offer")] public string Offer { get; internal set; }
    [JsonProperty("cost")] public int Cost { get; internal set; }
    [JsonProperty("issue")] public string Issue { get; internal set; }
}

public sealed class ProcurementEvent
{
    public string ProjectId { get; }
    public string Kind { get; }
    public string Message { get; }

    public ProcurementEvent(string projectId, string kind, string message)
    {
        ProjectId = projectId;
        Kind = kind;
        Message = message;
    }
}

public sealed partial class Procurement
{
    public const int InitialBudget = 100;
    public const int InspectionReward = 10;
    public const int OriginalProjectCount = 5;
    public const float TenderSeconds = 6f;
    public const string Tender = "tender";
    public const string OffersReady = "offers";
    public const string Construction = "construction";
    public const string ConstructionStartedMessage = "Çalışma alanı kapalı, uygulama sürüyor.";
    private const float ClockTolerance = 0.0001f;
    internal static readonly string[] TactileDistrictProjects = { "tactile_nw", "tactile_ne", "tactile_sw", "tactile_se" };

    public static IReadOnlyList<string> ProjectIds { get; } =
        Array.AsReadOnly(new[]
        {
            "ramp", "tactile", "shelter", "shade", "signal", "drainage", "rain_garden",
            "sidewalk", "boarding", "playground", "wayfinding", "assembly", "winter",
            "street_lighting", "water_fountain", "cycle_parking", "lookout_rail", "recycling", "picnic_area",
            "school_pavement", "greenway_access",
            "tree_grate", "rest_bench", "quiet_garden", "stop_light", "wide_gate", "accessible_parking", "emergency_board", "clear_drain",
            "ihl_square_light", "ihl_walk", "ihl_market", "ihl_cycle", "ihl_bench",
            TactileDistrictProjects[0], TactileDistrictProjects[1], TactileDistrictProjects[2], TactileDistrictProjects[3],
            "west_park_gate", "square_accessible_parking", "south_rest_point", "east_tree_grate", "north_quiet_area"
        });

    public static IReadOnlyList<string> OfferIds { get; } =
        Array.AsReadOnly(new[] { "economy", "balanced", "fast" });

    public static IReadOnlyDictionary<string, ProjectDefinition> Projects { get; } =
        new Dictionary<string, ProjectDefinition>
        {
            ["ramp"] = new ProjectDefinition("ramp", "Hastane", "rampa", 60,
                "Girişteki basamak, basamaksız yol arayan kişiler için engel oluşturuyor.",
                "Girişe kullanılabilir bir rampa eklenir. Kapı, iç mekân ve yolun erişilebilirliği ayrıca değerlendirilir.",
                "Zemin kotu çizimden farklı çıktı ve ölçüm yenilendi.", 4),
            ["tactile"] = new ProjectDefinition("tactile", "Adliye Sarayı", "kılavuz yüzey", 45,
                "Adliye girişine uzanan güzergâhta dokunarak izlenebilecek bir yönlendirme yok.",
                "Giriş yoluna sarı kılavuz yüzey eklenir. Yerleşim ve süreklilik uzmanlarla ve kullanıcılarla ayrıca doğrulanmalıdır.",
                "Drenaj kapağı kılavuz güzergâhıyla çakıştı ve yerleşim yeniden düzenlendi.", 3),
            ["shelter"] = new ProjectDefinition("shelter", "Çınar Parkı Durağı", "korunaklı bekleme", 55,
                "Mevcut korunaklı bekleme alanı ve oturma yerleri yoğun saatlerde yetersiz kalıyor.",
                "İkinci bir kapalı bekleme bölümü ve oturma yerleri eklenir.",
                "Yer altında işaretlenmemiş bir altyapı hattı bulundu.", 5),
            ["shade"] = new ProjectDefinition("shade", "Çınar Parkı Girişi", "gölgeli dinlenme", 40,
                "Parkın bu bölümünde dinlenme noktası yok. Uzun süre yürümekte zorlanan kişiler mola veremiyor.",
                "Gölgeli bir oturma noktası eklenir. Konfor, gölge ve ısı koşullarına göre ayrıca değerlendirilir.",
                "Gölge yönü ölçümü yetersiz bulundu ve yerleşim yeniden kontrol edildi.", 4),
            ["signal"] = new ProjectDefinition("signal", "Site kavşağı", "sesli ve görsel sinyal", 50,
                "Yaya geçidinde geçiş süresini farklı duyularla bildiren bir sinyal bulunmuyor.",
                "Geçide sesli ve görsel yaya sinyali eklenir. Ses düzeyi, titreşim, süre ve yerleşim kullanıcılarla ayrıca doğrulanmalıdır.",
                "Enerji bağlantısı için ek saha kontrolü gerekti.", 5),
            ["drainage"] = new ProjectDefinition("drainage", "Dere Caddesi", "yağmur suyu hattı", 42,
                "Sağanakta doğu geçidinde su birikiyor. Eski ızgaranın aralıkları baston ve küçük tekerlekler için de engel.",
                "Yağmur suyu hattı ve zemine hizalı ızgaralar suyun daha hızlı çekilmesini sağlar.",
                "Ekip mevcut su hattını gördü ve bağlantı yerini değiştirdi.", 4),
            ["rain_garden"] = new ProjectDefinition("rain_garden", "Su Parkı", "yağmur bahçesi", 36,
                "Sert yüzeylerden gelen yağmur suyu doğu caddesine hızla akıyor.",
                "Sığ bir yağmur bahçesi ile geçirgen bir yaya yolu suyun bir bölümünü tutar. Caddeye ulaşan su azalır.",
                "Zemin geçirgenliği yeniden kontrol edildi.", 3),
            ["sidewalk"] = new ProjectDefinition("sidewalk", "Batı Caddesi", "kaldırım onarımı", 35,
                "Yıpranmış kaplama, yüksek kenar ve uygunsuz park yaya güzergâhını daraltıyor.",
                "Düz kaplama, hizalı kenar rampası ve araçların kaldırıma çıkmasını önleyen babalar eklenir.",
                "Bir ağaç kökü korunarak kaplama yeniden yerleştirildi.", 3),
            ["boarding"] = new ProjectDefinition("boarding", "Doğu Durağı", "seviyeli biniş", 45,
                "Biniş alanı ile araç arasında seviye farkı var. Bekleyenler seferi yalnızca tabeladan öğrenebiliyor.",
                "Biniş platformu, alçak tabanlı otobüs ve sesli bildirimle desteklenen bir durak ekranı kurulur.",
                "Otobüsün yanaşma mesafesi tekrar ölçüldü.", 4),
            ["playground"] = new ProjectDefinition("playground", "Çınar Parkı", "kapsayıcı oyun alanı", 38,
                "Çakıllı yol ve dar oturma alanı parkın bir bölümüne erişimi zorlaştırıyor.",
                "Düz oyun zemini, eşlikçi alanı olan bank ve basamaksız oyun platformu yapılır.",
                "Oyun alanının güvenli dönüş mesafesi yeniden ölçüldü.", 3),
            ["wayfinding"] = new ProjectDefinition("wayfinding", "İlçe Sağlık Müdürlüğü", "bilgi noktası", 24,
                "Küçük yazılı yönlendirmeler ve tek kanallı bilgilendirme yol bulmayı ve hizmet almayı zorlaştırıyor.",
                "Göz hizasında okunaklı yön tabelaları ve sade bir mahalle haritası yerleştirilir.",
                "Tabelaların yerleri farklı yaklaşma yönlerinden kontrol edildi.", 2),
            ["assembly"] = new ProjectDefinition("assembly", "Kuzey Meydanı", "toplanma alanı", 34,
                "Toplanma yeri yeterince belirgin değil. Görsel uyarı ve aydınlatma eksik.",
                "Meydana basamaksız bir yaklaşım, görünür toplanma işareti ve ışıklı uyarı direği eklenir.",
                "Uyarı direğinin enerji bağlantısı yenilendi.", 3),
            ["winter"] = new ProjectDefinition("winter", "Şehir geneli", "ısıtmalı kaldırım ağı", 32,
                "Kışın mahalle kaldırımları buz tutuyor. Yürüyüş yavaşlıyor.",
                "Mevcut ve yeni mahalle kaldırımlarına zemin altı ısıtma eklenir. Kışın yaya güzergâhı açık kalır.",
                "Kaldırımın ısıtılan bölümü montaj öncesi yeniden ölçüldü.", 4),
            ["street_lighting"] = new("street_lighting", "Batı Mahallesi", "sokak aydınlatması", 22,
                "Yaya yolunun kenarındaki hasarlı direk akşamları yanmıyor.",
                "Armatür ve direk değiştirilir. Yaya yolu akşamları aydınlatılır.",
                "Direğin temelindeki kablo geçişi yeniden açıldı.", 3),
            ["water_fountain"] = new("water_fountain", "Batı gezinti yolu", "içme suyu çeşmesi", 19,
                "Eski çeşmenin musluğu sökülmüş ve teknesi çatlamış.",
                "İki farklı yükseklikte su alınabilen, önü açık bir çeşme kurulur.",
                "Çeşmenin atık su bağlantısı yenilendi.", 2),
            ["cycle_parking"] = new("cycle_parking", "Park batı girişi", "bisiklet parkı", 17,
                "Bisikletler girişteki korkuluğa bağlanıyor ve yaya alanını daraltıyor.",
                "Girişin yanına bisiklet park cepleri kurulur. Yaya yaklaşımı açılır.",
                "Park demirlerinin ankrajları yeniden hizalandı.", 2),
            ["lookout_rail"] = new("lookout_rail", "Güney gezinti yolu", "seyir alanı korkuluğu", 23,
                "Seyir alanının yamaca bakan kenarında koruma yok.",
                "Manzarayı açık bırakan, sağlam bir korkuluk eklenir.",
                "Korkuluğun kenar temelleri sağlam zemine taşındı.", 2),
            ["recycling"] = new("recycling", "Doğu Mahallesi", "ayrıştırma noktası", 16,
                "Torba ve kartonlar tek kutunun çevresinde birikiyor.",
                "Kâğıt, cam ve ambalaj için ayrı kutular yerleştirilir.",
                "Toplama ekibinin yaklaşım alanı yeniden düzenlendi.", 2),
            ["picnic_area"] = new("picnic_area", "Doğu yeşil alanı", "piknik masası ve gölgelik", 26,
                "Yıpranmış masada oturma yeri eksik ve gölge yok.",
                "Gölgelikli bir masa ve tekerlekli sandalye için açık bir yaklaşım hazırlanır.",
                "Gölgelik ayaklarının yerleri değiştirildi.", 3),
            ["school_pavement"] = new("school_pavement", "Çınar Okulu batı girişi", "yaya yolu kaplaması", 21,
                "Kırılmış ve çökmüş taşlar okulun yan girişindeki geçişi zorlaştırıyor.",
                "Yaya yolu boyunca taşlar aynı kota getirilir. Girintiler kapatılır.",
                "Yaya yolunun gevşek tabanı sıkıştırıldı.", 3),
            ["greenway_access"] = new("greenway_access", "Kuzeydoğu yeşil yolu", "patika geçişi", 24,
                "Eğimli patikanın drenaj kanalını geçen kısmı kopmuş.",
                "Su akışını açık bırakan düz bir geçiş ve iki kenar tutamağı yapılır.",
                "Yan ayakların yerleşimi yağmur suyu kanalına göre değiştirildi.", 3),
            ["tree_grate"] = new("tree_grate", "Kuzey çevre yolu", "ağaç dibi ızgarası", 14,
                "Yaya yolunun kenarındaki ağaç çukuru açık. Ayağın veya baston ucunun takılabileceği bir kenar var.",
                "Çukur zeminle aynı hizada, dar aralıklı bir ızgarayla kapatılır.", "Izgara gövdesi köke yer açacak şekilde düzeltildi.", 2),
            ["rest_bench"] = new("rest_bench", "Çınar Parkı gezinti yolu", "kolçaklı bank", 16,
                "Yürüyüş güzergâhındaki oturağın sırtlığı ve kalkarken destek alınacak kolçakları yok.",
                "Yol kenarında sırtlıklı ve iki kolçaklı bir bank kullanıma açılır.", "Bankın ayakları zemine yeniden sabitlendi.", 2),
            ["quiet_garden"] = new("quiet_garden", "Su Parkı", "sessiz dinlenme alanı", 26,
                "Caddeye bakan bu açık cepte sakin bir dinlenme köşesi bulunmuyor.",
                "Dinlenme cebi bitkiler ve ahşap perdelerle çevrelenir. Yaya girişi açık kalır.", "Perde ayakları yer altı hattından uzaklaştırıldı.", 3),
            ["stop_light"] = new("stop_light", "Hastane Durağı", "durak aydınlatması", 18,
                "Bekleme cebinin armatürü arızalı. Akşamları platformun bu ucu karanlık kalıyor.",
                "Yeni armatür akşam saatlerinde bekleme ve yaya yaklaşımını aydınlatır.", "Besleme kablosu için ikinci bir kontrol yapıldı.", 2),
            ["wide_gate"] = new("wide_gate", "Çınar Parkı ana kapısı", "geniş park girişi", 17,
                "Dar giriş demirleri bebek arabasıyla ve tekerlekli sandalyeyle geçişi güçleştiriyor.",
                "Giriş genişletilir ve iki yanda kısa, görünür sınır bırakılır.", "Yeni kapı açıklığı yerinde ölçüldü.", 2),
            ["accessible_parking"] = new("accessible_parking", "Sağlık Müdürlüğü otoparkı", "erişilebilir park cebi", 23,
                "İdari binanın yakınındaki park cebinde güvenli yan iniş alanı ve belirgin işaret yok.",
                "Kapıya yakın park cebinde iniş şeridi, işaret ve düz yaya bağlantısı hazırlanır.", "Yaya bağlantısının kotu yeniden ölçüldü.", 3),
            ["west_park_gate"] = new("west_park_gate", "Parkın batı girişi", "geniş park kapısı", 17,
                "Batı kapısındaki açıklık, tekerlekli sandalye ile parka doğrudan girmeyi engelliyor.",
                "Demirler arasındaki açıklık genişletilerek düz yaya yoluna bağlanır.", "Kapı genişliği yerinde ölçüldü.", 2),
            ["square_accessible_parking"] = new("square_accessible_parking", "Kuzey Meydanı park cebi", "güvenli yan iniş alanı", 23,
                "Park yerinin yanındaki engel, araçtan tekerlekli sandalyeye geçmek için gereken alanı kapatıyor.",
                "Engel kaldırılır, serbest iniş şeridi ve park işareti eklenir.", "İniş şeridinin genişliği yeniden ölçüldü.", 3),
            ["south_rest_point"] = new("south_rest_point", "Güney yürüyüş yolu", "destekli dinlenme bankı", 16,
                "Yürüyüş yolundaki alçak oturaktan kalkarken destek alınabilecek bir kolçak bulunmuyor.",
                "Sırtlıklı ve kolçaklı bank yaya cebi içinde sabitlenir.", "Bankın bağlantıları yeniden sıkıldı.", 2),
            ["east_tree_grate"] = new("east_tree_grate", "Doğu Mahallesi yaya yolu", "hemzemin ağaç ızgarası", 14,
                "Açık ağaç dibine beyaz baston ucu veya küçük tekerlek takılabiliyor.",
                "Ağaç kökü korunarak boşluk yaya yoluyla aynı hizada kapatılır.", "Izgara kenarının yüksekliği düzeltildi.", 2),
            ["north_quiet_area"] = new("north_quiet_area", "Kuzey Mahallesi dinlenme cebi", "sakin mola alanı", 26,
                "Çevredeki gürültüden uzaklaşmak isteyen duyusal hassasiyeti olan kişiler için bu bölgede sakin yer yok.",
                "Yaya yolundan ulaşılabilen bir oturma cebi ve perdeleme eklenir.", "Perde panellerinin bağlantıları güçlendirildi.", 3),
            ["emergency_board"] = new("emergency_board", "Kuzey Meydanı", "afet bilgi panosu", 21,
                "Toplanma yerindeki eski pano karanlıkta okunmuyor ve elektrik kesilince kapanıyor.",
                "Bataryalı ve güneş panelli afet panosu kurulur. Bilgi karanlıkta da okunur.", "Akü bölmesinin su yalıtımı yenilendi.", 3),
            ["clear_drain"] = new("clear_drain", "Dere Caddesi doğu kaldırımı", "mazgal temizliği", 15,
                "Mazgal yaprakla dolmuş. Sağanakta yağmur suyu yola geri taşıyor.",
                "Mazgal temizlenir ve yaprak tutucu takılır. Su birikintisi daha hızlı çekilir.", "Ekip biriken çamuru da temizledi.", 2),
            ["ihl_square_light"] = new("ihl_square_light", "Ihlamur Hizmet Meydanı", "meydan aydınlatması", 15,
                "Meydanın batı girişindeki arızalı armatür akşamları geçişi karanlık bırakıyor.",
                "Armatür ve kablo yenilenerek girişteki aydınlatma geri getirilir.", "Kablo bağlantısında su yalıtımı yenilendi.", 2),
            ["ihl_walk"] = new("ihl_walk", "Ihlamur yaya bağlantısı", "düz yaya geçişi", 19,
                "Oturma ceplerine ulaşan taşlar yerinden oynamış ve tekerlekli geçişi aksatıyor.",
                "Taşlar sökülür, alt tabaka düzeltilir ve yüzey yeniden döşenir.", "Döşeme altındaki gevşek tabaka sıkıştırıldı.", 3),
            ["ihl_market"] = new("ihl_market", "Ihlamur pazar girişi", "pazar bekleme sundurması", 23,
                "Pazar girişindeki bekleme noktasında yağmur ve güneşten korunacak yer bulunmuyor.",
                "Geçişi açık tutan bir sundurma ve bir oturma sırası kurulur.", "Sundurma ayaklarının bağlantıları güçlendirildi.", 3),
            ["ihl_cycle"] = new("ihl_cycle", "Atölye Parkı", "güvenli bisiklet parkı", 16,
                "Parkın girişine bırakılan bisikletler yaya yolunu daraltıyor.",
                "Parkın kenarına bisiklet kadrosunu kilitlemeye uygun demirler yerleştirilir.", "Zayıf bağlantı noktaları yeniden açıldı.", 2),
            ["ihl_bench"] = new("ihl_bench", "Güney yerleşimi", "dinlenme bankı", 14,
                "Konutlara çıkan yolda kullanılabilir bir dinlenme bankı kalmamış.",
                "Yürüyüş hattının kenarına kollu, sağlam bir bank yerleştirilir.", "Yeni oturak taşıyıcıları sabitlendi.", 2),
            [TactileDistrictProjects[0]] = TactileDistrictProject(TactileDistrictProjects[0], "Kuzeybatı kaldırımları"),
            [TactileDistrictProjects[1]] = TactileDistrictProject(TactileDistrictProjects[1], "Kuzeydoğu kaldırımları"),
            [TactileDistrictProjects[2]] = TactileDistrictProject(TactileDistrictProjects[2], "Güneybatı kaldırımları"),
            [TactileDistrictProjects[3]] = TactileDistrictProject(TactileDistrictProjects[3], "Güneydoğu kaldırımları")
        };

    private static ProjectDefinition TactileDistrictProject(string id, string place) => new(id, place,
        "hissedilebilir yaya ağı", 25,
        "Kaldırımlarda bastonla izlenebilen bir güzergâh yok. Yaya geçitleri ve durak kenarları ayırt edilemiyor.",
        "Bu bölgenin kaldırımlarına boyuna kılavuz şeritler, geçit ve durak yaklaşımlarına noktalı uyarı yüzeyleri döşenir.",
        "Döşeme ekibi geçit yaklaşımındaki noktaların konumunu yeniden ölçtü.", 3);

    public static IReadOnlyDictionary<string, OfferDefinition> Offers { get; } =
        new Dictionary<string, OfferDefinition>
        {
            ["economy"] = new OfferDefinition("economy", "Ekonomik teklif", 85, 18, "Düşük bedel, uzun süre"),
            ["balanced"] = new OfferDefinition("balanced", "Dengeli teklif", 100, 12, "Maliyet ve süre dengeli"),
            ["fast"] = new OfferDefinition("fast", "Hızlı teslim", 115, 8, "Kısa süre, ek maliyet")
        };

    public static IReadOnlyList<PersonDefinition> People { get; } = Array.AsReadOnly(new[]
    {
        new PersonDefinition("Elif", "Site evlerinden hastaneye", "Tekerlekli sandalye kullanıyor.", "ramp", "signal"),
        new PersonDefinition("Mert", "Çınar Parkı Durağı'ndan Adliye Sarayı'na", "Az görüyor, dokunsal ve sesli yönlendirmeden yararlanıyor.",
            "tactile", "signal", "shelter"),
        new PersonDefinition("Nermin", "Çınar Parkı girişi ve durak arasında", "Uzun süre ayakta kalmakta ve sıcakta yürümekte zorlanıyor.",
            "shade", "shelter")
    });

    public ProgressState State { get; }

    public Procurement() : this(new ProgressState()) { }

    public Procurement(ProgressState state)
    {
        State = state ?? throw new ArgumentNullException(nameof(state));
    }

    public int OriginalInspections => ProjectIds.Take(OriginalProjectCount).Count(State.Inspections.Contains);
    public bool CanEvaluate => (State.Generated != null ? State.Inspections.Count >= 5 : OriginalInspections == OriginalProjectCount) &&
        State.Improvements.Count >= 3;

    public static int OfferCost(string id, string offerId)
    {
        double multiplier = Offers[offerId].Percent / 100d;
        return (int)Math.Round(Projects[id].Cost * multiplier, MidpointRounding.AwayFromZero);
    }

    public bool Inspect(string id)
    {
        if (State.Finance.Failed || id == null || !Projects.ContainsKey(id) || !IsProjectAvailable(State, id) ||
            State.Inspections.Contains(id)) return false;
        State.Inspections.Add(id);
        State.Budget = Math.Min(MaximumBudget, State.Budget + InspectionReward);
        return true;
    }

    public bool OpenTender(string id)
    {
        if (State.Finance.Failed || id == null || !IsProjectAvailable(State, id) || !State.Inspections.Contains(id) ||
            State.Improvements.Contains(id) || State.Contracts.ContainsKey(id))
            return false;

        State.Contracts.Add(id, new ActiveContract { Stage = Tender, Remaining = TenderSeconds });
        return true;
    }

    public bool Award(string id, string offerId)
    {
        if (State.Finance.Failed || id == null || offerId == null || !Offers.TryGetValue(offerId, out var offer)
            || !IsProjectAvailable(State, id) || !State.Contracts.TryGetValue(id, out var contract) || contract.Stage != OffersReady)
            return false;

        int cost = OfferCost(id, offerId);
        if (State.Budget < cost) return false;

        State.Budget -= cost;
        State.Contracts[id] = new ActiveContract
        {
            Stage = Construction,
            Remaining = offer.Duration,
            Total = offer.Duration,
            Offer = offerId,
            Cost = cost,
            Issue = ConstructionStartedMessage
        };
        return true;
    }

    public IReadOnlyList<ProcurementEvent> Tick(float delta)
    {
        if (delta <= 0 || float.IsNaN(delta) || float.IsInfinity(delta) || State.Contracts.Count == 0)
            return Array.Empty<ProcurementEvent>();

        List<ProcurementEvent> events = null;
        foreach (string id in ProjectIds)
        {
            if (!State.Contracts.TryGetValue(id, out var contract) || contract.Stage == OffersReady) continue;

            var project = Projects[id];
            contract.Remaining -= delta;
            if (contract.Stage == Tender)
            {
                if (contract.Remaining <= ClockTolerance)
                {
                    contract.Remaining = 0;
                    contract.Stage = OffersReady;
                    (events ??= new List<ProcurementEvent>()).Add(new ProcurementEvent(id, OffersReady, $"{ProjectTitle(id)} için teklifler geldi."));
                }
                continue;
            }

            if (!contract.IssueTriggered && contract.Remaining <= contract.Total * 0.5f + ClockTolerance)
            {
                contract.IssueTriggered = true;
                contract.Remaining += project.Delay;
                contract.Issue = $"Saha sorunu · {project.ConstructionIssue} (+{project.Delay} sn)";
                (events ??= new List<ProcurementEvent>()).Add(new ProcurementEvent(id, "issue", $"{ProjectTitle(id)} · {contract.Issue}"));
            }

            if (contract.Remaining > ClockTolerance) continue;

            State.Improvements.Add(id);
            State.ContractHistory[id] = new CompletedContract { Offer = contract.Offer, Cost = contract.Cost, Issue = contract.Issue };
            State.Contracts.Remove(id);
            (events ??= new List<ProcurementEvent>()).Add(new ProcurementEvent(id, "completed", $"{ProjectTitle(id)} tamamlandı ve alan yeniden açıldı."));
        }

        if (events == null) return Array.Empty<ProcurementEvent>();
        return events;
    }

    public JourneyImpact Impact(PersonDefinition person)
    {
        var completed = new List<string>();
        var remaining = new List<string>();
        foreach (string id in person.Needs)
        {
            if (State.Improvements.Contains(id)) completed.Add(id);
            else remaining.Add(id);
        }
        return new JourneyImpact(completed, remaining);
    }

    public PlanReport Report()
    {
        var report = new PlanReport
        {
            Completed = ProjectIds.Where(State.Improvements.Contains).ToArray(),
            Remaining = ProjectIds.Where(id => IsProjectAvailable(State, id) && !State.Improvements.Contains(id)).ToArray(),
            Budget = State.Budget,
            Earned = State.OpeningBudget + State.Inspections.Count * InspectionReward + State.LegacyGrantUnits + State.Finance.TaxCollected
        };

        foreach (string id in report.Completed)
        {
            int estimate = Projects[id].Cost;
            report.Estimated += estimate;
            report.Spent += State.ContractHistory.TryGetValue(id, out var contract) ? contract.Cost : estimate;
        }

        foreach (var person in CityPeople)
        {
            switch (Impact(person).Level)
            {
                case "DESTEKLENİYOR": report.Supported++; break;
                case "KISMİ": report.Partial++; break;
                default: report.Waiting++; break;
            }
        }
        return report;
    }
}
