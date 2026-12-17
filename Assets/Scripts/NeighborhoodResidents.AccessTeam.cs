using System;
using UnityEngine;
using static NeighborhoodWorld;

internal sealed partial class NeighborhoodResidents
{
    private void BuildAccessTeam()
    {
        var tire = Surface("Ekipman kauçuğu", new Color32(38, 43, 49, 255));
        var metal = Surface("Ekipman taşıyıcısı", new Color32(155, 170, 179, 255));
        var park = GeneratedLayout?.Park ?? default;
        var plaza = GeneratedLayout?.Plaza ?? default;
        bool generated = GeneratedLayout != null;

        // Each route stays on one side of the street and leaves space to turn at the ends.
        AddMobilityUser("Derya", "Woman1", "ManuelSandalye", Drive.Push, 1.08f,
            new(48, 114, 195, 255), 1.23f, new(0f, .76f, -.103f), new(.112f, .357f, .455f), new(.32f, .78f, -.045f),
            generated
                ? new Vector2[] { new(park.xMin + 4f, park.yMin + 1.35f), new(park.center.x, park.yMin + 1.35f), new(park.xMax - 7f, park.yMin + 1.35f) }
                : new Vector2[] { new(-21.2f, 15.4f), new(-26.5f, 15.4f), new(-31.6f, 15.4f) }, tire, metal);
        AddMobilityUser("Emre", "Adam1", "AkuluSandalye", Drive.Motor, 1.32f,
            new(111, 76, 163, 255), 1.57f, new(0f, .695f, -.198f), new(.115f, .397f, .384f), new(.275f, 1f, .135f),
            generated
                ? new Vector2[] { new(plaza.xMin + 6f, plaza.yMax - .78f), new(plaza.xMin + 11.5f, plaza.yMax - .78f) }
                : new Vector2[] { new(22.35f, -7.18f), new(30.1f, -7.18f), new(39.6f, -7.18f) }, tire, metal);
        AddMobilityUser("Selin", "Woman2", "MobiliteScooteri", Drive.Motor, 1.48f,
            new(35, 138, 131, 255), 1.48f, new(0f, .675f, -.477f), new(.14f, .31f, .042f), new(.23f, 1.16f, -.087f),
            generated
                ? new Vector2[] { new(plaza.xMin + 2.4f, Mathf.Max(8.2f, plaza.yMin - 3.6f)), new(plaza.xMin + 2.4f, plaza.yMin + .4f), new(plaza.xMin + 1.3f, plaza.yMin + 3f), new(plaza.xMin + 1.3f, plaza.yMax - 1.15f) }
                : new Vector2[] { new(68.75f, -10.8f), new(68.75f, -20.0f), new(68.75f, -29.5f) }, tire, metal);
        AddMobilityUser("Can", "Adam3", "YarisSandalyesi", Drive.Push, 1.63f,
            new(210, 97, 34, 255), 1.02f, new(0f, .555f, -.71f), new(.114f, .295f, -.115f), new(.39f, .84f, -.54f),
            generated
                ? new Vector2[] { new(park.xMin + 4f, park.yMin + 7.6f), new(park.center.x, park.yMin + 7.6f), new(park.xMax - 5f, park.yMin + 7.6f) }
                : new Vector2[] { new(-33.2f, 17.2f), new(-33.2f, 25.2f), new(-33.2f, 33.2f) }, tire, metal);
        AddMobilityUser("Eren", "Adam4", "SporSandalyesi", Drive.Push, 1.21f,
            new(184, 55, 69, 255), 1.14f, new(0f, .745f, -.055f), new(.11f, .325f, .41f), new(.332f, .89f, .1f),
            generated
                ? new Vector2[] { new(park.xMax - 2.5f, park.yMax - 2f), new(park.xMax - 2.5f, park.yMin + 4.5f) }
                : new Vector2[] { new(-19.0f, 14.1f), new(-14.0f, 14.1f), new(-8.5f, 14.1f) }, tire, metal);
        AddMobilityUser("Kemal", "Adam2", "Yurutec", Drive.Walker, .58f,
            new(103, 145, 160, 255), 1.04f, new(0f, .795f, -.29f), new(.115f, .073f, -.29f), new(.286f, 1.04f, -.105f),
            generated
                ? new Vector2[] { new(park.xMin + 10f, park.yMin + 4.8f), new(park.center.x + 2f, park.yMin + 4.8f), new(park.xMax - 6f, park.yMin + 4.8f) }
                : new Vector2[] { new(-21.0f, 35.0f), new(-24.0f, 35.0f), new(-26.8f, 35.0f) }, tire, metal);
    }

    // The hip, ankle and hand anchors are in metres from the unrotated model's ground centre.
    private Resident AddMobilityUser(string name, string character, string asset, Drive drive, float speed, Color32 color,
        float height, Vector3 hips, Vector3 ankle, Vector3 hand, Vector2[] route, Material tire, Material metal, bool loop = false)
    {
        var person = AddResident(name, ResidentRole.MobilityAidUser, character, 1f, speed, 1.1f, loop, route);
        var motion = new MobilityMotion { Mode = drive, Ankle = ankle, Hand = hand };
        person.Mobility = motion;
        var root = person.Body.transform;
        // Fit by height before rotation. A diagonal chair must not shrink to fit its world-space width.
        var model = AddModel("NeighborhoodModels/AccessTeam/" + asset, transform, Vector3.zero,
            new Vector3(3f, height, 3f), 0f);
        var paint = Surface(asset, color);
        var renderers = model.GetComponentsInChildren<MeshRenderer>();
        var bounds = renderers[0].bounds;
        float ground = float.PositiveInfinity;
        foreach (var renderer in renderers)
        {
            string part = renderer.name;
            bool frame = part.Contains("Bracket", StringComparison.Ordinal) || part.EndsWith("_Handle", StringComparison.Ordinal);
            bool wheel = !frame && (part.Contains("_Wheel_", StringComparison.Ordinal) ||
                part.EndsWith("_L", StringComparison.Ordinal) || part.EndsWith("_R", StringComparison.Ordinal));
            if (wheel)
            {
                // Some FBX pivots are off-centre. Spin each mesh around its own hub.
                var center = renderer.bounds.center;
                var hub = Group("Tekerlek göbeği", model, model.InverseTransformPoint(center));
                renderer.transform.SetParent(hub, true);
                float tilt = renderer.bounds.size.x > .25f ? Mathf.Sign(center.x) * 16f : 0f;
                motion.Wheels.Add((hub, Quaternion.AngleAxis(tilt, Vector3.forward) * Vector3.right,
                    center.x, Mathf.Rad2Deg / renderer.bounds.extents.y));
            }
            if (wheel || drive == Drive.Walker)
                ground = Mathf.Min(ground, renderer.bounds.min.y);
            var materials = renderer.sharedMaterials;
            Array.Fill(materials, frame ? metal : wheel ? tire : paint);
            renderer.sharedMaterials = materials;
            bounds.Encapsulate(renderer.bounds);
        }

        model.SetParent(root, false);
        model.localPosition = Vector3.down * (float.IsInfinity(ground) ? bounds.min.y : ground);
        if (asset == "YarisSandalyesi")
        {
            // This frame has a central beam but no support for the rider's shoes.
            Box("Ayaklık bağlantısı", root, new(0f, .312f, -.036f), new(.052f, .17f, .065f), metal);
            Box("Ayaklık", root, new(0f, .222f, -.036f), new(.385f, .032f, .235f), tire);
        }
        var collider = root.gameObject.AddComponent<BoxCollider>();
        collider.size = new Vector3(bounds.size.x * .92f, .67f, bounds.size.z * .94f);
        collider.center = Vector3.up * .38f;
        var capsule = root.GetComponent<CapsuleCollider>();
        capsule.center = hips + Vector3.up * .32f;
        capsule.height = 1.36f;
        SetMobilityPose(person, hips, ankle, hand);
        motion.Frame = model;
        motion.Origin = model.localPosition;
        motion.HalfSize = new Vector3(bounds.extents.x, .75f, bounds.extents.z);
        return person;
    }

    private static void SetMobilityPose(Resident person, Vector3 hips, Vector3 ankle, Vector3 hand)
    {
        var pose = person.Visual;
        var root = person.Body.transform;
        person.WalkAnimation.Sample();
        person.WalkAnimation.Stop();
        person.WalkAnimation.enabled = false;
        Vector3 pelvis = (pose.LegBones[0].Joint.position + pose.LegBones[2].Joint.position) * .5f;
        person.ModelPivot.position += root.TransformPoint(hips) - pelvis;
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            SetFoot(person, i, new Vector3(side * ankle.x, ankle.y, ankle.z));
            SetHand(person, i, new Vector3(side * hand.x, hand.y, hand.z));
        }
    }

    private static void SetFoot(Resident person, int i, Vector3 ankle)
    {
        var root = person.Body.transform;
        var pose = person.Visual;
        int index = i * 2;
        var thigh = pose.LegBones[index];
        var shin = pose.LegBones[index + 1];
        Vector3 footTarget = root.TransformPoint(ankle);
        BendLimb(thigh.Joint, shin.Joint, shin.Tip, footTarget, root.forward);

        // The shoes in these FBX rigs have independent controls outside the leg hierarchy.
        var foot = pose.ModelFeet[i];
        foot.position = shin.Tip.position;
        var toe = foot.GetChild(0);
        foot.rotation = Quaternion.FromToRotation(toe.position - foot.position, root.forward - root.up * .058f) * foot.rotation;
    }

    private static void SetHand(Resident person, int i, Vector3 hand)
    {
        var root = person.Body.transform;
        var pose = person.Visual;
        int index = i * 2;
        float side = i == 0 ? -1f : 1f;
        var upperArm = pose.ArmBones[index];
        var forearm = pose.ArmBones[index + 1];
        Vector3 handTarget = root.TransformPoint(hand);
        BendLimb(upperArm.Joint, forearm.Joint, forearm.Tip, handTarget, root.right * side * .4f - root.up - root.forward);
    }

    // Solve each two-bone chain without stretching it, with knees forward and elbows out.
    private static void BendLimb(Transform start, Transform joint, Transform end, Vector3 target, Vector3 bend)
    {
        float upper = Vector3.Distance(start.position, joint.position);
        float lower = Vector3.Distance(joint.position, end.position);
        Vector3 delta = target - start.position;
        float reach = Mathf.Clamp(delta.magnitude, Mathf.Abs(upper - lower) + .0001f, upper + lower - .0001f);
        float along = (upper * upper - lower * lower + reach * reach) / (2f * reach);
        float away = Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along));
        Vector3 direction = delta.normalized;
        Vector3 toJoint = direction * along + Vector3.ProjectOnPlane(bend, direction).normalized * away;
        start.rotation = Quaternion.FromToRotation(joint.position - start.position, toJoint) * start.rotation;
        joint.rotation = Quaternion.FromToRotation(end.position - joint.position, direction * reach - toJoint) * joint.rotation;
    }
}
