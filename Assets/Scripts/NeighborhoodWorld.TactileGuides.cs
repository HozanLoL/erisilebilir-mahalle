using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class NeighborhoodWorld
{
    private const float GuideTile = .36f;
    private const float GuideOffset = 1.12f;
    private static readonly List<(Rect Road, float Footway)> tactileStreets = new();
    private static readonly MeshFilter[] tactileGuides = new MeshFilter[4];
    private static Material[] tactileMaterials;

    private static void ResetTactileGuides()
    {
        tactileStreets.Clear();
        Array.Clear(tactileGuides, 0, tactileGuides.Length);
    }

    private static bool PrepareTactileGuide(string project, Transform parent)
    {
        int district = Array.IndexOf(Procurement.TactileDistrictProjects, project);
        if (district < 0)
            return false;
        tactileMaterials ??= new[] { TactileMaterial(dots: false), TactileMaterial(dots: true) };
        var surface = Group("Döşenmiş hissedilebilir yaya ağı", parent, Vector3.zero);
        var renderer = surface.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterials = tactileMaterials;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        tactileGuides[district] = surface.gameObject.AddComponent<MeshFilter>();
        return true;
    }

    private static void RefreshTactileGuides()
    {
        var eastWest = new List<Rect>();
        var northSouth = new List<Rect>();
        var warnings = new List<Rect>();
        foreach (var (road, footway) in tactileStreets)
        {
            bool alongX = road.width >= road.height;
            float offset = Mathf.Min(GuideOffset, footway * .63f);
            if (alongX)
            {
                Along(road.xMin - offset, road.xMax + offset, road.yMin - offset, true);
                Along(road.xMin - offset, road.xMax + offset, road.yMax + offset, true);
            }
            else
            {
                Along(road.yMin - offset, road.yMax + offset, road.xMin - offset, false);
                Along(road.yMin - offset, road.yMax + offset, road.xMax + offset, false);
            }
        }

        foreach (float x in MainRoadCrossings)
        {
            bool ramp = Array.IndexOf(CurbCrossings, x) >= 0;
            Crossing(x, 0f, RoadHalfWidth, eastWestRoad: true, ramp ? CurbRampDepth + .20f : .54f);
        }
        foreach (float z in PerpendicularRoadCrossings)
            Crossing(0f, z, RoadHalfWidth, eastWestRoad: false, .54f);
        if (GeneratedLayout != null)
            foreach (int row in new[] { 1, 3 })
                Crossing(8f, GeneratedLayout.ParallelStreets[row], LocalRoadHalfWidth, eastWestRoad: true, .54f);
        if (City == Municipality.Ihlamur)
        {
            Crossing(103f, SquareStreet, LocalRoadHalfWidth, eastWestRoad: true, .54f);
            Crossing(103f, SouthLocalStreet, LocalRoadHalfWidth, eastWestRoad: true, .54f);
            Crossing(WorkshopStreet, 37f, LocalRoadHalfWidth, eastWestRoad: false, .54f);
        }

        foreach (var stop in NeighborhoodTransit.Stops)
        {
            float curb = stop.Side * stop.Curb;
            float guide = stop.Side * (RoadHalfWidth + GuideOffset);
            if (stop.HasBay)
            {
                float bypass = curb + stop.Side * .90f;
                float west = stop.Bay.xMin - .64f;
                float east = stop.Bay.xMax + .64f;
                Along(west, east, bypass, true);
                Along(guide, bypass, west, false);
                Along(guide, bypass, east, false);
                guide = bypass;
            }
            float approach = curb + stop.Side * .46f;
            Along(guide, approach, stop.Platform.x, false);
            warnings.Add(new Rect(stop.Platform.x - .65f, approach - .23f, 1.30f, .46f));
        }

        foreach (var horizontal in eastWest)
        foreach (var vertical in northSouth)
            if (Intersect(horizontal, vertical, out Rect joint) && joint.width >= GuideTile * .8f && joint.height >= GuideTile * .8f)
                warnings.Add(joint);

        for (int district = 0; district < tactileGuides.Length; district++)
        {
            var target = tactileGuides[district];
            if (target == null)
                continue;
            bool east = (district & 1) != 0;
            bool south = district >= 2;
            var area = Rect.MinMaxRect(east ? 0f : MapBounds.xMin, south ? 0f : MapBounds.yMin,
                east ? MapBounds.xMax : 0f, south ? MapBounds.yMax : 0f);
            Mesh prior = target.sharedMesh;
            target.sharedMesh = MakeTactileMesh(target.transform, area, warnings, eastWest, northSouth);
            if (prior != null)
                UnityEngine.Object.Destroy(prior);
        }

        void Along(float start, float end, float axis, bool alongX)
        {
            float low = Mathf.Min(start, end), high = Mathf.Max(start, end);
            float half = GuideTile * .5f;
            if (alongX)
                eastWest.Add(Rect.MinMaxRect(low - half, axis - half, high + half, axis + half));
            else
                northSouth.Add(Rect.MinMaxRect(axis - half, low - half, axis + half, high + half));
        }

        void Crossing(float x, float z, float roadHalf, bool eastWestRoad, float warningOffset)
        {
            foreach (int side in new[] { -1, 1 })
            {
                float across = (eastWestRoad ? z : x) + side * (roadHalf + warningOffset);
                float route = (eastWestRoad ? z : x) + side * (roadHalf + GuideOffset);
                float along = eastWestRoad ? x : z;
                Along(route, across, along, !eastWestRoad);
                warnings.Add(eastWestRoad ? new Rect(x - .47f, across - .23f, .94f, .46f) :
                    new Rect(across - .23f, z - .47f, .46f, .94f));
            }
        }
    }

    private static Mesh MakeTactileMesh(Transform target, Rect district, List<Rect> warnings, List<Rect> eastWest,
        List<Rect> northSouth)
    {
        var occupied = new List<Rect>();
        var pieces = new List<Rect>();
        var vertices = new List<Vector3>();
        var uv = new List<Vector2>();
        var lines = new List<int>();
        var dots = new List<int>();
        Add(warnings, dots, false);
        Add(eastWest, lines, true);
        Add(northSouth, lines, false);
        var mesh = new Mesh { name = "Kılavuz şeritler ve noktalı uyarı karoları", subMeshCount = 2 };
        if (vertices.Count > ushort.MaxValue)
            mesh.indexFormat = IndexFormat.UInt32;
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(lines, 0);
        mesh.SetTriangles(dots, 1);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        return mesh;

        void Add(List<Rect> source, List<int> indices, bool alongX)
        {
            foreach (Rect rect in source)
            {
                if (!Intersect(rect, district, out Rect zone))
                    continue;
                foreach (Rect pavement in streetFootways)
                {
                    if (!Intersect(zone, pavement, out Rect clipped))
                        continue;
                    pieces.Clear();
                    pieces.Add(clipped);
                    foreach (Rect existing in occupied)
                    {
                        if (!clipped.Overlaps(existing))
                            continue;
                        for (int i = pieces.Count - 1; i >= 0; i--)
                        {
                            Rect piece = pieces[i];
                            if (!Intersect(piece, existing, out Rect overlap))
                                continue;
                            pieces.RemoveAt(i);
                            Keep(piece.xMin, piece.yMin, overlap.xMin, piece.yMax);
                            Keep(overlap.xMax, piece.yMin, piece.xMax, piece.yMax);
                            Keep(overlap.xMin, piece.yMin, overlap.xMax, overlap.yMin);
                            Keep(overlap.xMin, overlap.yMax, overlap.xMax, piece.yMax);
                        }
                    }
                    foreach (Rect tile in pieces)
                    {
                        occupied.Add(tile);
                        int index = vertices.Count;
                        Vertex(tile.xMin, tile.yMin);
                        Vertex(tile.xMin, tile.yMax);
                        Vertex(tile.xMax, tile.yMax);
                        Vertex(tile.xMax, tile.yMin);
                        indices.Add(index);
                        indices.Add(index + 1);
                        indices.Add(index + 2);
                        indices.Add(index);
                        indices.Add(index + 2);
                        indices.Add(index + 3);
                    }

                    void Vertex(float x, float z)
                    {
                        vertices.Add(target.InverseTransformPoint(new Vector3(x, WalkGrade + .007f, z)));
                        uv.Add((alongX ? new Vector2(z - rect.yMin, x - rect.xMin) :
                            new Vector2(x - rect.xMin, z - rect.yMin)) / GuideTile);
                    }
                }
            }
        }

        void Keep(float x0, float z0, float x1, float z1)
        {
            if (x1 - x0 > .003f && z1 - z0 > .003f)
                pieces.Add(Rect.MinMaxRect(x0, z0, x1, z1));
        }
    }

    private static bool Intersect(Rect a, Rect b, out Rect intersection)
    {
        intersection = Rect.MinMaxRect(Mathf.Max(a.xMin, b.xMin), Mathf.Max(a.yMin, b.yMin),
            Mathf.Min(a.xMax, b.xMax), Mathf.Min(a.yMax, b.yMax));
        return intersection.width > .003f && intersection.height > .003f;
    }

    private static Material TactileMaterial(bool dots)
    {
        const int size = 96;
        const float step = 1f / size;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, anisoLevel = 8 };
        var normal = new Texture2D(size, size, TextureFormat.RGBA32, true, true) { filterMode = FilterMode.Trilinear, anisoLevel = 8 };
        var color = new Color32[size * size];
        var relief = new Color32[color.Length];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float u = (x + .5f) * step, v = (y + .5f) * step;
            float height = Height(u, v);
            float grout = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
            float grain = Mathf.Sin((x * 17 + y * 59) * 2.39f) * .025f;
            color[y * size + x] = Color32.Lerp(new Color32(145, 108, 55, 255), new Color32(238, 195, 100, 255),
                Mathf.Clamp01((grout < .019f ? .2f : .58f) + height * .39f + grain));
            var n = new Vector3((Height(u - step, v) - Height(u + step, v)) * 1.05f,
                (Height(u, v - step) - Height(u, v + step)) * 1.05f, 1f).normalized;
            relief[y * size + x] = new Color(n.x * .5f + .5f, n.y * .5f + .5f, n.z, 1f);
        }
        texture.SetPixels32(color);
        texture.Apply(true, true);
        normal.SetPixels32(relief);
        normal.Apply(true, true);
        var material = Surface(dots ? "Noktalı uyarı karosu" : "Kabartmalı yön karosu", Color.white);
        material.SetTexture("_BaseMap", texture);
        material.SetTexture("_BumpMap", normal);
        material.EnableKeyword("_NORMALMAP");
        return material;

        float Height(float u, float v)
        {
            float across = Mathf.Abs(Mathf.Repeat(u * 4f, 1f) - .5f);
            float along = dots ? Mathf.Abs(Mathf.Repeat(v * 4f, 1f) - .5f) : Mathf.Max(.07f - Mathf.Min(v, 1f - v), 0f) * 6f;
            float distance = Mathf.Sqrt(across * across + along * along);
            return 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.15f, .40f, distance));
        }
    }
}
