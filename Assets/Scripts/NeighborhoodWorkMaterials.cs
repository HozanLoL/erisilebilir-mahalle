using UnityEngine;
using static NeighborhoodWorld;

internal static class NeighborhoodWorkMaterials
{
    private static Material lumber, soil, bedding, gravel, conduit, sleeve, steel, caseShell, caseLatch;
    private static Mesh pipeSection;

    internal static void Build(Transform site, string project, Vector2 size)
    {
        if (lumber == null)
        {
            lumber = Surface("Şantiye kalıp tahtası", new Color32(147, 116, 84, 255));
            soil = Surface("Açılmış toprak", new Color32(104, 81, 64, 255));
            bedding = Surface("Boru yatağı", new Color32(78, 67, 57, 255));
            gravel = Surface("Kırma taş", new Color32(151, 138, 115, 255));
            conduit = Surface("Yağmur suyu borusu", new Color32(56, 78, 82, 255));
            sleeve = Surface("Boru bağlantı manşonu", new Color32(74, 96, 98, 255));
            steel = Surface("Montaj çeliği", new Color32(125, 139, 137, 255));
            caseShell = Surface("Alet çantası gövdesi", new Color32(53, 63, 60, 255));
            caseLatch = Surface("Alet çantası mandalı", new Color32(193, 151, 77, 255));
        }

        var contents = Group("Çalışma malzemeleri", site, Vector3.zero);
        if (project == "drainage" || project == "rain_garden")
        {
            AddToolCase(contents, new Vector3(-size.x * .35f, 0f, -size.y * .065f));
            AddPipeBedding(contents, size);
            return;
        }

        BuildAssemblyBench(contents, size);
        if (project == "ramp")
        {
            var boards = new Vector3(-size.x * .24f, .038f, -size.y * .29f);
            for (int piece = 0; piece < 3; piece++)
                Box("Rampa kalıp tahtası", contents, boards + Vector3.right * (piece * .10f),
                    new Vector3(.083f, .041f, size.y * .32f), lumber);
            AddToolCase(contents, new Vector3(size.x * .28f, 0f, -size.y * .26f));
            return;
        }

        var stock = new Vector3(size.x * .28f, .027f, -size.y * .24f);
        for (int layer = 0; layer < 3; layer++)
            Box("Montaj levhası", contents, stock + Vector3.up * (layer * .048f + .024f),
                new Vector3(.43f, .038f, .33f), layer == 2 ? steel : lumber);
    }

    private static void BuildAssemblyBench(Transform contents, Vector2 size)
    {
        // Crosspiece sits beneath the installer's drill and the longer boards stay at the back of the site.
        float centerX = -size.x * .22f + .21f;
        float centerZ = size.y * .12f - .36f;
        var bench = Group("Montaj tezgâhı", contents, new Vector3(centerX, 0f, centerZ));
        var model = RuntimeCustomMeshLoader.InstantiateEmh("MontajTezgahi", "Montaj tezgâhı", bench);
        if (model != null)
            return;
        foreach (float end in new[] { -.29f, .29f })
        {
            foreach (float side in new[] { -1f, 1f })
            {
                var leg = Box("Tezgâh ayağı", bench, new Vector3(end, .310f, side * .13f),
                    new Vector3(.06f, .63f, .06f), lumber);
                leg.transform.localRotation = Quaternion.Euler(-side * 12f, 0f, 0f);
            }
            Box("Tezgâh gergisi", bench, new Vector3(end, .22f, 0f), new Vector3(.055f, .07f, .31f), lumber);
        }
        Box("Tezgâh tablası", bench, new Vector3(0f, .641f, 0f), new Vector3(.76f, .048f, .28f), lumber);
        Box("Bağlantı levhası", bench, new Vector3(.084f, .671f, -.046f), new Vector3(.16f, .013f, .13f), steel);
    }

    private static void AddToolCase(Transform parent, Vector3 point)
    {
        var kit = Group("Kapalı el aleti çantası", parent, point);
        kit.localRotation = Quaternion.Euler(0f, -13f, 0f);
        Box("Çanta altı", kit, new Vector3(0f, .094f, 0f), new Vector3(.39f, .15f, .235f), caseShell);
        Box("Çanta kapağı", kit, new Vector3(0f, .176f, 0f), new Vector3(.402f, .035f, .244f), caseShell);
        foreach (float side in new[] { -.112f, .112f })
            Box("Mandal", kit, new Vector3(side, .157f, .124f), new Vector3(.032f, .035f, .016f), caseLatch);
        Box("Gömme taşıma kulbu", kit, new Vector3(0f, .203f, 0f), new Vector3(.13f, .019f, .031f), steel);
    }

    private static void AddPipeBedding(Transform contents, Vector2 size)
    {
        float z = -size.y * .015f;
        float length = size.x * .48f;
        Box("Kazı şeridi", contents, new Vector3(-.38f, .028f, z),
            new Vector3(length, .015f, .66f), soil);
        Box("Kırma taşla hazırlanan boru yatağı", contents, new Vector3(-.32f, .038f, z - .063f),
            new Vector3(length * .82f, .012f, .36f), bedding);

        for (int i = 0; i < 19; i++)
        {
            float x = (i / 18f - .5f) * length;
            var stone = Box("Kazı kenarındaki kırma taş", contents,
                new Vector3(x - .39f, .046f, z + .24f + .043f * Mathf.Sin(i * 4.8f)),
                new Vector3(.045f + .018f * (i % 3), .022f, .058f), gravel);
            stone.transform.localRotation = Quaternion.Euler(0f, i * 73f, 0f);
        }

        if (pipeSection == null)
            pipeSection = MakePipeSection();
        var pipe = Group("Açık uçlu yağmur suyu hattı", contents, new Vector3(-.24f, .174f, z - .062f));
        pipe.gameObject.AddComponent<MeshFilter>().sharedMesh = pipeSection;
        pipe.gameObject.AddComponent<MeshRenderer>().sharedMaterials = new[] { conduit, sleeve };
    }

    private static Mesh MakePipeSection()
    {
        const int sides = 20;
        const float radius = .136f;
        float[] along = { -.90f, -.90f, -.86f, -.754f, -.728f, .81f, .81f };
        float[] radii = { .107f, radius, .153f, .153f, radius, radius, .10f };
        var vertices = new Vector3[along.Length * sides];
        for (int row = 0; row < along.Length; row++)
        for (int i = 0; i < sides; i++)
        {
            float angle = i * (Mathf.PI * 2f / sides);
            vertices[row * sides + i] = new Vector3(along[row], Mathf.Cos(angle) * radii[row],
                Mathf.Sin(angle) * radii[row]);
        }

        var body = new System.Collections.Generic.List<int>();
        var joint = new System.Collections.Generic.List<int>();
        for (int row = 0; row < along.Length; row++)
        for (int i = 0; i < sides; i++)
        {
            int next = (i + 1) % sides;
            int currentRow = row * sides;
            int nextRow = (row + 1) % along.Length * sides;
            int a = currentRow + i;
            int b = currentRow + next;
            int c = nextRow + i;
            int d = nextRow + next;
            var triangles = row <= 3 ? joint : body;
            triangles.Add(a);
            triangles.Add(b);
            triangles.Add(c);
            triangles.Add(b);
            triangles.Add(d);
            triangles.Add(c);
        }

        var mesh = new Mesh { name = "Manşonlu yağmur suyu borusu", vertices = vertices, subMeshCount = 2 };
        mesh.SetTriangles(body, 0);
        mesh.SetTriangles(joint, 1);
        mesh.RecalculateNormals();
        return mesh;
    }
}
