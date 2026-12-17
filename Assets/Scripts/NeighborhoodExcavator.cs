using UnityEngine;

internal sealed class NeighborhoodExcavator : MonoBehaviour
{
    private const float CycleSeconds = 7.2f;
    private const float ReleasePhase = 5.78f / 7f;

    // Slew, boom, stick and bucket. Positive pitch is toward the work surface.
    private static readonly Vector4[] Cycle =
    {
        new(0f, -8f, -4f, -12f),
        new(0f, 4f, -11f, -23f),
        new(0f, 8f, -16f, -16f),
        new(0f, 4f, -1f, 22f),
        new(0f, -16f, 7f, 26f),
        new(-9f, -18f, 11f, 20f),
        new(-9f, -12f, 8f, -32f),
        new(0f, -8f, -4f, -12f)
    };

    private Transform turret, boom, stick, bucket;
    private Quaternion turretRest, boomRest, stickRest, bucketRest;
    private Vector3 slewAxis, boomAxis, stickAxis, bucketAxis;
    private float elapsed, minimumBoomLift;
    private bool loadingTruck;
    private Renderer[] bucketRenderers;
    private NeighborhoodDumpTruck truck;

    internal void Fit(Transform worksite, Vector2 size, Transform turretPivot, Transform boomPivot,
        Transform stickPivot, Transform bucketPivot, Transform trackRoot)
    {
        turret = turretPivot;
        boom = boomPivot;
        stick = stickPivot;
        bucket = bucketPivot;
        var forward = Vector3.ProjectOnPlane(bucket.position - boom.position, Vector3.up).normalized;
        transform.Rotate(Vector3.up, Vector3.SignedAngle(forward, worksite.right, Vector3.up), Space.World);
        var bendAxis = Vector3.Cross(Vector3.up, worksite.right);
        slewAxis = turret.InverseTransformDirection(Vector3.up);
        boomAxis = boom.InverseTransformDirection(bendAxis);
        stickAxis = stick.InverseTransformDirection(bendAxis);
        bucketAxis = bucket.InverseTransformDirection(bendAxis);
        turretRest = turret.localRotation;
        boomRest = boom.localRotation;
        stickRest = stick.localRotation;
        bucketRest = bucket.localRotation;

        var trackRenderers = trackRoot.GetComponentsInChildren<Renderer>();
        bucketRenderers = bucket.GetComponentsInChildren<Renderer>();
        var allRenderers = GetComponentsInChildren<Renderer>();
        loadingTruck = size.x >= 6.5f && size.y >= 6f;
        float trackHeight = Measure(trackRenderers).min.y;
        for (int attempt = 0; attempt < 8; attempt++)
        {
            float teethHeight = float.MaxValue;
            for (int i = 0; i <= 28; i++)
            {
                Pose(i / 28f);
                teethHeight = Mathf.Min(teethHeight, Measure(bucketRenderers).min.y);
            }
            if (teethHeight >= trackHeight + .035f)
                break;
            minimumBoomLift += 2.5f;
        }

        Pose(0f);
        var travel = Measure(allRenderers);
        for (int i = 1; i <= 42; i++)
        {
            Pose(i / 42f);
            travel.Encapsulate(Measure(allRenderers));
        }
        // Keep machinery, crew, and stored materials in separate parts of the fenced site.
        const float north = -.44f;
        float south = loadingTruck ? -.015f : size.y < 4f ? -.18f : -.13f;
        float limitX = size.x - (loadingTruck ? 1.45f : .66f);
        float limitZ = (south - north) * size.y;
        float scale = Mathf.Min(limitX / travel.size.x, limitZ / travel.size.z, 2.83f / (travel.max.y - trackHeight));
        transform.localScale *= scale;
        var original = transform.position;
        var sweptCenter = original + (travel.center - original) * scale;
        float scaledTrackHeight = original.y + (trackHeight - original.y) * scale;
        var center = worksite.TransformPoint(loadingTruck ? -.09f * size.x : 0f, 0f, (north + south) * size.y * .5f);
        transform.position += new Vector3(center.x - sweptCenter.x, worksite.position.y - scaledTrackHeight,
            center.z - sweptCenter.z);
        if (loadingTruck)
        {
            Pose(ReleasePhase);
            Vector3 release = worksite.InverseTransformPoint(BucketLoadPoint());
            truck = NeighborhoodDumpTruck.Build(worksite, size, release);
        }
        Pose(0f);
    }

    private void OnEnable()
    {
        elapsed = 0f;
        if (turret != null)
            Pose(0f);
        if (truck != null)
            truck.ResetLoad();
    }

    private void Update()
    {
        float previous = elapsed / CycleSeconds;
        elapsed = Mathf.Repeat(elapsed + Time.deltaTime, CycleSeconds);
        float phase = elapsed / CycleSeconds;
        Pose(phase);
        if (truck == null)
            return;
        if (previous < ReleasePhase && phase >= ReleasePhase)
            truck.Release(BucketLoadPoint());
        truck.Simulate(Time.deltaTime);
    }

    private void Pose(float phase)
    {
        float step = Mathf.Clamp01(phase) * (Cycle.Length - 1);
        int key = Mathf.Min((int)step, Cycle.Length - 2);
        float ratio = Mathf.SmoothStep(0f, 1f, step - key);
        var pose = Vector4.LerpUnclamped(Cycle[key], Cycle[key + 1], ratio);
        if (loadingTruck)
        {
            pose.x *= 2.9f;
            float lift = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3f, 5.1f, step)) *
                (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(6f, 7f, step)));
            pose.y -= 39f * lift;
        }
        turret.localRotation = turretRest * Quaternion.AngleAxis(pose.x, slewAxis);
        boom.localRotation = boomRest * Quaternion.AngleAxis(pose.y - minimumBoomLift, boomAxis);
        stick.localRotation = stickRest * Quaternion.AngleAxis(pose.z, stickAxis);
        bucket.localRotation = bucketRest * Quaternion.AngleAxis(pose.w, bucketAxis);
    }

    private Vector3 BucketLoadPoint()
    {
        Bounds bounds = Measure(bucketRenderers);
        return new Vector3(bounds.center.x, Mathf.Lerp(bounds.min.y, bounds.max.y, .25f), bounds.center.z);
    }

    private static Bounds Measure(Renderer[] renderers)
    {
        var bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }
}

public static partial class NeighborhoodWorld
{
    internal static void AddConstructionExcavator(Transform parent, Vector2 workSize)
    {
        var machine = AddModel("NeighborhoodModels/Santiye/Kepce", parent, Vector3.zero,
            new Vector3(workSize.x, 3f, workSize.y), 0f, uniform: true);
        machine.name = "Paletli kepçe";
        Transform turret = null;
        Transform boom = null;
        Transform stick = null;
        Transform bucket = null;
        Transform tracks = null;
        foreach (var part in machine.GetComponentsInChildren<Transform>())
        {
            switch (part.name)
            {
                case "Turret | slew pivot": turret = part; break;
                case "Boom | hinge": boom = part; break;
                case "Stick | hinge": stick = part; break;
                case "Bucket | hinge": bucket = part; break;
                case "Undercarriage": tracks = part; break;
            }
        }
        if (turret == null || boom == null || stick == null || bucket == null || tracks == null)
            throw new System.InvalidOperationException("Kepçe modelinin mafsalları bulunamadı.");
        machine.gameObject.AddComponent<NeighborhoodExcavator>().Fit(parent, workSize, turret, boom, stick, bucket, tracks);
    }
}
