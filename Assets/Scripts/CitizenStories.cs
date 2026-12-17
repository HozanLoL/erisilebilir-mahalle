internal enum CitizenPerspective
{
    General,
    Wheelchair,
    Walker,
    WhiteCane,
    GuideDog,
    Deaf,
    SensorySensitive,
    Crutches
}

// The phone shows the original report. A neighbour can describe the same place from another perspective.
internal static class CitizenStories
{
    internal static string Describe(string project, string speaker, bool wheels, bool walker) =>
        Describe(project, speaker, wheels ? CitizenPerspective.Wheelchair : walker ? CitizenPerspective.Walker : CitizenPerspective.General);

    internal static string Describe(string project, string speaker, CitizenPerspective perspective)
    {
        if (perspective != CitizenPerspective.General)
        {
            string experience = OwnExperience(project, perspective);
            if (experience != null)
                return experience;
        }

        // Keep the same story when the player returns to this neighbour or reloads the city.
        uint voice = 0;
        foreach (char letter in speaker)
            voice = unchecked(voice * 31 + letter);

        string Pick(string first, string second) => (voice & 1) == 0 ? first : second;
        return project switch
        {
            "ramp" => (voice % 4) switch
            {
                0 => "Ablam tekerlekli sandalye kullanıyor. Dün hastaneye gittik. Kapının önünde basamak vardı. Ablam içeri giremedi. Buraya bir rampa yapabilir misin?",
                1 => "Babam yürüteç kullanıyor. Hastanenin girişinde yürütecini basamağın üstüne çıkaramadı. Kapıya kadar düz bir yol olsa kendi başına girebilir.",
                2 => "Kardeşim tekerlekli sandalye kullanıyor. Hastanede doktor onu bekliyordu ama merdiveni aşamadık. Girişe rampa lazım.",
                _ => "Bugün annemle hastaneye gittik. Annem tekerlekli sandalyesiyle ilk basamakta kaldı. O da herkes gibi ön kapıdan girebilsin istiyorum."
            },
            "boarding" => (voice % 4) switch
            {
                0 => "Oğlum tekerlekli sandalye kullanıyor. Otobüs geldi ama kapı duraktan yüksekte kaldı. Oğlum binemedi, birlikte eve döndük.",
                1 => "Teyzem görme engelli. Durakta otobüsün numarası ekranda yazıyor ama sesli söylenmiyor. Teyzem geçen gün kendi otobüsünü kaçırdı.",
                2 => "Dedem yürüteçle yürüyor. Otobüse binerken aradaki yüksek basamağı çıkamadı. Durakla kapı aynı hizada olabilir mi?",
                _ => "Arkadaşım akülü sandalye kullanıyor. Birlikte maça gidecektik. Otobüs kapısına kadar geldik ama tekerlekler yukarı çıkamadı."
            },
            "tactile_nw" => (voice % 4) switch
            {
                0 => "Babam görme engelli. Kuzeybatıdaki kaldırımda beyaz bastonuyla takip edebileceği kabartmalı bir yol yok. Bu yüzden geçidi bulamadı.",
                1 => "Görme engelli ablamla yürüdük. Kuzeybatıdaki köşede sarı çizgi yok. Ablam bastonuyla geçide giden yolu bulamadı.",
                2 => "Dayım görme engelli. Kuzeybatıdaki kaldırımda hangi yöne döneceğini anlamıyor. Yerdeki kabartmalı şerit onu geçide götürebilir.",
                _ => "Komşum beyaz baston kullanıyor. Kuzeybatıdaki sokakta geçidi ararken köşeyi geçti. Bastonuyla izleyebileceği bir şerit yapılabilir mi?"
            },
            "tactile" => Pick("Teyzem görme engelli. Adliyeye giderken bastonuyla izlediği şerit kapıdan önce bitti. Girişi bulamadı.",
                "Abim beyaz baston kullanıyor. Adliyenin önünde ona yol gösterecek kabartmalı çizgi yok. Kapıya kadar uzansa çok iyi olur."),
            "tactile_ne" => Pick("Annem görme engelli. Kuzeydoğudaki durakta kaldırımın bittiğini fark edemedi. Kenara kabartmalı uyarı taşları lazım.",
                "Kuzenim beyaz baston kullanıyor. Kuzeydoğudaki durakta nerede durması gerektiğini anlayamadı. Yerdeki kabartmalı noktalar ona yolun kenarını gösterebilir."),
            "tactile_sw" => Pick("Görme engelli arkadaşım güneybatıdaki köşede geçidi aradı. Bastonuyla takip edebileceği bir çizgi olmadığı için geçidi bulamadı.",
                "Annem beyaz baston kullanıyor. Güneybatıdaki sokakta hangi yolun geçide çıktığını anlayamıyor. Yere kabartmalı şerit ekleyebilir misin?"),
            "tactile_se" => Pick("Kardeşim görme engelli. Güneydoğuda karşıya geçince bastonuyla izlediği şerit kesildi. Durağın yönünü bulamadı.",
                "Görme engelli amcamın güneydoğudaki durağa giderken izlediği kabartmalı yol yarıda bitiyor. Yolun devamını da yapabilir misin?"),
            "shelter" => Pick("Annem yürüteç kullanıyor. Duraktaki tek bank yağmurda ıslanınca oturamadı. Ayakta da uzun süre bekleyemediği için eve döndük.",
                "Dedem bastonla yürüyor. Yağmur yağınca otobüsü beklerken oturabileceği kuru bir yer kalmıyor. Bankın üstü kapatılsa çok iyi olur."),
            "shade" or "ihl_market" => Pick("Babam koltuk değnekleriyle yürüyor. Biraz oturup dinlenmesi gerekiyor ama burada bütün banklar güneş altında. Gölgede bir yer yapabilir misin?",
                "Anneannem yürüteç kullanıyor. Sıcakta yorulunca oturacak gölgeli bir yer bulamadık. Yolumuza devam edemedik."),
            "signal" => Pick("Kardeşim görme engelli. Yaya ışığı yeşile döndü ama ses çıkmadı. Kardeşim geçiş sırasının kendisine geldiğini anlayamadı.",
                "Annem görme engelli. Kavşaktaki ışık ses vermediği için karşıya ne zaman geçeceğini başkasına sormak zorunda kalıyor."),
            "drainage" or "clear_drain" => Pick("Ablam tekerlekli sandalye kullanıyor. Yağmurda su geçidi kapladı. Tekerleklerinin önündeki çukuru göremediği için geri döndü.",
                "Dedem beyaz bastonuyla yürürken burada biriken suyun altında kaldırımın kenarını bulamadı. Suyun akacağı yolu açabilir misin?"),
            "rain_garden" => Pick("Kardeşim sandalyeyle parka geliyor. Yağmurdan sonra su patikaya taşıyor. Tekerlekleri çamura saplanınca geri döndük.",
                "Babam yürüteçle yürürken parkta su biriken köşeyi geçemiyor. Yağmur suyunu çiçeklerin olduğu tarafa yönlendirebilir miyiz?"),
            "sidewalk" => Pick("Arkadaşım tekerlekli sandalye kullanıyor. Karşıya geçtik ama kaldırım çok yüksekti. Arkadaşım yolda kaldı. Kenara rampa gerekiyor.",
                "Annem yürütecini yüksek kaldırıma çıkaramadı. Burada kırık taşlar da var. Yolu düzeltip kaldırıma rampa ekleyebilir misin?"),
            "playground" => Pick("Kızım tekerlekli sandalye kullanıyor. Tekerlekleri çakıla saplandı. Arkadaşları oynarken o parkın girişinde kaldı.",
                "Yeğenim yürüteç kullanıyor. Oyun alanındaki basamağı geçemiyor. O da arkadaşlarının yanına kendi başına gidebilsin istiyorum."),
            "wayfinding" => Pick("Babam az görüyor. Sağlık Müdürlüğündeki küçük yazıları okuyamadı ve yanlış kapıya gitti. Büyük harfli bir tabela yardımcı olur.",
                "Ablam az görüyor. Danışmayı gösteren açık renkli yazılar duvarla aynı renkte görünüyor. Harfleri büyütüp koyu renkle yazabilir miyiz?"),
            "assembly" or "emergency_board" => Pick("Kardeşim işitme engelli. Anonsu duyamadı. Hava karardığında panoyu da okuyamadı. Nereye gideceğini gösteren ışıklı bir levha lazım.",
                "Teyzem işitme engelli. Herkes anonsu dinleyip yürümeye başladı. Teyzem nerede buluşacağımızı öğrenemedi. Bilgiyi görebilmesi gerekiyor."),
            "winter" => Pick("Annem baston kullanıyor. Kaldırım buz tutunca bastonu kaydı. O gün sağlık ocağına kadar gidemedik.",
                "Kuzenim tekerlekli sandalye kullanıyor. Buzlu yolda tekerlekleri kaydı. Güvenle geçebileceği bir yol açabilir misin?"),
            "street_lighting" or "ihl_square_light" or "stop_light" => Pick("Abim az görüyor. Buradaki lamba yanmayınca kaldırımın ucunu seçemiyor. Akşam eve dönerken ayağı takıldı.",
                "Teyzem işitme engelli. Konuşurken yüzümü görmesi gerekiyor. Burası karanlık olduğu için dudaklarımı okuyamadı. Lambayı onarabilir misin?"),
            "water_fountain" => Pick("Kardeşim tekerlekli sandalyesinden çeşmeye uzanamadı. Kendi suyunu kendisi doldurmak istiyor.",
                "Arkadaşım koltuk değneği kullanıyor. Buradaki çeşme çalışmayınca su almak için çok daha uzağa yürümek zorunda kaldı."),
            "cycle_parking" or "ihl_cycle" => Pick("Ablam görme engelli. Girişte yolun ortasına bırakılan bisiklete bastonu takıldı. Bisikletler için ayrı bir yer lazım.",
                "Eşim tekerlekli sandalye kullanıyor. Bisikletleri girişe bırakmışlar. Sandalyeyle geçecek yer bulamadık."),
            "lookout_rail" => Pick("Babam az görüyor. Seyir yerinde korkuluğun bittiğini fark edemedi. Kenara çok yaklaşınca korktuk.",
                "Anneannem bastonla yürürken korkuluğa tutunuyor. Burada korkuluk yarıda bitince manzarayı görmeden geri döndük."),
            "recycling" => Pick("Görme engelli arkadaşım camı hangi kutuya atacağını dokunarak anlamak istiyor. Ayrı kutulara kabartmalı işaretler koyabilir miyiz?",
                "Kardeşim az görüyor. Kâğıtla camı evde ayırıyoruz ama burada ayrı kutular bulamadık. Kutulara büyük işaretler de ekler misin?"),
            "picnic_area" => Pick("Kuzenim tekerlekli sandalyesiyle çimde ilerleyemedi. Piknikte aynı masaya oturamadık. Masaya kadar düz bir yol lazım.",
                "Teyzem tekerlekli sandalye kullanıyor. Masanın etrafı sabit banklarla çevrili. Teyzem de yanımıza gelebilsin diye bir tarafı açık kalabilir mi?"),
            "school_pavement" or "ihl_walk" => Pick("Kardeşim tekerlekli sandalye kullanıyor. Küçük ön tekerlekleri oynayan taşların arasına sıkıştı. Bu yolu düzeltebilir misin?",
                "Arkadaşım koltuk değnekleriyle yürüyor. Buradaki taşlardan biri ayağının altında oynadı. Az daha düşüyordu."),
            "greenway_access" => Pick("Dedem yürüteçle yürüyüş yoluna girmek istedi ama girişte basamak var. Yolu düz bir şekilde bağlayabilir misin?",
                "Ablam tekerlekli sandalyesiyle patikaya ulaşamadı. Yolun başındaki yüksek kenar yüzünden birlikte gezemedik."),
            "tree_grate" or "east_tree_grate" => Pick("Babam görme engelli. Beyaz bastonunun ucu ağacın dibindeki boşluğa sıkıştı. Oraya düz bir ızgara koyabilir misin?",
                "Kardeşimin tekerlekli sandalyesinin ön tekeri ağacın yanındaki çukura girdi. Çukurun üstü kaldırımla aynı hizada olmalı."),
            "rest_bench" or "south_rest_point" => Pick("Annem yürüteç kullanıyor. Bankta dinlendi ama kalkarken tutunacak bir yer bulamadı. Banka kolçak ekler misin?",
                "Dedem bastonla yürüyor. Oturduktan sonra kalkarken bankın yanlarına tutunması gerekiyor. Buradaki bankın kolçakları yok."),
            "ihl_bench" => Pick("Babam bastonla yokuşu çıkarken burada dinlenirdi. Bank kırıldığından beri yolun yarısında kalıyor.",
                "Anneannem yürüteç kullanıyor. Buradaki bank kırıldığı için mola veremiyor. Bankı onarabilir misin?"),
            "quiet_garden" or "north_quiet_area" => Pick("Oğlum otizmli. Gürültü çok geldiğinde kulaklarını kapatıp biraz sessizlik istiyor. Yakında sakin bir yer olsa sonra oyuna dönebilir.",
                "Kız kardeşim otizmli. Kalabalığın sesi onu yoruyor. Dün eve erken döndük. Burada sessiz bir köşede dinlenebilseydi biraz daha kalabilirdik."),
            "wide_gate" or "west_park_gate" => Pick("Yeğenim tekerlekli sandalye kullanıyor. Parkın girişinde iki tekeri birden kapıya takıldı. Arkadaşlarına ulaşmak için parkın etrafını dolaştık.",
                "Babam akülü sandalyesiyle parkın kapısından geçemedi. Tekerlekleri iki yana da değiyor. Eşiksiz ve geniş bir giriş yapabilir misin?"),
            "accessible_parking" or "square_accessible_parking" => Pick("Annem tekerlekli sandalye kullanıyor. Arabayı park ettik ama kapının yanında sandalyeyi açacak yer yoktu. Annem arabadan inemedi.",
                "Abim arabadan tekerlekli sandalyesine geçmek istedi. Yan tarafta boş yer olmadığı için kapıyı tam açamadık."),
            _ => CitizenMessage.For(project).Body
        };
    }

    private static string OwnExperience(string project, CitizenPerspective perspective) => perspective switch
    {
        CitizenPerspective.Wheelchair => project switch
        {
            "ramp" => "Hastanenin kapısına kadar geldim. Tekerleklerim basamağa takıldı. Bir rampa olsa tek başıma içeri girebilirim.",
            "boarding" => "Otobüs yanaştı ama kapı duraktan yüksekte kaldı. Tekerleklerim o basamağı aşamadı. Ben de otobüse binmek istiyorum.",
            "sidewalk" or "greenway_access" => "Yolun kenarı çok yüksek. Tekerleklerim oraya takılınca geri dönmek zorunda kaldım. Düz bir geçiş lazım.",
            "school_pavement" or "ihl_walk" => "Tekerleklerim gevşek taşların arasına takıldı. Yol düz olsa kendi başıma geçebilirim.",
            "tree_grate" or "east_tree_grate" => "Ön tekerim ağacın dibindeki boşluğa girdi. Oraya kaldırımla aynı yükseklikte bir ızgara lazım.",
            "wide_gate" or "west_park_gate" => "Parkın kapısında iki tekerim de kenarlara dayandı. İçeri giremedim. Girişi genişletebilir misin?",
            "picnic_area" => "Çimde tekerleklerim ilerlemedi. Arkadaşlarımın oturduğu masaya ulaşamadım. Masaya kadar düz bir yol yapılabilir mi?",
            _ => null
        },
        CitizenPerspective.Walker => project switch
        {
            "ramp" => "Yürütecimi hastanenin basamağına kaldırınca tutunacak yerim kalmıyor. Kapıya kadar bir rampa yapabilir misin?",
            "boarding" => "Yürütecimle otobüsün basamağını çıkamadım. Durakla kapı aynı yükseklikte olsa kendi başıma binebilirim.",
            "sidewalk" or "greenway_access" => "Yürütecimi bu yüksek kenardan geçiremiyorum. Buradan basamaksız geçebilir miyim?",
            "school_pavement" or "ihl_walk" => "Yürütecimin bir ayağı oynayan taşa denk geldi. Dengemi kaybettim. Taşları düzeltir misin?",
            "tree_grate" or "east_tree_grate" => "Yürütecimin ayağı ağacın yanındaki çukura takıldı. Bu boşluğu düz bir ızgarayla kapatabilir misin?",
            "south_rest_point" or "rest_bench" => "Yürüteçle biraz yürüyüp burada dinleniyorum. Bankın kolçağı olmayınca kendi başıma kalkamıyorum.",
            "shelter" => "Yürütecimle uzun süre ayakta bekleyemiyorum. Yağmurda bank ıslanınca oturamadım. Durağa bir çatı lazım.",
            _ => null
        },
        CitizenPerspective.WhiteCane => project switch
        {
            "tactile" => "Beyaz bastonumla adliyeye gelirken kabartmalı yol kapıdan önce bitiyor. Girişe kadar kesintisiz kılavuz yüzey yapabilir misin?",
            "tactile_nw" or "tactile_ne" or "tactile_sw" or "tactile_se" => "Görme engelliyim. Kaldırımda beyaz bastonumla takip edebileceğim kabartmalı şerit ve geçit uyarı noktaları yok; yönümü bulmakta zorlanıyorum.",
            "signal" => "Yaya ışığının yeşile döndüğünü göremiyorum. Kavşağa sesli yaya sinyali eklenirse karşıya tek başıma geçebilirim.",
            "boarding" => "Durakta hangi otobüsün geldiğini göremiyorum. Sesli duyuru ve kabartmalı bekleme sınırı olursa otobüsümü kaçırmam.",
            "tree_grate" or "east_tree_grate" => "Beyaz bastonumun ucu kaldırımdaki açık ağaç çukuruna takıldı. Zeminle aynı hizada bir ızgara çok güvenli olur.",
            "cycle_parking" or "ihl_cycle" => "Yaya yolunun ortasına bırakılan bisikletlere bastonum takılıyor. Bisikletler için ayrı bir park cebi yapabilir misin?",
            "drainage" or "clear_drain" => "Yağmurda biriken suyun altında kaldırım kenarını bastonumla ayırt edemiyorum. Suyun akacağı hattı açabilir misin?",
            "winter" => "Kaldırım buz tutunca hem bastonum kayıyor hem adımlarım güvensizleşiyor. Isıtmalı bir yaya yolu kışın çok işimize yarar.",
            "recycling" => "Hangi geri dönüşüm kutusunun cam ya da kâğıt olduğunu dokunarak anlayabilmem için ayrı ve kabartmalı kutular gerekiyor.",
            _ => null
        },
        CitizenPerspective.GuideDog => project switch
        {
            "tactile" or "tactile_nw" or "tactile_ne" or "tactile_sw" or "tactile_se" => "Rehber köpeğim geçitleri bulmama yardım ediyor ama kaldırımda kılavuz şerit ve uyarı noktaları da olursa ikimiz için yol çok daha güvenli olur.",
            "signal" => "Rehber köpeğim beni geçidin kenarında durduruyor ama ışık rengini ayırt edemez. Karşıya geçmek için sesli yaya sinyaline ihtiyacımız var.",
            "boarding" => "Rehber köpeğimle otobüse binerken durakla kapı arasında yükseklik farkı kalıyor, sefer de sesli söylenmiyor. Düz biniş ve sesli duyuru çok yardımcı olur.",
            "sidewalk" or "school_pavement" or "ihl_walk" => "Kırık taşlar ve kaldırıma park eden araçlar yüzünden rehber köpeğim beni araç yoluna yaklaştırmak zorunda kalıyor. Kaldırımı açıp düzeltebilir misin?",
            "cycle_parking" or "ihl_cycle" => "Girişe bırakılan bisikletler yolu daraltıyor; rehber köpeğimle yan yana geçecek alan kalmıyor. Ayrı bisiklet parkı yapabilir misin?",
            "tree_grate" or "east_tree_grate" => "Kaldırımdaki açık ağaç çukuru hem benim adımım hem rehber köpeğimin patisi için tehlikeli. Üstünü dar aralıklı ızgarayla kapatabilir misin?",
            "drainage" or "clear_drain" => "Sağanakta geçitte derin su birikince rehber köpeğimle yolumuzu değiştirmek zorunda kalıyoruz. Mazgal ve yağmur hattını düzenleyebilir misin?",
            "winter" => "Kışın buzlanan kaldırımda rehber köpeğimin patileri kayıyor, ikimiz de düşme tehlikesi yaşıyoruz. Buz tutmayan bir kaldırım ağı çok rahatlatır.",
            _ => null
        },
        CitizenPerspective.Deaf => project switch
        {
            "assembly" or "emergency_board" => "Sağırım, sesli anonsları duyamıyorum. Elektrik kesilince karanlık panoyu da okuyamıyorum; aydınlatmalı bir afet bilgi panosu şart.",
            "street_lighting" or "ihl_square_light" or "stop_light" => "İşitme engelliyim; iletişim için karşındakinin yüzünü ve işaret dilini görmem gerekiyor. Burası karanlık kalınca anlaşmak çok zorlaşıyor.",
            "signal" => "Geçiş süresini net ve belirgin bir görsel sinyalle takip etmek istiyorum. Kavşaktaki sinyali hem görsel hem sesli yenileyebilir misin?",
            "boarding" => "Duraktaki sesli anonsları duyamıyorum. Otobüsün hangi hatta olduğunu ve kaç dakika kaldığını gösteren okunaklı bir ekran çok yardımcı olur.",
            "wayfinding" => "Girişteki yazılar çok küçük ve yönlendirme tek kanallı. Büyük yazılı, belirgin görsel yön levhaları koyarsan hiç sormadan yolumu bulurum.",
            _ => null
        },
        CitizenPerspective.SensorySensitive => project switch
        {
            "quiet_garden" or "north_quiet_area" => "Trafik ve kalabalık sesi beni çok yoruyor; gürültü önleyici kulaklığım bile bazen yetmiyor. Parkta sakin bir mola köşesi olsa çok rahatlarım.",
            "shade" or "ihl_market" => "Kalabalıkta yorulduğumda kenarda gölgeli, sakin bir oturma alanı bulamıyorum. Kısa bir mola verecek köşe ekleyebilir misin?",
            "rest_bench" or "south_rest_point" or "ihl_bench" => "Yürüyüş sırasında biraz nefeslenip sakinleşmek için yol kenarında düzenli bir dinlenme bankına ihtiyacım var.",
            "wayfinding" => "Karmaşık tabelalar bunaltıcı oluyor. Sade, net ve kolay okunan bir yön haritası mahallede kendimi çok daha güvende hissettirir.",
            _ => null
        },
        CitizenPerspective.Crutches => project switch
        {
            "ramp" => "Önkol koltuk değneklerimle hastane girişindeki basamağı çıkmak çok zor. Kapıya kadar güvenli bir rampa yapabilir misin?",
            "sidewalk" or "greenway_access" => "Yüksek kaldırım kenarı ve kırık taşlar koltuk değneklerimin dengesini bozuyor. Düz ve basamaksız bir geçiş gerekiyor.",
            "school_pavement" or "ihl_walk" => "Oynayan kaldırım taşlarında koltuk değneğimin ucu kayıyor. Taşları aynı yükseklikte sabitleyebilir misin?",
            "winter" => "Buzlu kaldırımda koltuk değneklerim kaydığı için dışarı çıkamıyorum. Kışın buz tutmayan yaya yolu çok büyük destek olur.",
            "shade" or "ihl_market" or "shelter" => "Koltuk değnekleriyle uzun süre yürüyünce sık mola vermem gerekiyor. Gölgeli ve yağmurdan koruyan bir oturma alanı ekler misin?",
            "rest_bench" or "south_rest_point" or "ihl_bench" => "Oturduktan sonra koltuk değneklerimle ayağa kalkabilmek için mutlaka kolçaklı bir banka ihtiyacım var.",
            _ => null
        },
        _ => null
    };
}
