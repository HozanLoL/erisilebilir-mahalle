using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static partial class NeighborhoodWorld
{
    private const int TerrainHalfWidth = 146;
    private const int TerrainHalfDepth = 108;
    private const int TerrainColumns = TerrainHalfWidth * 2 + 1;
    private const int TerrainRows = TerrainHalfDepth * 2 + 1;
    // The margin covers one full grid diagonal at the corners of level pads.
    private const float TerrainPadMargin = 1.45f;
    private const float TerrainTransition = 14.0f;
    private static readonly List<Rect> terrainPads = new();
    private static readonly List<Rect> woodlandExclusions = new();
    private static readonly List<Transform> terrainTrees = new();
    private static float[] terrainHeights;

    private static readonly Hill[] NeighborhoodHills =
    {
        new(-67f, 31f, 32f, 29f, 3.8f, 25f),
        new(-16f, -40f, 27f, 25f, 2.65f, 14f),
        new(-16f, 21.7f, 8.5f, 15f, .62f, -11f),
        new(32f, 36f, 27f, 23f, 2.8f, -15f),
        new(47f, -42f, 33f, 27f, 3.3f, -20f),
        new(73f, 47f, 19f, 23f, 3.1f, -12f)
    };

    private static readonly Hill[] SkylineHills =
    {
        new(-48f, -101f, 91f, 43f, 11.2f, 4f),
        new(70f, -92f, 77f, 42f, 10.8f, -12f),
        new(123f, 28f, 39f, 64f, 9.9f, -9f),
        new(35f, 95f, 91f, 40f, 11.4f, -7f),
        new(-119f, 29f, 37f, 63f, 10.4f, 11f)
    };

    private static readonly Hill[] IhlamurHills =
    {
        new(-94f, 17f, 28f, 35f, 4.6f, 11f),
        new(-83f, -58f, 26f, 18f, 3.5f, -14f),
        new(66f, 63f, 35f, 23f, 4.2f, 9f)
    };

    private static readonly Rect[] WoodlandAreas =
    {
        Rect.MinMaxRect(-83f, 40f, -65f, 57f),
        Rect.MinMaxRect(-69f, 14f, -57f, 21f),
        Rect.MinMaxRect(-25f, -55f, -8f, -41f),
        Rect.MinMaxRect(8f, 31f, 14.6f, 41f),
        Rect.MinMaxRect(74f, 44f, 83f, 57f),
        Rect.MinMaxRect(46f, -56f, 56f, -47f)
    };

    private static readonly Rect[] IhlamurWoodland =
    {
        Rect.MinMaxRect(-108f, 6f, -81f, 24.5f), Rect.MinMaxRect(-101f, -65f, -77f, -50f),
        Rect.MinMaxRect(56f, 57f, 81.5f, 65f)
    };

    private static readonly Rect[] RegionalWoodland = WoodlandAreas.Concat(IhlamurWoodland).ToArray();
    internal static IReadOnlyList<Rect> WoodlandFootprints => (IReadOnlyList<Rect>)GeneratedLayout?.Woodlands ??
        (City == Municipality.Ihlamur ? RegionalWoodland : WoodlandAreas);

    private readonly struct Hill
    {
        private readonly float x;
        private readonly float z;
        private readonly float width;
        private readonly float depth;
        private readonly float height;
        private readonly float cosine;
        private readonly float sine;

        public Hill(float x, float z, float width, float depth, float height, float degrees)
        {
            this.x = x;
            this.z = z;
            this.width = width;
            this.depth = depth;
            this.height = height;
            cosine = Mathf.Cos(degrees * Mathf.Deg2Rad);
            sine = Mathf.Sin(degrees * Mathf.Deg2Rad);
        }

        public float HeightAt(float worldX, float worldZ)
        {
            float dx = worldX - x;
            float dz = worldZ - z;
            float along = (dx * cosine + dz * sine) / width;
            float across = (dz * cosine - dx * sine) / depth;
            float falloff = Mathf.Max(0f, 1f - along * along - across * across);
            return height * falloff * falloff;
        }
    }

    public static float SampleTerrainHeight(float x, float z)
    {
        if (terrainHeights == null || x < -TerrainHalfWidth || x > TerrainHalfWidth ||
            z < -TerrainHalfDepth || z > TerrainHalfDepth)
            return 0f;

        float gridX = x + TerrainHalfWidth;
        float gridZ = z + TerrainHalfDepth;
        int column = Mathf.Min((int)gridX, TerrainColumns - 2);
        int row = Mathf.Min((int)gridZ, TerrainRows - 2);
        float u = gridX - column;
        float v = gridZ - row;
        int index = row * TerrainColumns + column;
        float a = terrainHeights[index];
        float b = terrainHeights[index + 1];
        float c = terrainHeights[index + TerrainColumns + 1];
        float d = terrainHeights[index + TerrainColumns];

        // Use the same diagonal as the walking mesh so resting positions follow its triangles.
        return u >= v ? a + (b - a) * u + (c - b) * v : a + (d - a) * v + (c - d) * u;
    }

    private static void ResetTerrainLayout()
    {
        terrainPads.Clear();
        woodlandExclusions.Clear();
        terrainTrees.Clear();
        terrainHeights = null;

        ReserveTerrainPad(GeneratedLayout?.Spawn ?? SpawnPosition, 2f, 1.2f);
        terrainPads.Add(Rect.MinMaxRect(-MapHalfWidth, -6f, MapHalfWidth, 6f));
        terrainPads.Add(Rect.MinMaxRect(-6f, -MapHalfDepth, 6f, MapHalfDepth));
        if (GeneratedLayout == null)
        {
            terrainPads.Add(Rect.MinMaxRect(-40f, 8f, -6f, 42f));
            terrainPads.Add(Rect.MinMaxRect(6f, 30.2f, 22.9f, 39f));
            terrainPads.Add(Rect.MinMaxRect(-48f, 23f, -36f, 34f));
            woodlandExclusions.Add(Rect.MinMaxRect(-48f, 24.4f, -36f, 32.6f));
        }
    }

    private static void ExcludeWoodland(Rect area) => woodlandExclusions.Add(area);

    private static void ExcludeWoodlandPad(Vector3 point, float halfWidth, float halfDepth)
    {
        woodlandExclusions.Add(Rect.MinMaxRect(point.x - halfWidth, point.z - halfDepth,
            point.x + halfWidth, point.z + halfDepth));
    }

    private static void ExcludeWoodlandPanel(Transform panel, float halfWidth, float halfDepth)
    {
        Vector3 width = panel.TransformVector(halfWidth, 0f, 0f);
        Vector3 depth = panel.TransformVector(0f, 0f, halfDepth);
        ExcludeWoodlandPad(panel.position, Mathf.Abs(width.x) + Mathf.Abs(depth.x), Mathf.Abs(width.z) + Mathf.Abs(depth.z));
    }

    private static void ReserveTerrainPad(Vector3 point, float halfWidth, float halfDepth)
    {
        terrainPads.Add(Rect.MinMaxRect(point.x - halfWidth, point.z - halfDepth,
            point.x + halfWidth, point.z + halfDepth));
    }

    private static void ReserveTerrainBounds(Bounds bounds)
    {
        ReserveTerrainPad(bounds.center, bounds.extents.x, bounds.extents.z);
    }

    private static void ReserveTerrainPanel(Transform panel, float halfWidth, float halfDepth)
    {
        Vector3 width = panel.TransformVector(halfWidth, 0f, 0f);
        Vector3 depth = panel.TransformVector(0f, 0f, halfDepth);
        ReserveTerrainPad(panel.position, Mathf.Abs(width.x) + Mathf.Abs(depth.x), Mathf.Abs(width.z) + Mathf.Abs(depth.z));
    }

    private static void BuildTerrain(Transform world)
    {
        terrainHeights = new float[TerrainColumns * TerrainRows];
        for (int row = 0; row < TerrainRows; row++)
        for (int column = 0; column < TerrainColumns; column++)
            terrainHeights[row * TerrainColumns + column] = ShapeTerrain(column - TerrainHalfWidth, row - TerrainHalfDepth);
        LimitNeighborhoodGrades();

        var vertices = new List<Vector3>(terrainHeights.Length);
        var coordinates = new List<Vector2>(vertices.Capacity);
        var indices = new List<int>((TerrainColumns - 1) * (TerrainRows - 1) * 6);
        for (int row = 0; row < TerrainRows; row++)
        for (int column = 0; column < TerrainColumns; column++)
        {
            int index = row * TerrainColumns + column;
            float x = column - TerrainHalfWidth;
            float z = row - TerrainHalfDepth;
            vertices.Add(new Vector3(x, terrainHeights[index], z));
            coordinates.Add(new Vector2(x, z) / 2.6f);
        }

        for (int row = 0; row < TerrainRows - 1; row++)
        for (int column = 0; column < TerrainColumns - 1; column++)
        {
            int index = row * TerrainColumns + column;
            int nextRow = index + TerrainColumns;
            AddTerrainTriangles(indices, index, index + 1, nextRow + 1, nextRow);
        }

        var terrain = Group("Mahalle arazisi", world, Vector3.zero);
        var mesh = new Mesh { name = "Tepeler ve düz alanlar" };
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, coordinates);
        mesh.SetTriangles(indices, 0);
        mesh.RecalculateNormals();
        terrain.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var terrainRenderer = terrain.gameObject.AddComponent<MeshRenderer>();
        terrainRenderer.sharedMaterial = Grain("Çimenlik", new Color32(98, 122, 76, 255), 17, 22);
        RegisterSeasonTerrain(terrainRenderer);
        terrain.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;

        BuildNeighborhoodWoodland(world);
        foreach (Transform tree in terrainTrees)
        {
            Vector3 point = tree.position;
            float height = SampleTerrainHeight(point.x, point.z);
            tree.position = point + Vector3.up * Mathf.Max(0f, height - .055f);
        }
    }

    private static void BuildNeighborhoodWoodland(Transform world)
    {
        var woodland = Group("Yamaç ve yeşil koridor ağaçlandırması", world, Vector3.zero);
        var bark = Surface("Koru ağacı kabuğu", new Color32(93, 74, 55, 255));
        var darkLeaf = Surface("Koru gölgeli yaprak", new Color32(62, 87, 60, 255));
        var leaf = Surface("Koru meşe yaprağı", new Color32(79, 110, 65, 255));
        var bright = Surface("Koru yeni yaprak", new Color32(111, 132, 76, 255));
        var pine = Surface("Koru çam iğnesi", new Color32(63, 95, 71, 255));
        var lightPine = Surface("Koru çam ucu", new Color32(78, 115, 81, 255));
        var random = new System.Random(4188);
        var pineCrowns = new Mesh[4];
        for (int layer = 0; layer < pineCrowns.Length; layer++)
            pineCrowns[layer] = BuildPineCrownMesh(layer);
        foreach (Rect area in WoodlandFootprints)
        for (float z = area.yMin + 2.1f; z < area.yMax - 1f; z += 4.8f)
        for (float x = area.xMin + 1.7f; x < area.xMax - 1f; x += 4.5f)
        {
            var point = new Vector3(x + (float)random.NextDouble() * .88f, 0f, z + (float)random.NextDouble() * .77f);
            var separation = new Rect(point.x - 1.8f, point.z - 1.8f, 3.6f, 3.6f);
            bool occupied = false;
            foreach (Rect road in Roads)
                occupied |= separation.Overlaps(road);
            foreach (Rect walk in streetFootways)
                occupied |= separation.Overlaps(walk);
            foreach (Rect excluded in woodlandExclusions)
                occupied |= separation.Overlaps(excluded);
            foreach (Rect building in Buildings)
                occupied |= separation.Overlaps(building);
            foreach (var parcel in zoningParcels)
                occupied |= separation.Overlaps(parcel.Lot);
            foreach (var link in zoningLinks)
                occupied |= separation.Overlaps(link.Footprint);
            if (GeneratedLayout == null)
                occupied |= separation.Overlaps(RenewalDistrict);
            foreach (Vector3 marker in (GeneratedLayout?.Projects ?? ProjectPoints).Values)
                occupied |= (new Vector2(marker.x, marker.z) - separation.center).sqrMagnitude < 10.0f;
            foreach (Transform tree in terrainTrees)
                occupied |= (new Vector2(tree.position.x, tree.position.z) - separation.center).sqrMagnitude < 9.0f;
            if (occupied)
                continue;

            float scale = .62f + (float)random.NextDouble() * .55f;
            int roll = random.Next(20);
            string species = roll < 5 ? "KoruCami" : roll < 9 ? "CamAgaci" : roll < 14 ? "Cinar" : roll < 17 ? "Hus" : "Sogut";
            if (RuntimeCustomMeshLoader.HasEmh(species))
            {
                float heightFit = species switch
                {
                    "KoruCami" => 1.45f,
                    "CamAgaci" => 1.42f,
                    "Hus" => 1.15f,
                    "Sogut" => 1.25f,
                    _ => .98f
                };
                var tree = Group(species, woodland, point);
                tree.localRotation = Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f);
                tree.localScale = Vector3.one * (scale * heightFit);
                terrainTrees.Add(tree);
                RuntimeCustomMeshLoader.InstantiateEmh(species, species, tree);
                Box("Orman ağacı gövdesi çarpışması", tree, new Vector3(0f, 1.35f, 0f), new Vector3(.38f, 2.7f, .38f), null, true);
                foreach (var r in tree.GetComponentsInChildren<Renderer>())
                    seasonalLeaves.Add(r);

                if (roll % 4 == 0)
                {
                    string shrub = (roll / 4) switch { 0 => "Cali", 1 => "Cim", 2 => "Cicek", _ => "Kaya" };
                    if (RuntimeCustomMeshLoader.HasEmh(shrub))
                    {
                        var accent = Group(shrub, woodland, point + new Vector3(1.1f, 0f, -.8f));
                        accent.localRotation = Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f);
                        accent.localScale = Vector3.one * (.75f + (float)random.NextDouble() * .35f);
                        terrainTrees.Add(accent);
                        RuntimeCustomMeshLoader.InstantiateEmh(shrub, shrub, accent);
                    }
                }
            }
            else if (random.Next(3) == 0)
            {
                var tree = Group("Çam", woodland, point);
                tree.localScale = Vector3.one * scale;
                terrainTrees.Add(tree);
                Primitive(PrimitiveType.Cylinder, "Çam gövdesi", tree, Vector3.up * 1.1f,
                    new Vector3(.19f, 1.1f, .19f), bark, true);
                for (int layer = 0; layer < 4; layer++)
                {
                    var crown = Group("Çam taç dalı", tree, Vector3.zero);
                    crown.gameObject.AddComponent<MeshFilter>().sharedMesh = pineCrowns[layer];
                    crown.gameObject.AddComponent<MeshRenderer>().sharedMaterial = layer % 2 == 0 ? pine : lightPine;
                }
            }
            else
                AddTree(woodland, point, scale, bark, darkLeaf, leaf, bright, true);
        }
    }

    private static Mesh BuildPineCrownMesh(int layer)
    {
        const int sides = 10;
        float radius = 1.12f - layer * .195f;
        float y = 1.42f + layer * .58f;
        var mesh = new Mesh { name = "Katmanlı çam tacı" };
        var vertices = new Vector3[sides + 2];
        vertices[sides] = Vector3.up * (y + 1.19f);
        vertices[sides + 1] = Vector3.up * y;
        var triangles = new int[sides * 6];
        for (int i = 0; i < sides; i++)
        {
            float angle = i * Mathf.PI * 2f / sides;
            vertices[i] = new Vector3(Mathf.Cos(angle) * radius, y + .028f * Mathf.Sin(i * 1.48f), Mathf.Sin(angle) * radius);
            int next = (i + 1) % sides;
            int t = i * 6;
            triangles[t] = i;
            triangles[t + 1] = sides;
            triangles[t + 2] = next;
            triangles[t + 3] = i;
            triangles[t + 4] = next;
            triangles[t + 5] = sides + 1;
        }
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        return mesh;
    }

    private static void AddTerrainTriangles(List<int> indices, int bottomLeft, int bottomRight, int topRight, int topLeft)
    {
        indices.Add(bottomLeft);
        indices.Add(topRight);
        indices.Add(bottomRight);
        indices.Add(bottomLeft);
        indices.Add(topLeft);
        indices.Add(topRight);
    }

    private static float ShapeTerrain(float x, float z)
    {
        float local = GeneratedLayout?.Height(x, z) ?? 0f;
        if (GeneratedLayout == null)
            foreach (Hill hill in NeighborhoodHills)
                local += hill.HeightAt(x, z);
        if (City == Municipality.Ihlamur)
            foreach (Hill hill in IhlamurHills)
                local += hill.HeightAt(x, z);

        float distanceOutside = Mathf.Max(Mathf.Abs(x) - MapHalfWidth, Mathf.Abs(z) - MapHalfDepth);
        float distant = 0f;
        if (distanceOutside > 0f)
        {
            foreach (Hill hill in SkylineHills)
                distant += hill.HeightAt(x, z);
            distant *= Mathf.SmoothStep(0f, 1f, distanceOutside / 16f);
        }

        float landNoise = .982f + .032f * Mathf.PerlinNoise(x * .023f + 18f, z * .021f + 32f);
        float elevation = (Mathf.Min(local, 4f) + distant) * landNoise;
        if (elevation <= 0f)
            return 0f;

        float nearest = (TerrainTransition + TerrainPadMargin) * (TerrainTransition + TerrainPadMargin);
        foreach (Rect pad in terrainPads)
        {
            float dx = Mathf.Max(0f, Mathf.Max(pad.xMin - x, x - pad.xMax));
            float dz = Mathf.Max(0f, Mathf.Max(pad.yMin - z, z - pad.yMax));
            nearest = Mathf.Min(nearest, dx * dx + dz * dz);
            if (nearest <= TerrainPadMargin * TerrainPadMargin)
                return 0f;
        }
        float fade = (Mathf.Sqrt(nearest) - TerrainPadMargin) / TerrainTransition;
        return elevation * Mathf.SmoothStep(0f, 1f, fade);
    }

    private static void LimitNeighborhoodGrades()
    {
        // Limit the developed neighborhood to broad walkable slopes.
        const float grade = .23f;
        const float diagonalGrade = grade * 1.414214f;
        int minColumn = TerrainHalfWidth - (int)MapHalfWidth - 2;
        int maxColumn = TerrainHalfWidth + (int)MapHalfWidth + 2;
        int minRow = TerrainHalfDepth - (int)MapHalfDepth - 2;
        int maxRow = TerrainHalfDepth + (int)MapHalfDepth + 2;
        for (int pass = 0; pass < 2; pass++)
        {
            int direction = pass == 0 ? 1 : -1;
            int rowOffset = direction * TerrainColumns;
            for (int r = minRow; r <= maxRow; r++)
            for (int c = minColumn; c <= maxColumn; c++)
            {
                int row = pass == 0 ? r : minRow + maxRow - r;
                int column = pass == 0 ? c : minColumn + maxColumn - c;
                int index = row * TerrainColumns + column;
                float height = terrainHeights[index];
                height = Mathf.Min(height, terrainHeights[index - direction] + grade);
                height = Mathf.Min(height, terrainHeights[index - rowOffset] + grade);
                height = Mathf.Min(height, terrainHeights[index - rowOffset - 1] + diagonalGrade);
                height = Mathf.Min(height, terrainHeights[index - rowOffset + 1] + diagonalGrade);
                terrainHeights[index] = height;
            }
        }
    }
}
