using UnityEngine;

public static partial class NeighborhoodWorld
{
    private static void BuildGeneratedMunicipality(Transform world, Material paving)
    {
        var plan = GeneratedLayout;
        foreach (var lot in plan.Lots)
            BuildZoningLot("urban:" + lot.Name, lot.Name, lot.Footprint, lot.Sidewalk, lot.Use);

        var scenery = Group("Belediyenin meydan ve parkları", world, Vector3.zero);
        var board = Surface("Kurum levhası", new Color32(39, 75, 73, 255));
        var lens = Surface("Meydan armatür camı", new Color32(237, 208, 151, 255));
        var stone = Surface("Meydan açık bordür taşı", new Color32(171, 166, 148, 255));
        var water = Surface("Meydan su aynası", new Color32(71, 131, 146, 255));
        var bark = Surface("Kent ağacı kabuğu", new Color32(96, 75, 54, 255));
        var shade = Surface("Kent korusu gölgeli yaprağı", new Color32(60, 95, 66, 255));
        var green = Surface("Kent korusu yaprağı", new Color32(92, 129, 69, 255));
        var fresh = Surface("Kent taze yaprağı", new Color32(136, 160, 90, 255));
        var plaza = plan.Plaza;
        GroundPanel("Hizmet Meydanı taş döşemesi", scenery, plaza.center.x, plaza.center.y, plaza.width, plaza.height,
            .022f, paving, 1.15f);
        AddConnectingPaving(scenery, "Meydan ve kent caddesi yaya bağlantısı", plaza.xMin + 2.4f, 5.9f, plaza.yMin, 3f, paving);
        AddConnectingPaving(scenery, "Meydan güney yaya çıkışı", plaza.xMax - 2f, plaza.yMax,
            plan.ParallelStreets[3] - 4.08f, 2.5f, paving);
        AddStreetSign(scenery, new Vector3(plaza.xMin + 1f, .022f, plaza.yMin + 1.35f), "HİZMET MEYDANI", 0f, parcelSteel, board);
        AddStreetLamp(scenery, new Vector3(plaza.xMax - 1.1f, .022f, plaza.yMax - 1.1f), parcelSteel, lens);

        var fountain = Group("Meydan çeşmesi", scenery, new Vector3(plaza.xMin + 14.2f, .023f, plaza.yMax - 1.82f));
        Primitive(PrimitiveType.Cylinder, "Alçak taş havuz", fountain, Vector3.up * .21f, new Vector3(3.15f, .21f, 3.15f), stone, true);
        Primitive(PrimitiveType.Cylinder, "Çeşme su yüzeyi", fountain, Vector3.up * .428f, new Vector3(2.80f, .008f, 2.80f), water, false);
        AddBench(scenery, new Vector3(plaza.xMin + 4.3f, .023f, plaza.yMax - 1.2f), 180f, parcelTimber, parcelSteel, true);
        AddBench(scenery, new Vector3(plaza.xMax - 4.1f, .023f, plaza.yMax - 1.65f), 180f, parcelTimber, parcelSteel);
        AddTree(scenery, new Vector3(plaza.xMin - 1.2f, 0f, plaza.yMax - 1.7f), 1.28f, bark, shade, green, fresh, true);

        bool newLayout = plan.LayoutRevision >= GeneratedMunicipality.ExpandedLayoutRevision;
        Civic("Belediye Hizmet Binası", "BELEDİYE HİZMET BİNASI", "Mahalle-Ofis", plan.Hall,
            new Vector3(12.4f, 16f, 8.2f), plan.HallSidewalk);
        Civic("Kent Kültür Evi", "KENT KÜLTÜR EVİ", "Mahalle-Okulu", new Vector3(plan.Hall.x, 0f, 14.85f),
            new Vector3(12.5f, 7.8f, 6.2f), newLayout ? 5.88f : 10.47f, true);

        var park = plan.Park;
        GroundPanel("Kent Parkı ana yürüyüş yolu", scenery, park.center.x, park.yMin + 2.4f, park.width - 3f,
            2.6f, .022f, parkWalkMaterial, 1.12f);
        AddConnectingPaving(scenery, "Kent Parkı durak bağlantısı", park.xMin + 11f, newLayout ? 5.88f : 10.41f,
            park.yMin + 1.13f, 2.45f, paving);
        AddConnectingPaving(scenery, "Kent Parkı güney girişi", park.xMax - 2.5f, park.yMin + 3.67f, park.yMax, 2.3f, paving);
        AddStreetSign(scenery, new Vector3(park.xMin + 3f, .022f, park.yMin + .64f), "KENT PARKI", 0f, parcelSteel, board);
        BuildParkPlayground(scenery, new Vector3(park.center.x, 0f, park.yMax - 3.8f));
        AddBenchAlcove(scenery, new Vector3(park.xMin + 7f, .023f, park.yMin + 4.75f), 180f, parkWalkMaterial, parcelTimber, parcelSteel);
        AddBenchAlcove(scenery, new Vector3(park.xMax - 4f, .023f, park.yMin + .21f), 0f, parkWalkMaterial, parcelTimber, parcelSteel);
        for (int index = 0; index < 4; index++)
        {
            float x = Mathf.Lerp(park.xMin + 3f, park.xMax - 6f, index / 3f);
            AddTree(scenery, new Vector3(x, 0f, park.yMin - 1.3f), .99f + index * .06f, bark, shade, green, fresh, true);
        }

        var serviceHouse = PlaceResidence(scenery, "Batı servis yolu konutu", "Mustakil-Ev", plan.WestServiceHouse,
            new Vector3(9.1f, 6.1f, 8.5f), 0f, plan.WestServiceSpur.yMin - 1.2f, paving);
        RegisterFacility(serviceHouse.name, Buildings[^1], plan.WestServiceSpur.yMin - 1.2f);

        AddOffStreetPaving("Yağmur hattı bakım cebi", scenery, 43f, -6.72f, 7.9f, 1.8f, .024f, paving);
        foreach (float x in plan.CrossStreets)
            foreach (float z in plan.ParallelStreets)
            {
                if (newLayout && !plan.Streets.Exists(road => road.height > road.width &&
                    x >= road.xMin && x <= road.xMax && z >= road.yMin && z <= road.yMax))
                    continue;
                float dx = x < 0f ? 3.6f : -3.6f;
                float dz = z < 0f ? 3.6f : -3.6f;
                if (Mathf.Abs(x) > 10f && Mathf.Abs(z) > 10f)
                    AddStreetLamp(scenery, new Vector3(x + dx, SidewalkHeight, z + dz), parcelSteel, lens);
            }

        void Civic(string name, string sign, string asset, Vector3 center, Vector3 size, float sidewalk, bool north = false)
        {
            var building = AddModel(BuildingModels + asset, scenery, center, size, north ? 180f : 0f, uniform: false);
            building.name = name;
            var bounds = AddModelCollider(building, "Kamu binası çarpışma hacmi", 3f);
            Buildings.Add(Rect.MinMaxRect(bounds.min.x, bounds.min.z, bounds.max.x, bounds.max.z));
            RegisterFacility(name, Buildings[^1], sidewalk);
            AddBuildingSign(scenery, bounds, sign, north ? -1f : 1f, board);
            AddConnectingPaving(scenery, "Kamu binası yaya yolu", center.x, sidewalk, north ? bounds.min.z : bounds.max.z, 2.5f, paving);
        }
    }
}
