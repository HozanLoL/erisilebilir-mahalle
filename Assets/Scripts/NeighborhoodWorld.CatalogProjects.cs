using UnityEngine;

public static partial class NeighborhoodWorld
{
    private static GameObject BuildCatalogProject(string id, Transform site, Transform improvement)
    {
        if (id is not ("tree_grate" or "rest_bench" or "quiet_garden" or "stop_light" or "wide_gate" or
            "accessible_parking" or "emergency_board" or "clear_drain"))
            return null;

        var issue = Group("Mevcut durum", site, Vector3.zero);
        var iron = Surface("Mahalle donatısı çeliği", new Color32(49, 66, 69, 255));
        var oak = Surface("Mahalle donatısı ahşabı", new Color32(141, 102, 69, 255));
        var mortar = Surface("Donatı taşı", new Color32(168, 160, 142, 255));
        var earth = Surface("Donatı toprağı", new Color32(86, 67, 49, 255));

        switch (id)
        {
            case "tree_grate":
                GroundPanel("Ağaç çevresi yaya cebi", site, 0f, -.06f, 2.25f, 1.85f, .023f, mortar, 1.2f);
                Box("Açık ağaç dibi", issue, new Vector3(0f, .026f, .18f), new Vector3(1.30f, .013f, 1.22f), earth);
                for (int side = -1; side <= 1; side += 2)
                    Box("Düzensiz çukur kenarı", issue, new Vector3(side * .66f, .077f, .18f), new Vector3(.12f, .11f, 1.27f), mortar, true);
                AddTree(site, new Vector3(0f, 0f, .18f), .60f, earth, parcelLeaf, parcelLeaf,
                    Surface("Ağaç taze yaprağı", new Color32(116, 137, 80, 255)), true);
                for (int slit = -5; slit <= 5; slit++)
                {
                    float x = slit * .113f;
                    foreach (float side in new[] { -1f, 1f })
                        Box("Hemzemin ızgara lameli", improvement, new Vector3(x, .026f, .18f + side * .352f),
                            new Vector3(.071f, .012f, .511f), iron);
                }
                Box("Izgara taşıyıcı çerçevesi", improvement, new Vector3(0f, .014f, .18f),
                    new Vector3(1.35f, .012f, 1.25f), earth, true);
                break;
            case "rest_bench":
                GroundPanel("Bank cebi yaya bağlantısı", site, -1.53f, 0f, 4.1f, 1.56f, .022f, parkWalkMaterial, 1.1f);
                foreach (float side in new[] { -.58f, .58f })
                    Box("Eski oturak kaidesi", issue, new Vector3(side, .19f, 0f), new Vector3(.16f, .38f, .39f), mortar, true);
                Box("Sırtlıksız oturak", issue, new Vector3(0f, .41f, 0f), new Vector3(1.51f, .09f, .40f), oak, true);
                AddBench(improvement, new Vector3(0f, .023f, 0f), 0f, oak, iron, armrests: true);
                break;
            case "quiet_garden":
                GroundPanel("Su Parkı dinlenme cebi", site, -1.19f, 0f, 4.06f, 2.68f, .025f, parkWalkMaterial, 1.1f);
                Box("Eski beton oturma bloğu", issue, new Vector3(0f, .215f, .71f), new Vector3(1.7f, .43f, .44f), mortar, true);
                AddBench(improvement, new Vector3(0f, .025f, .58f), 0f, oak, iron, armrests: true);
                BuildQuietScreen(improvement, oak, iron);
                break;
            case "stop_light":
                GroundPanel("Armatür bakım cebi", site, 0f, .46f, 1.34f, 2.20f, .024f, mortar, 1.11f);
                Box("Arızalı durak armatürü gövdesi", issue, new Vector3(0f, 1.22f, 0f), new Vector3(.11f, 2.44f, .105f), iron, true);
                Box("Işığı sönmüş armatür", issue, new Vector3(.13f, 2.43f, -.045f), new Vector3(.35f, .096f, .21f), iron)
                    .transform.localRotation = Quaternion.Euler(12f, 0f, -15f);
                AddStreetLamp(improvement, Vector3.zero, iron, Surface("Durak armatür camı", new Color32(227, 217, 181, 255)));
                break;
            case "wide_gate":
                AddParkGate(issue, .58f, iron, Surface("Dar geçiş uyarısı", new Color32(218, 147, 69, 255)));
                AddParkGate(improvement, 2.32f, iron, Surface("Açık geçiş işareti", new Color32(62, 161, 126, 255)));
                break;
            case "accessible_parking":
                BuildParkingBay(issue, false, mortar, iron);
                BuildParkingBay(improvement, true, mortar, iron);
                break;
            case "emergency_board":
                Box("Okunamayan pano kasası", issue, new Vector3(0f, 1.25f, 0f), new Vector3(1.05f, .82f, .15f), earth, true);
                Box("Pano ayağı", issue, new Vector3(0f, .47f, 0f), new Vector3(.10f, .94f, .11f), iron, true);
                var board = Surface("Acil bilgi panosu yeşili", new Color32(42, 97, 68, 255));
                board.SetColor("_EmissionColor", new Color(.035f, .19f, .10f));
                board.EnableKeyword("_EMISSION");
                InfrastructureBoard(improvement, Vector3.zero, "AFET BİLGİ  ·  TOPLANMA", iron, board);
                Box("Panonun güneş paneli", improvement, new Vector3(0f, 1.57f, 0f), new Vector3(.82f, .05f, .53f), iron)
                    .transform.localRotation = Quaternion.Euler(-21f, 0f, 0f);
                Box("Panonun akü kutusu", improvement, new Vector3(0f, .28f, .1f), new Vector3(.43f, .48f, .24f), iron, true);
                break;
            case "clear_drain":
                AddDrainCover(issue, iron);
                AddDrainCover(improvement, iron);
                var leaves = Surface("Mazgaldaki ıslak yaprak", new Color32(132, 92, 56, 255));
                for (int index = 0; index < 13; index++)
                {
                    float angle = index * 2.40f;
                    var leaf = Box("Mazgalı tıkayan yaprak", issue, new Vector3(.31f * Mathf.Cos(angle), .025f, .17f * Mathf.Sin(angle)),
                        new Vector3(.18f, .011f, .096f), index % 3 == 0 ? earth : leaves);
                    leaf.transform.localRotation = Quaternion.Euler(11f, index * 43f, index * 8f);
                }
                break;
        }
        return issue.gameObject;
    }

    private static void AddParkGate(Transform parent, float opening, Material metal, Material clearance)
    {
        if (RuntimeCustomMeshLoader.HasEmh("ParkKapisi"))
        {
            var gateRoot = Group("Park giriş kapısı", parent, Vector3.zero);
            var model = RuntimeCustomMeshLoader.InstantiateEmh("ParkKapisi", "Park giriş kapısı", gateRoot);
            model.transform.localScale = new Vector3(1.48f, 1.04f, 1.04f);
            bool wideOpen = opening >= 1.2f;
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Gate_L")
                    t.localRotation = wideOpen ? Quaternion.Euler(0f, -85f, 0f) : Quaternion.identity;
                else if (t.name == "Gate_R")
                    t.localRotation = wideOpen ? Quaternion.Euler(0f, 85f, 0f) : Quaternion.identity;
            }
            foreach (float side in new[] { -1f, 1f })
            {
                Box("Park giriş direği çarpışması", gateRoot, new Vector3(side * 1.18f, .52f, 0f), new Vector3(.18f, 1.04f, .24f), null, true);
                Box("Geçiş sınırı", gateRoot, new Vector3(side * (opening * .5f + .035f), .43f, 0f),
                    new Vector3(.07f, .85f, .13f), clearance, !wideOpen);
            }
            if (!wideOpen)
                Box("Dar kapı engeli", gateRoot, new Vector3(0f, .48f, 0f), new Vector3(opening + .2f, .96f, .14f), null, true);
            return;
        }
        float middle = (opening * .5f + 1.58f) * .5f;
        float length = 1.58f - opening * .5f;
        foreach (float side in new[] { -1f, 1f })
        {
            Box("Park giriş direği", parent, new Vector3(side * 1.59f, .52f, 0f), new Vector3(.095f, .98f, .10f), metal, true);
            Box("Park giriş kanadı", parent, new Vector3(middle * side, .61f, 0f), new Vector3(length, .078f, .094f), metal, true);
            Box("Park giriş eteği", parent, new Vector3(middle * side, .18f, 0f), new Vector3(length, .065f, .07f), metal);
            Box("Geçiş sınırı", parent, new Vector3(side * (opening * .5f + .035f), .43f, 0f),
                new Vector3(.07f, .85f, .13f), clearance, true);
        }
    }

    private static void BuildQuietScreen(Transform parent, Material wood, Material frame)
    {
        foreach (float side in new[] { -1f, 1f })
        {
            Box("Sessiz alan perde ayağı", parent, new Vector3(side * 1.36f, .86f, 1.22f), new Vector3(.07f, 1.72f, .08f), frame, true);
            Box("Sessiz alan yan bitki yatağı", parent, new Vector3(side * 1.40f, .17f, .55f), new Vector3(.44f, .34f, 1.24f), wood, true);
            foreach (float z in new[] { .10f, .53f, .96f })
            {
                if (RuntimeCustomMeshLoader.HasEmh("Cali"))
                    AddEmhModel("Cali", "Sessiz alan çalısı", parent, new Vector3(side * 1.4f, .34f, z),
                        new Vector3(.48f, .50f, .44f), z * 75f);
                else
                    Sphere("Sessiz alan çalısı", parent, new Vector3(side * 1.4f, .46f, z), new Vector3(.41f, .55f, .43f), parcelLeaf);
            }
        }
        for (int lath = -9; lath <= 9; lath++)
            Box("Ahşap perde çıtası", parent, new Vector3(lath * .14f, .92f, 1.22f), new Vector3(.12f, 1.44f, .072f), wood);
        Box("Perde taşıyıcısı", parent, new Vector3(0f, .46f, 1.24f), new Vector3(2.66f, .09f, .15f), frame, true);
    }

    private static void BuildParkingBay(Transform parent, bool improved, Material concrete, Material metal)
    {
        var paint = Surface("Park yeri çizgisi", new Color32(229, 229, 207, 255));
        var fill = improved ? Surface("Erişilebilir park yeri mavisi", new Color32(58, 98, 136, 255)) : concrete;
        GroundPanel("Sağlık Müdürlüğü park cebi", parent, 0f, 0f, 3.35f, 4.30f, .021f, fill, 1.74f);
        foreach (float side in new[] { -1f, 1f })
            Box("Park cebi kenar çizgisi", parent, new Vector3(side * 1.62f, .025f, 0f), new Vector3(.054f, .007f, 4.26f), paint);
        if (!improved)
        {
            Box("İniş alanındaki beton engel", parent, new Vector3(1.18f, .165f, .6f), new Vector3(.46f, .33f, 1.56f), metal, true);
            return;
        }
        for (int stripe = -3; stripe <= 3; stripe++)
            Box("Yan iniş şeridi işareti", parent, new Vector3(1.18f, .025f, stripe * .54f), new Vector3(.8f, .007f, .049f), paint)
                .transform.localRotation = Quaternion.Euler(0f, 36f, 0f);
        InfrastructureBoard(parent, new Vector3(-.56f, 0f, 1.98f), "ERİŞİLEBİLİR PARK", metal, fill);
    }

    private static void AddDrainCover(Transform parent, Material metal)
    {
        if (RuntimeCustomMeshLoader.HasEmh("YagmurIzgarasi"))
        {
            AddEmhModel("YagmurIzgarasi", "Mazgal kapağı", parent, new Vector3(0f, .005f, 0f),
                new Vector3(1.04f, .035f, .53f), 0f, uniform: false);
            Box("Mazgal taşıyıcı yüzeyi", parent, new Vector3(0f, .012f, 0f), new Vector3(1.04f, .016f, .53f), null, true);
            return;
        }
        Box("Mazgal boşluğu", parent, new Vector3(0f, .008f, 0f), new Vector3(1.04f, .011f, .53f), metal);
        for (int bar = -5; bar <= 5; bar++)
            Box("Mazgal çubuğu", parent, new Vector3(bar * .087f, .017f, 0f), new Vector3(.048f, .009f, .51f), metal);
    }
}
