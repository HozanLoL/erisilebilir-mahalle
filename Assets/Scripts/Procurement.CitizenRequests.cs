using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

internal enum CitizenRequestStatus { Received, Inspected, Tender, OffersReady, Construction, Resolved }

[JsonObject(MemberSerialization.OptIn)]
internal sealed class CitizenRequest
{
    [JsonProperty("project")] internal string ProjectId { get; set; }
    [JsonProperty("received_at")] internal float ReceivedAt { get; set; }
    [JsonProperty("read")] internal bool Read { get; set; }
}

[JsonObject(MemberSerialization.OptIn)]
internal sealed class CitizenRequestInbox
{
    internal const float DeliveryInterval = 32f;
    [JsonProperty("delivery_seconds")] internal float DeliverySeconds { get; set; } = DeliveryInterval;
    [JsonProperty("entries")] internal List<CitizenRequest> Entries { get; } = new();
    [JsonProperty("tracked_project")] internal string TrackedProjectId { get; set; }
    internal int Unread => Entries.Count(entry => !entry.Read);
}

public sealed partial class ProgressState
{
    [JsonProperty("citizen_requests")] internal CitizenRequestInbox CitizenRequests { get; } = new();
}

public sealed partial class Procurement
{
    private static readonly string[] FirstRequests =
        { "ramp", "tactile_nw", "boarding", "ihl_walk", "ihl_market" };

    internal static bool IsAccessibilityRequest(string id) => id is
        "ramp" or "tactile" or "tactile_nw" or "tactile_ne" or "tactile_sw" or "tactile_se" or
        "shelter" or "shade" or "signal" or "sidewalk" or "boarding" or "playground" or
        "wayfinding" or "winter" or "picnic_area" or "school_pavement" or "greenway_access" or
        "tree_grate" or "rest_bench" or "quiet_garden" or "wide_gate" or "accessible_parking" or
        "emergency_board" or "ihl_walk" or "ihl_market" or "ihl_bench" or
        "west_park_gate" or "square_accessible_parking" or "south_rest_point" or "east_tree_grate" or "north_quiet_area";

    internal void SeedCitizenRequests()
    {
        if (State.Finance.Failed || State.CitizenRequests.Entries.Count != 0)
            return;
        foreach (string id in FirstRequests.Concat(ProjectIds.Where(IsAccessibilityRequest)))
        {
            if (TryReceiveRequest(id) && State.CitizenRequests.Entries.Count == 3)
                break;
        }
    }

    internal bool AdvanceCitizenRequests(float delta, bool heavyRain)
    {
        if (State.Finance.Failed || delta <= 0f || !float.IsFinite(delta))
            return false;

        var inbox = State.CitizenRequests;
        if (delta < inbox.DeliverySeconds)
        {
            inbox.DeliverySeconds -= delta;
            return false;
        }

        inbox.DeliverySeconds = CitizenRequestInbox.DeliveryInterval;
        // Give accessibility four out of five routine deliveries while both groups have work.
        bool prioritizeAccess = inbox.Entries.Count % 5 != 4;

        // The saved inbox and city seed determine the next request.
        int start = (int)(((long)State.CareerSeed + State.CitySeed + inbox.Entries.Count * 11L) % ProjectIds.Count);
        return TryReceiveRoutineRequest(prioritizeAccess, heavyRain, start) ||
            TryReceiveRoutineRequest(!prioritizeAccess, heavyRain, start);
    }

    private bool TryReceiveRoutineRequest(bool accessibility, bool heavyRain, int start)
    {
        if (!accessibility && heavyRain &&
            (TryReceiveRequest("drainage") || TryReceiveRequest("clear_drain") || TryReceiveRequest("rain_garden")))
            return true;

        for (int scanned = 0; scanned < ProjectIds.Count; scanned++)
        {
            string id = ProjectIds[(start + scanned) % ProjectIds.Count];
            if (IsAccessibilityRequest(id) == accessibility && TryReceiveRequest(id))
                return true;
        }
        return false;
    }

    private bool TryReceiveRequest(string id)
    {
        var entries = State.CitizenRequests.Entries;
        if (!IsProjectAvailable(State, id) || State.Improvements.Contains(id) || State.Contracts.ContainsKey(id) ||
            entries.Exists(entry => entry.ProjectId == id))
            return false;
        entries.Add(new CitizenRequest { ProjectId = id, ReceivedAt = (float)State.CityMinutes });
        return true;
    }

    internal CitizenRequestStatus RequestStatus(string project)
    {
        if (State.Improvements.Contains(project))
            return CitizenRequestStatus.Resolved;
        if (State.Contracts.TryGetValue(project, out var contract))
            return contract.Stage switch
            {
                Tender => CitizenRequestStatus.Tender,
                OffersReady => CitizenRequestStatus.OffersReady,
                Construction => CitizenRequestStatus.Construction,
                _ => CitizenRequestStatus.Inspected
            };
        return State.Inspections.Contains(project) ? CitizenRequestStatus.Inspected : CitizenRequestStatus.Received;
    }
}

internal readonly struct CitizenMessage
{
    internal readonly string Author;
    internal readonly string Subject;
    internal readonly string Body;

    private CitizenMessage(string author, string subject, string body) => (Author, Subject, Body) = (author, subject, body);

    internal static CitizenMessage For(string project) => project switch
    {
        "ramp" => new("Elif", "Hastane girişine rampa", "Kontrole geldiğimde girişteki basamak yüzünden sandalyemle kapıya ulaşamadım. Kaldırımdan kapıya kadar kesintisiz bir geçiş yapılabilir mi?"),
        "tactile" => new("Mert", "Kapıya giden yolu bulamıyorum", "Kaldırımdan binanın kapısına giden yönü bastonla takip etmek zor. Girişe kadar uzanan hissedilebilir bir şerit çok işime yarar."),
        "tactile_nw" => new("Cem", "Kuzeybatıda kılavuz şerit yok", "Kuzeybatıdaki kaldırımlarda beyaz bastonla düz ilerlemek zor oluyor. Geçide yaklaşınca yönümü bulmak için yere hissedilebilir bir şerit döşenebilir mi?"),
        "tactile_ne" => new("İlknur", "Kuzeydoğuda durak kenarı belirsiz", "Kuzeydoğu mahallesinde durakta beklerken kaldırımın nerede bittiğini bastonla ayırt edemiyorum. Yaklaşma bölümüne noktalı uyarı karoları rica ediyorum."),
        "tactile_sw" => new("Baran", "Güneybatıdaki geçide ulaşamıyorum", "Güneybatı sokaklarında hangi köşenin yaya geçidine çıktığını anlamakta zorlanıyorum. Kaldırıma yönü gösteren kabartmalı bir hat eklenebilir mi?"),
        "tactile_se" => new("Rıza", "Güneydoğudaki yaya hattı eksik", "Güneydoğu mahallesinde bir kaldırımdan diğerine geçince izlediğim hat kesiliyor. Kavşak ve duraklara kadar hissedilebilir kılavuz yüzey istiyoruz."),
        "shelter" => new("Nermin", "Durakta yağmur altında kalıyoruz", "Yürüteç kullanıyorum ve ayakta uzun süre bekleyemiyorum. Yağmurda kuru bir oturma yeri bulamayınca otobüse binmeden eve döndüm. Durakta korunaklı bir oturak yapılabilir mi?"),
        "shade" => new("Hülya", "Park girişinde gölge eksik", "Hareket kısıtlılığım nedeniyle yürürken sık sık mola veriyorum. Öğlen park girişindeki banklar güneşte kalıyor. Yola devam edebilmek için gölgeli bir oturma alanına ihtiyacım var."),
        "signal" => new("Ozan", "Yaya ışığını duyamıyorum", "Geçiş sırasının geldiğini ışığı göremediğimde anlayamıyorum. Kavşağa sesli yaya sinyali eklenebilir mi?"),
        "drainage" => new("Ece", "Sağanakta caddeyi su basıyor", "Yağmur bastırınca cadde kenarındaki su yaya geçidine kadar geliyor. Karşı kaldırıma geçmek için yolumuzu değiştirmek zorunda kalıyoruz."),
        "rain_garden" => new("Derya", "Parkın köşesinde su birikiyor", "Yağmurdan sonra parkın alçak kısmına su doluyor ve patikaya taşıyor. Bu köşede suyu tutacak bitkili bir alan olabilir mi?"),
        "sidewalk" => new("Zeynep", "Yüksek bordür geçişi kesiyor", "Batı Caddesi’nde tekerlekli sandalyemin ön tekerlekleri bordürde takılıyor. Karşıya tek başıma geçebilmem için kaldırıma hizalı bir rampa ve düz kaplama gerekiyor."),
        "boarding" => new("Sibel", "Otobüse geçişte seviye farkı", "Otobüs yanaştığında durakla kapı arasında yükseklik farkı kalıyor. Düz bir biniş yeri yapılırsa kendi başıma binebilirim."),
        "playground" => new("Arda’nın annesi Gül", "Oyun alanına herkes ulaşabilsin", "Çocuklar birlikte oynamak istiyor ama bazı oyunlara basamakla ulaşılıyor. Tekerlekli sandalyeyle kullanılabilecek bir oyun bölümü rica ederiz."),
        "wayfinding" => new("Hasan", "Danışma girişini bulamadım", "Az görüyorum. Sağlık Müdürlüğü girişindeki küçük yazıları kaldırımdan okuyamadım ve yanlış kapıya gittim. Büyük yazılı, yüksek kontrastlı bir yön levhası yardımcı olur."),
        "assembly" => new("Suat", "Toplanma yeri belli olmuyor", "Komşularla konuşurken afet sonrası nerede buluşacağımızı kimsenin iyi bilmediğini fark ettik. Meydandaki sınır ve giriş daha belirgin olabilir mi?"),
        "winter" => new("Vedat", "Soğukta kaldırımlar buzlanıyor", "Bastonla yürürken buzlu kaldırımda dengemi kaybettim. Kışın sağlık ocağına kadar güvenle gidebileceğim bir yaya yolu gerekiyor."),
        "street_lighting" => new("Murat", "Ara sokak karanlık kalıyor", "Akşam eve dönerken kaldırımın bu bölümünde önümdeki çukuru son anda gördüm. Sokak lambasının onarılmasını rica ediyorum."),
        "water_fountain" => new("Nihan", "Yürüyüş yolundaki çeşme", "Uzun yürüyüşte su dolduracak bir yer aradık, çeşmeyi kullanamadık. Çalışır ve çocukların da ulaşabileceği bir çeşme çok iyi olur."),
        "cycle_parking" => new("Gökçe", "Bisiklet bağlayacak yer yok", "Parkta bisikleti bağlayacak yer bulamayınca insanlar girişe bırakıyor. Yaya yolunu açık tutacak bir bisiklet parkı istiyoruz."),
        "lookout_rail" => new("Duygu", "Seyir alanındaki korkuluk eksik", "Manzaraya bakan kenarda korkuluk kesiliyor. Çocuklarla yaklaşırken tedirgin oluyoruz."),
        "recycling" => new("Pınar", "Ayrı atık kutuları istiyoruz", "Kâğıt, cam ve diğer atıkların hepsi aynı yere bırakılıyor. Mahalleye ayrı kutular konursa evde ayırdıklarımızı getirebiliriz."),
        "picnic_area" => new("Musa", "Piknik masasına yanaşamıyorum", "Masa çimin ortasında kalmış. Sandalyemle rahat yanaşabileceğim düz bir yol ve oturma boşluğu bırakılabilir mi?"),
        "school_pavement" => new("Sena", "Okul yolunda tekerlekler takılıyor", "Okul girişine giderken tekerlekli sandalyem gevşek taşlara takıldı. Tek başıma ilerleyebilmek için girişteki döşemenin düz ve sağlam olması gerekiyor."),
        "greenway_access" => new("Meryem", "Patikanın girişi zor geçiliyor", "Yürüteçle patikaya girmek istedim ama girişteki kot farkını aşamadım. Yeşil alana basamaksız ulaşabileceğim düz bir bağlantı gerekiyor."),
        "tree_grate" => new("Kerem", "Ağaç dibi kaldırımda açık", "Ağacın çevresindeki boşluğa bastonum takıldı. Boşluk, ağaca zarar vermeden kaldırım seviyesinde kapatılabilir mi?"),
        "rest_bench" => new("Hatice", "Kalkmaya destek olan bir bank", "Park yolunda dinlenmek için oturdum ama tutunacak kol olmadığı için kalkmakta zorlandım. Sırt ve kol desteği olan bir bank rica ediyorum."),
        "quiet_garden" => new("Deniz’in babası Ali", "Parkta sessiz bir köşe", "Otizmli çocuğum parkta gürültüden bunaldığında kısa bir mola vermek istiyor. Parktan ayrılmadan dinlenebileceğimiz sakin bir köşe olabilir mi?"),
        "stop_light" => new("Osman", "Durak lambası yanmıyor", "Akşam vardiyasından dönerken durağın ışığı sönüktü. Kaldırım kenarını ve yaklaşan otobüsü seçmek zor oluyor."),
        "wide_gate" => new("Burak", "Park kapısından geçemiyorum", "Park girişinde tekerlekli sandalyem kapının açıklığına sığmadı. Eşiksiz ve daha geniş bir giriş olursa parka kendi başıma girebilirim."),
        "accessible_parking" => new("Buse", "Park yerinde yana açılacak boşluk yok", "Arabadan sandalyeye geçebilmem için kapının yanında boşluk gerekiyor. Binaya yakın park yerlerinden biri buna uygun düzenlenebilir mi?"),
        "west_park_gate" => new("Şeyma", "Batı kapısı sandalyem için dar", "Parkın batı kapısı evime daha yakın ama sandalyem oradan geçmiyor. Her seferinde parkın etrafını dolaşmam gerekiyor."),
        "square_accessible_parking" => new("Bahar", "Meydanda araçtan inemiyorum", "Aracımı meydana yakın yere bıraktığımda kapı tarafındaki beton engel sandalyemi açmamı önlüyor. Kapının yanında boş bir iniş alanı gerekli."),
        "south_rest_point" => new("Nihat", "Yürüyüş yolundaki bankta kolçak yok", "Güney yolunda mola verdim ama oturaktan kalkmak için birinden yardım istedim. Tutunabileceğim kolçaklar olursa bu yolu daha rahat kullanırım."),
        "east_tree_grate" => new("İsmail", "Bastonum ağaç dibine takıldı", "Doğu Mahallesi’nde yaya yolunun hemen kenarında açık bir ağaç çukuru var. Zeminle aynı seviyede bir ızgara geçişi güvenli kılar."),
        "north_quiet_area" => new("Ceyda", "Kuzeyde sakin mola alanı var mı?", "Çocuğum gürültüden yorulduğunda yakında oturup sakinleşebileceğimiz bir yer bulamıyoruz. Mahallede yaya yoluna bağlı bir dinlenme alanı istiyoruz."),
        "emergency_board" => new("Leyla", "Afet panosu karanlıkta okunmuyor", "İşitme engelliyim ve anonsları duyamıyorum. Elektrik kesildiğinde de okunabilen bir afet panosu olursa toplanma yerini ve yapılacakları öğrenebilirim."),
        "clear_drain" => new("Ezgi", "Mazgal yaprakla kapanmış", "Kaldırımın yanındaki mazgalın üstü yaprak dolu. Son yağmurda su çekilmek yerine kaldırıma yayıldı. Temizlenmesini rica ederim."),
        "ihl_square_light" => new("Taylan", "Meydanın batı girişi karanlık", "İşten çıktığımda meydanın batı girişindeki lamba yanmıyordu. Meydandan geçerken kaldırımın kenarını seçemiyoruz."),
        "ihl_walk" => new("Melike", "Meydandaki taşlar yerinden oynamış", "Oturma yerlerine giden yolda tekerlerim oynayan taşlara takıldı. Bu kısa bağlantı yeniden düz döşenebilir mi?"),
        "ihl_market" => new("Gülay", "Pazar girişinde gölgelik", "Yürüteçle pazara gidiyorum. Ayakta uzun süre bekleyemediğim için yolu daraltmayan, gölgeli bir oturma alanına ihtiyacım var."),
        "ihl_cycle" => new("İlyas", "Park girişine bisiklet bırakılıyor", "Bisikletleri bağlayacak yer olmadığı için girişte birikiyorlar. Kenarda güvenli bir bisiklet parkı olursa geçiş rahatlar."),
        "ihl_bench" => new("Hayri", "Konut yolundaki bank kırık", "Bastonla yokuşu çıkarken bu bankta dinleniyorum. Tahtası kırılınca mola verecek yer kalmadı. Bankı onarabilir misiniz?"),
        _ => new("Mahalle sakini", Procurement.Projects[project].ShortName, Procurement.Projects[project].Issue)
    };
}
