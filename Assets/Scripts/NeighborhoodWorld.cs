using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class NeighborhoodWorld
{
    public static readonly Vector3 SpawnPosition = new(-11f, 0.16f, -4.75f);
    public static readonly Quaternion SpawnRotation = Quaternion.Euler(0f, 90f, 0f);
    internal static Municipality City { get; private set; }
    internal static int CitySeed { get; private set; }
    internal static string CityName { get; private set; } = "Batman";
    internal static GeneratedMunicipality GeneratedLayout { get; private set; }
    private static Transform townRoot;
    public static Rect MapBounds { get; private set; } = BoundsFor(Municipality.Cinar);
    public static float MapHalfWidth => MapBounds.xMax;
    public static float MapHalfDepth => MapBounds.yMax;
    public static IReadOnlyList<Rect> RoadFootprints => Roads;
    public static IReadOnlyList<Rect> BuildingFootprints => Buildings;

    private const float SidewalkHeight = 0.12f;
    private const float RoadHalfWidth = 3.4f;
    private static readonly float[] MainRoadCrossings = { -48f, -20f, -5.25f, 5.25f, 20f, 43f };
    private static readonly float[] PerpendicularRoadCrossings = { -34f, -5.25f, 5.25f, 35f };
    private static readonly Rect[] HomeDrives =
    {
        Rect.MinMaxRect(-57.8f, -11.85f, -54.2f, -RoadHalfWidth),
        Rect.MinMaxRect(35.2f, RoadHalfWidth, 38.8f, 11.9f)
    };
    private static readonly List<Rect> Buildings = new();

    private const string BuildingModels = "NeighborhoodModels/Mahalle-FBX/";
    private const string AccessModels = "NeighborhoodModels/Erisilebilirlik-Modelleri/";

    private static readonly Dictionary<string, Vector3> ProjectPoints = new()
    {
        ["ramp"] = new Vector3(20f, 0f, -8f),
        ["tactile"] = new Vector3(-20f, 0f, -8f),
        ["shelter"] = new Vector3(NeighborhoodTransit.WestStopX - 2.55f, SidewalkHeight, 9.14f),
        ["shade"] = new Vector3(-11.5f, 0f, 16.25f),
        ["signal"] = new Vector3(20f, 0f, 7.75f),
        ["drainage"] = new Vector3(43f, 0f, -6.45f),
        ["rain_garden"] = new Vector3(15f, 0f, 34f),
        ["sidewalk"] = new Vector3(-50f, SidewalkHeight, -4.75f),
        ["boarding"] = new Vector3(53f, SidewalkHeight, 8.02f),
        ["playground"] = new Vector3(-23f, 0f, 35f),
        ["wayfinding"] = new Vector3(61f, 0f, -9.2f),
        ["assembly"] = new Vector3(17f, 0f, -34.8f),
        ["winter"] = new Vector3(-8.2f, 0f, -34.5f),
        ["street_lighting"] = new Vector3(-49.15f, 0f, 29f),
        ["water_fountain"] = new Vector3(-48f, 0f, 45f),
        ["cycle_parking"] = new Vector3(-34f, 0f, 43f),
        ["lookout_rail"] = new Vector3(37f, 0f, 55f),
        ["recycling"] = new Vector3(41.1f, 0f, 27.5f),
        ["picnic_area"] = new Vector3(79.1f, 0f, 43.9f),
        ["school_pavement"] = new Vector3(-43f, 0f, -19.95f),
        ["greenway_access"] = new Vector3(77f, 0f, -49f),
        ["tree_grate"] = new Vector3(-16.4f, 0f, -41.1f),
        ["rest_bench"] = new Vector3(-14.1f, 0f, 25.9f),
        ["quiet_garden"] = new Vector3(8.5f, 0f, 41.1f),
        ["stop_light"] = new Vector3(36.45f, 0f, -11.53f),
        ["wide_gate"] = new Vector3(-19.5f, 0f, 10.9f),
        ["accessible_parking"] = new Vector3(65.98f, 0f, -16.85f),
        ["emergency_board"] = new Vector3(21.4f, 0f, -38.2f),
        ["west_park_gate"] = new Vector3(-37.7f, 0f, 12.8f),
        ["square_accessible_parking"] = new Vector3(7.3f, 0f, -37.5f),
        ["south_rest_point"] = new Vector3(-8.0f, 0f, 37.0f),
        ["east_tree_grate"] = new Vector3(42.1f, 0f, 31.8f),
        ["north_quiet_area"] = new Vector3(-18.0f, 0f, -51.6f),
        ["clear_drain"] = new Vector3(58.45f, SidewalkHeight, -4.67f),
        ["ihl_square_light"] = new Vector3(88.3f, .023f, 7.8f),
        ["ihl_walk"] = new Vector3(96.3f, .023f, 14.95f),
        ["ihl_market"] = new Vector3(105.6f, .023f, 7.5f),
        ["ihl_cycle"] = new Vector3(102.3f, .022f, 35.2f),
        ["ihl_bench"] = new Vector3(86.8f, .022f, 31.4f),
        ["tactile_nw"] = new Vector3(-13.4f, WalkGrade, -4.65f),
        ["tactile_ne"] = new Vector3(13.4f, WalkGrade, -4.65f),
        ["tactile_sw"] = new Vector3(-11.8f, WalkGrade, 4.65f),
        ["tactile_se"] = new Vector3(14f, WalkGrade, 4.65f),
    };

    private sealed class ProjectSite
    {
        public GameObject Root;
        public GameObject Works;
        public GameObject RoadWarnings;
        public GameObject Survey;
        public GameObject Improvement;
        public GameObject ExistingIssue;
    }

    private static readonly Dictionary<string, ProjectSite> Sites = new();
    private static readonly Dictionary<(Material Source, bool Opaque), Material> ModelMaterials = new();
    private static Shader litShader;
    private static Material worksMarker;
    private static NeighborhoodTraffic traffic;
    private static NeighborhoodDistrictTraffic districtTraffic;

    public static Vector3 GetProjectPoint(string id) => GeneratedLayout != null && GeneratedLayout.Projects.TryGetValue(id, out var point)
        ? point : ProjectPoints[id];

    public static void BindPedestrian(CharacterController pedestrian)
    {
        if (traffic != null)
            traffic.BindPedestrian(pedestrian);
        if (districtTraffic != null)
            districtTraffic.BindPedestrian(pedestrian);
        if (ihlamurTraffic != null)
            ihlamurTraffic.BindPedestrian(pedestrian);
    }

    public static void Build(Transform parent) => Build(parent, new ProgressState());

    internal static void Build(Transform parent, ProgressState state)
    {
        City = state.City;
        CitySeed = state.CitySeed;
        CityName = state.CityName;
        GeneratedLayout = state.Generated;
        MapBounds = GeneratedLayout?.Bounds ?? BoundsFor(City);
        NeighborhoodTransit.SetMunicipality(GeneratedLayout != null);
        var world = Group(City == Municipality.Cinar ? "Mahalle" : CityName, parent, Vector3.zero);
        townRoot = world;
        Sites.Clear();
        Buildings.Clear();
        benches.Clear();
        ResetZoning();
        ResetTerrainLayout();
        ResetSidewalkHeating();
        ResetTactileGuides();
        ResetSeasonSurfaces();
        sidewalkOriginalCurb = null;
        ModelMaterials.Clear();
        var worldMaterial = Resources.Load<Material>("NeighborhoodSurface");
        litShader = worldMaterial != null ? worldMaterial.shader : Shader.Find("Universal Render Pipeline/Lit");
        if (litShader == null)
            throw new System.InvalidOperationException("Mahalle için URP/Lit gölgelendiricisi bulunamadı.");

        worksMarker = Surface("Şantiye", new Color32(235, 107, 53, 255));

        var paving = BuildStreets(world, out var cobbles);
        PrepareZoning(world, paving);
        if (GeneratedLayout != null)
            BuildGeneratedMunicipality(world, paving);
        else
        {
            BuildBuildings(world, paving, cobbles);
            BuildExpandedDistricts(world, paving, cobbles);
            if (City == Municipality.Ihlamur)
                BuildIhlamur(world, paving);
            BuildRenewalDistrict();
            BuildStreetFurniture(world, paving);
        }
        BuildTransitStops(world);
        BuildProjectSites(world);
        RefreshTactileGuides();
        FinishZoning();
        BuildHeatIndicators(world);
        BuildSeasonLights(world);
        BuildTerrain(world);
        BuildResidents(world);
        traffic = Group("Mahalle trafiği", world, Vector3.zero).gameObject.AddComponent<NeighborhoodTraffic>();
        traffic.Build();
        BuildDistrictTraffic(world);
        BuildIhlamurTraffic(world);
        BuildTransit(world);
    }

    public static void SetProjectStage(string id, bool underConstruction, bool completed, bool announced = false,
        bool available = true)
    {
        if (!Sites.TryGetValue(id, out var site))
            return;

        site.Root.SetActive(available);
        if (site.RoadWarnings != null)
        {
            site.RoadWarnings.SetActive(underConstruction);
            traffic.SetDrainageWorksite(site.Works, underConstruction);
        }
        else
            site.Works.SetActive(underConstruction);
        site.Survey.SetActive(announced && !underConstruction);
        site.Improvement.SetActive(completed);
        if (site.ExistingIssue != null)
            site.ExistingIssue.SetActive(!underConstruction && !completed);
        if (id == "sidewalk" && sidewalkOriginalCurb != null)
            sidewalkOriginalCurb.SetActive(!completed);
    }

    private static Material BuildStreets(Transform world, out Material cobbles)
    {
        var asphalt = Grain("Asfalt agregası", new Color32(55, 60, 61, 255), 29, 22);
        cobbles = CobblestoneSurface();
        var pavement = Grain("Beton kaldırım taşları", new Color32(174, 166, 150, 255), 32, 17, joints: true);
        var curb = Surface("Taş bordür", new Color32(163, 163, 153, 255));
        var white = Grain("Yol boyası", new Color32(233, 227, 206, 255), 57, 20);
        var park = Grain("Park yürüyüş yolu", new Color32(183, 157, 124, 255), 30, 19, joints: true);
        PrepareParkSurfaces();

        BuildStreetNetwork(world, asphalt, cobbles, pavement, curb);
        if (GeneratedLayout == null)
        {
            GroundPanel("Park giriş meydanı", world, -12f, 15.4f, 9.6f, 8.6f, 0.018f, parkWalkMaterial, 1.05f);
            GroundPanel("Kuzey Meydanı", world, 17f, -34.8f, 14f, 11f, 0.019f, park, 1.2f);
            GroundPanel("Su Parkı yolu", world, 11f, 34f, 10.3f, 2.8f, 0.018f, pavement, 1.18f);
            GroundPanel("Kuzey bakım yolu", world, -10f, -34.5f, 8.8f, 2.7f, 0.018f, pavement, 1.18f);
        }

        BuildWestServiceSpur(world, asphalt);

        foreach (float x in MainRoadCrossings)
            PaintCrossing(world, x, 0f, true, white);
        foreach (float z in PerpendicularRoadCrossings)
            PaintCrossing(world, 0f, z, false, white);
        if (City == Municipality.Ihlamur)
        {
            PaintCrossing(world, 103f, SquareStreet, true, white, 4);
            PaintCrossing(world, 103f, SouthLocalStreet, true, white, 4);
            PaintCrossing(world, WorkshopStreet, 37f, false, white, 4);
        }
        if (GeneratedLayout != null)
        {
            foreach (float z in new[] { GeneratedLayout.ParallelStreets[1], GeneratedLayout.ParallelStreets[3] })
                PaintCrossing(world, 8f, z, true, white, 4);
        }

        for (float x = -MapHalfWidth - 34f; x <= MapHalfWidth + 34f; x += 4f)
        {
            if (Mathf.Abs(x) > 8.2f && Mathf.Abs(Mathf.Abs(x) - 20f) > 2.1f &&
                Mathf.Abs(x + 48f) > 2.1f && Mathf.Abs(x - 43f) > 2.1f &&
                Mathf.Abs(x - EastLocalStreet) > 3.6f && Mathf.Abs(x - WestLocalStreet) > 3.6f &&
                Mathf.Abs(x - OrchardStreet) > 3.6f)
                GroundPanel("Şerit çizgisi", world, x, 0f, 1.8f, 0.095f, 0.021f, white, 1f);
        }
        for (float z = -MapHalfDepth - 19f; z <= MapHalfDepth + 19f; z += 4f)
        {
            if (Mathf.Abs(z) > 8f && Mathf.Abs(z + 34f) > 2.1f && Mathf.Abs(z - 35f) > 2.1f &&
                Mathf.Abs(z - SouthLocalStreet) > 3.6f && Mathf.Abs(z - NorthLocalStreet) > 3.6f)
                GroundPanel("Şerit çizgisi", world, 0f, z, 0.095f, 1.8f, 0.021f, white, 1f);
        }

        foreach (float side in new[] { -1f, 1f })
        {
            GroundPanel("Dur çizgisi", world, side * 6.78f, side * 1.62f, 0.22f, 2.96f, 0.021f, white, 1f);
            GroundPanel("Dur çizgisi", world, -side * 1.62f, side * 6.78f, 2.96f, 0.22f, 0.021f, white, 1f);
            Box("Mahalle sınırı", world, new Vector3((MapHalfWidth + .15f) * side, 3.4f, 0f), new Vector3(.3f, 8.0f, MapBounds.height + .6f), null, true);
            Box("Mahalle sınırı", world, new Vector3(0f, 3.4f, (MapHalfDepth + .15f) * side), new Vector3(MapBounds.width + .6f, 8.0f, .3f), null, true);
        }
        return pavement;
    }

    private static void PaintCrossing(Transform parent, float x, float z, bool alongX, Material paint, int halfStripes = 5)
    {
        for (int stripe = -halfStripes; stripe <= halfStripes; stripe++)
        {
            float offset = stripe * 0.56f;
            GroundPanel("Yaya geçidi", parent, alongX ? x : x + offset, alongX ? z + offset : z,
                alongX ? 1.95f : 0.31f, alongX ? 0.31f : 1.95f, 0.022f, paint, 1f);
        }
    }

    private static Material Grain(string name, Color32 baseColor, int contrast, int seed, bool joints = false)
    {
        const int size = 128;
        var material = Surface(name, Color.white);
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: true)
        {
            name = name,
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Trilinear,
            anisoLevel = 8
        };
        var random = new System.Random(seed);
        var pixels = new Color32[size * size];
        for (int z = 0; z < size; z++)
        for (int x = 0; x < size; x++)
        {
            int variation = random.Next(-contrast, contrast + 1);
            if (joints)
            {
                int offset = (z / 32) % 2 == 0 ? 0 : 16;
                variation += (x + offset) % 32 < 2 || z % 32 < 2 ? -31 : 1;
            }
            pixels[z * size + x] = new Color32((byte)Mathf.Clamp(baseColor.r + variation, 0, 255),
                (byte)Mathf.Clamp(baseColor.g + variation, 0, 255), (byte)Mathf.Clamp(baseColor.b + variation, 0, 255), 255);
        }
        texture.SetPixels32(pixels);
        texture.Apply(updateMipmaps: true, makeNoLongerReadable: true);
        material.SetTexture("_BaseMap", texture);
        material.SetFloat("_Smoothness", 0.12f);
        return material;
    }

    private static void GroundPanel(string name, Transform parent, float x, float z, float width, float depth,
        float y, Material material, float repeat)
    {
        float halfWidth = width * 0.5f;
        float halfDepth = depth * 0.5f;
        var panel = Group(name, parent, new Vector3(x, y, z));
        if (width >= .44f && depth >= .44f)
        {
            ReserveTerrainPanel(panel, halfWidth, halfDepth);
            ExcludeWoodlandPanel(panel, halfWidth, halfDepth);
        }
        var mesh = new Mesh { name = name };
        mesh.vertices = new[] { new Vector3(-halfWidth, 0f, -halfDepth), new Vector3(halfWidth, 0f, -halfDepth),
            new Vector3(halfWidth, 0f, halfDepth), new Vector3(-halfWidth, 0f, halfDepth) };
        mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(width / repeat, 0f),
            new Vector2(width / repeat, depth / repeat), new Vector2(0f, depth / repeat) };
        mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
        mesh.RecalculateNormals();
        panel.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = panel.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        if (name.Contains("kaldırım", System.StringComparison.OrdinalIgnoreCase) ||
            name == "Kuzey bakım yolu" || name == "Durak yaya platformu")
            RegisterHeatedSidewalk(panel, width, depth, renderer);
    }

    private static void BuildBuildings(Transform world, Material paving, Material cobbles)
    {
        var buildings = Group("Binalar", world, Vector3.zero);
        var signBase = Surface("Kurum tabelası gövdesi", new Color32(41, 60, 64, 255));
        AddHospital(buildings, paving, signBase);
        AddMarket(buildings, paving);
        BuildCinarApartments(buildings, paving, cobbles, signBase);
        AddSchool(buildings, "Çınar Ortaokulu", "ÇINAR ORTAOKULU", new Vector3(-37.35f, SidewalkHeight, -33.65f),
            27.5f, paving, signBase);
        var court = AddCourt(buildings, paving);
        AddResidence(buildings, "Müstakil ev", "Mustakil-Ev", new Vector3(37f, 0f, 18.5f),
            new Vector3(10.5f, 7.5f, 12f), 180f, HomeDrives[1].yMax, paving, driveway: HomeDrives[1], cobbles: cobbles);
        GroundPanel("Çınar Parkı giriş yolu", world, -19.5f, 10.85f, 2.45f, 10.0f, .023f, parkWalkMaterial, 1.05f);
        GroundPanel("Çınar Parkı dinlenme yolu", world, -16.85f, 15.4f, 7.6f, 2.5f, .024f, parkWalkMaterial, 1.05f);
        AddBuildingSign(buildings, court, "ADLİYE SARAYI", 1f, signBase);
        AddLowFloorBusBay(buildings, paving);
    }

    private static void AddMarket(Transform parent, Material paving)
    {
        var market = AddModel(BuildingModels + "Mahalle-Marketi", parent, new Vector3(39.5f, 0f, -19.5f),
            new Vector3(11.5f, 6.2f, 8.8f), 0f);
        market.name = "Mahalle Marketi";
        var bounds = AddModelCollider(market, "Bina çarpışma hacmi", 3.0f);
        Buildings.Add(Rect.MinMaxRect(bounds.min.x, bounds.min.z, bounds.max.x, bounds.max.z));
        RegisterFacility(market.name, Buildings[^1], SidewalkInnerEdge);
        AddRaisedPaving(parent, "Market giriş sahanlığı", 37.5f, bounds.max.z - .04f, bounds.max.z + 1.45f, 8.8f, paving);
        AddRaisedPaving(parent, "Market yaya bağlantısı", 33.8f, bounds.max.z + 1.35f, SidewalkInnerEdge, 2.4f, paving);
    }

    private static void AddLowFloorBusBay(Transform parent, Material paving)
    {
        var center = new Vector3(-63.5f, 0f, 12.2f);
        var asphalt = Grain("Örnek durak bekleme cebi asfaltı", new Color32(55, 60, 61, 255), 29, 22);
        GroundPanel("Alçak tabanlı otobüs cebi", parent, center.x, center.z, 12.2f, 3.8f, .016f, asphalt, 1.6f);
        GroundPanel("Alçak tabanlı otobüs biniş bağlantısı", parent, -64.5f, 8.15f, 2.4f, 4.6f, .022f, paving, 1.18f);
        var bus = AddModel(AccessModels + "09-Alcak-Tabanli-Otobus", parent, center + Vector3.up * .018f,
            new Vector3(10.8f, 3.25f, 2.70f), 90f);
        bus.name = "Alçak tabanlı belediye otobüsü · Örnek durak";
        var bounds = AddModelCollider(bus, "Alçak tabanlı otobüs çarpışması", 2.0f);
        ReserveTerrainBounds(bounds);
        ExcludeWoodlandPad(bounds.center, bounds.extents.x + .6f, bounds.extents.z + .6f);
    }

    private static void AddBuildingSign(Transform parent, Bounds building, string title, float front, Material backing)
    {
        float z = front > 0f ? building.max.z : building.min.z;
        var board = Group(title, parent, new Vector3(building.center.x, Mathf.Min(3.3f, building.max.y - 0.43f), z + front * 0.09f));
        board.localRotation = Quaternion.Euler(0f, front > 0f ? 180f : 0f, 0f);
        Box("Cephe tabelası", board, Vector3.zero, new Vector3(4.4f, 0.62f, 0.10f), backing);
        AddSignText(board, title, new Vector3(0f, 0f, -0.059f), .075f, 4f, .38f);
    }

    private static Font worldSignFont;
    private static Material worldSignMaterial;

    private static void RefreshWorldSignAtlas(Font font)
    {
        if (font == worldSignFont && worldSignMaterial != null)
            worldSignMaterial.mainTexture = font.material.mainTexture;
    }

    private static void AddSignText(Transform parent, string value, Vector3 position, float size, float maxWidth, float maxHeight)
    {
        if (worldSignMaterial == null)
        {
            worldSignFont = Resources.Load<Font>("Typography/DejaVuSans");
            var shader = Resources.Load<Shader>("WorldSignText");
            if (worldSignFont == null || shader == null)
                return;

            worldSignMaterial = new Material(shader) { name = "Derinlik sınamalı tabela yazısı" };
            Font.textureRebuilt -= RefreshWorldSignAtlas;
            Font.textureRebuilt += RefreshWorldSignAtlas;
            RefreshWorldSignAtlas(worldSignFont);
        }

        var text = Group("Tabela yazısı", parent, position).gameObject.AddComponent<TextMesh>();
        text.font = worldSignFont;
        var renderer = text.GetComponent<MeshRenderer>();
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        text.text = value;
        text.fontSize = 72;
        text.characterSize = size;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.color = new Color32(245, 241, 218, 255);
        Vector3 span = renderer.bounds.size;
        text.characterSize *= Mathf.Min(1f, maxWidth / Mathf.Max(span.x + span.z, .01f),
            maxHeight / Mathf.Max(span.y, .01f));
        renderer.sharedMaterial = worldSignMaterial;
    }

    private static void BuildStreetFurniture(Transform world, Material paving)
    {
        var furniture = Group("Sokak donatıları", world, Vector3.zero);
        AddObstacle(AccessModels + "10-Egimli-Yol-Korkulugu", furniture, new Vector3(-12.1f, 0f, 20.1f), new Vector3(3.5f, 1.11f, 0.35f), 0f);
        AddObstacle(AccessModels + "11-Merdiven-Korkulugu", furniture, new Vector3(-32f, 0f, -14.65f), new Vector3(0.44f, 1.2f, 1.23f), 90f);

        var iron = Surface("Mat metal", new Color32(59, 69, 69, 255));
        var light = Surface("Sokak lambası camı", new Color32(242, 222, 176, 255));
        var wood = Surface("Oturma tahtası", new Color32(128, 86, 58, 255));
        var bark = Surface("Ağaç gövdesi", new Color32(100, 84, 64, 255));
        var darkLeaf = Surface("Koyu yaprak", new Color32(58, 87, 55, 255));
        var leaf = Surface("Yeşil yaprak", new Color32(81, 111, 63, 255));
        var brightLeaf = Surface("Yeni yaprak", new Color32(114, 142, 77, 255));
        var rims = Surface("Saksı ve bordür taşı", new Color32(147, 135, 112, 255));
        var banner = Surface("Cadde levhası", new Color32(26, 74, 91, 255));

        foreach (var point in new[] { new Vector3(-31f, 0.12f, -10.1f), new Vector3(-13.8f, 0.12f, -5.45f),
                     new Vector3(11.5f, 0.12f, -5.45f), new Vector3(31f, 0.12f, -10.1f),
                     new Vector3(-13.8f, 0.12f, 5.46f), new Vector3(11.5f, 0.12f, 5.46f), new Vector3(31f, 0.12f, 5.46f),
                     new Vector3(-5.46f, 0.12f, -22f), new Vector3(5.46f, 0.12f, 22f) })
            AddStreetLamp(furniture, point, iron, light);

        var random = new System.Random(914);
        var trees = new[] { new Vector3(-39.5f, 0f, 9.8f), new Vector3(-34.8f, 0f, 12f), new Vector3(-11.3f, 0f, 9f),
            new Vector3(-7.2f, 0f, 9.6f), new Vector3(-8.7f, 0f, 21.4f), new Vector3(-13.6f, 0f, 21f), new Vector3(-7.5f, 0f, 26.8f),
            new Vector3(10f, 0f, 8.5f), new Vector3(28.2f, 0f, 10.3f), new Vector3(32.5f, 0f, 27.6f), new Vector3(40.6f, 0f, 25.45f),
            new Vector3(-37.5f, 0f, -10f), new Vector3(-9.2f, 0f, -10.5f), new Vector3(-7.2f, 0f, -15f),
            new Vector3(7.8f, 0f, -10.8f), new Vector3(30.9f, 0f, -10.8f), new Vector3(40f, 0f, -12f) };
        foreach (Vector3 point in trees)
            AddTree(furniture, point, 0.86f + (float)random.NextDouble() * 0.31f, bark, darkLeaf, leaf, brightLeaf, true);

        for (int i = 0; i <= 12; i++)
        {
            float along = -MapHalfWidth * .95f + i * MapHalfWidth * (1.9f / 12f);
            if (Mathf.Abs(along) < 6f)
                continue;

            float size = 0.92f + (float)random.NextDouble() * 0.73f;
            AddTree(furniture, new Vector3(along, 0f, -MapHalfDepth - 3f - (float)random.NextDouble() * 6f), size, bark, darkLeaf, leaf, brightLeaf, false);
            AddTree(furniture, new Vector3(along, 0f, MapHalfDepth + 3f + (float)random.NextDouble() * 6f), size, bark, darkLeaf, leaf, brightLeaf, false);
        }
        for (int i = -4; i <= 4; i++)
        {
            if (i == 0)
                continue;

            float along = i * MapHalfDepth * .23f;
            AddTree(furniture, new Vector3(-MapHalfWidth - 3f - (float)random.NextDouble() * 5f, 0f, along), 1.24f, bark, darkLeaf, leaf, brightLeaf, false);
            AddTree(furniture, new Vector3(MapHalfWidth + 3f + (float)random.NextDouble() * 5f, 0f, along), 1.24f, bark, darkLeaf, leaf, brightLeaf, false);
        }

        AddBenchAlcove(furniture, new Vector3(26.55f, .021f, 7.05f), 0f, paving, wood, iron);

        float approachX = hospitalWorkCenter.x;
        foreach (Vector3 point in new[] { new Vector3(approachX - 3.12f, 0f, -9.8f),
                     new Vector3(approachX + 3.12f, 0f, -9.8f), new Vector3(28.03f, 0f, 7.30f) })
        {
            if (RuntimeCustomMeshLoader.HasEmh("BitkiKasasi"))
            {
                var planter = AddEmhModel("BitkiKasasi", "Bitki kasası", furniture, point,
                    new Vector3(1.25f, 0.80f, 0.72f), 0f);
                AddModelCollider(planter, "Bitki kasası çarpışması", .44f);
            }
            else
            {
                Box("Bitki kasası", furniture, point + Vector3.up * 0.22f, new Vector3(1.25f, 0.44f, 0.56f), rims, true);
                for (int plant = -1; plant <= 1; plant++)
                    Sphere("Yer örtücü bitki", furniture, point + new Vector3(plant * 0.36f, 0.46f, 0f),
                        new Vector3(0.47f, 0.38f + (float)random.NextDouble() * 0.16f, 0.51f), plant == 0 ? brightLeaf : leaf);
            }
        }

        AddStreetSign(furniture, new Vector3(-6.25f, SidewalkHeight, -5.35f), "ÇINAR CD.", 180f, iron, banner);
        AddStreetSign(furniture, new Vector3(5.35f, SidewalkHeight, 7.45f), "UMUT CD.", 90f, iron, banner);
    }

    private static void AddStreetLamp(Transform parent, Vector3 position, Material metal, Material lens)
    {
        var lamp = Group("Sokak lambası", parent, position);
        ReserveTerrainPad(lamp.position, .30f, .30f);
        ExcludeWoodlandPad(lamp.position, .65f, .65f);
        lamp.localRotation = Quaternion.Euler(0f, position.z > 0f ? 180f : 0f, 0f);
        var model = RuntimeCustomMeshLoader.InstantiateEmh("SokakLambasi", "Sokak lambası", lamp);
        if (model != null)
        {
            Box("Lamba direği çarpışması", lamp, new Vector3(0f, 2.65f, 0f), new Vector3(.26f, 5.30f, .26f), null, true);
            streetBulbs.Add(Primitive(PrimitiveType.Sphere, "Armatür camı", lamp, new Vector3(0f, 5.155f, 1.06f),
                new Vector3(0.26f, 0.055f, 0.44f), lens, false).GetComponent<Renderer>());
            return;
        }
        Primitive(PrimitiveType.Cylinder, "Lamba direği", lamp, new Vector3(0f, 2.65f, 0f), new Vector3(0.12f, 2.65f, 0.12f), metal, true);
        Primitive(PrimitiveType.Cylinder, "Direk kaidesi", lamp, new Vector3(0f, 0.075f, 0f), new Vector3(0.32f, 0.075f, 0.32f), metal, false);
        var neck = Box("Lamba kolu", lamp, new Vector3(0f, 5.23f, 0.33f), new Vector3(0.10f, 0.10f, 0.78f), metal);
        neck.transform.localRotation = Quaternion.Euler(-9f, 0f, 0f);
        Sphere("Armatür gövdesi", lamp, new Vector3(0f, 5.25f, 0.8f), new Vector3(0.35f, 0.15f, 0.61f), metal);
        streetBulbs.Add(Primitive(PrimitiveType.Sphere, "Armatür camı", lamp, new Vector3(0f, 5.19f, 0.8f),
            new Vector3(0.28f, 0.07f, 0.49f), lens, false).GetComponent<Renderer>());
    }

    private static void AddTree(Transform parent, Vector3 position, float size, Material bark, Material shade,
        Material leaves, Material bright, bool solid)
    {
        var tree = Group("Çınar", parent, position);
        if (tree.position.y <= .025f)
            terrainTrees.Add(tree);
        tree.localRotation = Quaternion.Euler(0f, position.x * 7.1f, 0f);
        tree.localScale *= size;
        var model = RuntimeCustomMeshLoader.InstantiateEmh("Cinar", "Çınar", tree);
        if (model != null)
        {
            model.transform.localScale = Vector3.one * 1.04f;
            if (solid)
                Box("Ağaç gövdesi çarpışması", tree, new Vector3(0f, 1.45f, 0f), new Vector3(.45f, 2.9f, .45f), null, true);
            foreach (var renderer in model.GetComponentsInChildren<Renderer>())
                seasonalLeaves.Add(renderer);
            return;
        }
        Primitive(PrimitiveType.Cylinder, "Gövde", tree, Vector3.up * 1.4f, new Vector3(0.33f, 1.4f, 0.33f), bark, solid);
        var branch = Primitive(PrimitiveType.Cylinder, "Dal", tree, new Vector3(0.27f, 2.65f, -0.2f),
            new Vector3(0.19f, 0.88f, 0.19f), bark, false);
        branch.transform.localRotation = Quaternion.Euler(-20f, 0f, -31f);
        Sphere("Yaprak kümesi", tree, new Vector3(0f, 3.66f, 0f), new Vector3(3.42f, 2.37f, 3.17f), shade);
        Sphere("Yaprak kümesi", tree, new Vector3(-0.92f, 4.19f, 0.18f), new Vector3(2.35f, 2.05f, 2.55f), leaves);
        Sphere("Yaprak kümesi", tree, new Vector3(0.77f, 4.47f, -0.45f), new Vector3(2.83f, 2.55f, 2.66f), leaves);
        Sphere("Yaprak kümesi", tree, new Vector3(0.21f, 5.22f, 0.13f), new Vector3(2.13f, 1.75f, 2.21f), bright);
        foreach (var renderer in tree.GetComponentsInChildren<Renderer>())
            if (renderer.name == "Yaprak kümesi")
                seasonalLeaves.Add(renderer);
    }

    private static void AddBench(Transform parent, Vector3 position, float yaw, Material wood, Material metal, bool armrests = false)
    {
        var bench = Group("Park oturma yeri", parent, position);
        ReserveTerrainPad(bench.position, .95f, .95f);
        ExcludeWoodlandPad(bench.position, 1.15f, 1.05f);
        bench.localRotation = Quaternion.Euler(0f, yaw, 0f);
        RegisterBench(bench);
        var model = RuntimeCustomMeshLoader.InstantiateEmh("ParkBanki", "Park bankı", bench);
        if (model != null)
        {
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Box("Bank çarpışması", bench, new Vector3(0f, .44f, 0f), new Vector3(1.65f, .88f, .56f), null, true);
            return;
        }
        foreach (float x in new[] { -0.64f, 0.64f })
        {
            Box("Bank ayağı", bench, new Vector3(x, 0.22f, 0f), new Vector3(0.09f, 0.44f, 0.47f), metal, true);
            Box("Bank sırt taşıyıcısı", bench, new Vector3(x, 0.64f, 0.22f), new Vector3(0.085f, 0.68f, 0.085f), metal);
        }
        for (int i = -1; i <= 1; i++)
        {
            Box("Oturma tahtası", bench, new Vector3(0f, 0.45f, i * 0.145f), new Vector3(1.65f, 0.055f, 0.13f), wood, true);
            Box("Sırt tahtası", bench, new Vector3(0f, 0.79f + i * 0.125f, 0.24f), new Vector3(1.65f, 0.11f, 0.042f), wood);
        }
        if (armrests)
        {
            foreach (float side in new[] { -.76f, .76f })
            {
                Box("Bank kolçağı", bench, new Vector3(side, .70f, 0f), new Vector3(.065f, .065f, .41f), wood);
                Box("Kolçak desteği", bench, new Vector3(side, .572f, -.12f), new Vector3(.05f, .239f, .054f), metal, true);
            }
        }
    }

    private static void AddStreetSign(Transform parent, Vector3 position, string label, float yaw, Material metal, Material board)
    {
        var post = Group(label, parent, position);
        ReserveTerrainPad(post.position, .35f, .35f);
        ExcludeWoodlandPad(post.position, .75f, .55f);
        post.localRotation = Quaternion.Euler(0f, yaw, 0f);
        var model = RuntimeCustomMeshLoader.InstantiateEmh("SokakLevhasi", "Sokak levhası modeli", post);
        if (model != null)
        {
            Box("Levha direği çarpışması", post, new Vector3(0f, 1.15f, 0f), new Vector3(.13f, 2.30f, .13f), null, true);
            Box("Sokak levhası yüzü", post, new Vector3(0f, 2.236f, -.064f), new Vector3(1.72f, .25f, .008f), board);
            AddSignText(post, label, new Vector3(0f, 2.236f, -.070f), .035f, 1.60f, .185f);
            return;
        }
        Primitive(PrimitiveType.Cylinder, "Levha direği", post, new Vector3(0f, 1.17f, 0f), new Vector3(0.067f, 1.17f, 0.067f), metal, true);
        Box("Sokak levhası", post, new Vector3(0f, 2.13f, 0f), new Vector3(1.8f, 0.29f, 0.065f), board);
        AddSignText(post, label, new Vector3(0f, 2.13f, -0.038f), .035f, 1.65f, .189f);
    }

    private static void BuildProjectSites(Transform world)
    {
        var barrierFoot = Surface("Bariyer tabanı", new Color32(78, 76, 69, 255));
        var reflective = Surface("Bariyer reflektörü", new Color32(255, 222, 158, 255));

        var points = GeneratedLayout?.Projects ?? ProjectPoints;
        foreach (var entry in points)
        {
            var id = entry.Key;
            if (Procurement.IsIhlamurProject(id) && City == Municipality.Cinar)
                continue;
            string design = id switch
            {
                "west_park_gate" => "wide_gate",
                "square_accessible_parking" => "accessible_parking",
                "south_rest_point" => "rest_bench",
                "east_tree_grate" => "tree_grate",
                "north_quiet_area" => "quiet_garden",
                _ => id
            };
            var size = WorkSize(design);
            var site = Group("Uygulama - " + id, world, entry.Value);
            var works = Group("Şantiye", site, Vector3.zero);
            works.position = WorkCenter(id, entry.Value);
            ReserveTerrainPad(works.position, size.x * .5f + .35f, size.y * .5f + .35f);
            ExcludeWoodlandPad(works.position, size.x * .5f + .6f, size.y * .5f + .6f);
            var survey = Group("Saha keşif ekibi", site, new Vector3(.86f, 0f, -.48f));
            NeighborhoodCrew.BuildSurvey(survey);
            GameObject warnings = null;
            if (id == "drainage")
                warnings = BuildDrainageRoadWarnings(site);
            for (var side = -1; side <= 1; side += 2)
            {
                AddBarrier(works, new Vector3(0f, 0f, side * size.y * .5f), 0f, size.x, barrierFoot, reflective);
                AddBarrier(works, new Vector3(side * size.x * .5f, 0f, 0f), 90f, size.y, barrierFoot, reflective);
            }
            Box("Kapalı uygulama alanı", works, new Vector3(0f, 0.72f, 0f), new Vector3(size.x, 1.44f, size.y), null, true);
            NeighborhoodCrew.BuildConstruction(works, id, size);

            var improvement = Group("Tamamlanan uygulama", site, Vector3.zero);
            var existing = BuildCivicProject(id, site, improvement) ?? BuildCatalogProject(design, site, improvement) ??
                BuildIhlamurProject(id, site, improvement);
            if (existing == null)
                BuildImprovement(id, improvement);
            works.gameObject.SetActive(false);
            survey.gameObject.SetActive(false);
            improvement.gameObject.SetActive(false);

            Sites.Add(id, new ProjectSite
            {
                Root = site.gameObject,
                Works = works.gameObject,
                RoadWarnings = warnings,
                Survey = survey.gameObject,
                Improvement = improvement.gameObject,
                ExistingIssue = existing
            });
        }
    }

    private static Vector2 WorkSize(string id) => id switch
    {
        "ramp" or "tactile" or "wayfinding" => new Vector2(2.5f, 2.05f),
        "tactile_nw" or "tactile_ne" or "tactile_sw" or "tactile_se" => new Vector2(1.8f, .86f),
        "drainage" => DrainageWorkBounds.size,
        "rain_garden" => new Vector2(6.1f, 4.9f),
        "playground" => new Vector2(5.6f, 4.5f),
        "shade" => new Vector2(5.1f, 3.45f),
        "assembly" => new Vector2(5.4f, 4.2f),
        "sidewalk" or "boarding" or "winter" => new Vector2(4.9f, 2.2f),
        "picnic_area" => new Vector2(3.7f, 3.4f),
        "cycle_parking" or "lookout_rail" => new Vector2(3.45f, 2.1f),
        "school_pavement" => new Vector2(2.3f, 2.1f),
        "greenway_access" => new Vector2(2.5f, 2.8f),
        "quiet_garden" => new Vector2(3.65f, 2.8f),
        "wide_gate" => new Vector2(3.25f, 1.95f),
        "accessible_parking" => new Vector2(3.8f, 4.65f),
        "ihl_market" => new Vector2(3.8f, 2.8f),
        "ihl_walk" => new Vector2(3.25f, 1.6f),
        "ihl_cycle" => new Vector2(3.1f, 2.25f),
        _ => new Vector2(2.04f, 2.04f)
    };

    internal static bool PedestrianGreenPhase => traffic != null &&
        traffic.CurrentPhase == NeighborhoodTraffic.SignalPhase.Pedestrians;

    private sealed class AudioPedestrianSignalVisual : MonoBehaviour
    {
        private Renderer red;
        private Renderer green;
        private Material offMat;
        private Material redMat;
        private Material greenMat;
        private bool wasGreen;

        internal void Bind(Renderer red, Renderer green, Material offMat, Material redMat, Material greenMat)
        {
            this.red = red;
            this.green = green;
            this.offMat = offMat;
            this.redMat = redMat;
            this.greenMat = greenMat;
            Apply(true, force: true);
        }

        private void Update() => Apply(PedestrianGreenPhase, force: false);

        private void Apply(bool pedGreen, bool force)
        {
            if (!force && pedGreen == wasGreen)
                return;
            wasGreen = pedGreen;
            if (red != null)
                red.sharedMaterial = pedGreen ? offMat : redMat;
            if (green != null)
                green.sharedMaterial = pedGreen ? greenMat : offMat;
        }
    }

    private static void AddBarrier(Transform parent, Vector3 position, float yaw, float length, Material foot, Material reflective)
    {
        var side = Group("Şantiye bariyeri", parent, position);
        side.localRotation = Quaternion.Euler(0f, yaw, 0f);
        var model = RuntimeCustomMeshLoader.InstantiateEmh("SantiyeBariyeri", "Şantiye bariyeri", side);
        if (model != null)
        {
            model.transform.localScale = new Vector3(length / 2.574f, 1f, 1f);
            return;
        }
        side.localScale = new Vector3(length / 2.04f, 1f, 1f);
        Box("Bariyer üst ray", side, new Vector3(0f, 0.56f, 0f), new Vector3(2.1f, 0.19f, 0.09f), worksMarker);
        Box("Bariyer alt ray", side, new Vector3(0f, 0.27f, 0f), new Vector3(2.1f, 0.07f, 0.075f), worksMarker);

        for (var i = -4; i <= 4; i++)
        {
            var x = i * 0.207f;
            Box("Dikme", side, new Vector3(x, 0.39f, 0f), new Vector3(0.045f, 0.31f, 0.045f), worksMarker);
            if (i % 2 == 0)
            {
                Box("Reflektör", side, new Vector3(x, 0.56f, 0.052f), new Vector3(0.11f, 0.09f, 0.012f), reflective);
                Box("Reflektör", side, new Vector3(x, 0.56f, -0.052f), new Vector3(0.11f, 0.09f, 0.012f), reflective);
            }
        }
        Box("Ayak", side, new Vector3(-0.83f, 0.059f, 0f), new Vector3(0.19f, 0.11f, 0.37f), foot);
        Box("Ayak", side, new Vector3(0.83f, 0.059f, 0f), new Vector3(0.19f, 0.11f, 0.37f), foot);
    }

    private static void BuildImprovement(string id, Transform parent)
    {
        if (PrepareTactileGuide(id, parent))
            return;
        switch (id)
        {
            case "ramp":
                hospitalRamp.SetParent(parent, true);
                break;
            case "tactile":
                BuildCourtTactile(parent);
                break;
            case "shelter":
                AddShelter(parent, Vector3.zero, new Vector3(4.8f, 2.74f, 2.12f), 180f);
                break;
            case "shade":
                BuildParkPergola(parent);
                break;
            case "signal":
            {
                var sig = AddObstacle(AccessModels + "04-Sesli-Yaya-Sinyali", parent, new Vector3(0.75f, 0.03f, 1.01f),
                    new Vector3(0.86f, 2.13f, 0.78f), 180f);
                ConfigureAudioPedestrianSignal(sig);
                break;
            }
            default:
                BuildInfrastructure(id, parent);
                break;
        }
    }

    private static void ConfigureAudioPedestrianSignal(Transform signal)
    {
        if (signal == null)
            return;
        Renderer red = null, green = null;
        foreach (var r in signal.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (r.name == "Red")
                red = r;
            else if (r.name == "Green")
                green = r;
        }
        if (red == null && green == null)
            return;

        var offMat = Surface("Sesli sinyal · kapalı mercek", new Color32(36, 44, 42, 255));
        var redMat = MakeSignalLensMaterial("Sesli sinyal kırmızı", new Color32(230, 42, 36, 255));
        var greenMat = MakeSignalLensMaterial("Sesli sinyal yeşil", new Color32(60, 215, 117, 255));
        signal.gameObject.AddComponent<AudioPedestrianSignalVisual>().Bind(red, green, offMat, redMat, greenMat);
    }

    internal static Material MakeSignalLensMaterial(string name, Color color)
    {
        var material = Surface(name, color);
        material.SetFloat("_Smoothness", .6f);
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", color * .65f);
        return material;
    }

    private static void AddShelter(Transform parent, Vector3 position, Vector3 size, float yaw)
    {
        var shelter = AddModel(AccessModels + "07-Durak-Golgeligi", parent, position, size, yaw, uniform: false);
        AddSurfaceColliders(shelter, "Shelter upright", "windbreak", "Seat", "Bench");
        ExcludeWoodlandPad(shelter.position, size.x * .5f + .4f, size.z * .5f + .4f);
    }

    private static void AddSurfaceColliders(Transform model, params string[] names)
    {
        foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
        foreach (var name in names)
        {
            if (filter.sharedMesh == null || filter.name.IndexOf(name, System.StringComparison.OrdinalIgnoreCase) < 0)
                continue;

            filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
            break;
        }
    }

    private static Transform AddObstacle(string path, Transform parent, Vector3 position, Vector3 size, float yaw)
    {
        var asset = AddModel(path, parent, position, size, yaw);
        var bounds = AddModelCollider(asset, "Donatı çarpışma hacmi", minimumHeight: 0f);
        ReserveTerrainBounds(bounds);
        ExcludeWoodlandPad(bounds.center, bounds.extents.x + .3f, bounds.extents.z + .3f);
        return asset;
    }

    private static Bounds AddModelCollider(Transform model, string name, float minimumHeight)
    {
        var bounds = RenderBounds(model.GetComponentsInChildren<Renderer>());
        var size = new Vector3(bounds.size.x, Mathf.Max(bounds.size.y, minimumHeight), bounds.size.z);
        var center = new Vector3(bounds.center.x, bounds.min.y + size.y * 0.5f, bounds.center.z);
        Box(name, model, model.InverseTransformPoint(center), size, null, true);
        return bounds;
    }

    private static bool TryMapToEmh(string path, out string emhName)
    {
        emhName = null;
        if (string.IsNullOrEmpty(path))
            return false;

        if (path.StartsWith("Mahalle019/", System.StringComparison.OrdinalIgnoreCase))
        {
            emhName = path.Substring("Mahalle019/".Length);
            return RuntimeCustomMeshLoader.HasEmh(emhName);
        }

        string mapped = path switch
        {
            BuildingModels + "Hastane" => "Hastane",
            BuildingModels + "Mahalle-Okulu" => "MahalleOkulu",
            BuildingModels + "Mahalle-Ofis" => "MahalleOfis",
            BuildingModels + "Mahalle-Marketi" => "MahalleMarketi",
            BuildingModels + "Mustakil-Ev" => "MustakilEv",
            BuildingModels + "Pastel-Apartman" => "PastelApartman",
            "NeighborhoodModels/UploadedModels/Apartman" => "Apartman",
            "NeighborhoodModels/UploadedModels/MustakilEv" => "BahceliEv",
            AccessModels + "02-Kaldirim-Rampasi" => "KaldirimRampasi",
            AccessModels + "03-Isitmali-Kaldirim" => "IsitmaliKaldirim",
            AccessModels + "04-Sesli-Yaya-Sinyali" => "SesliYayaSinyali",
            AccessModels + "05-Yon-Cizgili-Karo" => "YonKarosu",
            AccessModels + "06-Noktali-Uyari-Karosu" => "UyariKarosu",
            AccessModels + "07-Durak-Golgeligi" => "DurakGolgeligi",
            AccessModels + "08-Dis-Cephe-Asansoru" => "CepheAsansoru",
            AccessModels + "09-Alcak-Tabanli-Otobus" => "AlcakTabanliOtobus",
            AccessModels + "10-Egimli-Yol-Korkulugu" => "EgimliKorkuluk",
            AccessModels + "11-Merdiven-Korkulugu" => "MerdivenKorkulugu",
            "NeighborhoodModels/BebekArabasi" => "BebekArabasi",
            "NeighborhoodModels/VoleybolTopu" => "VoleybolTopu",
            "NeighborhoodModels/Santiye/Kamyon" => "Kamyon",
            "NeighborhoodModels/LandscapePack/BirchTree_1" => "Hus",
            "NeighborhoodModels/LandscapePack/Bush_1" => "Cali",
            "NeighborhoodModels/LandscapePack/Flowers" => "Cicek",
            "NeighborhoodModels/LandscapePack/Grass" => "Cim",
            "NeighborhoodModels/LandscapePack/PineTree_1" => "CamAgaci",
            "NeighborhoodModels/LandscapePack/Rock_1" => "Kaya",
            "NeighborhoodModels/LandscapePack/Willow_1" => "Sogut",
            _ => null
        };
        if (mapped == null || !RuntimeCustomMeshLoader.HasEmh(mapped))
            return false;
        emhName = mapped;
        return true;
    }

    internal static Transform AddEmhModel(string emhName, string objectName, Transform parent, Vector3 position,
        Vector3 size, float yaw, bool uniform = true)
    {
        var holder = Group(objectName, parent, position);
        var savedRotation = holder.rotation;
        holder.rotation = Quaternion.identity;
        var inner = AddModel("Mahalle019/" + emhName, holder, Vector3.zero, size, 0f, uniform);
        inner.localRotation = Quaternion.Euler(0f, yaw, 0f);
        holder.rotation = savedRotation;
        return holder;
    }

    internal static Transform AddModel(string path, Transform parent, Vector3 position, Vector3 size, float yaw, bool uniform = true)
    {
        string modelName;
        GameObject model;
        Transform holder;
        bool isEmh = TryMapToEmh(path, out string emhName);
        if (isEmh)
        {
            modelName = emhName;
            holder = Group(modelName, parent, position);
            model = RuntimeCustomMeshLoader.InstantiateEmh(emhName, modelName, holder);
            if (model == null)
                throw new System.InvalidOperationException("Mahalle .emh modeli yüklenemedi: " + emhName);
        }
        else
        {
            var prefab = Resources.Load<GameObject>(path);
            if (prefab == null)
                throw new System.InvalidOperationException("Mahalle modeli bulunamadı: " + path);
            modelName = prefab.name;
            holder = Group(modelName, parent, position);
            model = Object.Instantiate(prefab, holder);
            model.name = modelName;
        }

        model.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * model.transform.localRotation;

        var renderers = model.GetComponentsInChildren<Renderer>();
        var bounds = RenderBounds(renderers);
        var widthScale = size.x / Mathf.Max(bounds.size.x, 0.01f);
        var heightScale = size.y / Mathf.Max(bounds.size.y, 0.01f);
        var depthScale = size.z / Mathf.Max(bounds.size.z, 0.01f);
        var fit = uniform ? Vector3.one * Mathf.Min(widthScale, heightScale, depthScale)
            : new Vector3(widthScale, heightScale, depthScale);

        // Fit in world axes before moving the model to its ground contact point.
        var fitRoot = Group("Model ölçeği", holder, Vector3.zero);
        model.transform.SetParent(fitRoot, false);
        fitRoot.localScale = fit;
        bounds = RenderBounds(renderers);
        var fittingOffset = holder.position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        fitRoot.position += fittingOffset;
        if (path.StartsWith(BuildingModels, System.StringComparison.Ordinal) ||
            path.StartsWith("NeighborhoodModels/UploadedModels/", System.StringComparison.Ordinal))
        {
            bounds.center += fittingOffset;
            ReserveTerrainBounds(bounds);
        }

        if (!isEmh)
        {
            foreach (var renderer in renderers)
            {
                var materials = renderer.sharedMaterials;
                for (var i = 0; i < materials.Length; i++)
                    materials[i] = ToUrp(materials[i]);
                renderer.sharedMaterials = materials;
            }
        }
        return holder;
    }

    internal static Transform AddAlignedVehicleModel(string path, Transform parent, Vector3 size, string markerName,
        bool markerAtRear, bool uniform)
    {
        var vehicle = Group("Ölçek ve yön", parent, Vector3.zero);
        vehicle.rotation = Quaternion.identity;
        var model = AddModel(path, vehicle, Vector3.zero, Vector3.one, 0f);
        var parts = model.GetComponentsInChildren<Renderer>();
        Renderer marker = System.Array.Find(parts, part => part.name.StartsWith(markerName, System.StringComparison.Ordinal));
        if (marker == null)
            throw new System.InvalidOperationException("Araç modelinin yön parçası bulunamadı: " + markerName);
        Vector3 facing = Vector3.ProjectOnPlane(marker.bounds.center - model.position, Vector3.up);
        model.localRotation = Quaternion.Euler(0f, Vector3.SignedAngle(facing,
            markerAtRear ? Vector3.back : Vector3.forward, Vector3.up), 0f);
        Vector3 native = RenderBounds(parts).size;
        var axisFit = new Vector3(size.x / native.x, size.y / native.y, size.z / native.z);
        vehicle.localScale = uniform ? Vector3.one * Mathf.Min(axisFit.x, axisFit.y, axisFit.z) : axisFit;
        vehicle.localRotation = Quaternion.identity;
        return vehicle;
    }

    private static Bounds RenderBounds(Renderer[] renderers)
    {
        if (renderers.Length == 0)
            throw new System.InvalidOperationException("Mahalle modelinde çizilecek geometri bulunamadı.");

        var bounds = renderers[0].bounds;
        for (var i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    internal static Material ToUrp(Material source, bool opaque = false)
    {
        if (source == null)
            return Surface("Varsayılan model yüzeyi", new Color32(185, 175, 158, 255));
        if (!opaque && source.shader == litShader)
            return source;
        var key = (source, opaque);
        if (ModelMaterials.TryGetValue(key, out var mapped))
            return mapped;

        var color = source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") :
            source.HasProperty("_Color") ? source.GetColor("_Color") : Color.white;
        if (opaque)
            color.a = 1f;
        var material = Surface(source.name, color);
        if (source.HasProperty("_BaseMap"))
            material.SetTexture("_BaseMap", source.GetTexture("_BaseMap"));
        else if (source.HasProperty("_MainTex"))
            material.SetTexture("_BaseMap", source.GetTexture("_MainTex"));
        if (source.HasProperty("_Metallic"))
            material.SetFloat("_Metallic", source.GetFloat("_Metallic"));
        if (source.HasProperty("_Glossiness"))
            material.SetFloat("_Smoothness", Mathf.Min(source.GetFloat("_Glossiness"), 0.68f));

        if (color.a < 0.98f)
        {
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
        }

        ModelMaterials.Add(key, material);
        return material;
    }

    internal static Material Surface(string name, Color color)
    {
        var material = new Material(litShader) { name = name, color = color };
        material.SetFloat("_Smoothness", 0.2f);
        return material;
    }

    internal static Transform Group(string name, Transform parent, Vector3 position)
    {
        var group = new GameObject(name).transform;
        group.SetParent(parent, false);
        group.localPosition = position;
        return group;
    }

    internal static GameObject Box(string name, Transform parent, Vector3 position, Vector3 size, Material material, bool solid = false)
    {
        if (material == null)
        {
            var invisible = Group(name, parent, position);
            var collider = invisible.gameObject.AddComponent<BoxCollider>();
            collider.size = size;
            return invisible.gameObject;
        }

        return Primitive(PrimitiveType.Cube, name, parent, position, size, material, solid);
    }

    private static void Sphere(string name, Transform parent, Vector3 position, Vector3 size, Material material)
    {
        Primitive(PrimitiveType.Sphere, name, parent, position, size, material, false);
    }

    internal static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 size,
        Material material, bool solid)
    {
        var primitive = GameObject.CreatePrimitive(type);
        primitive.name = name;
        primitive.transform.SetParent(parent, false);
        primitive.transform.localPosition = position;
        primitive.transform.localScale = size;
        primitive.GetComponent<Renderer>().sharedMaterial = material;
        if (!solid)
        {
            var collider = primitive.GetComponent<Collider>();
            collider.enabled = false;
            if (Application.isPlaying)
                Object.Destroy(collider);
            else
                Object.DestroyImmediate(collider);
        }
        return primitive;
    }
}
