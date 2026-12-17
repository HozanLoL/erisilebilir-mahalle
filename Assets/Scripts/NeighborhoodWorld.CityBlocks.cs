using UnityEngine;

public static partial class NeighborhoodWorld
{
    private static void BuildCityBlocks(Transform district, Material paving, Material sign, Material wood, Material metal)
    {
        var blocks = Group("Konut yapı adaları", district, Vector3.zero);
        AddResidence(blocks, "Ihlamur apartmanı", "Pastel-Apartman", new Vector3(-64.25f, 0f, -34.9f),
            new Vector3(11.3f, 21f, 5.5f), 0f, -32.08f, paving);
        AddResidence(blocks, "Çiçek Sokak evi", "Mustakil-Ev", new Vector3(-64.65f, 0f, -20.5f),
            new Vector3(7.1f, 5.4f, 6.4f), 180f, -23.92f, paving);
        AddResidence(blocks, "Ihlamur evleri", "Mustakil-Ev", new Vector3(-64.25f, 0f, -54.1f),
            new Vector3(8.2f, 6f, 7.6f), 0f, -50.08f, paving);
        AddResidence(blocks, "Öğretmenler apartmanı", "UploadedModels/Apartman", new Vector3(61f, 0f, -36.5f),
            new Vector3(12.2f, 22.2f, 10f), 180f, -41.92f, paving);
        AddResidence(blocks, "Yelkovan apartmanı", "Pastel-Apartman", new Vector3(61f, 0f, -54.7f),
            new Vector3(9.5f, 17f, 8.2f), 0f, -50.08f, paving);
        AddResidence(blocks, "Bağlar Sokak evi", "UploadedModels/MustakilEv", new Vector3(79f, 0f, 32.8f),
            new Vector3(7.25f, 6.0f, 7.2f), 180f, 28.8f, paving);
        GroundPanel("Bağlar evi yaya bağlantısı", blocks, 78.1f, 28.8f, 4.06f, 1.4f, .023f, paving, 1.18f);
        AddResidence(blocks, "Çamlık bahçe evi", "UploadedModels/MustakilEv", new Vector3(31.25f, 0f, 40.32f),
            new Vector3(8.65f, 6.0f, 9.0f), 0f, 44.92f, paving);
        AddResidence(blocks, "Çamlık apartmanı", "Pastel-Apartman", new Vector3(26f, 0f, 55.5f),
            new Vector3(9.2f, 17.9f, 6.85f), 180f, 53.08f, paving);
        AddStreetSign(blocks, new Vector3(66.9f, 0f, 7.1f), "YELKOVAN SK.", 0f, metal, sign);
        AddStreetSign(blocks, new Vector3(-68.75f, 0f, -6.3f), "IHLAMUR SK.", 180f, metal, sign);
        AddStreetSign(blocks, new Vector3(6.8f, 0f, 45.1f), "ÇAMLIK SK.", 0f, metal, sign);
        AddBenchAlcove(blocks, new Vector3(67.4f, .021f, 9.6f), -90f, paving, wood, metal);
        AddBenchAlcove(blocks, new Vector3(-68.9f, .021f, 17.4f), 90f, paving, wood, metal);

        AddResidence(blocks, "Kestane bahçe evi", "UploadedModels/MustakilEv", new Vector3(-61.7f, 0f, 24.90f),
            new Vector3(6.2f, 5.4f, 7.4f), 0f, 30.03f, paving);
        AddResidence(blocks, "Dut sokağı konutları", "UploadedModels/Apartman", new Vector3(-61.7f, 0f, 41.45f),
            new Vector3(10f, 16f, 6.55f), 180f, 38.08f, paving);
        AddResidence(blocks, "Güney çevre konutları", "UploadedModels/Apartman", new Vector3(61f, 0f, 55.9f),
            new Vector3(9.2f, 16.5f, 5.5f), 180f, 53.08f, paving);
        AddStreetSign(blocks, new Vector3(-49.2f, 0f, 32.2f), "KESTANE SK.", 0f, metal, sign);
        AddStreetSign(blocks, new Vector3(50.7f, SidewalkHeight, 21.7f), "BAĞLAR SK.", 180f, metal, sign);
        AddDistrictProjectApproaches(blocks, paving);
    }

    private static void AddDistrictProjectApproaches(Transform blocks, Material paving)
    {
        foreach (var (x, z, width, depth) in new[]
        {
            (-49.55f, 29.0f, 1.90f, 2.8f), (-48.05f, 45.0f, 2.0f, 2.2f),
            (-34.0f, 42.3f, 2.5f, 5.24f), (37.0f, 54.54f, 2.6f, 2.92f),
            (42.1f, 27.5f, 2.2f, 2.6f), (78.1f, 43.9f, 4.2f, 2.9f),
            (-43.0f, -18.0f, 2.45f, 6.0f), (77.3f, -47.0f, 2.64f, 6.5f)
        })
            AddOffStreetPaving("Mahalle projesi yaklaşım kaldırımı", blocks, x, z, width, depth, .023f, paving);
    }

    private static void BuildCinarApartments(Transform parent, Material paving, Material cobbles, Material sign)
    {
        var site = Group("Çınar Sitesi yapı adası", parent, Vector3.zero);
        AddResidence(site, "Çınar Sitesi", "Pastel-Apartman", new Vector3(13.9f, 0f, 18.5f),
            new Vector3(10.9f, 23f, 10.5f), 180f, 5.89f, paving, sign);
        AddResidence(site, "Çınar Sitesi B Blok", "Pastel-Apartman", new Vector3(26f, 0f, 18.5f),
            new Vector3(8.6f, 18f, 9.6f), 180f, 5.89f, paving);
        AddResidence(site, "Çınar Sitesi C Blok", "Pastel-Apartman", new Vector3(24.6f, 0f, 31.2f),
            new Vector3(10.2f, 18.1f, 8.35f), 180f, 26.55f, paving);

        GroundPanel("Çınar Sitesi ortak avlu döşemesi", site, 20.4f, 25.3f, 19.2f, 2.5f, .023f, cobbles, 1.25f);
        GroundPanel("Çınar Sitesi avlu kaldırımı", site, 20.54f, 15.0f, 1.75f, 18.10f, .023f, paving, 1.18f);

        var benchWood = Surface("Çınar Sitesi avlu bankı ahşabı", new Color32(142, 96, 62, 255));
        var metal = Surface("Çınar Sitesi avlu profili", new Color32(64, 78, 69, 255));
        AddBenchAlcove(site, new Vector3(13.3f, .021f, 26.96f), 0f, paving, benchWood, metal);
        AddBenchAlcove(site, new Vector3(18.2f, .021f, 26.96f), 0f, paving, benchWood, metal);
    }

    private static void BuildDistrictTraffic(Transform world)
    {
        districtTraffic = Group("Konut sokakları trafiği", world, Vector3.zero).gameObject.AddComponent<NeighborhoodDistrictTraffic>();
        districtTraffic.Build(GeneratedLayout?.LocalTrafficLoop ?? new[]
        {
            new Vector3(WestLocalStreet, RoadGrade, NorthLocalStreet),
            new Vector3(WestLoopInnerX, RoadGrade, NorthLocalStreet),
            new Vector3(WestLoopInnerX, .014f, WestLoopSouth),
            new Vector3(WestLocalStreet, .014f, WestLoopSouth)
        });
    }
}
