using System.Collections.Generic;
using UnityEngine;

public static partial class NeighborhoodWorld
{
    private const float WestLocalStreet = -74f;
    private const float EastLocalStreet = 72f;
    private const float NorthLocalStreet = -46f;
    private const float SouthLocalStreet = 49f;
    private const float WestLoopInnerX = -55f;
    private const float WestLoopSouth = -28f;
    private const float OrchardStreet = -53f;
    private const float EastGardenStreet = 47f;
    private const float EastQuarterNorth = 25f;
    private const float LocalRoadHalfWidth = 2.4f;
    private const float LocalFootway = 1.68f;
    private const float RoadGrade = .014f;
    private const float WalkGrade = SidewalkHeight + .003f;

    internal static readonly Rect RenewalDistrict = Rect.MinMaxRect(EastGardenStreet, EastQuarterNorth, EastLocalStreet, SouthLocalStreet);
    private static readonly Rect NorthSouthRenewalRoad = StreetRect(RenewalDistrict.center.x, EastQuarterNorth, SouthLocalStreet, false, 1.65f);
    private static readonly Rect EastWestRenewalRoad = StreetRect(RenewalDistrict.center.y, EastGardenStreet, EastLocalStreet, true, 1.65f);

    private static readonly Rect[] LocalStreetAreas =
    {
        StreetRect(WestLocalStreet, NorthLocalStreet, SouthLocalStreet, false),
        StreetRect(EastLocalStreet, NorthLocalStreet, SouthLocalStreet, false),
        StreetRect(NorthLocalStreet, WestLocalStreet, EastLocalStreet, true),
        StreetRect(SouthLocalStreet, WestLocalStreet, EastLocalStreet, true),
        StreetRect(WestLoopInnerX, NorthLocalStreet, WestLoopSouth, false),
        StreetRect(WestLoopSouth, WestLocalStreet, WestLoopInnerX, true),
        StreetRect(OrchardStreet, 0f, SouthLocalStreet, false),
        StreetRect(34f, WestLocalStreet, OrchardStreet, true),
        StreetRect(EastGardenStreet, EastQuarterNorth, SouthLocalStreet, false),
        StreetRect(EastQuarterNorth, EastGardenStreet, EastLocalStreet, true),
        Rect.MinMaxRect(WestLocalStreet, -10.15f, WestServiceSpurBounds.xMin, -6.75f)
    };

    private static Rect[] Roads = System.Array.Empty<Rect>();
    private static Rect[] streetFootways = System.Array.Empty<Rect>();
    private static MeshFilter asphaltMesh;
    private static MeshFilter cobbleRoadMesh;
    private static MeshFilter walkingMesh;
    private static MeshCollider asphaltCollider;
    private static MeshCollider cobbleRoadCollider;
    private static MeshCollider walkingCollider;
    private static MeshFilter walkingFrostMesh;
    private static RenewalRoads streetRoads;
    private static readonly HashSet<string> activeStreetLinks = new();

    private static Rect StreetRect(float axis, float from, float to, bool eastWest, float halfWidth = LocalRoadHalfWidth) => eastWest
        ? Rect.MinMaxRect(from - halfWidth, axis - halfWidth, to + halfWidth, axis + halfWidth)
        : Rect.MinMaxRect(axis - halfWidth, from - halfWidth, axis + halfWidth, to + halfWidth);

    private static Rect Inflate(Rect area, float margin) => Rect.MinMaxRect(area.xMin - margin, area.yMin - margin,
        area.xMax + margin, area.yMax + margin);

    private static Rect ClipToMap(Rect area) => Rect.MinMaxRect(Mathf.Max(area.xMin, MapBounds.xMin),
        Mathf.Max(area.yMin, MapBounds.yMin), Mathf.Min(area.xMax, MapBounds.xMax), Mathf.Min(area.yMax, MapBounds.yMax));

    private static void BuildStreetNetwork(Transform world, Material road, Material cobbles, Material pavers, Material curb)
    {
        var network = Group("Mahalle yol ağı", world, Vector3.zero);
        asphaltMesh = SurfaceObject("Sokak ve kavşak asfaltı", road, out asphaltCollider);
        cobbleRoadMesh = SurfaceObject("Yenilenen küp taş sokağı", cobbles, out cobbleRoadCollider);
        walkingMesh = SurfaceObject("Kesintisiz kaldırım ağı", pavers, out walkingCollider);
        walkingFrostMesh = null;
        RebuildStreetNetwork(new RenewalPlan(), reserveTerrain: true);

        foreach (float side in new[] { -1f, 1f })
        foreach (float crossing in CurbCrossings)
        {
            if (GeneratedLayout == null && crossing == RepairedCrossingX && side < 0f)
            {
                var oldCurb = Group("Onarım öncesi bordür", network, Vector3.zero);
                sidewalkOriginalCurb = oldCurb.gameObject;
                float z = side * (RoadHalfWidth + CurbRampDepth * .5f);
                Box("Eski bordür hacmi", oldCurb, new Vector3(crossing, SidewalkHeight * .5f, z),
                    new Vector3(CurbRampWidth, SidewalkHeight, CurbRampDepth), null, true);
                GroundPanel("Eski kaldırım", oldCurb, crossing, z, CurbRampWidth, CurbRampDepth, WalkGrade, curb, 1.18f);
            }
            else
            {
                AddCurbRamp(network, crossing, side);
            }
        }

        MeshFilter SurfaceObject(string name, Material material, out MeshCollider collider)
        {
            var surface = Group(name, network, Vector3.zero);
            surface.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
            collider = surface.gameObject.AddComponent<MeshCollider>();
            return surface.gameObject.AddComponent<MeshFilter>();
        }
    }

    private static bool RebuildStreetNetwork(RenewalPlan renewal, bool reserveTerrain = false)
    {
        if (!reserveTerrain && streetRoads == renewal.Roads && activeStreetLinks.SetEquals(renewal.StreetChanges))
            return false;

        streetRoads = renewal.Roads;
        activeStreetLinks.Clear();
        activeStreetLinks.UnionWith(renewal.StreetChanges);
        var asphalt = new List<Rect>();
        var pavedRoads = new List<Rect>();
        var walking = new List<Rect>();
        tactileStreets.Clear();
        var openings = new List<Rect> { WestServiceSpurBounds };
        if (GeneratedLayout == null)
            openings.AddRange(HomeDrives);
        AddRoad(Rect.MinMaxRect(-MapHalfWidth - 44f, -RoadHalfWidth, MapHalfWidth + 44f, RoadHalfWidth), 2.5f);
        AddRoad(Rect.MinMaxRect(-RoadHalfWidth, -MapHalfDepth - 23f, RoadHalfWidth, MapHalfDepth + 23f), 2.5f);
        var local = GeneratedLayout != null ? (IReadOnlyList<Rect>)GeneratedLayout.Streets : LocalStreetAreas;
        foreach (Rect area in local)
            AddRoad(area, LocalFootway);
        if (City == Municipality.Ihlamur)
            foreach (Rect area in IhlamurStreetAreas)
                AddRoad(area, LocalFootway);
        foreach (var link in zoningLinks)
            if (renewal.IsOpen(link))
            {
                if (link.PavingOnly)
                    pavedRoads.Add(link.Footprint);
                else
                    AddRoad(link.Footprint, 1.22f);
            }

        foreach (var stop in NeighborhoodTransit.Stops)
        {
            if (stop.HasBay)
                AddRoad(stop.Bay, 1.84f, guideStreet: false);
            walking.Add(stop.ShelterFootprint);
        }
        foreach (float side in new[] { -1f, 1f })
        {
            float terminal = side * (MapHalfWidth + 33f);
            asphalt.Add(new Rect(terminal - 22.1f, -7.9f, 44.2f, 15.8f));
            foreach (float crossing in CurbCrossings)
                openings.Add(new Rect(crossing - CurbRampWidth * .5f,
                    side < 0f ? -RoadHalfWidth - CurbRampDepth : RoadHalfWidth, CurbRampWidth, CurbRampDepth));
        }

        var plan = new NeighborhoodStreetMesh(asphalt, walking, openings, pavedRoads);
        Rect[] carriageways = plan.Rectangles(NeighborhoodStreetMesh.Street);
        Rect[] cobbled = plan.Rectangles(NeighborhoodStreetMesh.Cobbled);
        streetFootways = plan.Rectangles(NeighborhoodStreetMesh.Sidewalk);
        var trafficAreas = new List<Rect>(carriageways.Length + cobbled.Length + HomeDrives.Length + 1);
        foreach (var surface in new[] { carriageways, cobbled })
        foreach (Rect area in surface)
        {
            Rect clipped = ClipToMap(area);
            if (clipped.width > 0f && clipped.height > 0f)
                trafficAreas.Add(clipped);
        }
        if (GeneratedLayout == null)
            trafficAreas.AddRange(HomeDrives);
        trafficAreas.Add(WestServiceSpurBounds);
        Roads = trafficAreas.ToArray();
        ReplaceMesh(asphaltMesh, asphaltCollider, plan.CreateSurface("Birleşik asfalt", NeighborhoodStreetMesh.Street,
            carriageways, RoadGrade, 1.7f));
        ReplaceMesh(cobbleRoadMesh, cobbleRoadCollider, cobbled.Length == 0 ? null :
            plan.CreateSurface("Küp taş yol kaplaması", NeighborhoodStreetMesh.Cobbled, cobbled, RoadGrade, 1.32f));
        ReplaceMesh(walkingMesh, walkingCollider, plan.CreateSurface("Birleşik kaldırım", NeighborhoodStreetMesh.Sidewalk,
            streetFootways, WalkGrade, 1.18f, raised: true));
        if (walkingFrostMesh != null)
            walkingFrostMesh.sharedMesh = walkingMesh.sharedMesh;

        if (!reserveTerrain)
        {
            RefreshTactileGuides();
            return true;
        }
        foreach (Rect area in asphalt)
            terrainPads.Add(area);
        foreach (Rect area in walking)
            terrainPads.Add(area);
        if (GeneratedLayout == null)
            terrainPads.Add(Inflate(RenewalDistrict, 2f));
        return true;

        void AddRoad(Rect area, float footway, bool guideStreet = true)
        {
            asphalt.Add(area);
            walking.Add(ClipToMap(Inflate(area, footway)));
            if (guideStreet)
                tactileStreets.Add((area, footway));
        }
    }

    private static void ReplaceMesh(MeshFilter filter, MeshCollider collider, Mesh mesh)
    {
        Mesh previous = filter.sharedMesh;
        filter.sharedMesh = mesh;
        collider.sharedMesh = mesh;
        if (previous != null)
        {
            if (Application.isPlaying)
                Object.Destroy(previous);
            else
                Object.DestroyImmediate(previous);
        }
    }

    // Approaches retain their full width until the edge of the public carriageway.
    private static void AddOffStreetPaving(string name, Transform parent, float x, float z, float width, float depth,
        float y, Material material)
    {
        Vector3 center = parent.TransformPoint(x, y, z);
        var pieces = new List<Rect> { new(center.x - width * .5f, center.z - depth * .5f, width, depth) };
        foreach (Rect road in Roads)
        {
            for (int i = pieces.Count - 1; i >= 0; i--)
            {
                Rect pad = pieces[i];
                if (!pad.Overlaps(road))
                    continue;

                pieces.RemoveAt(i);
                float left = Mathf.Max(road.xMin, pad.xMin);
                float right = Mathf.Min(road.xMax, pad.xMax);
                Add(pad.xMin, pad.yMin, left, pad.yMax);
                Add(right, pad.yMin, pad.xMax, pad.yMax);
                Add(left, pad.yMin, right, Mathf.Max(pad.yMin, road.yMin));
                Add(left, Mathf.Min(pad.yMax, road.yMax), right, pad.yMax);
            }
        }
        foreach (Rect pad in pieces)
        {
            Vector3 local = parent.InverseTransformPoint(new Vector3(pad.center.x, center.y, pad.center.y));
            GroundPanel(name, parent, local.x, local.z, pad.width, pad.height, y, material, 1.18f);
        }

        void Add(float left, float back, float right, float front)
        {
            if (right - left > .006f && front - back > .006f)
                pieces.Add(Rect.MinMaxRect(left, back, right, front));
        }
    }
}
