using UnityEngine;

public static partial class NeighborhoodWorld
{
    private static Material parkWalkMaterial;
    private static Material parkPlayMaterial;
    private static Material parkSeatTimber;
    private static Material parkSeatMetal;

    private static void PrepareParkSurfaces()
    {
        parkWalkMaterial = Grain("Çınar Parkı tek renk doğal taş zemin", new Color32(179, 166, 143, 255), 12, 43);
        parkPlayMaterial = Grain("Çınar Parkı bütünleşik kauçuk zemin", new Color32(129, 106, 88, 255), 12, 26, joints: true);
        parkSeatTimber = Surface("Çınar Parkı bank ahşabı", new Color32(140, 100, 67, 255));
        parkSeatMetal = Surface("Çınar Parkı bank profili", new Color32(63, 77, 72, 255));
    }

    private static void BuildParkConnections(Transform district, Material paving, Material wood, Material metal)
    {
        var park = Group("Çınar Parkı yürüyüş ve dinlenme alanı", district, Vector3.zero);
        var path = parkWalkMaterial;
        var flowers = Surface("Park saksı çiçeği", new Color32(181, 126, 112, 255));
        var paleFlowers = Surface("Park açık renk çiçeği", new Color32(214, 197, 142, 255));
        var foliage = Surface("Park çiçeklik yaprağı", new Color32(86, 118, 70, 255));
        var stone = Surface("Çiçeklik bordür taşı", new Color32(141, 136, 116, 255));
        var soil = Surface("Park çiçeklik toprağı", new Color32(107, 87, 69, 255));

        // Baseline amenities stay beside the improvements so construction never owns the through path.
        AddParkWalk(park, "Girişten çocuk parkına yürüyüş bağlantısı", 2.25f, path,
            new Vector2(-15f, 18.9f), new Vector2(-15.6f, 21.25f), new Vector2(-16.95f, 23.2f),
            new Vector2(-17.85f, 25.25f), new Vector2(-18.25f, 27.35f), new Vector2(-17.85f, 29.25f),
            new Vector2(-16.9f, 31.2f), new Vector2(-16.65f, 35.1f));
        AddParkWalk(park, "Çınar Parkı batı gezinti yolu", 2.25f, path,
            new Vector2(-22.75f, 35f), new Vector2(-29.6f, 35f), new Vector2(-32.5f, 35.25f),
            new Vector2(-34.9f, 36.22f), new Vector2(-37.3f, 37.05f));
        GroundPanel("Çınar Parkı kesintisiz ana yaya güzergâhı", park, -14.35f, 35f, 17.75f, 2.25f,
            .021f, path, 1.18f);
        AddParkWalk(park, "Çınar Parkı kuzey-batı yürüyüş yolu", 2.25f, path,
            new Vector2(-20.4f, 15.4f), new Vector2(-26.5f, 15.4f), new Vector2(-33.2f, 15.4f), new Vector2(-37.7f, 15.4f));
        AddParkWalk(park, "Çınar Parkı batı kapısı bağlantısı", 2.25f, path,
            new Vector2(-37.7f, 8.7f), new Vector2(-37.7f, 12.8f), new Vector2(-37.7f, 15.4f));
        AddParkWalk(park, "Çınar Parkı batı gezinti bağlantısı", 2.25f, path,
            new Vector2(-33.2f, 15.4f), new Vector2(-33.2f, 25.2f), new Vector2(-33.2f, 35.1f));
        AddParkWalk(park, "Çınar Parkı piknik patikası", 1.92f, path,
            new Vector2(-29.55f, 35f), new Vector2(-30.3f, 36.8f), new Vector2(-30.78f, 38.2f),
            new Vector2(-31.1f, 39.35f));

        // Park içi doğal peyzaj vurguları (yürüyüş yollarının dışındaki çim adalar)
        AddParkLandscapeAccent(park, "Hus", "Huş ağacı", new Vector3(-26.5f, 0f, 20.5f), new Vector3(1.8f, 4.1f, 1.6f), 18f, solid: true);
        AddParkLandscapeAccent(park, "Sogut", "Söğüt ağacı", new Vector3(-29.8f, 0f, 20.8f), new Vector3(2.5f, 3.6f, 2.5f), -35f, solid: true);
        AddParkLandscapeAccent(park, "CamAgaci", "Çam ağacı", new Vector3(-35.6f, 0f, 22.0f), new Vector3(2.1f, 3.2f, 2.1f), 42f, solid: true);
        AddParkLandscapeAccent(park, "Cali", "Park çalısı", new Vector3(-24.0f, 0f, 20.0f), new Vector3(1.4f, 0.9f, 1.2f), 12f, solid: true);
        AddParkLandscapeAccent(park, "Cali", "Park çalısı", new Vector3(-11.2f, 0f, 28.5f), new Vector3(1.3f, 0.85f, 1.1f), 64f, solid: true);
        AddParkLandscapeAccent(park, "Cim", "Çim kümesi", new Vector3(-22.2f, 0f, 22.5f), new Vector3(.65f, .65f, .65f), 25f, solid: false);
        AddParkLandscapeAccent(park, "Cim", "Çim kümesi", new Vector3(-29.2f, 0f, 22.8f), new Vector3(.70f, .70f, .70f), 110f, solid: false);
        AddParkLandscapeAccent(park, "Cicek", "Kır çiçekleri", new Vector3(-23.0f, 0f, 24.0f), new Vector3(.62f, .75f, .60f), 5f, solid: false);
        AddParkLandscapeAccent(park, "Cicek", "Kır çiçekleri", new Vector3(-27.2f, 0f, 24.2f), new Vector3(.65f, .78f, .62f), 130f, solid: false);
        AddParkLandscapeAccent(park, "Kaya", "Dekoratif kaya", new Vector3(-25.4f, 0f, 18.8f), new Vector3(.95f, .72f, .82f), 32f, solid: true);
        AddParkLandscapeAccent(park, "Kaya", "Dekoratif kaya", new Vector3(-12.0f, 0f, 27.6f), new Vector3(.88f, .68f, .78f), -48f, solid: true);

        var parkLens = Surface("Park yürüyüş armatür camı", new Color32(242, 222, 176, 255));
        foreach (var lampPoint in new[] {
            new Vector3(-20.8f, .02f, 17.6f), new Vector3(-31.2f, .02f, 17.6f),
            new Vector3(-31.2f, .02f, 33.0f), new Vector3(-15.0f, .02f, 33.1f)
        })
            AddStreetLamp(park, lampPoint, metal, parkLens);

        GroundPanel("Çınar Parkı batı dinlenme terası", park, -37.2f, 37.7f, 4.7f, 4.05f, .023f, path, 1.18f);
        AddBench(park, new Vector3(-37.3f, .023f, 39.0f), 0f, parkSeatTimber, parkSeatMetal);
        GroundPanel("Park piknik masası zemini", park, -31.2f, 39.75f, 4.4f, 3.4f, .024f, path, 1.18f);
        AddPicnicTable(park, new Vector3(-31.2f, .024f, 40.08f), parkSeatTimber, parkSeatMetal);
        AddBenchAlcove(park, new Vector3(-15.8f, .022f, 17.45f), -90f, path, parkSeatTimber, parkSeatMetal);
        AddBenchAlcove(park, new Vector3(-20.24f, .023f, 26.0f), -90f, path, parkSeatTimber, parkSeatMetal);
        AddBenchAlcove(park, new Vector3(-16.66f, .023f, 37.27f), 0f, path, parkSeatTimber, parkSeatMetal);
        AddBenchAlcove(park, new Vector3(8.42f, .021f, 36.25f), 0f, paving, wood, metal);
        AddParkBed(park, new Vector3(-14.48f, .021f, 12.22f), 15f, soil, stone, foliage, flowers, paleFlowers);
        AddParkBed(park, new Vector3(-9.29f, .021f, 12.25f), -12f, soil, stone, foliage, paleFlowers, flowers);
        AddParkBed(park, new Vector3(-13.45f, .021f, 23.32f), 12f, soil, stone, foliage, flowers, paleFlowers);
        AddParkBed(park, new Vector3(-34.7f, .021f, 38.54f), 31f, soil, stone, foliage, paleFlowers, flowers);
        AddParkBed(park, new Vector3(-24.95f, .021f, 27.19f), 0f, soil, stone, foliage, flowers, paleFlowers);

        var rack = Group("Bisiklet park demirleri", park, new Vector3(-16.6f, .023f, 13.33f));
        GroundPanel("Bisiklet park cebi", rack, 0f, 0f, 2.15f, 1.32f, 0f, path, 1.18f);
        GroundPanel("Bisiklet parkı yaya bağlantısı", park, -17.83f, 13.33f, 2.20f, 1.15f, .0224f, path, 1.18f);
        if (RuntimeCustomMeshLoader.HasEmh("BisikletParki"))
        {
            var rackModel = AddEmhModel("BisikletParki", "Bisiklet park demirleri", rack, Vector3.zero,
                new Vector3(2.15f, .73f, 1.32f), 0f);
            AddModelCollider(rackModel, "Bisiklet parkı çarpışması", .70f);
            if (RuntimeCustomMeshLoader.HasEmh("Bisiklet"))
                AddEmhModel("Bisiklet", "Park edilmiş bisiklet", rack, new Vector3(-.55f, 0f, 0f),
                    new Vector3(.60f, 1.05f, 1.80f), 8f);
        }
        else
        {
            for (int i = -1; i <= 1; i++)
            {
                float x = i * .58f;
                var near = new Vector3(x, .61f, -.28f);
                var far = new Vector3(x, .61f, .28f);
                AddParkRod("Bisiklet demiri ayağı", rack, new Vector3(x, 0f, -.28f), near, .045f, metal, true);
                AddParkRod("Bisiklet demiri üstü", rack, near, far, .045f, metal);
                AddParkRod("Bisiklet demiri ayağı", rack, far, new Vector3(x, 0f, .28f), .045f, metal, true);
            }
        }
    }

    private static void AddParkLandscapeAccent(Transform park, string emhName, string label, Vector3 point,
        Vector3 size, float yaw, bool solid)
    {
        if (!RuntimeCustomMeshLoader.HasEmh(emhName))
            return;
        var item = AddEmhModel(emhName, label, park, point, size, yaw);
        ReserveTerrainPad(point, size.x * .5f, size.z * .5f);
        ExcludeWoodlandPad(point, size.x * .6f + .4f, size.z * .6f + .4f);
        if (solid)
            AddModelCollider(item, label + " çarpışması", .3f);
        foreach (var r in item.GetComponentsInChildren<Renderer>())
            seasonalLeaves.Add(r);
    }

    private static void AddParkWalk(Transform parent, string name, float width, Material material, params Vector2[] points)
    {
        var walk = Group(name, parent, Vector3.zero);
        var vertices = new Vector3[points.Length * 2];
        var uv = new Vector2[vertices.Length];
        var triangles = new int[(points.Length - 1) * 6];
        float distance = 0f;
        for (int i = 0; i < points.Length; i++)
        {
            Vector2 next = (points[Mathf.Min(i + 1, points.Length - 1)] - points[Mathf.Max(i - 1, 0)]).normalized;
            Vector2 across = new Vector2(next.y, -next.x) * (width * .5f);
            Vector2 left = points[i] - across;
            Vector2 right = points[i] + across;
            if (i > 0)
            {
                distance += Vector2.Distance(points[i - 1], points[i]);
                float half = width * .5f + .35f;
                ExcludeWoodland(Rect.MinMaxRect(
                    Mathf.Min(points[i - 1].x, points[i].x) - half,
                    Mathf.Min(points[i - 1].y, points[i].y) - half,
                    Mathf.Max(points[i - 1].x, points[i].x) + half,
                    Mathf.Max(points[i - 1].y, points[i].y) + half));
            }
            int a = i * 2;
            vertices[a] = new Vector3(left.x, .0196f, left.y);
            vertices[a + 1] = new Vector3(right.x, .0196f, right.y);
            uv[a] = new Vector2(0f, distance * .77f);
            uv[a + 1] = new Vector2(width * .77f, distance * .77f);
            if (i == points.Length - 1)
                continue;
            int t = i * 6;
            triangles[t] = a;
            triangles[t + 1] = a + 2;
            triangles[t + 2] = a + 1;
            triangles[t + 3] = a + 1;
            triangles[t + 4] = a + 2;
            triangles[t + 5] = a + 3;
        }
        var mesh = new Mesh { name = name, vertices = vertices, uv = uv, triangles = triangles };
        mesh.RecalculateNormals();
        walk.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var surface = walk.gameObject.AddComponent<MeshRenderer>();
        surface.sharedMaterial = material;
        ReserveTerrainBounds(surface.bounds);
    }

    private static void AddBenchAlcove(Transform parent, Vector3 point, float yaw, Material paving, Material wood, Material metal)
    {
        var alcove = Group("Yol dışında oturma cebi", parent, point);
        alcove.localRotation = Quaternion.Euler(0f, yaw, 0f);
        GroundPanel("Bank cepli kaldırım", alcove, 0f, -.23f, 2.1f, 1.79f, 0f, paving, 1.18f);
        AddBench(alcove, Vector3.zero, 0f, wood, metal);
    }

    private static void AddPicnicTable(Transform parent, Vector3 position, Material wood, Material metal)
    {
        if (RuntimeCustomMeshLoader.HasEmh("PiknikMasasi"))
        {
            var t = AddEmhModel("PiknikMasasi", "Park piknik masası", parent, position, new Vector3(2.12f, .78f, 1.56f), 0f);
            AddModelCollider(t, "Piknik masası çarpışması", .75f);
            return;
        }
        var table = Group("Park piknik masası", parent, position);
        foreach (float side in new[] { -.63f, .63f })
        {
            Box("Piknik masası ayak çerçevesi", table, new Vector3(side, .35f, 0f), new Vector3(.085f, .70f, .28f), metal, true);
            Box("Oturak kiriş bağlantısı", table, new Vector3(side, .40f, 0f), new Vector3(.093f, .07f, 1.29f), metal);
            Box("Piknik oturma sırası", table, new Vector3(0f, .453f, side), new Vector3(1.91f, .072f, .29f), wood, true);
        }
        for (int row = -2; row <= 2; row++)
            Box("Piknik masa tablası", table, new Vector3(0f, .735f, row * .168f),
                new Vector3(2.05f, .066f, .158f), wood, true);
    }

    private static void AddParkBed(Transform parent, Vector3 position, float yaw, Material soil,
        Material stone, Material foliage, Material flower, Material secondFlower)
    {
        if (RuntimeCustomMeshLoader.HasEmh("Ciceklik"))
        {
            var b = AddEmhModel("Ciceklik", "Mevsimlik park çiçekliği", parent, position, new Vector3(1.94f, .55f, 1.12f), yaw);
            AddModelCollider(b, "Çiçeklik çarpışması", .45f);
            return;
        }
        var bed = Group("Mevsimlik park çiçekliği", parent, position);
        bed.localRotation = Quaternion.Euler(0f, yaw, 0f);
        Box("Alçak çiçeklik yatağı", bed, Vector3.up * .10f, new Vector3(1.82f, .2f, .76f), stone, true);
        Box("Çiçek yatağı toprağı", bed, Vector3.up * .209f, new Vector3(1.69f, .024f, .63f), soil);
        for (int index = 0; index < 7; index++)
        {
            float wave = Mathf.Sin(index * 2.53f);
            var point = new Vector3(-.69f + index * .23f, .33f + .026f * wave, .15f * wave);
            Sphere("Yer örtücü park çiçeği", bed, point, new Vector3(.26f, .23f, .27f), foliage);
            Sphere("Park çiçek sapı ucu", bed, point + new Vector3(.035f * wave, .115f, 0f),
                new Vector3(.096f, .071f, .102f), index % 3 == 0 ? secondFlower : flower);
        }
    }

    private static void BuildParkPergola(Transform parent)
    {
        var pergola = Group("Ahşap park pergolası", parent, new Vector3(.55f, .024f, 1.05f));
        var model = RuntimeCustomMeshLoader.InstantiateEmh("Pergola", "Ahşap park pergolası modeli", pergola);
        if (model != null)
        {
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            foreach (float x in new[] { -2.11f, 2.11f })
            foreach (float z in new[] { -1.29f, 1.29f })
                Box("Pergola taşıyıcı direği çarpışması", pergola, new Vector3(x, 1.3f, z), new Vector3(.24f, 2.6f, .24f), null, true);
            RegisterBench(Group("Pergola sol bankı", pergola, new Vector3(-1.13f, 0f, .76f)));
            RegisterBench(Group("Pergola sağ bankı", pergola, new Vector3(1.13f, 0f, .76f)));
            Box("Pergola sol bank çarpışması", pergola, new Vector3(-1.13f, .44f, .76f), new Vector3(1.65f, .88f, .56f), null, true);
            Box("Pergola sağ bank çarpışması", pergola, new Vector3(1.13f, .44f, .76f), new Vector3(1.65f, .88f, .56f), null, true);
            return;
        }
        var wood = Grain("Pergola ahşabı", new Color32(132, 87, 54, 255), 13, 72);
        var slats = Surface("Pergola üst çıtası", new Color32(156, 110, 64, 255));
        var metal = Surface("Pergola ankrajları", new Color32(67, 66, 57, 255));
        var leaf = Surface("Sarıcı yapraklar", new Color32(79, 115, 69, 255));
        var flower = Surface("Sarıcı çiçeği", new Color32(178, 135, 102, 255));
        foreach (float x in new[] { -2.11f, 2.11f })
        {
            foreach (float z in new[] { -1.29f, 1.29f })
            {
                Box("Çelik ayak pabucu", pergola, new Vector3(x, .068f, z), new Vector3(.23f, .136f, .23f), metal);
                Box("Pergola taşıyıcı direği", pergola, new Vector3(x, 1.22f, z), new Vector3(.16f, 2.30f, .16f), wood, true);
                AddParkRod("Çapraz ahşap kuşak", pergola, new Vector3(x, 1.98f, z),
                    new Vector3(.81f * x, 2.37f, z), .085f, wood);
            }
        }
        foreach (float z in new[] { -1.29f, 1.29f })
            Box("Pergola ana kirişi", pergola, new Vector3(0f, 2.38f, z), new Vector3(4.8f, .18f, .145f), wood);

        for (int i = -7; i <= 7; i++)
            Box("Gölge oluşturan pergola merteği", pergola, new Vector3(i * .316f, 2.527f, 0f),
                new Vector3(.115f, .12f, 3.12f), slats);
        foreach (float z in new[] { -1.36f, -.98f, -.60f, -.22f, .16f, .54f, .92f, 1.30f })
            Box("Pergola gölgeleme çıtası", pergola, new Vector3(0f, 2.618f, z), new Vector3(4.64f, .055f, .12f), slats);

        AddBench(pergola, new Vector3(-1.03f, 0f, 1.09f), 0f, parkSeatTimber, parkSeatMetal);
        AddBench(pergola, new Vector3(1.18f, 0f, 1.09f), 0f, parkSeatTimber, parkSeatMetal);
        var masonry = Surface("Pergola saksı betonu", new Color32(157, 141, 113, 255));
        Box("Sarıcı bitki saksısı", pergola, new Vector3(-2.52f, .25f, 1.29f),
            new Vector3(.54f, .50f, .60f), masonry, true);
        for (int i = 0; i < 11; i++)
        {
            float x = i < 6 ? -2.16f + .13f * Mathf.Sin(i * 1.4f) : -2.0f + (i - 6) * .31f;
            float y = i < 6 ? .54f + i * .35f : 2.64f;
            var point = new Vector3(x, y, 1.28f + .17f * Mathf.Sin(i * 2.1f));
            Sphere("Pergola sarıcı yaprağı", pergola, point, new Vector3(.45f, .37f, .47f), leaf);
            if (i % 2 == 0)
                Sphere("Pergola çiçeği", pergola, point + new Vector3(.15f, .10f, -.155f),
                    new Vector3(.12f, .10f, .09f), flower);
        }
    }

    private static void BuildParkPlayground(Transform parent, Vector3? location = null)
    {
        var park = Group(location.HasValue ? "Kent Parkı çocuk oyun bahçesi" : "Çınar Parkı çocuk oyun bahçesi",
            parent, location ?? ProjectPoints["playground"]);
        var steel = Surface("Boyalı oyun alanı çeliği", new Color32(45, 91, 91, 255));
        var timber = Surface("Oyun alanı ahşabı", new Color32(156, 104, 64, 255));
        var yellow = Surface("Hardal sarısı park ekipmanı", new Color32(224, 173, 68, 255));
        var chain = Surface("Galvaniz salıncak zinciri", new Color32(122, 131, 126, 255));

        GroundPanel("Salıncak ve kaydırak düşme zemini", park, 0f, -3.625f, 9.35f, 5f, .024f, parkPlayMaterial, 1.02f);
        var swing = Group("Çift salıncak", park, new Vector3(-2.25f, .024f, -3.50f));
        var swingEmh = RuntimeCustomMeshLoader.InstantiateEmh("Salincak", "Çift salıncak modeli", swing);
        if (swingEmh != null)
        {
            foreach (float x in new[] { -1.55f, 1.55f })
                Box("Salıncak yan çerçeve çarpışması", swing, new Vector3(x, 1.1f, 0f), new Vector3(.22f, 2.2f, 1.75f), null, true);
        }
        else
        {
            foreach (float x in new[] { -1.45f, 1.45f })
            {
                foreach (float z in new[] { -.86f, .86f })
                    AddParkRod("Salıncak ayak borusu", swing, new Vector3(x + .16f * Mathf.Sign(x), .014f, z),
                        new Vector3(x, 2.14f, 0f), .095f, steel, true);
                AddParkRod("Salıncak yan gergisi", swing, new Vector3(x, .63f, -.60f),
                    new Vector3(x, .63f, .60f), .053f, steel);
            }
            AddParkRod("Salıncak üst traversi", swing, new Vector3(-1.54f, 2.14f, 0f),
                new Vector3(1.54f, 2.14f, 0f), .115f, steel);
            foreach (float x in new[] { -.64f, .64f })
            {
                Box("Kauçuk salıncak oturağı", swing, new Vector3(x, .52f, 0f), new Vector3(.43f, .055f, .25f), timber, true);
                foreach (float side in new[] { -.18f, .18f })
                    AddParkRod("Salıncak zinciri", swing, new Vector3(x + side, .545f, 0f),
                        new Vector3(x + side * .72f, 2.09f, 0f), .022f, chain);
            }
        }

        if (RuntimeCustomMeshLoader.HasEmh("Kaydirak"))
        {
            var slideModel = AddEmhModel("Kaydirak", "Korkuluklu çocuk kaydırağı", park, new Vector3(2.09f, .024f, -3.62f),
                new Vector3(.95f, 2.01f, 3.76f), 0f);
            AddModelCollider(slideModel, "Kaydırak çarpışması", 1.8f);
        }
        else
        {
            var slide = Group("Korkuluklu çocuk kaydırağı", park, new Vector3(2.09f, .024f, -3.62f));
            foreach (float x in new[] { -.47f, .47f })
            foreach (float z in new[] { -.43f, .23f })
                AddParkRod("Kaydırak platform ayağı", slide, new Vector3(x, .008f, z),
                    new Vector3(x, 1.50f, z), .085f, steel, true);
            Box("Kaydırak başlangıç platformu", slide, new Vector3(0f, 1.42f, -.04f),
                new Vector3(1.03f, .11f, .86f), timber, true);
            foreach (float x in new[] { -.43f, .43f })
            {
                AddParkRod("Kaydırak merdiven tutamağı", slide, new Vector3(x, .055f, -1.24f),
                    new Vector3(x, 2.00f, -.41f), .074f, steel);
                AddParkRod("Kaydırak platform yan korkuluğu", slide, new Vector3(x, 1.95f, -.43f),
                    new Vector3(x, 1.95f, .24f), .064f, steel);
            }
            for (int rung = 0; rung < 5; rung++)
            {
                float h = .23f + rung * .25f;
                float z = -1.14f + rung * .125f;
                Box("Tırtıklı kaydırak basamağı", slide, new Vector3(0f, h, z),
                    new Vector3(.78f, .06f, .145f), steel);
            }
            var profile = new[] { new Vector2(.28f, 1.47f), new Vector2(.60f, 1.44f), new Vector2(.97f, 1.31f),
                new Vector2(1.36f, .97f), new Vector2(1.77f, .57f), new Vector2(2.12f, .28f), new Vector2(2.43f, .18f) };
            AddSlideChute(slide, profile, yellow);
        }

        AddBenchAlcove(park, new Vector3(-4.15f, .024f, 2.20f), 0f, parkWalkMaterial, parkSeatTimber, parkSeatMetal);
        if (RuntimeCustomMeshLoader.HasEmh("CopKutusu"))
        {
            var bin = AddEmhModel("CopKutusu", "Park çöp kutusu", park, new Vector3(-5.18f, .024f, 1.98f),
                new Vector3(.46f, .88f, .46f), 0f);
            AddModelCollider(bin, "Çöp kutusu çarpışması", .85f);
        }
        else
        {
            Box("Park çöp kutusu", park, new Vector3(-5.18f, .39f, 1.98f), new Vector3(.35f, .73f, .35f), steel, true);
            Box("Park çöp kutusu kapağı", park, new Vector3(-5.18f, .77f, 1.98f), new Vector3(.4f, .07f, .38f), timber);
        }
    }

    private static void AddSlideChute(Transform parent, Vector2[] profile, Material plastic)
    {
        var vertices = new Vector3[profile.Length * 4];
        for (int row = 0; row < profile.Length; row++)
        {
            Vector2 point = profile[row];
            vertices[row * 4] = new Vector3(-.43f, point.y + .135f, point.x);
            vertices[row * 4 + 1] = new Vector3(-.32f, point.y, point.x);
            vertices[row * 4 + 2] = new Vector3(.32f, point.y, point.x);
            vertices[row * 4 + 3] = new Vector3(.43f, point.y + .135f, point.x);
        }
        var triangles = new int[(profile.Length - 1) * 18];
        int index = 0;
        for (int row = 0; row < profile.Length - 1; row++)
        for (int panel = 0; panel < 3; panel++)
        {
            int a = row * 4 + panel;
            int b = a + 1;
            triangles[index++] = a;
            triangles[index++] = a + 4;
            triangles[index++] = b;
            triangles[index++] = b;
            triangles[index++] = a + 4;
            triangles[index++] = b + 4;
        }
        var slide = Group("Kavisli ve yanaklı kayma yüzeyi", parent, Vector3.zero);
        var mesh = new Mesh { name = "Kaydırak oluk yüzeyi", vertices = vertices, triangles = triangles };
        mesh.RecalculateNormals();
        slide.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        slide.gameObject.AddComponent<MeshRenderer>().sharedMaterial = plastic;
        slide.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
        for (int i = 0; i < profile.Length - 1; i++)
        foreach (float side in new[] { -.425f, .425f })
            AddParkRod("Yuvarlatılmış kaydırak kenarı", slide, new Vector3(side, profile[i].y + .135f, profile[i].x),
                new Vector3(side, profile[i + 1].y + .135f, profile[i + 1].x), .059f, plastic);
    }

    private static void BuildPlaygroundUpgrade(Transform site)
    {
        var frame = Surface("Oyun paneli taşıyıcısı", new Color32(56, 82, 76, 255));
        var shell = Surface("Oyun paneli sarısı", new Color32(216, 162, 73, 255));
        var blue = Surface("Oyun paneli turkuazı", new Color32(87, 149, 155, 255));
        var cream = Surface("Oyun paneli açık kapağı", new Color32(239, 220, 170, 255));
        GroundPanel("Basamaksız erişilebilir oyun zemini", site, 0f, 3.18f, 6.55f, 4.10f, .024f, parkPlayMaterial, 1.02f);
        foreach (float x in new[] { -1.77f, 1.71f })
        {
            if (RuntimeCustomMeshLoader.HasEmh("OyunPaneli"))
            {
                float yaw = 180f + (x < 0f ? -22f : 22f);
                var panelModel = AddEmhModel("OyunPaneli", "Tekerlekli sandalye hizasında erişilebilir oyun paneli",
                    site, new Vector3(x, .025f, 3.10f), new Vector3(1.05f, 1.13f, .24f), yaw);
                AddModelCollider(panelModel, "Oyun paneli çarpışması", 1.10f);
                continue;
            }
            var panel = Group("Tekerlekli sandalye hizasında erişilebilir oyun paneli", site, new Vector3(x, .025f, 3.10f));
            panel.localRotation = Quaternion.Euler(0f, x < 0f ? -22f : 22f, 0f);
            foreach (float side in new[] { -.47f, .47f })
                AddParkRod("Oyun panosu boru ayağı", panel, new Vector3(side, .006f, 0f),
                    new Vector3(side, 1.11f, 0f), .08f, frame, true);
            Box("Oyun paneli yuvarlak köşeli çerçevesi", panel, new Vector3(0f, .79f, 0f),
                new Vector3(.94f, .55f, .07f), x < 0f ? blue : shell, true);
            for (int row = 0; row < 2; row++)
            for (int beat = -1; beat <= 1; beat++)
                AddParkRod("Dokunsal oyun düğmesi", panel, new Vector3(beat * .25f, .65f + row * .25f, -.034f),
                    new Vector3(beat * .25f, .65f + row * .25f, -.095f), .117f + row * .02f,
                    (beat + row) % 2 == 0 ? cream : frame);
        }
        AddBench(site, new Vector3(-1.94f, .024f, 4.66f), 0f, parkSeatTimber, parkSeatMetal);
        InfrastructureBoard(site, new Vector3(3.06f, .028f, 2.15f), "ERİŞİLEBİLİR OYUN", frame, blue);
    }

    private static void BuildAssemblySquareFurniture(Transform district, Material wood, Material metal)
    {
        var edge = Group("Kuzey Meydanı çevre oturma alanı", district, ProjectPoints["assembly"]);
        foreach (float x in new[] { -3.8f, 0f, 3.8f })
            AddBench(edge, new Vector3(x, .020f, -4.15f), 180f, wood, metal);
        AddBench(edge, new Vector3(5.92f, .020f, .14f), 90f, wood, metal);
        AddBench(edge, new Vector3(-5.78f, .020f, 3.62f), -90f, wood, metal);
        var stone = Surface("Meydan saksısı doğal taş", new Color32(150, 135, 109, 255));
        var leaf = Surface("Meydan çalısı", new Color32(91, 119, 75, 255));
        foreach (float x in new[] { -5.95f, 5.95f })
        {
            if (RuntimeCustomMeshLoader.HasEmh("MeydanSaksisi"))
            {
                var pot = AddEmhModel("MeydanSaksisi", "Meydan köşe saksısı", edge, new Vector3(x, .020f, -4.16f),
                    new Vector3(1.06f, .82f, .92f), 0f);
                AddModelCollider(pot, "Meydan saksısı çarpışması", .75f);
            }
            else
            {
                Box("Meydan köşe saksısı", edge, new Vector3(x, .24f, -4.16f), new Vector3(.94f, .44f, .85f), stone, true);
                Sphere("Meydan saksısı çalısı", edge, new Vector3(x, .64f, -4.16f), new Vector3(.79f, .57f, .74f), leaf);
            }
        }
    }

    private static void BuildAssemblyMarkings(Transform site, Material metal, Material green, Material warning)
    {
        var paint = Surface("Toplanma alanı zemin çizgisi", new Color32(234, 220, 170, 255));
        foreach (float x in new[] { -3.14f, 3.14f })
            GroundPanel("Toplanma alanı yan çizgisi", site, x, .85f, .105f, 4.65f, .026f, paint, 1f);
        foreach (float z in new[] { -1.46f, 3.16f })
            GroundPanel("Toplanma alanı sınır çizgisi", site, 0f, z, 6.4f, .105f, .026f, paint, 1f);

        if (RuntimeCustomMeshLoader.HasEmh("ToplanmaLevhasi"))
        {
            var signEmh = AddEmhModel("ToplanmaLevhasi", "TOPLANMA ALANI", site, new Vector3(-4.82f, .021f, -1.38f),
                new Vector3(2.00f, 2.55f, .22f), 90f);
            AddModelCollider(signEmh, "Toplanma levhası çarpışması", 2.0f);
        }
        else
        {
            var sign = Group("TOPLANMA ALANI", site, new Vector3(-4.82f, .021f, -1.38f));
            sign.localRotation = Quaternion.Euler(0f, 90f, 0f);
            foreach (float x in new[] { -.81f, .81f })
                AddParkRod("Toplanma levhası ayağı", sign, new Vector3(x, 0f, 0f), new Vector3(x, 2.04f, 0f), .069f, metal, true);
            Box("Çift yönlü toplanma levhası", sign, new Vector3(0f, 1.70f, 0f), new Vector3(2.0f, .56f, .075f), green);
            AddSignText(sign, "TOPLANMA ALANI", new Vector3(0f, 1.735f, -.041f), .036f, 1.76f, .21f);
            AddSignText(sign, "KUZEY MEYDANI", new Vector3(0f, 1.535f, -.041f), .026f, 1.72f, .13f);
            var back = Group("Levha arka yüzü", sign, Vector3.zero);
            back.localRotation = Quaternion.Euler(0f, 180f, 0f);
            AddSignText(back, "TOPLANMA ALANI", new Vector3(0f, 1.735f, -.041f), .036f, 1.76f, .21f);
            AddSignText(back, "KUZEY MEYDANI", new Vector3(0f, 1.535f, -.041f), .026f, 1.72f, .13f);
        }

        var lamp = Group("Toplanma alanı aydınlatması", site, new Vector3(4.98f, .02f, 3.36f));
        AddStreetLamp(lamp, Vector3.zero, metal, warning);
        Box("Uyarı ışığı", lamp, Vector3.up * 2.30f, new Vector3(.24f, .22f, .24f), warning);
        Box("Yardım noktası", lamp, new Vector3(0f, .69f, -.25f), new Vector3(.24f, 1.38f, .23f), metal, true);
        Box("Yardım noktası etiketi", lamp, new Vector3(0f, 1.27f, -.371f), new Vector3(.18f, .13f, .02f), green);
    }

    private static void AddParkRod(string name, Transform parent, Vector3 start, Vector3 end, float diameter,
        Material material, bool solid = false)
    {
        Vector3 axis = end - start;
        var rod = Primitive(PrimitiveType.Cylinder, name, parent, (start + end) * .5f,
            new Vector3(diameter, axis.magnitude * .5f, diameter), material, solid);
        rod.transform.localRotation = Quaternion.FromToRotation(Vector3.up, axis);
    }
}
