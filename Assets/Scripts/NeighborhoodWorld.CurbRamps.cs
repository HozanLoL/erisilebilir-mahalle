using UnityEngine;

public static partial class NeighborhoodWorld
{
    private const float CurbRampWidth = 2.50f;
    private const float CurbRampDepth = 2.10f;
    private const float RepairedCrossingX = -48f;
    private static readonly float[] CurbCrossings = { RepairedCrossingX, -20f, 20f };
    private static GameObject sidewalkOriginalCurb;

    private static void AddCurbRamp(Transform parent, float x, float side)
    {
        float road = side * RoadHalfWidth;
        float rear = side * (RoadHalfWidth + CurbRampDepth);
        Vector3 center = new(x, 0f, (road + rear) * .5f);
        var model = AddModel(AccessModels + "02-Kaldirim-Rampasi", parent, parent.InverseTransformPoint(center),
            new Vector3(CurbRampWidth, .20f, CurbRampDepth), side < 0f ? 0f : 180f, uniform: false);
        Bounds landing = MeshBounds(model, "Sidewalk top landing");
        model.position += Vector3.up * (SidewalkHeight - landing.max.y);
        float top = side < 0f ? landing.max.z : landing.min.z;
        foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
        {
            if (renderer.name != "Main sloped curb ramp" && renderer.name != "Sidewalk top landing")
                continue;
            var bounds = renderer.bounds;
            RegisterHeatedSidewalk(Rect.MinMaxRect(bounds.min.x, bounds.min.z, bounds.max.x, bounds.max.z), renderer);
        }

        var surface = Group("Yaya geçidi rampa yüzeyi", parent, Vector3.zero);
        Vector3 Local(float across, float height, float along) =>
            surface.InverseTransformPoint(new Vector3(x + across, height, along));
        float halfRamp = CurbRampWidth * .5f;
        float halfDeck = MeshBounds(model, "Main sloped curb ramp").size.x * .5f;
        var triangles = new int[18];
        for (int strip = 0; strip < 3; strip++)
        {
            int a = strip;
            int b = strip + 1;
            int c = strip + 5;
            int d = strip + 4;
            int index = strip * 6;
            triangles[index] = a;
            triangles[index + 1] = side < 0f ? b : c;
            triangles[index + 2] = side < 0f ? c : b;
            triangles[index + 3] = a;
            triangles[index + 4] = side < 0f ? c : d;
            triangles[index + 5] = side < 0f ? d : c;
        }
        var mesh = new Mesh
        {
            name = "Bordür rampası fizik yüzeyi",
            vertices = new[]
            {
                Local(-halfRamp, SidewalkHeight, road), Local(-halfDeck, 0f, road),
                Local(halfDeck, 0f, road), Local(halfRamp, SidewalkHeight, road),
                Local(-halfRamp, SidewalkHeight, top), Local(-halfDeck, SidewalkHeight, top),
                Local(halfDeck, SidewalkHeight, top), Local(halfRamp, SidewalkHeight, top)
            },
            triangles = triangles
        };
        mesh.RecalculateBounds();
        surface.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
        Box("Bordür rampası sahanlığı", parent,
            parent.InverseTransformPoint(new Vector3(x, SidewalkHeight * .5f, (top + rear) * .5f)),
            new Vector3(CurbRampWidth, SidewalkHeight, Mathf.Abs(top - rear)), null, true);
    }
}
