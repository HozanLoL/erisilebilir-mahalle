using System.Collections.Generic;
using UnityEngine;
using static NeighborhoodWorld;

internal sealed partial class NeighborhoodResidents
{
    private enum ResidentRole
    {
        Adult, Child, Elder, Stroller, MobilityAidUser,
        WhiteCaneUser, GuideDogUser, DeafCitizen, SensorySensitive, ForearmCrutchUser
    }

    private sealed class Appearance
    {
        public Transform Body;
        public Transform Spine;
        public Transform Head;
        public readonly Transform[] Hips = new Transform[2];
        public readonly Transform[] Knees = new Transform[2];
        public readonly Transform[] Shoes = new Transform[2];
        public readonly Transform[] Shoulders = new Transform[2];
        public readonly Transform[] Elbows = new Transform[2];
        public Transform Cane;
        public WhiteCaneRig WhiteCane;
        public GuideDogRig GuideDog;
        public ForearmCrutchesRig Crutches;
        public bool Signing;
        public Transform[] StrollerWheels;
        public float StrollerWheelDegrees;
        public readonly (Transform Joint, Transform Tip, Transform Control, Transform Target)[] ArmBones = new (Transform, Transform, Transform, Transform)[4];
        public readonly (Transform Joint, Transform Tip, Transform Control, Transform Target)[] LegBones = new (Transform, Transform, Transform, Transform)[4];
        public Transform ModelHead;
        public readonly Transform[] ModelFeet = new Transform[2];
        public Quaternion HeadRest;

        public void ApplyPose(bool arms, bool legs)
        {
            if (arms)
                AimBones(ArmBones);
            if (legs)
                AimBones(LegBones);
        }

        private static void AimBones((Transform Joint, Transform Tip, Transform Control, Transform Target)[] bones)
        {
            foreach (var bone in bones)
            {
                if (bone.Joint == null || bone.Tip == null)
                    continue;
                Vector3 current = bone.Tip.position - bone.Joint.position;
                Vector3 target = bone.Target.position - bone.Control.position;
                if (current.sqrMagnitude > .00001f && target.sqrMagnitude > .00001f)
                    bone.Joint.rotation = Quaternion.FromToRotation(current, target) * bone.Joint.rotation;
            }
        }

        public void ApplyHeadPose()
        {
            if (ModelHead == null)
                return;
            Quaternion relative = Quaternion.Inverse(ModelHead.parent.rotation) * Body.rotation;
            ModelHead.localRotation = relative * Head.localRotation * Quaternion.Inverse(relative) * HeadRest;
        }


        public void Pose(ResidentRole role, float phase, float amount, float time, float kick = 0f)
        {
            if (role == ResidentRole.DeafCitizen && Signing && amount < .08f)
            {
                PoseSigning(this, time);
                return;
            }

            bool child = role == ResidentRole.Child;
            float swing = (child ? 33f : role is ResidentRole.Elder or ResidentRole.ForearmCrutchUser ? 17f : 24f) * amount;
            float sway = Mathf.Sin(phase) * amount;
            Spine.localPosition = new Vector3(sway * .009f, .85f, 0f);
            Spine.localRotation = Quaternion.Euler((child ? 7f : role is ResidentRole.Elder or ResidentRole.ForearmCrutchUser ? 5f : 2f) * amount,
                sway * 2.8f, sway * -2.2f);
            float headYaw = role == ResidentRole.DeafCitizen
                ? Mathf.Sin(time * 1.45f) * 11f
                : role == ResidentRole.SensorySensitive
                    ? Mathf.Sin(time * .72f) * 2.5f
                    : Mathf.Sin(time * 1.15f) * 4.3f;
            Head.localRotation = Quaternion.Euler(-amount * 3f, headYaw, -sway * 1.5f);

            for (int i = 0; i < 2; i++)
            {
                float stride = Mathf.Sin(phase + i * Mathf.PI);
                float hip = stride * swing - (i == 1 ? kick * 48f : 0f);
                float knee = Mathf.Max(0f, -stride) * swing * .86f + (i == 1 ? kick * 24f : 0f);
                Hips[i].localRotation = Quaternion.Euler(hip, 0f, 0f);
                Knees[i].localRotation = Quaternion.Euler(knee, 0f, 0f);
                Shoes[i].localRotation = Quaternion.Euler(-hip - knee + Mathf.Max(0f, -stride) * 12f * amount, 0f, 0f);
                float arm = role == ResidentRole.Stroller ? -31f : stride * -swing * .59f;
                float armYaw = 0f;
                float spread = (i == 0 ? 1f : -1f) * (child ? 14f : 6f);
                float elbow = role == ResidentRole.Stroller ? -47f : -15f - Mathf.Abs(stride) * 10f * amount;

                if (Cane != null && i == 1)
                    arm = -9f - stride * 11f * amount;
                else if (role == ResidentRole.WhiteCaneUser && i == 1)
                {
                    arm = -24f;
                    armYaw = Mathf.Sin(phase) * 13f * amount;
                    elbow = -32f;
                }
                else if (role == ResidentRole.ForearmCrutchUser)
                {
                    arm = -16f - stride * 13f * amount;
                    spread = (i == 0 ? 1f : -1f) * 12f;
                    elbow = -26f;
                }

                Shoulders[i].localRotation = Quaternion.Euler(arm, armYaw, spread);
                Elbows[i].localRotation = Quaternion.Euler(elbow, 0f, 0f);
            }

            float sole = Mathf.Min(SoleHeight(Shoes[0]), SoleHeight(Shoes[1]));
            Spine.localPosition -= Vector3.up * sole;

            if (Cane != null)
            {
                Cane.localPosition = new Vector3(.265f, Mathf.Max(0f, sway) * .04f, .22f + sway * .07f);
                Cane.localRotation = Quaternion.Euler(-sway * 7f, 0f, 8f);
            }
            if (StrollerWheels != null)
            {
                foreach (Transform wheel in StrollerWheels)
                    wheel.localRotation = Quaternion.Euler(phase * StrollerWheelDegrees, 0f, 0f);
            }
        }

        private float SoleHeight(Transform shoe)
        {
            var center = Body.InverseTransformPoint(shoe.position);
            // The shoe is an ellipsoid, so project its three scaled axes onto the local vertical.
            var x = Body.InverseTransformVector(shoe.TransformVector(Vector3.right * .5f));
            var y = Body.InverseTransformVector(shoe.TransformVector(Vector3.up * .5f));
            var z = Body.InverseTransformVector(shoe.TransformVector(Vector3.forward * .5f));
            return center.y - Mathf.Sqrt(x.y * x.y + y.y * y.y + z.y * z.y);
        }

        public void SitOnSwing(float blend, float wave)
        {
            Spine.localPosition = new Vector3(0f, .85f, 0f);
            Spine.localRotation = Quaternion.Euler(wave * 8f, 0f, 0f);
            Head.localRotation = Quaternion.Euler(-wave * 4f, 0f, 0f);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? 1f : -1f;
                Hips[i].localRotation = Quaternion.Euler((-84f + wave * 6f) * blend, 0f, 0f);
                Knees[i].localRotation = Quaternion.Euler((72f - wave * 15f) * blend, 0f, 0f);
                Shoes[i].localRotation = Quaternion.Euler(10f * blend, 0f, 0f);
                Shoulders[i].localRotation = Quaternion.Euler(-61f * blend, 0f, side * (7f + 17f * blend));
                Elbows[i].localRotation = Quaternion.Euler(-55f * blend, 0f, 0f);
            }
        }

        public void SitOnBench(float blend, float hips, float time)
        {
            Spine.localPosition = new Vector3(0f, Mathf.Lerp(.85f, hips, blend), 0f);
            Spine.localRotation = Quaternion.Euler(Mathf.Sin(time * 1.45f) * 1.8f * blend, 0f, 0f);
            Head.localRotation = Quaternion.Euler(3f * blend, Mathf.Sin(time * .67f) * 9f * blend, 0f);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? 1f : -1f;
                Hips[i].localRotation = Quaternion.Euler(-82f * blend, side * 5f * blend, 0f);
                Knees[i].localRotation = Quaternion.Euler(81f * blend, 0f, 0f);
                Shoes[i].localRotation = Quaternion.identity;
                Shoulders[i].localRotation = Quaternion.Euler(-19f * blend, 0f, side * (6f - 5f * blend));
                Elbows[i].localRotation = Quaternion.Euler(-62f * blend, 0f, 0f);
            }
            if (Cane != null)
                Cane.localPosition = new Vector3(.285f, 0f, .31f);
        }

        public void ReachForVolleyball(float reach)
        {
            if (reach < .01f)
                return;

            Spine.localRotation = Quaternion.Euler(-5f * reach, 0f, 0f);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? 1f : -1f;
                var shoulder = Quaternion.Euler(-136f, side * 10f, side * 12f);
                Shoulders[i].localRotation = Quaternion.Slerp(Shoulders[i].localRotation, shoulder, reach);
                Elbows[i].localRotation = Quaternion.Slerp(Elbows[i].localRotation, Quaternion.Euler(-29f, 0f, 0f), reach);
            }
        }
    }

    private static Appearance MakeAppearance(Transform root, ResidentRole role, Transform model, float scale)
    {
        var body = Group("Eklem hedefleri", root, Vector3.zero);
        body.localScale = Vector3.one * scale;
        var pose = new Appearance { Body = body, Spine = Group("Gövde", body, new Vector3(0f, .85f, 0f)) };
        pose.Head = Group("Baş", pose.Spine, new Vector3(0f, .69f, 0f));
        var joints = new Dictionary<string, Transform>();
        foreach (var joint in model.GetComponentsInChildren<Transform>())
            joints.TryAdd(joint.name, joint);
        if (joints.TryGetValue("Head", out pose.ModelHead))
            pose.HeadRest = pose.ModelHead.localRotation;

        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            string suffix = i == 0 ? ".L" : ".R";
            pose.Hips[i] = Group("Üst bacak hedefi", pose.Spine, new Vector3(side * .087f, -.035f, -.006f));
            pose.Knees[i] = Group("Diz hedefi", pose.Hips[i], new Vector3(0f, -.372f, .014f));
            pose.Shoes[i] = Group("Ayak hedefi", pose.Knees[i], new Vector3(0f, -.389f, .045f));
            pose.Shoes[i].localScale = new Vector3(.131f, .101f, .247f);
            pose.Shoulders[i] = Group("Omuz hedefi", pose.Spine, new Vector3(side * .185f, .385f, -.011f));
            pose.Elbows[i] = Group("Dirsek hedefi", pose.Shoulders[i], new Vector3(0f, -.242f, 0f));
            var hand = Group("El hedefi", pose.Elbows[i], new Vector3(0f, -.214f, .005f));

            joints.TryGetValue("UpperLeg" + suffix, out var thigh);
            joints.TryGetValue("LowerLeg" + suffix, out var shin);
            joints.TryGetValue("LowerLeg" + suffix + "_end", out var ankle);
            joints.TryGetValue("Foot" + suffix, out pose.ModelFeet[i]);
            joints.TryGetValue("UpperArm" + suffix, out var upperArm);
            joints.TryGetValue("LowerArm" + suffix, out var lowerArm);
            joints.TryGetValue("Palm" + suffix, out var palm);
            pose.LegBones[i * 2] = (thigh, shin, pose.Hips[i], pose.Knees[i]);
            pose.LegBones[i * 2 + 1] = (shin, ankle, pose.Knees[i], pose.Shoes[i]);
            pose.ArmBones[i * 2] = (upperArm, lowerArm, pose.Shoulders[i], pose.Elbows[i]);
            pose.ArmBones[i * 2 + 1] = (lowerArm, palm, pose.Elbows[i], hand);
        }

        if (role == ResidentRole.Elder)
        {
            pose.Cane = Group("Baston", body, Vector3.zero);
            var caneModel = RuntimeCustomMeshLoader.InstantiateEmh("Baston", "Baston modeli", pose.Cane);
            if (caneModel != null)
            {
                caneModel.transform.localScale = Vector3.one * (.80f / .865f);
            }
            else
            {
                var wood = Surface("Baston ahşabı", new Color32(69, 49, 35, 255));
                Rod(pose.Cane, "Baston gövdesi", Vector3.up * .024f, Vector3.up * .78f, .028f, wood);
                Rod(pose.Cane, "Baston tutamağı", new Vector3(0f, .78f, -.083f), new Vector3(0f, .78f, .035f), .036f, wood);
            }
        }
        if (role == ResidentRole.Stroller)
            pose.StrollerWheels = MakeStroller(body, out pose.StrollerWheelDegrees);
        AttachAccessibilityGear(root, role, model, pose, scale);
        return pose;
    }

    private static Transform[] MakeStroller(Transform parent, out float degreesPerStride)
    {
        const string handleName = "Push handle | Closed arch";
        var stroller = Group("Bebek arabası", parent, Vector3.zero);
        var model = AddAlignedVehicleModel("NeighborhoodModels/BebekArabasi", stroller, new Vector3(.68f, 1.04f, 1.27f),
            handleName, markerAtRear: true, uniform: true);
        var renderers = model.GetComponentsInChildren<Renderer>();
        var handle = System.Array.Find(renderers, part => part.name.StartsWith(handleName, System.StringComparison.Ordinal));
        Vector3 grip = stroller.InverseTransformPoint(handle.bounds.center);
        stroller.localPosition = new Vector3(0f, 0f, .28f - grip.z);

        var prefixes = new[] { "Front L | ", "Front R | ", "Handle end L | ", "Handle end R | " };
        var wheels = new Transform[prefixes.Length];
        degreesPerStride = 0f;
        for (int index = 0; index < prefixes.Length; index++)
        {
            string prefix = prefixes[index];
            var tyre = System.Array.Find(renderers, part =>
                part.name.StartsWith(prefix + "Wheel", System.StringComparison.Ordinal) ||
                part.name.StartsWith(prefix + "Rounded rubber tyre", System.StringComparison.Ordinal));
            if (tyre == null)
                throw new System.InvalidOperationException("Bebek arabası tekeri bulunamadı: " + prefix);
            var wheel = Group("Bebek arabası tekerleği", stroller, stroller.InverseTransformPoint(tyre.bounds.center));
            foreach (Renderer part in renderers)
            {
                if (part.name.StartsWith(prefix, System.StringComparison.Ordinal))
                    part.transform.SetParent(wheel, true);
            }
            wheels[index] = wheel;
            degreesPerStride = Mathf.Rad2Deg / (5.9f * tyre.bounds.extents.y / stroller.lossyScale.y);
        }
        return wheels;
    }

    private static GameObject Part(PrimitiveType type, string name, Transform parent, Vector3 point, Vector3 size, Material material)
    {
        return Primitive(type, name, parent, point, size, material, false);
    }

    private static void Rod(Transform parent, string name, Vector3 from, Vector3 to, float diameter, Material material)
    {
        Vector3 direction = to - from;
        var rod = Part(PrimitiveType.Cylinder, name, parent, (from + to) * .5f,
            new Vector3(diameter, direction.magnitude * .5f, diameter), material);
        rod.transform.localRotation = Quaternion.FromToRotation(Vector3.up, direction);
    }
}
