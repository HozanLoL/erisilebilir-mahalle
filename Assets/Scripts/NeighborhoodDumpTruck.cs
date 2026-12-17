using UnityEngine;
using static NeighborhoodWorld;

internal sealed class NeighborhoodDumpTruck
{
    private const int DropCount = 16;
    private static readonly Vector3 VehicleSize = new(1.86f, 1.89f, 4.03f);
    private static Material aggregate;

    private readonly Transform body;
    private readonly Transform pile;
    private readonly Bounds floor;
    private readonly Transform[] drops = new Transform[DropCount];
    private readonly Vector3[] targets = new Vector3[DropCount];
    private Vector3 release;
    private float time = -1f;
    private int loads;

    internal float RimHeight { get; }

    private NeighborhoodDumpTruck(Transform body, Bounds floor, float rimHeight)
    {
        this.body = body;
        this.floor = floor;
        RimHeight = rimHeight;
        pile = Group("Damperde biriken dolgu", body, floor.center);
        for (int index = 0; index < DropCount; index++)
        {
            float angle = index * 2.40f;
            float spread = Mathf.Sqrt((index + 1f) / DropCount);
            var stone = new Vector3(Mathf.Cos(angle) * floor.extents.x * .73f * spread, .04f,
                Mathf.Sin(angle) * floor.extents.z * .78f * spread);
            var mound = Box("Damperde taş", pile, stone, new Vector3(.21f, .135f, .23f), aggregate);
            mound.transform.localRotation = Quaternion.Euler(17f, index * 49f, 33f);
            drops[index] = Box("Kepçeden düşen dolgu", body, Vector3.zero,
                Vector3.one * (.075f + .016f * (index % 4)), aggregate).transform;
            targets[index] = stone;
        }
        ResetLoad();
    }

    internal static NeighborhoodDumpTruck Build(Transform site, Vector2 size, Vector3 release)
    {
        aggregate ??= Surface("Kamyon · hafriyat", new Color32(128, 111, 88, 255));
        var body = Group("Damperli hafriyat kamyonu", site, Vector3.zero);
        var model = AddAlignedVehicleModel("NeighborhoodModels/Santiye/Kamyon", body, VehicleSize,
            "Bonnet | Sculpted shell", markerAtRear: false, uniform: false);
        var parts = model.GetComponentsInChildren<Renderer>();
        Renderer floorRenderer = System.Array.Find(parts, part => part.name.StartsWith("Dump body | Floor plate",
            System.StringComparison.Ordinal));
        Renderer rear = System.Array.Find(parts, part =>
            part.name.StartsWith("PIVOT | Tailgate", System.StringComparison.Ordinal) ||
            part.name.StartsWith("Tailgate | Stamped main plate", System.StringComparison.Ordinal));
        if (floorRenderer == null || rear == null)
            throw new System.InvalidOperationException("Kamyon modelinin damper tabanı veya arka kapağı eksik.");

        var floor = new Bounds(body.InverseTransformPoint(floorRenderer.bounds.center), floorRenderer.bounds.size);
        float rimHeight = rear.bounds.max.y - body.position.y;
        float freeX = (size.x - VehicleSize.x) * .5f - .12f;
        float freeZ = (size.y - VehicleSize.z) * .5f - .085f;
        body.localPosition = new Vector3(Mathf.Clamp(release.x - floor.center.x + floor.extents.x * .66f, -freeX, freeX), 0f,
            Mathf.Clamp(release.z - floor.center.z, -freeZ, freeZ));
        return new NeighborhoodDumpTruck(body, floor, rimHeight);
    }

    internal void ResetLoad()
    {
        foreach (var drop in drops)
            drop.gameObject.SetActive(false);
        loads = 0;
        time = -1f;
        pile.gameObject.SetActive(false);
    }

    internal void Release(Vector3 position)
    {
        release = body.InverseTransformPoint(position);
        time = 0f;
    }

    internal void Simulate(float delta)
    {
        if (time < 0f)
            return;

        time += delta;
        const float cadence = .023f;
        const float fallDuration = .37f;
        for (int index = 0; index < drops.Length; index++)
        {
            float age = time - index * cadence;
            bool falling = age >= 0f && age < fallDuration;
            var fragment = drops[index];
            if (fragment.gameObject.activeSelf != falling)
                fragment.gameObject.SetActive(falling);
            if (!falling)
                continue;

            float t = age / fallDuration;
            Vector3 destination = release + targets[index] * .67f;
            destination.x = Mathf.Clamp(destination.x, floor.min.x + .08f, floor.max.x - .08f);
            destination.y = floor.max.y + .07f + Mathf.Min(loads, 3) * .025f;
            destination.z = Mathf.Clamp(destination.z, floor.min.z + .10f, floor.max.z - .10f);
            var position = Vector3.Lerp(release, destination, t);
            position.y = Mathf.Lerp(release.y, destination.y, t * t);
            fragment.localPosition = position;
            fragment.localRotation = Quaternion.Euler(index * 42f + t * 150f, index * 17f, index * 8f);
        }
        if (time < (drops.Length - 1) * cadence + fallDuration)
            return;

        loads++;
        pile.localPosition = new Vector3(floor.center.x, floor.max.y + .035f + Mathf.Min(loads, 3) * .025f, floor.center.z);
        pile.localScale = new Vector3(.72f + .08f * Mathf.Min(loads, 3), .8f + .15f * Mathf.Min(loads, 3), 1f);
        pile.gameObject.SetActive(true);
        time = -1f;
    }
}
