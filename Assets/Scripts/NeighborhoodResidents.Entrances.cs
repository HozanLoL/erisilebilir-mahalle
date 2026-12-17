using System.Collections.Generic;
using UnityEngine;

internal sealed partial class NeighborhoodResidents
{
    private sealed class Entrance
    {
        public Transform Building;
        public Vector3 Center;
        public Vector3 Outward;
        public float HalfWidth;
        public float Open;
        public bool WantsOpen;
        public DoorLeaf[] Leaves;

        public bool IsDoorway(Vector3 point)
        {
            float depth = Vector3.Dot(point - Center, Outward);
            return depth >= -.33f && depth < .58f && Mathf.Abs(point.x - Center.x) < HalfWidth;
        }

        public void Animate(float step)
        {
            float before = Open;
            Open = Mathf.MoveTowards(Open, WantsOpen ? 1f : 0f, step * (WantsOpen ? 2.8f : 1.5f));
            if (Mathf.Approximately(before, Open))
                return;

            float t = Mathf.SmoothStep(0f, 1f, Open);
            foreach (DoorLeaf leaf in Leaves)
                leaf.Pose(t);
        }
    }

    private readonly struct DoorLeaf
    {
        private readonly Transform mesh;
        private readonly Vector3 closedPosition;
        private readonly Quaternion closedRotation;
        private readonly Vector3 slide;
        private readonly Vector3 hinge;
        private readonly float degrees;

        public DoorLeaf(Transform mesh, Vector3 slide, Vector3 hinge, float degrees)
        {
            this.mesh = mesh;
            this.slide = slide;
            this.hinge = hinge;
            this.degrees = degrees;
            closedPosition = mesh.position;
            closedRotation = mesh.rotation;
        }

        public void Pose(float amount)
        {
            var turn = Quaternion.AngleAxis(degrees * amount, Vector3.up);
            mesh.SetPositionAndRotation(hinge + turn * (closedPosition - hinge) + slide * amount, turn * closedRotation);
        }
    }

    private void AddHospitalVisitor(Transform world, string model)
    {
        var hospital = world.Find("Binalar/Hastane");
        if (!TryFindMesh(hospital, "Automatic glass door frame", out var frame) ||
            !TryFindMesh(hospital, "Entry landing", out var floor))
            return;

        Bounds gate = frame.bounds;
        Vector3 doorCenter = new(gate.center.x, floor.bounds.max.y, gate.max.z + .03f);
        var leaves = new List<DoorLeaf>(2);
        foreach (var candidate in hospital.GetComponentsInChildren<MeshRenderer>())
        {
            float offset = candidate.bounds.center.x - doorCenter.x;
            bool slidingPanel = candidate.name.StartsWith("Automatic glass door panel", System.StringComparison.Ordinal) &&
                Mathf.Abs(offset) < gate.size.x * .29f;
            if (slidingPanel || candidate.name == "Door grip" || candidate.name == "Door grip.001")
            {
                var travel = new Vector3(Mathf.Sign(offset) * .59f, 0f, -.027f);
                leaves.Add(new DoorLeaf(candidate.transform, travel, Vector3.zero, 0f));
            }
        }
        if (leaves.Count == 0)
            return;

        var door = new Entrance
        {
            Building = hospital, Center = doorCenter, Outward = Vector3.forward,
            HalfWidth = gate.size.x * .34f, Leaves = leaves.ToArray()
        };
        var visitor = AddResident("Hastane ziyaretçisi", ResidentRole.Adult, model, 1.01f, 1.12f, 1.1f, false,
            new Vector2(11.8f, -4.56f), new Vector2(doorCenter.x, -4.69f), new Vector2(doorCenter.x, -8.8f),
            new Vector2(doorCenter.x, doorCenter.z + .66f), new Vector2(doorCenter.x, doorCenter.z - .16f));
        visitor.Door = door;
        visitor.IndoorSeconds = 7.4f;
        entrances.Add(door);
    }

    private void AddHomeVisitor(Transform world, string model)
    {
        var house = FindBuilding(world, "Müstakil ev");
        if (!TryFindMesh(house, "Sage front door", out var doorMesh) ||
            !TryFindMesh(house, "Porch landing", out var landing))
            return;

        Bounds gate = doorMesh.bounds;
        Vector3 doorCenter = new(gate.center.x, landing.bounds.max.y, gate.min.z - .019f);
        Vector3 hinge = new(gate.min.x + .021f, gate.center.y, gate.center.z);
        var panels = new List<DoorLeaf> { new(doorMesh.transform, Vector3.zero, hinge, -78f) };
        foreach (var part in house.GetComponentsInChildren<MeshRenderer>())
        {
            if (part.name == "Brass handle")
                panels.Add(new DoorLeaf(part.transform, Vector3.zero, hinge, -78f));
        }
        var entrance = new Entrance
        {
            Building = house, Center = doorCenter, Outward = Vector3.back,
            HalfWidth = Mathf.Max(.32f, gate.size.x * .39f), Leaves = panels.ToArray()
        };
        var actor = AddResident("Eve dönen komşu", ResidentRole.Adult, model, .94f, .94f, .87f, false,
            new Vector2(doorCenter.x, 11.94f), new Vector2(doorCenter.x, doorCenter.z - 1.45f),
            new Vector2(doorCenter.x, doorCenter.z + .16f));
        actor.Door = entrance;
        actor.IndoorSeconds = 9.2f;
        entrances.Add(entrance);
    }

    private void AddHouseVisitor(Transform house, string label, string model, Vector3 outward, Vector2 sidewalk, float insideSeconds)
    {
        if (!TryFindMesh(house, "Sage front door", out var leaf) || !TryFindMesh(house, "Porch landing", out var landing))
            return;

        Bounds bounds = leaf.bounds;
        float facade = outward.z > 0f ? bounds.max.z + .019f : bounds.min.z - .019f;
        var center = new Vector3(bounds.center.x, landing.bounds.max.y, facade);
        var hinge = new Vector3(bounds.min.x + .021f, bounds.center.y, bounds.center.z);
        var leaves = new List<DoorLeaf> { new(leaf.transform, Vector3.zero, hinge, outward.z * 78f) };
        if (TryFindMesh(house, "Brass handle", out var handle))
            leaves.Add(new DoorLeaf(handle.transform, Vector3.zero, hinge, outward.z * 78f));
        var door = new Entrance
        {
            Building = house, Center = center, Outward = outward,
            HalfWidth = Mathf.Max(.32f, bounds.size.x * .39f), Leaves = leaves.ToArray()
        };
        AddNeighborhoodVisitor(label, model, door, sidewalk, .93f, .82f, insideSeconds);
    }

    private void AddApartmentVisitor(Transform building, string label, string model, Vector3 outward, Vector2 sidewalk, float insideSeconds)
    {
        if (!TryFindMesh(building, "Lobby opening", out var opening) || !TryFindMesh(building, "Entrance threshold", out var landing))
            return;

        Bounds bounds = opening.bounds;
        float facade = outward.z > 0f ? bounds.max.z + .042f : bounds.min.z - .042f;
        var center = new Vector3(bounds.center.x, landing.bounds.max.y, facade);
        var leaves = new List<DoorLeaf>();
        foreach (MeshRenderer part in building.GetComponentsInChildren<MeshRenderer>())
        {
            float x = part.bounds.center.x - center.x;
            string name = part.name;
            bool doorDetail = name.StartsWith("Lobby glass panel", System.StringComparison.Ordinal) ||
                name.StartsWith("Lobby door pull", System.StringComparison.Ordinal) ||
                name.StartsWith("Lobby door mullion", System.StringComparison.Ordinal);
            if (doorDetail && Mathf.Abs(x) < bounds.size.x * .42f && Mathf.Abs(part.bounds.center.z - center.z) < .46f)
            {
                var slide = new Vector3(Mathf.Sign(x) * Mathf.Min(.63f, bounds.size.x * .36f), 0f, -outward.z * .03f);
                leaves.Add(new DoorLeaf(part.transform, slide, Vector3.zero, 0f));
            }
        }
        if (leaves.Count == 0)
            return;

        var door = new Entrance
        {
            Building = building, Center = center, Outward = outward,
            HalfWidth = Mathf.Max(.32f, bounds.size.x * .33f), Leaves = leaves.ToArray()
        };
        AddNeighborhoodVisitor(label, model, door, sidewalk, 1.06f, .77f, insideSeconds);
    }

    private void AddNeighborhoodVisitor(string label, string model, Entrance door, Vector2 sidewalk, float speed, float dusk,
        float insideSeconds)
    {
        Vector3 porch = door.Center + door.Outward * .69f;
        var actor = AddResident(label, ResidentRole.Adult, model, .97f, speed, dusk, false, sidewalk,
            new Vector2(door.Center.x, sidewalk.y), new Vector2(porch.x, porch.z),
            new Vector2(door.Center.x, door.Center.z - door.Outward.z * .20f));
        actor.Door = door;
        actor.IndoorSeconds = insideSeconds;
        entrances.Add(door);
    }

    private static bool TryFindMesh(Transform building, string part, out MeshRenderer match)
    {
        match = null;
        if (building == null)
            return false;

        foreach (var renderer in building.GetComponentsInChildren<MeshRenderer>())
        {
            if (renderer.name != part)
                continue;
            match = renderer;
            return true;
        }
        return false;
    }
}
