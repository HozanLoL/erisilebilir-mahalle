using UnityEngine;

public static partial class NeighborhoodWorld
{
    private static void BuildExpandedDistricts(Transform world, Material paving, Material cobbles)
    {
        var district = Group("Dere Caddesi ve yeni mahalle alanları", world, Vector3.zero);
        var buildings = Group("Yeni mahalle binaları", district, Vector3.zero);
        var board = Surface("Mahalle tabelası", new Color32(35, 68, 73, 255));
        var pole = Surface("Cadde donatısı", new Color32(72, 87, 88, 255));
        var amber = Surface("Armatür", new Color32(236, 223, 173, 255));
        var bench = Surface("Park oturağı", new Color32(129, 91, 57, 255));
        var bark = Surface("Koru ağaç gövdesi", new Color32(97, 77, 55, 255));
        var leaf = Surface("Koru yaprağı", new Color32(74, 107, 70, 255));
        var brightLeaf = Surface("Genç yaprak", new Color32(111, 143, 86, 255));
        var deepLeaf = Surface("Koyu koru yaprağı", new Color32(56, 82, 59, 255));

        AddHealthOffice(buildings, paving, board);
        AddResidence(buildings, "Dere konutları", "Pastel-Apartman", new Vector3(61f, 0f, 16.8f),
            new Vector3(12f, 17.5f, 8.1f), 180f, 8.69f, paving);
        var westHouse = AddResidence(buildings, "Batı konutları", "Mustakil-Ev", WestServiceHouseCenter,
            new Vector3(11f, 7.5f, 11f), 0f, HomeDrives[0].yMin, paving, driveway: HomeDrives[0], cobbles: cobbles, editable: false);
        RegisterFacility(westHouse.name, Buildings[^1], HomeDrives[0].yMin);
        var rearWestHouse = AddResidence(buildings, "Batı konutları arka ev", "Mustakil-Ev", new Vector3(-66.2f, 0f, -13.6f),
            new Vector3(6.1f, 5.5f, 5.4f), 0f, -10.16f, paving, editable: false);
        RegisterFacility(rearWestHouse.name, Buildings[^1], -10.16f);
        AddSchool(buildings, "Çınar Ortaokulu Ek Bina", "ÇINAR ORTAOKULU  ·  EK BİNA",
            new Vector3(35.2f, SidewalkHeight, -35.7f), 24.5f, paving, board);
        AddOffStreetPaving("Drenaj şantiye cebi", district, 43f, -6.75f, 8.7f, 2.1f, .023f, paving);
        foreach (var location in new[] {
            new Vector3(-49.28f, SidewalkHeight, 5.2f), new Vector3(41.8f, SidewalkHeight, 8.25f),
            new Vector3(62f, SidewalkHeight, -5.18f), new Vector3(-4.7f, SidewalkHeight, 37f),
            new Vector3(4.7f, SidewalkHeight, -40f)
        })
            AddStreetLamp(district, location, pole, amber);
        AddStreetSign(district, new Vector3(40.1f, SidewalkHeight, 4.95f), "DERE CD.", 0f, pole, board);
        AddStreetSign(district, new Vector3(-47.2f, SidewalkHeight, -5.55f), "BATI CD.", 180f, pole, board);
        AddStreetSign(district, new Vector3(6.85f, .020f, 36.04f), "SU PARKI", 0f, pole, board);
        AddStreetSign(district, new Vector3(-14.9f, .020f, 37.32f), "ÇINAR PARKI", 0f, pole, board);
        BuildParkConnections(district, paving, bench, pole);
        BuildParkPlayground(district);
        BuildAssemblySquareFurniture(district, bench, pole);
        var trees = new[] {
            new Vector3(12f, 0f, 40.5f), new Vector3(22.8f, 0f, 38.4f), new Vector3(18.5f, 0f, 42.1f),
            new Vector3(-28.8f, 0f, 32f), new Vector3(-20.2f, 0f, 40f), new Vector3(-25.6f, 0f, 40.5f),
            new Vector3(47.8f, 0f, -12.9f), new Vector3(66.4f, 0f, -23.5f),
            new Vector3(-60.3f, 0f, 8.3f), new Vector3(51.8f, 0f, 19.6f),
            new Vector3(-14.6f, 0f, -37.4f), new Vector3(8.0f, 0f, -27.5f)
        };
        for (int index = 0; index < trees.Length; index++)
            AddTree(district, trees[index], .86f + (index % 4) * .11f, bark, deepLeaf, leaf, brightLeaf, true);

        BuildCityBlocks(district, paving, board, bench, pole);
    }

    private static void BuildInfrastructure(string id, Transform site)
    {
        var metal = Surface("Altyapı çeliği", new Color32(55, 67, 69, 255));
        var pale = Surface("Yerel beton", new Color32(177, 177, 157, 255));
        var green = Surface("Altyapı yeşili", new Color32(66, 108, 76, 255));
        var gold = Surface("Saha uyarı sarısı", new Color32(224, 170, 57, 255));
        switch (id)
        {
            case "drainage":
                for (int inlet = -1; inlet <= 1; inlet++)
                {
                    if (RuntimeCustomMeshLoader.HasEmh("YagmurIzgarasi"))
                    {
                        AddEmhModel("YagmurIzgarasi", "Zeminle hizalı yağmur suyu ızgarası", site,
                            new Vector3(inlet * 2.5f, .021f, 3.21f), new Vector3(.64f, .025f, .40f), 0f);
                        continue;
                    }
                    var grate = Group("Zeminle hizalı yağmur suyu ızgarası", site, new Vector3(inlet * 2.5f, .027f, 3.21f));
                    Box("Izgara çerçevesi", grate, Vector3.zero, new Vector3(.64f, .012f, .4f), metal);
                    for (int slot = -3; slot <= 3; slot++)
                        Box("Kısa ızgara kanalı", grate, new Vector3(.075f * slot, .009f, 0f),
                            new Vector3(.03f, .005f, .3f), pale);
                }
                InfrastructureBoard(site, new Vector3(-2.7f, 0f, -.5f), "YAĞMUR SUYU HATTI", metal, green);
                break;
            case "rain_garden":
                var earth = Surface("Yağmur bahçesi toprağı", new Color32(94, 74, 57, 255));
                Primitive(PrimitiveType.Cylinder, "Bitkilendirilmiş su tutma çanağı", site, new Vector3(0f,.018f, .8f),
                    new Vector3(5.35f, .012f, 3.75f), earth, false);
                for (int index = 0; index < 13; index++)
                {
                    float angle = index * (Mathf.PI * 2f / 13f);
                    var groundPoint = new Vector3(Mathf.Cos(angle) * 2.28f, .025f, .8f + Mathf.Sin(angle) * 1.46f);
                    string emhAsset = (index % 4) switch
                    {
                        0 => "Cali",
                        1 => "Cicek",
                        2 => "Cim",
                        _ => "Kaya"
                    };
                    if (RuntimeCustomMeshLoader.HasEmh(emhAsset))
                    {
                        Vector3 fit = emhAsset == "Cali" ? new Vector3(.75f, .62f, .70f)
                            : emhAsset == "Kaya" ? new Vector3(.65f, .48f, .58f)
                            : new Vector3(.55f, .68f, .55f);
                        AddEmhModel(emhAsset, "Yağmur bahçesi peyzajı", site, groundPoint, fit, index * 37f);
                    }
                    else
                    {
                        var point = groundPoint + Vector3.up * .205f;
                        Sphere("Yağmur bahçesi bitkisi", site, point, new Vector3(.37f, .49f + (index % 3) * .14f, .38f), green);
                        Sphere("Çiçek", site, point + Vector3.up * .25f, new Vector3(.13f, .11f, .13f), gold);
                    }
                }
                InfrastructureBoard(site, new Vector3(-2.4f, 0f, -1.5f), "YAĞMUR BAHÇESİ", metal, green);
                break;
            case "sidewalk":
                float rampStart = RepairedCrossingX - CurbRampWidth * .5f - site.position.x;
                GroundPanel("Onarılmış düz kaldırım", site, (rampStart - 2.8f) * .5f, 0f, rampStart + 2.8f, 2.26f, .007f,
                    Grain("Yeni yaya kaplaması", new Color32(169, 166, 151, 255), 18, 39, joints: true), 1.1f);
                foreach (float x in new[] { -2.8f, -.75f, rampStart + CurbRampWidth + .31f })
                {
                    Primitive(PrimitiveType.Cylinder, "Park engelleyici baba", site, new Vector3(x, .36f, 1.03f),
                        new Vector3(.13f, .36f, .13f), metal, true);
                    Primitive(PrimitiveType.Cylinder, "Görünürlük bandı", site, new Vector3(x, .57f, 1.03f),
                        new Vector3(.137f, .043f, .137f), gold, false);
                }
                AddCurbRamp(site, RepairedCrossingX, -1f);
                break;
            case "boarding":
                Box("Seviyeli biniş platformu", site, new Vector3(0f, .025f, -.42f), new Vector3(5.7f, .12f, 1.22f), pale, true);
                InfrastructureBoard(site, new Vector3(-2.25f, 0f, .23f), "D4  ·  DOĞU HATTI", metal, green);
                Group("Durak sesli uyarısı", site, new Vector3(-2.25f, 1.2f, .23f)).gameObject.AddComponent<NeighborhoodStopSignal>();
                break;
            case "playground":
                BuildPlaygroundUpgrade(site);
                break;
            case "wayfinding":
                InfrastructureBoard(site, new Vector3(0f, 0f, .72f), "SAĞLIK MÜDÜRLÜĞÜ DANIŞMA", metal, green);
                var terminal = Group("Erişilebilir bilgi panosu", site, new Vector3(1.27f, 0f, .72f));
                Box("Pano ayağı", terminal, Vector3.up * .43f, new Vector3(.27f, .86f, .25f), metal, true);
                Box("Yön haritası", terminal, Vector3.up * .97f, new Vector3(.86f, .37f, .16f), green);
                AddSignText(terminal, "MAHALLE HARİTASI", new Vector3(0f, .97f, -.086f), .022f, .78f, .20f);
                break;
            case "assembly":
                BuildAssemblyMarkings(site, metal, green, gold);
                break;
            case "winter":
                InfrastructureBoard(site, new Vector3(-1.8f, 0f, 1.68f), "ISITMA AĞI", metal, green);
                if (RuntimeCustomMeshLoader.HasEmh("IsitmaliKaldirim"))
                    AddModel(AccessModels + "03-Isitmali-Kaldirim", site, new Vector3(0.4f, 0.01f, 0.45f),
                        new Vector3(1.86f, 0.23f, 2.20f), 0f);
                break;
        }
    }

    private static void InfrastructureBoard(Transform parent, Vector3 point, string text, Material metal, Material face)
    {
        var sign = Group(text, parent, point);
        Box("Tabela ayağı", sign, new Vector3(0f, .58f, 0f), new Vector3(.095f, 1.16f, .10f), metal, true);
        Box("Bilgi levhası", sign, Vector3.up * 1.23f, new Vector3(1.65f, .32f, .09f), face);
        AddSignText(sign, text, new Vector3(0f, 1.23f, -.052f), .027f, 1.51f, .21f);
    }
}
