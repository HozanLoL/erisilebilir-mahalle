using UnityEngine;
using static NeighborhoodWorld;

public sealed partial class NeighborhoodCrew
{
    private const string ConstructionModels = "NeighborhoodModels/Santiye/";
    private const float WorkerHeight = 1.71f;
    private static readonly Vector3 ChestPivot = new(0f, .90f, -.015f);
    private static readonly Vector3 NeckPivot = new(0f, 1.37f, -.015f);

    private static Mesh workerMesh;
    private static Material workerMaterial;

    private sealed class Worker
    {
        public Work Job;
        public Transform Root;
        public Transform Chest;
        public Transform Head;
        public Transform Tool;
        public Transform Subject;
        public Arm Left;
        public Arm Right;
    }

    private readonly struct Arm
    {
        public readonly Transform Shoulder;
        public readonly Transform Elbow;
        public readonly Transform Hand;

        public Arm(Transform shoulder, Transform elbow, Transform hand)
        {
            Shoulder = shoulder;
            Elbow = elbow;
            Hand = hand;
        }
    }

    private static Worker MakeWorker(Transform parent, Vector3 point, float yaw, Work job)
    {
        var root = Group(job == Work.Inspection || job == Work.Survey ? "Saha teknisyeni" : "Yapım işçisi", parent, point);
        var chest = Group("Gövde", root, ChestPivot);
        var head = Group("Baş", chest, NeckPivot - ChestPivot);
        var left = MakeArm(chest, "Sol", -1f);
        var right = MakeArm(chest, "Sağ", 1f);
        var bones = new[] { root, chest, head, left.Shoulder, left.Elbow, left.Hand, right.Shoulder, right.Elbow, right.Hand };
        if (workerMesh == null)
            ImportWorkerMesh(root, bones);

        var renderer = root.gameObject.AddComponent<SkinnedMeshRenderer>();
        renderer.sharedMesh = workerMesh;
        renderer.sharedMaterial = workerMaterial;
        renderer.bones = bones;
        renderer.rootBone = root;
        renderer.localBounds = new Bounds(new Vector3(0f, .85f, .11f), new Vector3(1.35f, 1.84f, 1.45f));
        root.localRotation = Quaternion.Euler(0f, yaw, 0f);
        if (job == Work.Inspection || job == Work.Survey)
            root.localScale = Vector3.one * .97f;
        return new Worker { Job = job, Root = root, Chest = chest, Head = head, Left = left, Right = right };
    }

    private static Arm MakeArm(Transform chest, string side, float sign)
    {
        var shoulder = new Vector3(sign * .198f, 1.257f, -.022f);
        var elbow = new Vector3(sign * .333f, 1.052f, -.020f);
        var wrist = new Vector3(sign * .443f, .854f, -.010f);
        var upper = Group(side + " omuz", chest, shoulder - ChestPivot);
        var lower = Group(side + " dirsek", upper, elbow - shoulder);
        var hand = Group(side + " bilek", lower, wrist - elbow);
        return new Arm(upper, lower, hand);
    }

    private static void ImportWorkerMesh(Transform root, Transform[] bones)
    {
        var asset = Resources.Load<GameObject>(ConstructionModels + "Isci");
        var authoredModel = Instantiate(asset);
        authoredModel.SetActive(false);
        var filter = authoredModel.GetComponentInChildren<MeshFilter>(true);
        var source = filter.sharedMesh;
        var sourceToWorld = filter.transform.localToWorldMatrix;
        var sourceNormalToWorld = sourceToWorld.inverse.transpose;
        var vertices = source.vertices;
        var normals = source.normals;

        Bounds bounds = new(sourceToWorld.MultiplyPoint3x4(vertices[0]), Vector3.zero);
        for (int index = 0; index < vertices.Length; index++)
        {
            vertices[index] = sourceToWorld.MultiplyPoint3x4(vertices[index]);
            normals[index] = sourceNormalToWorld.MultiplyVector(normals[index]).normalized;
            bounds.Encapsulate(vertices[index]);
        }

        // The toes of the source mesh identify its forward direction across FBX axis settings.
        float ground = bounds.min.y;
        float height = bounds.size.y;
        float toeSum = 0f, ankleSum = 0f;
        int toeCount = 0, ankleCount = 0;
        foreach (Vector3 vertex in vertices)
        {
            float ratio = (vertex.y - ground) / height;
            if (ratio < .058f)
            {
                toeSum += vertex.z;
                toeCount++;
            }
            else if (ratio > .085f && ratio < .125f)
            {
                ankleSum += vertex.z;
                ankleCount++;
            }
        }
        bool reverse = toeCount > 0 && ankleCount > 0 && toeSum / toeCount < ankleSum / ankleCount;
        Quaternion orientation = reverse ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
        Vector3 origin = new(bounds.center.x, ground, bounds.center.z);
        float fit = WorkerHeight / height;
        var weights = new BoneWeight[vertices.Length];
        for (int index = 0; index < vertices.Length; index++)
        {
            vertices[index] = orientation * ((vertices[index] - origin) * fit);
            normals[index] = orientation * normals[index];
            weights[index] = AssignWeights(vertices[index]);
        }

        var bindPoses = new Matrix4x4[bones.Length];
        for (int index = 0; index < bones.Length; index++)
            bindPoses[index] = bones[index].worldToLocalMatrix * root.localToWorldMatrix;

        workerMesh = Instantiate(source);
        workerMesh.name = "İşçi FBX — çalışma pozu";
        workerMesh.vertices = vertices;
        workerMesh.normals = normals;
        workerMesh.boneWeights = weights;
        workerMesh.bindposes = bindPoses;
        workerMesh.RecalculateBounds();
        workerMesh.RecalculateTangents();

        if (Application.isPlaying)
            Destroy(authoredModel);
        else
            DestroyImmediate(authoredModel);

        workerMaterial = Surface("İşçi FBX malzemesi", Color.white);
        workerMaterial.SetTexture("_BaseMap", Resources.Load<Texture2D>(ConstructionModels + "Isci-Albedo"));
        workerMaterial.SetTexture("_BumpMap", Resources.Load<Texture2D>(ConstructionModels + "Isci-Normal"));
        workerMaterial.SetTexture("_MetallicGlossMap", Resources.Load<Texture2D>(ConstructionModels + "Isci-MetallicSmoothness"));
        workerMaterial.SetFloat("_Smoothness", .58f);
        workerMaterial.SetFloat("_Metallic", 1f);
        workerMaterial.EnableKeyword("_NORMALMAP");
        workerMaterial.EnableKeyword("_METALLICSPECGLOSSMAP");
    }

    private static BoneWeight AssignWeights(Vector3 vertex)
    {
        float x = Mathf.Abs(vertex.x);
        float y = vertex.y;
        if (y > 1.34f)
            return BlendBones(1, 2, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.34f, 1.43f, y)));

        // Separate the A-pose sleeves and hands from the body before bending the arms.
        float sleeveStart = .188f + Mathf.Max(0f, 1.247f - y) * .27f;
        if (x > sleeveStart && y > .62f)
        {
            int shoulder = vertex.x < 0f ? 3 : 6;
            if (y > 1.14f && x < sleeveStart + .055f)
                return BlendBones(1, shoulder, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(sleeveStart, sleeveStart + .055f, x)));
            if (y > .963f)
                return BlendBones(shoulder + 1, shoulder, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.99f, 1.10f, y)));
            return BlendBones(shoulder + 2, shoulder + 1, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.811f, .913f, y)));
        }

        // The mesh below the belt remains in its original planted pose.
        return BlendBones(0, 1, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.83f, 1.06f, y)));
    }

    private static BoneWeight BlendBones(int first, int second, float blend)
    {
        if (blend > .5f)
            return new BoneWeight { boneIndex0 = second, weight0 = blend, boneIndex1 = first, weight1 = 1f - blend };
        return new BoneWeight { boneIndex0 = first, weight0 = 1f - blend, boneIndex1 = second, weight1 = blend };
    }

    private static void Pose(Worker worker, float time)
    {
        float sway = Mathf.Sin(time * 1.8f);
        float lean;
        Vector3 left;
        Vector3 right;
        Quaternion toolRotation;
        if (worker.Job == Work.Excavation)
        {
            float dig = .5f - .5f * Mathf.Cos(time * 2.4f);
            lean = 12f + 18f * dig;
            toolRotation = Quaternion.Euler(-12f - 15f * dig, 0f, -8f + 7f * sway);
            worker.Tool.localPosition = new Vector3(.1f + sway * .045f, .938f - dig * .125f, .36f + dig * .094f);
            worker.Tool.localRotation = toolRotation;
            left = worker.Tool.localPosition + toolRotation * new Vector3(0f, -.055f, 0f);
            right = worker.Tool.localPosition + toolRotation * new Vector3(0f, .165f, 0f);
        }
        else if (worker.Job == Work.Installation)
        {
            float press = .5f - .5f * Mathf.Cos(time * 2.6f);
            lean = 18f + 8f * press;
            toolRotation = Quaternion.Euler(64f + 14f * press, -8f, -5f);
            Vector3 drillTip = new(-.052f, .680f + .089f * (1f - press), .499f);
            worker.Tool.localPosition = drillTip - toolRotation * new Vector3(0f, .03f, .248f);
            worker.Tool.localRotation = toolRotation;
            left = worker.Tool.localPosition + toolRotation * new Vector3(-.044f, .03f, .052f);
            right = worker.Tool.localPosition + toolRotation * new Vector3(.017f, -.037f, -.043f);
        }
        else if (worker.Job == Work.Inspection)
        {
            lean = 7f + 2f * sway;
            toolRotation = Quaternion.Euler(69f + 4f * sway, -12f, -5f);
            worker.Tool.localPosition = new Vector3(0f, 1.04f + .014f * sway, .333f);
            worker.Tool.localRotation = toolRotation;
            left = worker.Tool.localPosition + toolRotation * new Vector3(-.11f, -.07f, .002f);
            right = worker.Tool.localPosition + toolRotation * new Vector3(.088f + .019f * sway, -.03f, -.025f);
        }
        else
        {
            lean = 16f + 4f * sway;
            left = worker.Root.InverseTransformPoint(worker.Subject.TransformPoint(new Vector3(-.066f, 1.057f, -.091f)));
            right = worker.Root.InverseTransformPoint(worker.Subject.TransformPoint(new Vector3(.077f, 1.082f + .013f * sway, -.094f)));
        }

        worker.Chest.localRotation = Quaternion.Euler(lean, sway * 4f, sway * 2f);
        worker.Head.localRotation = Quaternion.Euler(5f + sway * 3f, sway * -7f, sway);
        PoseArm(worker, worker.Left, left, -1f);
        PoseArm(worker, worker.Right, right, 1f);
    }

    private static void PoseArm(Worker worker, Arm arm, Vector3 palm, float side)
    {
        var target = worker.Root.TransformPoint(palm);
        Vector3 shoulder = arm.Shoulder.position;
        Vector3 towardPalm = target - shoulder;
        // The model's fingers extend beyond the wrist; solving toward the palm would overshoot the prop.
        target -= towardPalm.normalized * (.075f * worker.Root.lossyScale.x);
        Vector3 delta = target - shoulder;
        float first = arm.Elbow.localPosition.magnitude * worker.Root.lossyScale.x;
        float second = arm.Hand.localPosition.magnitude * worker.Root.lossyScale.x;
        float reach = Mathf.Clamp(delta.magnitude, .02f, first + second - .002f);
        Vector3 axis = delta.normalized;
        float along = (first * first - second * second + reach * reach) / (2f * reach);
        float rise = Mathf.Sqrt(Mathf.Max(0f, first * first - along * along));
        Vector3 preference = worker.Root.TransformDirection(new Vector3(side * .8f, -.85f, -.23f));
        Vector3 joint = shoulder + axis * along + Vector3.ProjectOnPlane(preference, axis).normalized * rise;
        arm.Shoulder.localRotation = Quaternion.FromToRotation(arm.Elbow.localPosition,
            arm.Shoulder.parent.InverseTransformDirection(joint - shoulder));
        arm.Elbow.localRotation = Quaternion.FromToRotation(arm.Hand.localPosition,
            arm.Elbow.parent.InverseTransformDirection(target - arm.Elbow.position));
        arm.Hand.localRotation = Quaternion.Euler(0f, 0f, side * -9f);
    }
}
