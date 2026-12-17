using UnityEngine;

public static partial class NeighborhoodWorld
{
    private const float IhlamurWest = -113f;
    private const float IhlamurEast = 113f;
    private const float IhlamurNorth = -70f;
    private const float IhlamurSouth = 70f;
    private const float WorkshopStreet = 91f;
    private const float SquareStreet = 20f;
    internal static readonly Rect IhlamurParkBounds = Rect.MinMaxRect(95.3f, 25.7f, 108.6f, 45.3f);

    private static readonly Rect[] IhlamurStreetAreas =
    {
        StreetRect(IhlamurNorth, IhlamurWest, IhlamurEast, true),
        StreetRect(IhlamurSouth, IhlamurWest, IhlamurEast, true),
        StreetRect(IhlamurWest, IhlamurNorth, IhlamurSouth, false),
        StreetRect(IhlamurEast, IhlamurNorth, IhlamurSouth, false),
        StreetRect(-28f, IhlamurWest, WestLocalStreet, true),
        StreetRect(34f, IhlamurWest, WestLocalStreet, true),
        StreetRect(NorthLocalStreet, EastLocalStreet, IhlamurEast, true),
        StreetRect(SquareStreet, EastLocalStreet, IhlamurEast, true),
        StreetRect(SouthLocalStreet, EastLocalStreet, IhlamurEast, true),
        StreetRect(WorkshopStreet, SquareStreet, IhlamurSouth, false),
        StreetRect(22f, IhlamurNorth, NorthLocalStreet, false),
        StreetRect(52f, IhlamurNorth, NorthLocalStreet, false),
        StreetRect(-36f, SouthLocalStreet, IhlamurSouth, false),
        StreetRect(35f, SouthLocalStreet, IhlamurSouth, false)
    };

    private static NeighborhoodDistrictTraffic ihlamurTraffic;

    internal static Rect BoundsFor(Municipality city) => city == Municipality.Ihlamur
        ? Rect.MinMaxRect(-124f, -84f, 124f, 84f)
        : Rect.MinMaxRect(-84f, -59f, 84f, 59f);

    internal static Vector3 SpawnFor(Municipality city) => city == Municipality.Ihlamur
        ? new Vector3(89.8f, .08f, 10.8f) : SpawnPosition;

    private static void BuildIhlamur(Transform world, Material paving)
    {
        var district = Group("Ihlamur kent merkezi ve çevre mahalleleri", world, Vector3.zero);
        var pavingWarm = Grain("Ihlamur meydanı andezit döşemesi", new Color32(154, 147, 136, 255), 16, 82, joints: true);
        var timber = Surface("Ihlamur kent mobilyası", new Color32(131, 90, 63, 255));
        var steel = Surface("Ihlamur demir donatısı", new Color32(51, 70, 68, 255));
        var stone = Surface("Ihlamur açık taş bordürü", new Color32(169, 169, 151, 255));
        var water = Surface("Meydan havuz suyu", new Color32(73, 126, 139, 255));
        var bark = Surface("Ihlamur ağacı gövdesi", new Color32(97, 75, 54, 255));
        var leaf = Surface("Ihlamur yaprağı", new Color32(109, 141, 69, 255));
        var darkLeaf = Surface("Ihlamur yaprak gölgesi", new Color32(69, 106, 64, 255));
        var lightLeaf = Surface("Ihlamur körpe yaprakları", new Color32(144, 163, 88, 255));
        var lens = Surface("Ihlamur lamba camı", new Color32(242, 219, 155, 255));
        const float roadside = SquareStreet - LocalRoadHalfWidth - LocalFootway;

        var square = Group("Ihlamur Hizmet Meydanı", district, Vector3.zero);
        GroundPanel("Meydan doğal taş zemini", square, 95.6f, 10.78f, 26.8f, 10.05f, .022f, pavingWarm, 1.18f);
        GroundPanel("Meydandan bulvara yaya bağlantısı", square, 91.1f, 5.83f, 3.1f, .55f, .023f, paving, 1.18f);
        GroundPanel("Meydandan Atölye Caddesi’ne yaya bağlantısı", square, 99f, (15.80f + roadside) * .5f, 3.3f,
            roadside - 15.80f + .12f, .024f, paving, 1.18f);
        var fountain = Group("Ihlamur Meydanı havuzu", square, new Vector3(98.8f, .022f, 8.2f));
        Primitive(PrimitiveType.Cylinder, "Havuz taş gövdesi", fountain, Vector3.up * .19f, new Vector3(3.25f, .19f, 3.25f), stone, true);
        Primitive(PrimitiveType.Cylinder, "Su aynası", fountain, Vector3.up * .386f, new Vector3(2.95f, .008f, 2.95f), water, false);
        Primitive(PrimitiveType.Cylinder, "Su çıkışı", fountain, Vector3.up * .44f, new Vector3(.44f, .08f, .44f), stone, false);
        AddBench(square, new Vector3(93.15f, .023f, 7.1f), 0f, timber, steel, true);
        AddBench(square, new Vector3(101.3f, .023f, 14.6f), 180f, timber, steel, true);
        AddStreetSign(square, new Vector3(84f, .023f, 7.15f), "IHLAMUR MEYDANI", 0f, steel, darkLeaf);
        AddStreetLamp(square, new Vector3(91f, .023f, 14.45f), steel, lens);
        AddStreetLamp(square, new Vector3(107.8f, .023f, 13.4f), steel, lens);

        var civic = Group("Ihlamur kamu binaları", district, Vector3.zero);
        AddCivicBuilding("Ihlamur Belediyesi", "IHLAMUR BELEDİYESİ", "Mahalle-Ofis", new Vector3(94.6f, 0f, -12.4f),
            new Vector3(13.4f, 18.5f, 10.1f), 0f, -5.9f);
        AddCivicBuilding("Ihlamur Kültür Evi", "IHLAMUR KÜLTÜR EVİ", "Mahalle-Okulu", new Vector3(99f, 0f, -31.2f),
            new Vector3(14.5f, 8.8f, 11.2f), 180f, NorthLocalStreet + LocalRoadHalfWidth + LocalFootway);
        AddCivicBuilding("Ihlamur Pazar Salonu", "IHLAMUR PAZAR SALONU", "Mahalle-Marketi", new Vector3(103.9f, 0f, 26.85f),
            new Vector3(9.6f, 6.4f, 5.15f), 180f, SquareStreet + LocalRoadHalfWidth + LocalFootway);

        var park = Group("Atölye Parkı", district, Vector3.zero);
        GroundPanel("Atölye Parkı ana yürüyüş yolu", park, 103f, 38.2f, 2.6f, 13.55f, .022f, pavingWarm, 1.18f);
        GroundPanel("Atölye Parkı kuzey bağlantısı", park, 96.9f, 29.76f, 2.0f, 11.36f, .022f, pavingWarm, 1.18f);
        GroundPanel("Atölye Parkı kuzey yaya yolu", park, 99.8f, 34.63f, 3.8f, 1.62f, .022f, pavingWarm, 1.18f);
        GroundPanel("Atölye Parkı gölgeli dinlenme alanı", park, 99.3f, 40.4f, 4.8f, 5.8f, .022f, pavingWarm, 1.18f);
        GroundPanel("Atölye Parkı güney çıkışı", park, 103f, 44.6f, 2.6f, .66f, .023f, paving, 1.18f);
        AddBench(park, new Vector3(97.9f, .023f, 40.2f), -90f, timber, steel, true);
        AddBench(park, new Vector3(106.5f, .022f, 37.2f), 90f, timber, steel);
        AddStreetSign(park, new Vector3(101.1f, .022f, 43.15f), "ATÖLYE PARKI", 0f, steel, darkLeaf);
        foreach (Vector2 tree in new Vector2[] { new(94.4f, 35.8f), new(107.3f, 34.7f), new(95.2f, 43.6f), new(107.8f, 43.4f),
                     new(80.4f, 10.6f), new(80.4f, 14.8f), new(80.2f, 34.6f), new(107.2f, -40.3f), new(-101.8f, 11.9f),
                     new(-84.2f, 29.2f), new(-96.2f, 28.3f), new(-104.8f, 25.7f), new(-14.7f, 62.2f), new(15.6f, 62.3f) })
            AddTree(district, new Vector3(tree.x, 0f, tree.y), 1.12f, bark, darkLeaf, leaf, lightLeaf, true);

        var housing = Group("Ihlamur konut adaları", district, Vector3.zero);
        ResidenceAsset("Çevre Bulvarı Apartmanı", "UploadedModels/Apartman", 100.75f, -57f, 8.4f, 17.8f, 7.8f, 180f, -65.92f);
        Residence("Atölye Apartmanı", 82.25f, 40.75f, 9.1f, 20.1f, 7.2f, 0f, 44.92f);
        ResidenceAsset("İpek Sokağı Apartmanı", "UploadedModels/Apartman", 102.8f, 59.4f, 10.2f, 19.1f, 11f, 0f, 65.92f);
        Residence("Söğüt Apartmanı", 46.55f, 59.7f, 10.7f, 17.7f, 9.3f, 180f, 53.08f);
        Residence("Çevre Yolu Apartmanı", -92.5f, -37.65f, 12f, 18.8f, 10.15f, 0f, -32.08f);
        Residence("Çevre Yolu Konutları", -103.7f, -15.3f, 9.7f, 13.9f, 10.2f, 180f, -23.92f);
        ResidenceAsset("Güney Sokak Evi", "UploadedModels/MustakilEv", -48.5f, 60f, 8.3f, 6.6f, 8.9f, 180f, 53.08f, house: true);
        Residence("Kuzey Sokak Evi", 11.5f, -60.1f, 8.7f, 6.5f, 8.7f, 180f, -65.92f, true);
        Residence("Kuzey Adası Apartmanı A", 30.8f, -60.1f, 9.0f, 17.6f, 9.6f, 180f, -65.92f);
        Residence("Kuzey Adası Apartmanı B", 41.7f, -60.45f, 10.4f, 16.9f, 9.55f, 180f, -65.92f);
        Residence("Kuzey Adası Apartmanı C", 76.85f, -60.4f, 10.5f, 19.4f, 9.3f, 180f, -65.92f);

        void Residence(string name, float x, float z, float width, float height, float depth, float yaw, float sidewalk, bool house = false) =>
            AddResidence(housing, name, house ? "Mustakil-Ev" : "Pastel-Apartman", new Vector3(x, 0f, z),
                new Vector3(width, height, depth), yaw, sidewalk, paving, house ? null : steel);

        void ResidenceAsset(string name, string asset, float x, float z, float width, float height, float depth, float yaw, float sidewalk, bool house = false) =>
            AddResidence(housing, name, asset, new Vector3(x, 0f, z),
                new Vector3(width, height, depth), yaw, sidewalk, paving, house ? null : steel);

        void AddCivicBuilding(string name, string sign, string model, Vector3 center, Vector3 size, float yaw, float sidewalk)
        {
            var building = AddModel(BuildingModels + model, civic, center, size, yaw, uniform: false);
            building.name = name;
            var footprint = AddModelCollider(building, "Kamu binası çarpışma hacmi", 3.0f);
            Buildings.Add(Rect.MinMaxRect(footprint.min.x, footprint.min.z, footprint.max.x, footprint.max.z));
            RegisterFacility(name, Buildings[^1], sidewalk);
            float face = yaw == 0f ? 1f : -1f;
            AddBuildingSign(civic, footprint, sign, face, steel);
            AddConnectingPaving(civic, "Kamu binası yaya yolu", center.x, sidewalk,
                face > 0f ? footprint.max.z : footprint.min.z, 2.35f, paving);
        }
    }

    private static void BuildIhlamurTraffic(Transform world)
    {
        ihlamurTraffic = null;
        if (City != Municipality.Ihlamur)
            return;

        ihlamurTraffic = Group("Ihlamur Atölye Caddesi trafiği", world, Vector3.zero).gameObject.AddComponent<NeighborhoodDistrictTraffic>();
        ihlamurTraffic.Build(new[]
        {
            new Vector3(WorkshopStreet, RoadGrade, SquareStreet), new Vector3(IhlamurEast, RoadGrade, SquareStreet),
            new Vector3(IhlamurEast, RoadGrade, SouthLocalStreet), new Vector3(WorkshopStreet, RoadGrade, SouthLocalStreet)
        });
    }

    private static GameObject BuildIhlamurProject(string id, Transform site, Transform completed)
    {
        if (!Procurement.IsIhlamurProject(id))
            return null;

        var existing = Group("Mevcut sorun", site, Vector3.zero);
        switch (id)
        {
            case "ihl_square_light":
                Primitive(PrimitiveType.Cylinder, "Arızalı meydan direği", existing, Vector3.up * 1.66f,
                    new Vector3(.13f, 1.66f, .13f), parcelSteel, true);
                AddStreetLamp(completed, Vector3.zero, parcelSteel, Surface("Meydan aydınlatma camı", new Color32(244, 212, 149, 255)));
                break;
            case "ihl_walk":
                for (int i = -2; i <= 2; i++)
                {
                    var slab = Box("Yerinden oynamış döşeme taşı", existing, new Vector3(i * .53f, .035f, 0f),
                        new Vector3(.46f, .07f, .72f), parcelPaving, true);
                    slab.transform.localRotation = Quaternion.Euler(i * 4f, i * 4f, 0f);
                }
                GroundPanel("Düzgün yaya döşemesi", completed, 0f, 0f, 3.05f, 1.35f, .009f, parcelPaving, 1.18f);
                break;
            case "ihl_market":
                Box("Üstü açık bekleme zemini", existing, new Vector3(0f, .016f, 0f), new Vector3(3.55f, .032f, 1.8f), parcelPaving);
                AddShelter(completed, Vector3.zero, new Vector3(3.65f, 2.58f, 1.85f), 180f);
                break;
            case "ihl_cycle":
                GroundPanel("Boş bisiklet park cebi", existing, 0f, 0f, 2.8f, 1.66f, .007f, parcelSoil, 1.18f);
                GroundPanel("Bisiklet parkı döşemesi", completed, 0f, 0f, 2.8f, 1.66f, .009f, parcelPaving, 1.18f);
                if (RuntimeCustomMeshLoader.HasEmh("BisikletParki"))
                {
                    var rack = AddEmhModel("BisikletParki", "Bisiklet park demirleri", completed, Vector3.zero,
                        new Vector3(2.15f, .73f, 1.32f), 0f);
                    AddModelCollider(rack, "Bisiklet park demiri çarpışması", .70f);
                }
                else
                {
                    for (int i = -1; i <= 1; i++)
                    {
                        float x = i * .7f;
                        Vector3 a = new(x, .66f, -.34f);
                        Vector3 b = new(x, .66f, .34f);
                        AddParkRod("Bisiklet parkı dikmesi", completed, new Vector3(x, 0f, -.34f), a, .05f, parcelSteel, true);
                        AddParkRod("Kilit barı", completed, a, b, .05f, parcelSteel);
                        AddParkRod("Bisiklet parkı dikmesi", completed, new Vector3(x, 0f, .34f), b, .05f, parcelSteel, true);
                    }
                }
                if (RuntimeCustomMeshLoader.HasEmh("Bisiklet"))
                    AddEmhModel("Bisiklet", "Park edilmiş bisiklet", completed, new Vector3(-.55f, 0f, 0f),
                        new Vector3(.60f, 1.05f, 1.80f), 12f);
                break;
            case "ihl_bench":
                Box("Hasarlı bank ayağı", existing, new Vector3(-.59f, .16f, 0f), new Vector3(.18f, .32f, .32f), parcelSteel, true);
                Box("Hasarlı bank tahtası", existing, new Vector3(.12f, .12f, .09f), new Vector3(1.48f, .07f, .24f), parcelTimber, true)
                    .transform.localRotation = Quaternion.Euler(0f, -12f, 10f);
                AddBench(completed, Vector3.zero, -90f, parcelTimber, parcelSteel, true);
                break;
        }
        return existing.gameObject;
    }
}
