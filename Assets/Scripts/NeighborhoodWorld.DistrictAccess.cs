using System.Collections.Generic;
using UnityEngine;

public static partial class NeighborhoodWorld
{
    private static Vector3 civicEntranceWorkPoint;
    private static Material entranceCobbles;

    private static Material CobblestoneSurface()
    {
        const int size = 512;
        const int columns = 8;
        const int rows = 10;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
        {
            name = "Şaşırtmalı doğal küp taş",
            filterMode = FilterMode.Trilinear,
            wrapMode = TextureWrapMode.Repeat,
            anisoLevel = 8
        };
        int DotHash(int x, int z)
        {
            return unchecked((x * 73856093 ^ z * 19349663) * 1274126177) & 0x7fffffff;
        }

        var pixels = new Color32[size * size];
        for (int z = 0; z < size; z++)
        for (int x = 0; x < size; x++)
        {
            float stoneZ = (z + .5f) / size * rows;
            int row = (int)stoneZ;
            float stoneX = (x + .5f) / size * columns + (row % 2 == 0 ? 0f : .5f);
            int col = (int)stoneX;
            int stone = DotHash(col % columns + 19, row + 31);
            int textureNoise = DotHash(x + 1, z + 1) % 13 - 6;
            float u = Mathf.Abs(stoneX - col - .5f) * 2f;
            float v = Mathf.Abs(stoneZ - row - .5f) * 2f;
            float wobble = .017f * Mathf.Sin(stoneZ * 49f) + .014f * Mathf.Sin(stoneX * 41f);
            float margin = Mathf.Max(u, v) + .27f * Mathf.Min(u, v) * Mathf.Min(u, v) * Mathf.Min(u, v) + wobble;
            float face = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.91f, .98f, margin));
            int tone = stone % 39 - 13 + textureNoise + (margin > .85f ? 3 : 0);
            pixels[x + z * size] = Color32.Lerp(new Color32(69, 64, 58, 255),
                new Color32((byte)(145 + tone), (byte)(136 + tone), (byte)(122 + tone), 255), face);
        }
        texture.SetPixels32(pixels);
        texture.Apply(updateMipmaps: true, makeNoLongerReadable: true);
        var material = Surface("Doğal küp taş konut yolu", Color.white);
        material.SetTexture("_BaseMap", texture);
        material.SetFloat("_Smoothness", .10f);
        entranceCobbles = new Material(material) { name = "Konut yaya şeridi küp taşı" };
        material.color = new Color(.80f, .80f, .80f);
        return material;
    }

    private static void BuildHomeDrive(Transform parent, Rect footprint, Material cobbles, Material paving, Bounds? entrance)
    {
        float side = Mathf.Sign(footprint.center.y);
        float end = side > 0f ? footprint.yMax : -footprint.yMin;
        var driveway = Group("Konut araç girişi", parent, Vector3.zero);
        // Vehicles climb gently to the continuous pedestrian level before entering the property.
        AddDriveSurface("Bordürsüz araç girişi", RoadHalfWidth, 4.17f, .013f, SidewalkHeight, cobbles);
        AddDriveSurface("Yaya öncelikli hemzemin bağlantı", 4.17f, 5.91f, SidewalkHeight, SidewalkHeight, paving);
        AddDriveSurface("Araç yolu eğimi", 5.91f, 7.08f, SidewalkHeight, .017f, cobbles);
        if (entrance is Bounds ramp)
        {
            float rampToe = side > 0f ? ramp.min.z : -ramp.max.z;
            float taperStart = Mathf.Max(7.16f, Mathf.Min(end - 2.0f, rampToe - 2.75f));
            float taperEnd = rampToe - .62f;
            AddDriveSurface("Konut küp taş döşemesi", 7.08f, taperStart, .017f, .017f, cobbles);
            AddDriveSurface("Konut araç yolundan girişe geçiş", taperStart, taperEnd, .017f, .017f, cobbles,
                endWidth: ramp.size.x, endX: ramp.center.x);
            AddDriveSurface("Rampa genişliğinde küp taş giriş", taperEnd, rampToe + .021f, .017f, .017f, entranceCobbles,
                ramp.size.x, ramp.center.x, ramp.size.x, ramp.center.x);
            AddApproachStrip(5.91f, 7.08f, SidewalkHeight, .017f);
            AddApproachStrip(7.08f, taperEnd, .017f, .017f);
        }
        else
            AddDriveSurface("Konut küp taş döşemesi", 7.08f, end, .017f, .017f, cobbles);

        void AddApproachStrip(float from, float to, float fromY, float toY)
        {
            Bounds ramp = entrance.GetValueOrDefault();
            const float surfaceOffset = .002f;
            AddDriveSurface("Rampa genişliğinde yaya hattı", from, to, fromY + surfaceOffset, toY + surfaceOffset, entranceCobbles,
                ramp.size.x, ramp.center.x, ramp.size.x, ramp.center.x, solid: false);
        }

        void AddDriveSurface(string label, float from, float to, float fromY, float toY, Material material,
            float? startWidth = null, float? startX = null, float? endWidth = null, float? endX = null, bool solid = true)
        {
            const float groundOffset = .003f;
            if (to - from < .01f)
                return;
            float lowZ = side > 0f ? from : -to;
            float highZ = side > 0f ? to : -from;
            float lowY = side > 0f ? fromY : toY;
            float highY = side > 0f ? toY : fromY;
            float farWidth = (endWidth ?? footprint.width) * .5f;
            float nearWidth = (startWidth ?? footprint.width) * .5f;
            float farX = (endX ?? footprint.center.x) - footprint.center.x;
            float nearX = (startX ?? footprint.center.x) - footprint.center.x;
            float lowW = side > 0f ? nearWidth : farWidth;
            float highW = side > 0f ? farWidth : nearWidth;
            float lowX = side > 0f ? nearX : farX;
            float highX = side > 0f ? farX : nearX;
            var part = Group(label, driveway, new Vector3(footprint.center.x, 0f, (lowZ + highZ) * .5f));
            float d = (highZ - lowZ) * .5f;
            var mesh = new Mesh { name = label };
            mesh.vertices = new[] { new Vector3(lowX - lowW, lowY + groundOffset, -d), new Vector3(lowX + lowW, lowY + groundOffset, -d),
                new Vector3(highX + highW, highY + groundOffset, d), new Vector3(highX - highW, highY + groundOffset, d) };
            const float repeat = 1.25f;
            mesh.uv = new[] { new Vector2((lowX - lowW) / repeat, lowZ / repeat), new Vector2((lowX + lowW) / repeat, lowZ / repeat),
                new Vector2((highX + highW) / repeat, highZ / repeat), new Vector2((highX - highW) / repeat, highZ / repeat) };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateNormals();
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var surface = part.gameObject.AddComponent<MeshRenderer>();
            surface.sharedMaterial = material;
            if (label == "Yaya öncelikli hemzemin bağlantı")
                RegisterHeatedSidewalk(part, footprint.width, highZ - lowZ, surface);
            if (solid)
            {
                part.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
                ReserveTerrainBounds(surface.bounds);
            }
        }
    }

    private static Transform AddResidence(Transform parent, string name, string asset, Vector3 point,
        Vector3 size, float yaw, float roadZ, Material paving, Material sign = null, Rect? driveway = null, Material cobbles = null,
        bool editable = true)
    {
        Transform approach = editable ? Group(name + " yaya bağlantısı", parent, Vector3.zero) : parent;
        var building = PlaceResidence(parent, name, asset, point, size, yaw, roadZ, paving, sign, driveway, cobbles, approach);
        if (editable)
            RegisterResidentialLot(name, building, approach, Buildings[^1], roadZ,
                asset is "Mustakil-Ev" or "UploadedModels/MustakilEv");
        return building;
    }

    private static Transform PlaceResidence(Transform parent, string name, string asset, Vector3 point,
        Vector3 size, float yaw, float roadZ, Material paving, Material sign = null, Rect? driveway = null,
        Material cobbles = null, Transform approachRoot = null)
    {
        string path = asset.Contains("/") ? "NeighborhoodModels/" + asset : BuildingModels + asset;
        var building = AddModel(path, parent, point, size, yaw);
        building.name = name;
        bool house = asset is "Mustakil-Ev" or "UploadedModels/MustakilEv";
        float front = yaw == 0f ? 1f : -1f;
        var bounds = RenderBounds(building.GetComponentsInChildren<Renderer>());
        Bounds foundation, landing;
        if (TryMeshBounds(building, house ? "Foundation plinth" : "Apricot foundation band", out foundation))
        {
            var entry = MeshBounds(building, house ? "Sage front door" : "Lobby opening");
            float frontWall = front > 0f ? Mathf.Max(foundation.max.z, entry.max.z) : Mathf.Min(foundation.min.z, entry.min.z);
            var bodyMin = new Vector3(foundation.min.x - .04f, bounds.min.y,
                front > 0f ? foundation.min.z - .04f : frontWall - .015f);
            var bodyMax = new Vector3(foundation.max.x + .04f, bounds.max.y,
                front > 0f ? frontWall + .015f : foundation.max.z + .04f);
            AddWorldBox("Bina çarpışma hacmi", building, bodyMin, bodyMax);
            string approach = house ? "Removable low slope entrance ramp" : "Entrance threshold";
            landing = MeshBounds(building, approach);
            AddSurfaceColliders(building, approach, "Porch landing", "Porch canopy post");
        }
        else
        {
            foundation = bounds;
            float recess = bounds.size.z * .06f;
            var bodyMin = new Vector3(bounds.min.x - .04f, bounds.min.y,
                front > 0f ? bounds.min.z - .04f : bounds.min.z + recess);
            var bodyMax = new Vector3(bounds.max.x + .04f, bounds.max.y,
                front > 0f ? bounds.max.z - recess : bounds.max.z + .04f);
            AddWorldBox("Bina çarpışma hacmi", building, bodyMin, bodyMax);
            landing = new Bounds(
                new Vector3(bounds.center.x, bounds.min.y + .10f, front > 0f ? bounds.max.z - .35f : bounds.min.z + .35f),
                new Vector3(Mathf.Min(2.4f, bounds.size.x * .34f), .20f, .70f));
        }
        Buildings.Add(Rect.MinMaxRect(bounds.min.x, bounds.min.z, bounds.max.x, bounds.max.z));

        float toe = (front > 0f ? landing.max.z : landing.min.z) - front * .035f;
        if (driveway.HasValue)
            BuildHomeDrive(parent, driveway.Value, cobbles, paving, house ? landing : null);
        if (!house || !driveway.HasValue)
        {
            AddConnectingPaving(approachRoot ?? parent, "Konut yaya yolu", landing.center.x, roadZ, toe, landing.size.x, paving);
            if (driveway.HasValue)
            {
                float x = (landing.center.x + driveway.Value.center.x) * .5f;
                GroundPanel("Konut yaya bağlantısı", approachRoot ?? parent, x, roadZ,
                    Mathf.Abs(landing.center.x - driveway.Value.center.x) + 1.15f, landing.size.x, .024f, paving, 1.18f);
            }
        }
        if (sign != null)
            MountEntranceLabel(building, "Entrance canopy", "ÇINAR SİTESİ", front, sign, fallbackYOffset: 2.85f, fallbackWidth: 3.1f);
        return building;
    }

    private static void AddSchool(Transform parent, string name, string title, Vector3 point, float width,
        Material paving, Material sign)
    {
        var school = AddModel(BuildingModels + "Mahalle-Okulu", parent, point, new Vector3(width, 11f, 18f), 0f);
        school.name = name;
        var bounds = RenderBounds(school.GetComponentsInChildren<Renderer>());
        Bounds ramp;
        if (TryMeshBounds(school, "Main block | foundation", out var foundation))
        {
            var portal = MeshBounds(school, "Central glazed lobby portal");
            AddWorldBox("Bina çarpışma hacmi", school,
                new Vector3(foundation.min.x - .05f, bounds.min.y, foundation.min.z - .05f),
                new Vector3(foundation.max.x + .05f, bounds.max.y, Mathf.Max(foundation.max.z, portal.max.z)));
            var wing = MeshBounds(school, "Low classroom wing | foundation");
            var wingRoof = MeshBounds(school, "Low classroom wing | roof slab");
            AddWorldBox("Derslik kanadı çarpışması", school,
                new Vector3(wing.min.x - .05f, bounds.min.y, wing.min.z - .05f),
                new Vector3(wing.max.x + .05f, wingRoof.max.y, wing.max.z + .05f));
            AddSurfaceColliders(school, "Entrance landing", "Separate shallow entry ramp", "Canopy columns");
            ramp = MeshBounds(school, "Separate shallow entry ramp");
            MountEntranceLabel(school, "Blue green canopy fascia", title, 1f, sign, "School entrance sign mesh");
        }
        else
        {
            AddWorldBox("Bina çarpışma hacmi", school,
                new Vector3(bounds.min.x - .05f, bounds.min.y, bounds.min.z - .05f),
                new Vector3(bounds.max.x + .05f, bounds.max.y, bounds.max.z - bounds.size.z * .07f));
            ramp = new Bounds(new Vector3(bounds.center.x, SidewalkHeight + .10f, bounds.max.z - .35f),
                new Vector3(3.8f, .20f, .70f));
            if (title != "ÇINAR ORTAOKULU")
                MountEntranceLabel(school, "Blue green canopy fascia", title, 1f, sign, fallbackYOffset: 3.05f, fallbackWidth: 4.8f);
        }
        Buildings.Add(Rect.MinMaxRect(bounds.min.x, bounds.min.z, bounds.max.x, bounds.max.z));
        float walkEdge = SidewalkInnerEdge;
        foreach (var stop in NeighborhoodTransit.Stops)
            if (stop.Side < 0f && ramp.center.x >= stop.Left && ramp.center.x <= stop.Right)
                walkEdge = -8.68f;
        RegisterFacility(school.name, Buildings[^1], walkEdge);
        AddRaisedPaving(parent, "Okul kaldırım bağlantısı", ramp.center.x, ramp.max.z - .035f, walkEdge,
            ramp.size.x, paving);
        if (name == "Çınar Ortaokulu")
        {
            float sideWalkX = ProjectPoints["school_pavement"].x;
            GroundPanel("Okul batı yolu bağlantısı", parent, (sideWalkX + ramp.center.x) * .5f, -15.8f,
                Mathf.Abs(sideWalkX - ramp.center.x) + .46f, 1.7f, .025f, paving, 1.18f);
        }
    }

    private static void AddHealthOffice(Transform parent, Material paving, Material sign)
    {
        var office = AddModel(BuildingModels + "Mahalle-Ofis", parent, new Vector3(57f, 0f, -20f),
            new Vector3(14f, 10f, 13.7f), 0f);
        office.name = "İlçe Sağlık Müdürlüğü";
        var bounds = RenderBounds(office.GetComponentsInChildren<Renderer>());
        Bounds landing;
        if (TryMeshBounds(office, "Level lobby landing", out landing))
        {
            var foundation = MeshBounds(office, "Concrete foundation");
            var door = MeshBounds(office, "Lobby door frame");
            AddEntranceBodyColliders(office, bounds, foundation, landing, door.max.z + .04f);
            AddSurfaceColliders(office, "Level lobby landing", "Cantilevered entrance canopy");
        }
        else
        {
            var foundation = bounds;
            foundation.max = new Vector3(bounds.max.x, bounds.max.y, bounds.max.z - bounds.size.z * .105f);
            landing = new Bounds(new Vector3(bounds.center.x, SidewalkHeight + .12f, bounds.max.z - .40f),
                new Vector3(3.8f, .24f, .80f));
            AddEntranceBodyColliders(office, bounds, foundation, landing, foundation.max.z);
        }
        Buildings.Add(Rect.MinMaxRect(bounds.min.x, bounds.min.z, bounds.max.x, bounds.max.z));
        RegisterFacility(office.name, Buildings[^1], SidewalkInnerEdge);

        AddRaisedPaving(parent, "Sağlık müdürlüğü giriş yolu", landing.center.x,
            landing.max.z - .035f, SidewalkInnerEdge, landing.size.x, paving);
        var information = ProjectPoints["wayfinding"];
        GroundPanel("Sağlık müdürlüğü danışma bağlantısı", parent, (landing.center.x + information.x) * .5f,
            information.z, Mathf.Abs(landing.center.x - information.x) + 2.7f, 2.1f, .025f, paving, 1.18f);
        civicEntranceWorkPoint = new Vector3(landing.center.x, SidewalkHeight, landing.max.z + 1.04f);
        MountEntranceLabel(office, "Office sign panel", "İLÇE SAĞLIK MÜDÜRLÜĞÜ", 1f, sign, "Mahalle Ofis entrance letters mesh",
            fallbackYOffset: 2.75f, fallbackWidth: 4.3f);
    }

    private static void AddConnectingPaving(Transform parent, string label, float x, float from, float to,
        float width, Material paving)
    {
        AddOffStreetPaving(label, parent, x, (from + to) * .5f, width, Mathf.Abs(to - from) + .055f, .024f, paving);
    }

    private static void MountEntranceLabel(Transform building, string panel, string title, float front,
        Material backing, string oldText = null, float fallbackYOffset = 2.85f, float fallbackWidth = 3.6f)
    {
        float centerX, centerY, z, width, height;
        if (TryMeshBounds(building, panel, out var fascia))
        {
            z = front > 0f ? fascia.max.z : fascia.min.z;
            centerX = fascia.center.x;
            centerY = fascia.center.y;
            width = fascia.size.x * .98f;
            height = fascia.size.y * .96f;
        }
        else
        {
            var b = RenderBounds(building.GetComponentsInChildren<Renderer>());
            centerX = b.center.x;
            centerY = b.min.y + fallbackYOffset;
            z = (front > 0f ? b.max.z : b.min.z) + front * .03f;
            width = Mathf.Min(fallbackWidth, b.size.x * .62f);
            height = .48f;
        }

        var label = Group(title, building, building.InverseTransformPoint(
            new Vector3(centerX, centerY, z + front * .008f)));
        if (front > 0f)
            label.localRotation = Quaternion.Euler(0f, 180f, 0f);
        Box("Giriş levhası", label, Vector3.zero, new Vector3(width, height, .017f), backing);
        AddSignText(label, title, new Vector3(0f, 0f, -.012f), .05f, width * .95f, height * .9f);

        if (oldText != null)
            foreach (var renderer in building.GetComponentsInChildren<MeshRenderer>())
                if (renderer.name == oldText)
                    renderer.enabled = false;
    }
}
