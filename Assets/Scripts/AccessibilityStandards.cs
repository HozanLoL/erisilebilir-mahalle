using System.Collections.Generic;

public readonly struct StandardReference
{
    public string Code { get; }
    public string Rule { get; }

    public StandardReference(string code, string rule)
    {
        Code = code;
        Rule = rule;
    }
}

public static class AccessibilityStandards
{
    private static readonly Dictionary<string, StandardReference> Cards = new()
    {
        ["ramp"] = new("TS 9111 · Bina Giriş Rampası",
            "Rampa eğimi en fazla %6–%8, net genişlik en az 100 cm olmalı; iki yanda kesintisiz tutunma korkuluğu ve düz sahanlık bulunmalıdır."),
        ["tactile"] = new("TS 12576 · Kılavuz Yüzey",
            "Görme engelli yayalar için bina girişine uzanan boyuna kılavuz şeritler yüksek renk kontrastıyla kesintisiz döşenmelidir."),
        ["tactile_nw"] = new("TS 12576 · Bölgesel Hissedilebilir Ağ",
            "Kaldırım ekseninde boyuna kılavuz şeritler, yaya geçidi ve durak yaklaşımlarında ise 60 cm derinlikte noktalı uyarı yüzeyi kullanılır."),
        ["tactile_ne"] = new("TS 12576 · Bölgesel Hissedilebilir Ağ",
            "Kılavuz izler kavşak dönüşlerinde noktalı uyarı karosuyla birleşerek beyaz bastonla güvenli yön değiştirmeyi sağlar."),
        ["tactile_sw"] = new("TS 12576 · Bölgesel Hissedilebilir Ağ",
            "Park ve konut kaldırımlarındaki hissedilebilir yüzeyler kesintisiz süreklilik ilkesiyle durak ve geçitlere bağlanmalıdır."),
        ["tactile_se"] = new("TS 12576 · Bölgesel Hissedilebilir Ağ",
            "Sarı yüksek kontrastlı hissedilebilir yüzeyler hem az gören hem de beyaz baston kullanan yayalara eş zamanlı kılavuzluk eder."),
        ["shelter"] = new("TS 12576 · Erişilebilir Durak",
            "Durak bekleme alanında yağmur/güneş koruması, kolçaklı oturma yeri ve en az 90 × 120 cm tekerlekli sandalye bekleme alanı bulunmalıdır."),
        ["shade"] = new("Evrensel Tasarım · Dinlenme Cebi",
            "Gölgeli dinlenme alanları ana yaya akışını daraltmadan yan cep olarak tasarlanmalı, eşlikçi ve sandalye boşluğu bırakmalıdır."),
        ["signal"] = new("TS 12576 · Sesli ve Işıklı Yaya Sinyali",
            "Sinyalize yaya geçitlerinde görme engelliler için sesli/titreşimli uyarı, işitme engelliler için yüksek görünürlüklü ışıklı gösterge birlikte yer almalıdır."),
        ["drainage"] = new("TS 12576 · Hemzemin Drenaj Izgarası",
            "Yaya güzergâhındaki drenaj ızgaraları zeminle aynı kotta olmalı; baston ucu ve tekerlek sıkışmaması için yarık genişliği 1,3 cm’yi geçmemelidir."),
        ["rain_garden"] = new("TS 12576 · Kaymaz ve Drenajlı Zemin",
            "Yağmur suyu yönetimi yaya yolunda su birikintisi ve kayma riskini önleyerek her mevsimde güvenli yürüyüş yüzeyi oluşturur."),
        ["sidewalk"] = new("TS 12576 · Kesintisiz Kaldırım & Rampa",
            "Kaldırım net yaya genişliği en az 150 cm, yüzey kot farkı en fazla 6 mm olmalı; geçitlerde bordür rampası ve araç engelleyici baba bulunmalıdır."),
        ["boarding"] = new("5378 s. Kanun & TS 12576 · Seviyeli Biniş",
            "Toplu taşıma duraklarında alçak tabanlı otobüsle hemzemin biniş platformu, kontrast güvenlik şeridi ve sesli/görsel hat bildirimi sağlanmalıdır."),
        ["playground"] = new("UNICEF & Evrensel Tasarım · Kapsayıcı Oyun",
            "Oyun alanlarında darbe emici düz kauçuk zemin ve tekerlekli sandalye hizasında erişilebilir oyun panelleri tüm çocukların birlikte oynamasını sağlar."),
        ["wayfinding"] = new("TS 9111 & BM CRPD Md. 9 · Yönlendirme",
            "Bilgi ve yönlendirme panoları göz hizasında (120–160 cm), parlama yapmayan mat yüzeyde ve yüksek kontrastlı puntolarla konumlandırılmalıdır."),
        ["assembly"] = new("TS 9111 · Erişilebilir Toplanma Alanı",
            "Afet toplanma alanlarına basamaksız ulaşılabilmeli; işitme engelliler için görsel uyarı ışığı ve açık tabela desteği bulunmalıdır."),
        ["winter"] = new("TS 12576 · Kış Erişilebilirliği",
            "Buzlanma ve kar birikimi baston, yürüteç ve tekerlekli sandalye hareketini durdurur; ısıtmalı/temiz yaya ağı yıl boyu kesintisiz erişim sunar."),
        ["street_lighting"] = new("TS 12576 · Yaya Yolu Aydınlatması",
            "Yaya yollarında homojen ve kamaşma yapmayan aydınlatma, az gören bireylerin yüzey değişimlerini ve engelleri akşamları seçebilmesini sağlar."),
        ["water_fountain"] = new("TS 9111 · Çift Kotlu İçme Çeşmesi",
            "Kamusal çeşmelerde ayakta kullanımın yanı sıra tekerlekli sandalye ve çocuklar için 75–85 cm yükseklikte, diz boşluklu ikinci musluk bulunmalıdır."),
        ["cycle_parking"] = new("TS 12576 · Engelsiz Yaya Koridoru",
            "Bisiklet park demirleri yaya koridorunun dışındaki ceplere yerleştirilerek görme engelli yayaların çarpma ve takılma riski ortadan kaldırılır."),
        ["lookout_rail"] = new("TS 9111 · Güvenlik Korkuluğu",
            "Kot farkı bulunan seyir ve yürüyüş kenarlarında 90–100 cm yükseklikte, tekerlek durdurucu etekli koruyucu korkuluk yer almalıdır."),
        ["recycling"] = new("TS 12576 · Donatı Yerleşim Kuralı",
            "Atık ve ayrıştırma kutuları yaya akış çizgisinin dışına, erişilebilir yükseklikte ve renk-sembol ayrımıyla yerleştirilmelidir."),
        ["picnic_area"] = new("Evrensel Tasarım · Erişilebilir Masa",
            "Piknik masalarında en az bir kenar tekerlekli sandalye yanaşmasına uygun açık diz boşluğuna (en az 70 cm yükseklik) sahip olmalıdır."),
        ["school_pavement"] = new("TS 12576 & UNESCO · Okul Yaklaşımı",
            "Okul giriş yollarında kırık ve çökük kaplamalar düzeltilerek tüm öğrencilerin tek bir ana girişten güvenle okula ulaşması sağlanmalıdır."),
        ["greenway_access"] = new("TS 12576 · Yeşil Koridor Geçişi",
            "Patika ve drenaj geçişlerinde kaymaz, en az 120 cm genişliğinde düz köprü döşemesi ve kenar tutamağı kesintisiz hareket sağlar."),
        ["tree_grate"] = new("TS 12576 · Hemzemin Ağaç Izgarası",
            "Kaldırım kenarındaki ağaç çukurları zeminle aynı seviyede koruyucu ızgarayla kapatılarak baston ve tekerlek takılması önlenmelidir."),
        ["east_tree_grate"] = new("TS 12576 · Hemzemin Ağaç Izgarası",
            "Ağaç dipleri yaya yolunu daraltmadan hemzemin ızgara ile kaplanmalı; açık toprak çukuru ve çıkıntılı bordür bırakılmamalıdır."),
        ["rest_bench"] = new("TS 12576 · Kolçaklı Dinlenme Bankı",
            "Yürüyüş hatlarında 100–200 m aralıklarla 45 cm oturma yüksekliğinde, sırtlıklı ve kalkmayı kolaylaştıran kolçaklı banklar yer almalıdır."),
        ["south_rest_point"] = new("TS 12576 · Yan Cep Dinlenme Noktası",
            "Dinlenme bankları yürüyüş yolunu kapatmayacak biçimde yan cebe alınmalı; kolçak desteği ve yanında tekerlekli sandalye bekleme cebi bulunmalıdır."),
        ["quiet_garden"] = new("Evrensel Tasarım · Duyusal Mola Alanı",
            "Gürültüden ve yoğun uyaranlardan etkilenen bireyler için bitkisel perdelemeli, yaya yoluna bağlı sakin dinlenme cepleri tasarlanmalıdır."),
        ["north_quiet_area"] = new("Evrensel Tasarım · Duyusal Mola Alanı",
            "Mahalle ölçeğindeki sakin mola alanları kaldırıma doğrudan bağlanmalı, gürültü azaltıcı perde ve kolçaklı oturma birimi sunmalıdır."),
        ["stop_light"] = new("TS 12576 · Durak Aydınlatması",
            "Toplu taşıma duraklarındaki yeterli gece aydınlatması hem az gören yayaların biniş kenarını görmesini hem de işaret dili iletişimini destekler."),
        ["wide_gate"] = new("TS 9111 · Geniş Park Girişi",
            "Park ve bahçe giriş kapıları tekerlekli sandalye, bebek arabası ve rehber köpekli geçişler için net en az 100–120 cm açıklığa sahip olmalıdır."),
        ["west_park_gate"] = new("TS 9111 · Geniş Park Girişi",
            "Dar turnike ve geçitler yerine basamaksız, en az 120 cm net genişlikte park girişleri tüm komşuların parka eşit erişimini sağlar."),
        ["accessible_parking"] = new("TS 9111 · Erişilebilir Otopark",
            "Erişilebilir araç park yeri en az 250 cm park + 150 cm taralı yan iniş-biniş koridoru ve dikey bilgilendirme tabelasıyla ayrılmalıdır."),
        ["square_accessible_parking"] = new("TS 9111 · Meydan Erişilebilir Park",
            "Kamusal meydan girişine en yakın noktada ayrılmış, engelsiz iniş şeritli ve yüksek kontrastlı mavi zeminli erişilebilir park cebi gereklidir."),
        ["emergency_board"] = new("BM CRPD Md. 9 · Çok Kanallı Afet Panosu",
            "Acil durum bilgilendirmesi yalnızca sesli anonsla sınırlı kalmamalı; işitme engelliler için güneş enerjili, gece okunabilen görsel panolarla desteklenmelidir."),
        ["clear_drain"] = new("TS 12576 · Engelsiz Kaldırım Bakımı",
            "Tıkanmış mazgallar ve yüzey birikintileri kaldırım erişilebilirliğini bozar; düzenli bakım hemzemin yaya güvenliğinin ayrılmaz parçasıdır."),
        ["ihl_square_light"] = new("TS 12576 · Meydan Aydınlatması",
            "Kent meydanlarında kesintisiz aydınlatma, akşam saatlerinde görsel yön bulmayı ve işaret diliyle iletişimi kolaylaştırır."),
        ["ihl_walk"] = new("TS 12576 · Düzgün Meydan Kaplaması",
            "Yerinden oynamış döşeme taşları tekerlekli sandalye ve baston kullanıcıları için düşme riski oluşturur; yüzey düzgünlüğü 6 mm toleransta tutulmalıdır."),
        ["ihl_market"] = new("Evrensel Tasarım · Korunaklı Bekleme",
            "Pazar ve kamusal hizmet girişlerinde yağmur-güneş korumalı, oturma destekli ve geniş geçişli bekleme alanları tüm kullanıcıları kapsar."),
        ["ihl_cycle"] = new("TS 12576 · Yaya ve Bisiklet Ayrımı",
            "Park girişlerinde bisiklet park ceplerinin yaya akışından ayrılması görme engelli bireyler için güvenli dolaşım koridoru oluşturur."),
        ["ihl_bench"] = new("TS 12576 · Destekli Konut Yolu Bankı",
            "Konut güzergâhlarında kolçaklı ve sırtlıklı banklar yaşlı, koltuk değnekli ve çabuk yorulan bireylerin bağımsız dış mekân kullanımını artırır."),
    };

    public static StandardReference ForProject(string projectId)
    {
        if (projectId != null && Cards.TryGetValue(projectId, out var reference))
            return reference;
        return new StandardReference("TS 9111 & TS 12576 · Erişilebilir Tasarım",
            "Kamusal yaya alanları basamaksız, kesintisiz, yüksek kontrastlı ve farklı engel gruplarının bağımsız kullanımına uygun olmalıdır.");
    }

    public static bool HasDedicatedCard(string projectId) =>
        projectId != null && Cards.ContainsKey(projectId);
}
