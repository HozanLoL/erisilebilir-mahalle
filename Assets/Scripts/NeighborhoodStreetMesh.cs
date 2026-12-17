using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

internal sealed class NeighborhoodStreetMesh
{
    private const float EdgeTolerance = .0005f;
    private readonly float[] x;
    private readonly float[] z;
    private readonly byte[,] cells;

    internal const byte Street = 1;
    internal const byte Sidewalk = 2;
    internal const byte Cobbled = 3;

    internal NeighborhoodStreetMesh(IReadOnlyList<Rect> streets, IReadOnlyList<Rect> sidewalks,
        IReadOnlyList<Rect> openings, IReadOnlyList<Rect> cobbles)
    {
        var xEdges = new List<float>();
        var zEdges = new List<float>();
        foreach (var areas in new[] { streets, sidewalks, openings, cobbles })
        foreach (Rect area in areas)
        {
            xEdges.Add(area.xMin);
            xEdges.Add(area.xMax);
            zEdges.Add(area.yMin);
            zEdges.Add(area.yMax);
        }
        x = SortEdges(xEdges);
        z = SortEdges(zEdges);
        cells = new byte[x.Length - 1, z.Length - 1];
        for (int row = 0; row < z.Length - 1; row++)
        for (int column = 0; column < x.Length - 1; column++)
        {
            var center = new Vector2((x[column] + x[column + 1]) * .5f, (z[row] + z[row + 1]) * .5f);
            if (Contains(streets, center))
                cells[column, row] = Contains(cobbles, center) ? Cobbled : Street;
            else if (Contains(sidewalks, center) && !Contains(openings, center))
                cells[column, row] = Sidewalk;
        }
    }

    private static float[] SortEdges(List<float> edges)
    {
        edges.Sort();
        var distinct = new List<float>(edges.Count);
        foreach (float edge in edges)
            if (distinct.Count == 0 || edge - distinct[^1] > EdgeTolerance)
                distinct.Add(edge);
        return distinct.ToArray();
    }

    private static bool Contains(IReadOnlyList<Rect> areas, Vector2 point)
    {
        foreach (Rect area in areas)
            if (area.Contains(point))
                return true;
        return false;
    }

    internal Rect[] Rectangles(byte surface)
    {
        var rectangles = new List<Rect>();
        var lastRow = new Dictionary<(int Left, int Right), int>();
        for (int row = 0; row < z.Length - 1; row++)
        {
            var thisRow = new Dictionary<(int Left, int Right), int>();
            int column = 0;
            while (column < x.Length - 1)
            {
                if (cells[column, row] != surface)
                {
                    column++;
                    continue;
                }
                int start = column++;
                while (column < x.Length - 1 && cells[column, row] == surface)
                    column++;

                if (lastRow.TryGetValue((start, column), out int previous))
                {
                    var area = rectangles[previous];
                    area.yMax = z[row + 1];
                    rectangles[previous] = area;
                    thisRow.Add((start, column), previous);
                }
                else
                {
                    thisRow.Add((start, column), rectangles.Count);
                    rectangles.Add(Rect.MinMaxRect(x[start], z[row], x[column], z[row + 1]));
                }
            }
            lastRow = thisRow;
        }
        return rectangles.ToArray();
    }

    internal Mesh CreateSurface(string name, byte surface, Rect[] areas, float height, float repeat, bool raised = false)
    {
        var vertices = new List<Vector3>(areas.Length * 6);
        var uv = new List<Vector2>(vertices.Capacity);
        var triangles = new List<int>(areas.Length * 9);
        foreach (Rect area in areas)
        {
            var a = new Vector3(area.xMin, height, area.yMin);
            var b = new Vector3(area.xMin, height, area.yMax);
            var c = new Vector3(area.xMax, height, area.yMax);
            var d = new Vector3(area.xMax, height, area.yMin);
            Quad(a, b, c, d, new Vector2(a.x, a.z), new Vector2(b.x, b.z), new Vector2(c.x, c.z), new Vector2(d.x, d.z));
        }
        if (raised)
        {
            for (int row = 0; row < z.Length - 1; row++)
            for (int column = 0; column < x.Length - 1; column++)
            {
                if (cells[column, row] != surface)
                    continue;
                var a = new Vector3(x[column], height, z[row]);
                var b = new Vector3(x[column], height, z[row + 1]);
                var c = new Vector3(x[column + 1], height, z[row + 1]);
                var d = new Vector3(x[column + 1], height, z[row]);
                if (column == 0 || cells[column - 1, row] != surface) Edge(a, b);
                if (row == z.Length - 2 || cells[column, row + 1] != surface) Edge(b, c);
                if (column == x.Length - 2 || cells[column + 1, row] != surface) Edge(c, d);
                if (row == 0 || cells[column, row - 1] != surface) Edge(d, a);
            }
        }

        var mesh = new Mesh { name = name };
        if (vertices.Count > ushort.MaxValue)
            mesh.indexFormat = IndexFormat.UInt32;
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        return mesh;

        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 uvA, Vector2 uvB, Vector2 uvC, Vector2 uvD)
        {
            int start = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            vertices.Add(d);
            uv.Add(uvA / repeat);
            uv.Add(uvB / repeat);
            uv.Add(uvC / repeat);
            uv.Add(uvD / repeat);
            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);
            triangles.Add(start);
            triangles.Add(start + 2);
            triangles.Add(start + 3);
        }

        void Edge(Vector3 a, Vector3 b)
        {
            float from = Mathf.Abs(a.x - b.x) > EdgeTolerance ? a.x : a.z;
            float to = Mathf.Abs(a.x - b.x) > EdgeTolerance ? b.x : b.z;
            const float baseHeight = -.025f;
            Vector3 lowA = a, lowB = b;
            lowA.y = lowB.y = baseHeight;
            Quad(a, lowA, lowB, b, new Vector2(from, height), new Vector2(from, baseHeight),
                new Vector2(to, baseHeight), new Vector2(to, height));
        }
    }
}
