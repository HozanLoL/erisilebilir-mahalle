using System;
using UnityEngine;
using static NeighborhoodWorld;

internal sealed partial class NeighborhoodResidents
{
    private static readonly Vector3 GuideDogOffset = new(-.44f, 0f, .58f);

    private sealed class WhiteCaneRig
    {
        public Transform Root;
        public Transform Shaft;
        public Transform Tip;

        public void Aim(Transform residentRoot, Transform rightPalm, float phase, float walkBlend, float scale)
        {
            if (Root == null || rightPalm == null)
                return;

            float sweep = Mathf.Sin(phase) * walkBlend;
            Vector3 start = rightPalm.position;
            Vector3 tipLocal = new Vector3((.19f + sweep * .30f) * scale, .032f * scale, (.96f - Mathf.Abs(sweep) * .05f) * scale);
            Vector3 end = residentRoot.TransformPoint(tipLocal);
            Vector3 delta = end - start;
            float length = Mathf.Max(.35f * scale, delta.magnitude);

            Root.position = start;
            Root.rotation = Quaternion.LookRotation(delta / length, residentRoot.up);
            if (Shaft != null)
                Shaft.localScale = new Vector3(1f, 1f, length);
            if (Tip != null)
                Tip.localPosition = new Vector3(0f, 0f, length);
        }
    }

    private sealed class GuideDogRig
    {
        public Transform Root;
        public Transform Body;
        public Transform Head;
        public Transform Tail;
        public Transform HandleGrip;
        public readonly Transform[] Legs = new Transform[4];
        public float BaseBodyY;
        public float BaseHeadPitch;
        public float BaseTailPitch = 26f;
        public Vector3 HandleLocalInResident;

        public void Animate(Transform residentRoot, float phase, float walkBlend, float time)
        {
            if (Root == null)
                return;

            float gait = phase * 1.45f;
            float stride = 26f * walkBlend;
            float bounce = Mathf.Abs(Mathf.Sin(gait)) * .018f * walkBlend;
            Body.localPosition = new Vector3(0f, BaseBodyY + bounce, 0f);
            Body.localRotation = Quaternion.Euler(Mathf.Sin(gait * 2f) * 1.6f * walkBlend, 0f,
                Mathf.Sin(gait) * 2.1f * walkBlend);

            float headPitch = BaseHeadPitch + Mathf.Sin(gait * 2f) * 3.2f * walkBlend;
            float headYaw = Mathf.Sin(time * 1.3f) * (walkBlend > .1f ? 4.5f : 11f);
            Head.localRotation = Quaternion.Euler(headPitch, headYaw, 0f);

            float wagSpeed = walkBlend > .1f ? 6.2f : 4.2f;
            float wagAmp = walkBlend > .1f ? 19f : 13f;
            Tail.localRotation = Quaternion.Euler(BaseTailPitch + walkBlend * 6f, Mathf.Sin(time * wagSpeed) * wagAmp, 0f);

            // Diagonal quadruped gait: front-left with back-right, front-right with back-left.
            float[] offsets = { 0f, Mathf.PI, Mathf.PI, 0f };
            for (int i = 0; i < Legs.Length; i++)
            {
                if (Legs[i] != null)
                    Legs[i].localRotation = Quaternion.Euler(Mathf.Sin(gait + offsets[i]) * stride, 0f, 0f);
            }

            if (HandleGrip != null)
                HandleLocalInResident = residentRoot.InverseTransformPoint(HandleGrip.position);
        }
    }

    private sealed class ForearmCrutchesRig
    {
        public readonly Transform[] Roots = new Transform[2];
        public readonly Transform[] Shafts = new Transform[2];
        public readonly Transform[] Tips = new Transform[2];

        public void Aim(Transform residentRoot, Transform[] palms, float phase, float walkBlend, float scale)
        {
            for (int i = 0; i < 2; i++)
            {
                if (Roots[i] == null || palms[i] == null)
                    continue;

                float side = i == 0 ? -1f : 1f;
                float swing = Mathf.Sin(phase + (i == 0 ? Mathf.PI : 0f)) * walkBlend;
                Vector3 gripWorld = palms[i].position;
                Vector3 tipLocal = new Vector3(side * .31f * scale, .016f * scale, (.14f + swing * .16f) * scale);
                Vector3 tipWorld = residentRoot.TransformPoint(tipLocal);
                Vector3 down = tipWorld - gripWorld;
                float length = Mathf.Max(.45f * scale, down.magnitude);

                Roots[i].position = gripWorld;
                Roots[i].rotation = Quaternion.LookRotation(down / length, residentRoot.forward);
                if (Shafts[i] != null)
                    Shafts[i].localScale = new Vector3(1f, 1f, length);
                if (Tips[i] != null)
                    Tips[i].localPosition = new Vector3(0f, 0f, length);
            }
        }
    }

    private static bool IsAccessibilityRole(ResidentRole role) => role is
        ResidentRole.MobilityAidUser or
        ResidentRole.WhiteCaneUser or
        ResidentRole.GuideDogUser or
        ResidentRole.DeafCitizen or
        ResidentRole.SensorySensitive or
        ResidentRole.ForearmCrutchUser;

    private void BuildAccessibilityCitizens()
    {
        var park = GeneratedLayout?.Park ?? default;
        var plaza = GeneratedLayout?.Plaza ?? default;
        bool generated = GeneratedLayout != null;

        // 1. Beyaz baston kullanan görme engelli vatandaşlar (Mert & İlknur)
        AddResident("Mert", ResidentRole.WhiteCaneUser, "Adam3", 1f, .92f, 1.05f, false,
            generated
                ? new Vector2[]
                {
                    new(plaza.xMin + 3.2f, plaza.yMin + 1.15f),
                    new(plaza.center.x, plaza.yMin + 1.15f),
                    new(plaza.xMax - 3.6f, plaza.yMin + 1.15f)
                }
                : new Vector2[]
                {
                    new(-10.0f, -4.55f), new(-6.2f, -4.55f),
                    new(-4.55f, -6.4f), new(-4.55f, -15.5f)
                });

        AddResident("İlknur", ResidentRole.WhiteCaneUser, "Woman2", .97f, .88f, 1.02f, false,
            generated
                ? new Vector2[]
                {
                    new(park.xMin + 4.5f, park.yMin + 3.4f),
                    new(park.center.x, park.yMin + 3.4f),
                    new(park.xMax - 5.2f, park.yMin + 3.4f)
                }
                : new Vector2[]
                {
                    new(4.50f, 8.5f), new(4.50f, 18.5f), new(4.50f, 29.0f)
                });

        // 2. Rehber köpekli görme engelli vatandaşlar (Tuna & Zehra)
        var tuna = AddResident("Tuna", ResidentRole.GuideDogUser, "Adam1", 1.01f, 1.02f, 1.08f, false,
            generated
                ? new Vector2[]
                {
                    new(plaza.xMin + 4.0f, Mathf.Lerp(plaza.yMin, plaza.yMax, .38f)),
                    new(plaza.center.x, Mathf.Lerp(plaza.yMin, plaza.yMax, .38f)),
                    new(plaza.xMax - 4.0f, Mathf.Lerp(plaza.yMin, plaza.yMax, .38f))
                }
                : new Vector2[]
                {
                    new(16.4f, 4.60f), new(22.8f, 4.60f), new(28.8f, 4.60f)
                });
        tuna.Visual.GuideDog = BuildGuideDog(tuna.Visual.Body, goldenCoat: true);

        var zehra = AddResident("Zehra", ResidentRole.GuideDogUser, "Woman1", .98f, .98f, 1.05f, false,
            generated
                ? new Vector2[]
                {
                    new(park.xMin + 4.5f, park.yMin + 6.0f),
                    new(park.center.x, park.yMin + 6.0f),
                    new(park.xMax - 5.0f, park.yMin + 6.0f)
                }
                : new Vector2[]
                {
                    new(-4.60f, 8.8f), new(-4.60f, 18.5f), new(-4.60f, 28.8f)
                });
        zehra.Visual.GuideDog = BuildGuideDog(zehra.Visual.Body, goldenCoat: false);

        // 3. Sağır / işitme engelli vatandaşlar (Leyla & Ozan — koklear implant + işaret dili)
        AddResident("Leyla", ResidentRole.DeafCitizen, "Woman2", .98f, 1.08f, 1.06f, false,
            generated
                ? new Vector2[]
                {
                    new(plaza.xMin + 3.8f, Mathf.Lerp(plaza.yMin, plaza.yMax, .64f)),
                    new(plaza.center.x, Mathf.Lerp(plaza.yMin, plaza.yMax, .64f)),
                    new(plaza.xMax - 4.2f, Mathf.Lerp(plaza.yMin, plaza.yMax, .64f))
                }
                : new Vector2[]
                {
                    new(4.55f, -8.5f), new(4.55f, -19.5f), new(4.55f, -30.5f)
                });

        AddResident("Ozan", ResidentRole.DeafCitizen, "Adam4", 1f, 1.04f, 1.02f, false,
            generated
                ? new Vector2[]
                {
                    new(plaza.xMax - 4.0f, plaza.yMax - 2.2f),
                    new(plaza.center.x, plaza.yMax - 2.2f),
                    new(plaza.xMin + 4.5f, plaza.yMax - 2.2f)
                }
                : new Vector2[]
                {
                    new(11.8f, -30.6f), new(16.8f, -30.6f), new(21.4f, -30.6f)
                });

        AddResident("Melih", ResidentRole.DeafCitizen, "Adam2", 1.01f, 1.00f, 1.04f, false,
            generated
                ? new Vector2[]
                {
                    new(plaza.xMin + 4.2f, plaza.yMax - 3.6f),
                    new(plaza.center.x, plaza.yMax - 3.6f),
                    new(plaza.xMax - 4.4f, plaza.yMax - 3.6f)
                }
                : new Vector2[]
                {
                    new(-18.5f, 4.55f), new(-13.0f, 4.55f), new(-7.5f, 4.55f)
                });

        // 4. Duyusal hassasiyetli / otizmli vatandaş (Kaan — gürültü önleyici kulaklık)
        var kaan = AddResident("Kaan", ResidentRole.SensorySensitive, "Adam3", .96f, .90f, .88f, false,
            generated
                ? new Vector2[]
                {
                    new(park.xMin + 5.5f, park.yMax - 2.4f),
                    new(park.center.x, park.yMax - 2.4f),
                    new(park.xMax - 5.5f, park.yMax - 2.4f)
                }
                : new Vector2[]
                {
                    new(-14.5f, 35.0f), new(-11.2f, 35.0f), new(-8.4f, 35.0f)
                });
        kaan.MayRest = true;

        // 5. Önkol koltuk değneği kullanan vatandaş (Sena)
        var sena = AddResident("Sena", ResidentRole.ForearmCrutchUser, "Woman1", .98f, .76f, .96f, false,
            generated
                ? new Vector2[]
                {
                    new(plaza.xMin + 5.0f, plaza.yMin + 2.9f),
                    new(plaza.center.x + 2.5f, plaza.yMin + 2.9f)
                }
                : new Vector2[]
                {
                    new(15.2f, -4.55f), new(18.0f, -4.55f), new(20.2f, -4.55f)
                });
        sena.MayRest = true;
    }

    private static void AttachAccessibilityGear(Transform root, ResidentRole role, Transform model, Appearance pose, float scale)
    {
        if (role == ResidentRole.WhiteCaneUser)
        {
            AttachHeadGear(root, model, pose.ModelHead, role, scale);
            pose.WhiteCane = BuildWhiteCane(root, scale);
        }
        else if (role == ResidentRole.GuideDogUser)
        {
            AttachHeadGear(root, model, pose.ModelHead, role, scale);
        }
        else if (role is ResidentRole.DeafCitizen or ResidentRole.SensorySensitive)
        {
            AttachHeadGear(root, model, pose.ModelHead, role, scale);
        }
        else if (role == ResidentRole.ForearmCrutchUser)
        {
            pose.Crutches = BuildForearmCrutches(root, scale);
        }
    }

    private static void AttachHeadGear(Transform root, Transform model, Transform modelHead, ResidentRole role, float scale)
    {
        if (modelHead == null)
            return;

        Transform headEnd = null;
        Renderer eyesRenderer = null;
        Renderer hairRenderer = null;
        foreach (Transform child in model.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == "Head_end")
                headEnd = child;
            if (child.TryGetComponent<Renderer>(out var r))
            {
                if (child.name == "Eyes")
                    eyesRenderer = r;
                else if (child.name is "Hair" or "HairBase")
                    hairRenderer = r;
            }
        }

        Vector3 headBase = root.InverseTransformPoint(modelHead.position);
        Vector3 headTop = headEnd != null
            ? root.InverseTransformPoint(headEnd.position)
            : headBase + Vector3.up * (.24f * scale);
        float headHeight = Mathf.Max(.18f * scale, headTop.y - headBase.y);

        Vector3 eyeLocal;
        float eyeFrontZ;
        float eyeHalfSpan;
        if (eyesRenderer != null)
        {
            Bounds eb = LocalBounds(root, eyesRenderer.bounds);
            eyeLocal = eb.center;
            eyeFrontZ = eb.max.z;
            eyeHalfSpan = Mathf.Clamp(eb.extents.x, .035f * scale, .072f * scale);
        }
        else
        {
            eyeLocal = new Vector3(0f, Mathf.Lerp(headBase.y, headTop.y, .52f), .075f * scale);
            eyeFrontZ = eyeLocal.z + .018f * scale;
            eyeHalfSpan = .048f * scale;
        }

        float earHalfWidth = Mathf.Max(eyeHalfSpan * 1.95f, .092f * scale);
        float earY = eyeLocal.y - .015f * scale;
        float crownY = hairRenderer != null
            ? Mathf.Max(headTop.y, LocalBounds(root, hairRenderer.bounds).max.y)
            : headTop.y;

        // Build in character root-aligned space first, then parent to ModelHead so orientation stays clean.
        var mount = Group("Baş aksesuarı", root, new Vector3(0f, eyeLocal.y, 0f));
        float s = scale;

        if (role is ResidentRole.WhiteCaneUser or ResidentRole.GuideDogUser)
        {
            var frame = Surface("Gözlük çerçevesi", new Color32(28, 32, 38, 255));
            var lens = Surface("Koyu güneş gözlüğü camı", new Color32(16, 20, 26, 255));
            float zLens = eyeFrontZ + .014f * s;
            float lensW = Mathf.Max(.044f * s, eyeHalfSpan * .92f);
            float lensH = .034f * s;
            float lensX = Mathf.Max(.029f * s, eyeHalfSpan * .62f);

            for (int side = -1; side <= 1; side += 2)
            {
                Part(PrimitiveType.Cube, "Gözlük camı", mount, new Vector3(side * lensX, 0f, zLens),
                    new Vector3(lensW, lensH, .009f * s), lens);
                Part(PrimitiveType.Cube, "Gözlük çerçeve üstü", mount, new Vector3(side * lensX, lensH * .5f, zLens),
                    new Vector3(lensW + .008f * s, .006f * s, .012f * s), frame);
                // Temple arm wrapping smoothly back along the side of the head.
                Rod(mount, "Gözlük sapı",
                    new Vector3(side * (lensX + lensW * .48f), .004f * s, zLens - .002f * s),
                    new Vector3(side * (earHalfWidth + .004f * s), -.004f * s, -.022f * s),
                    .007f * s, frame);
            }
            Part(PrimitiveType.Cube, "Gözlük köprüsü", mount, new Vector3(0f, .005f * s, zLens),
                new Vector3(lensX * 2f - lensW + .012f * s, .008f * s, .009f * s), frame);
        }
        else if (role == ResidentRole.DeafCitizen)
        {
            float relEarY = earY - eyeLocal.y;
            float aidScale = 1.65f * s;
            var rightAid = RuntimeCustomMeshLoader.InstantiateEmb("Isitme_Sag.emb", "Sağ İşitme Cihazı", mount, castShadows: false);
            var leftAid = RuntimeCustomMeshLoader.InstantiateEmb("Isitme_Sol.emb", "Sol İşitme Cihazı", mount, castShadows: false);
            if (rightAid != null && leftAid != null)
            {
                rightAid.transform.localPosition = new Vector3(earHalfWidth + .004f * s, relEarY - .002f * s, -.004f * s);
                rightAid.transform.localRotation = Quaternion.identity;
                rightAid.transform.localScale = Vector3.one * aidScale;

                leftAid.transform.localPosition = new Vector3(-(earHalfWidth + .004f * s), relEarY - .002f * s, -.004f * s);
                leftAid.transform.localRotation = Quaternion.identity;
                leftAid.transform.localScale = Vector3.one * aidScale;
            }
            else
            {
                var processor = Surface("Koklear implant işlemcisi", new Color32(43, 134, 146, 255));
                var coil = Surface("Koklear implant bobini", new Color32(34, 46, 54, 255));
                var accent = Surface("İmplant gösterge halkası", new Color32(233, 196, 106, 255));

                for (int side = -1; side <= 1; side += 2)
                {
                    float xEar = side * (earHalfWidth + .007f * s);
                    Part(PrimitiveType.Capsule, "Kulak arkası işlemci", mount,
                        new Vector3(xEar, relEarY + .006f * s, -.024f * s),
                        new Vector3(.013f * s, .022f * s, .018f * s), processor);
                    Vector3 coilPos = new(side * (earHalfWidth + .002f * s), relEarY + .056f * s, -.052f * s);
                    Rod(mount, "İmplant kablosu",
                        new Vector3(xEar, relEarY + .022f * s, -.026f * s),
                        coilPos, .0045f * s, coil);
                    var disc = Part(PrimitiveType.Cylinder, "Manyetik bobin", mount, coilPos,
                        new Vector3(.032f * s, .005f * s, .032f * s), coil);
                    disc.transform.localRotation = Quaternion.Euler(0f, 0f, side * 82f);
                    var ring = Part(PrimitiveType.Cylinder, "Bobin halkası", mount,
                        coilPos + new Vector3(side * .0035f * s, 0f, 0f),
                        new Vector3(.020f * s, .003f * s, .020f * s), accent);
                    ring.transform.localRotation = Quaternion.Euler(0f, 0f, side * 82f);
                }
            }
        }
        else if (role == ResidentRole.SensorySensitive)
        {
            var shell = Surface("Gürültü önleyici kulaklık gövdesi", new Color32(72, 166, 152, 255));
            var cushion = Surface("Kulaklık yastığı", new Color32(36, 42, 48, 255));
            var band = Surface("Kulaklık kafa bandı", new Color32(46, 56, 62, 255));
            float relEarY = earY - eyeLocal.y;
            float relCrownY = (crownY - eyeLocal.y) + .024f * s;
            float cupX = earHalfWidth + .014f * s;
            float cupZ = -.008f * s;

            for (int side = -1; side <= 1; side += 2)
            {
                var pad = Part(PrimitiveType.Cylinder, "Kulaklık yastığı", mount,
                    new Vector3(side * (cupX - .009f * s), relEarY, cupZ),
                    new Vector3(.064f * s, .012f * s, .072f * s), cushion);
                pad.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

                var cup = Part(PrimitiveType.Cylinder, "Kulaklık kapağı", mount,
                    new Vector3(side * (cupX + .005f * s), relEarY, cupZ),
                    new Vector3(.058f * s, .014f * s, .064f * s), shell);
                cup.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }

            // Smooth 6-segment headband arcing cleanly over the crown of the head.
            const int segments = 6;
            Vector3 previous = default;
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                float angle = Mathf.Lerp(Mathf.PI, 0f, t);
                Vector3 current = new(Mathf.Cos(angle) * (cupX + .004f * s),
                    relEarY + Mathf.Sin(angle) * (relCrownY - relEarY), cupZ);
                if (i > 0)
                    Rod(mount, "Kulaklık bandı", previous, current, .018f * s, band);
                previous = current;
            }
        }

        mount.SetParent(modelHead, true);
    }

    private static WhiteCaneRig BuildWhiteCane(Transform parent, float scale)
    {
        var root = Group("Beyaz baston", parent, Vector3.zero);
        var shaftGroup = Group("Baston şaftı", root, Vector3.zero);
        var emh = RuntimeCustomMeshLoader.InstantiateEmh("BeyazBaston", "Beyaz baston modeli", shaftGroup);
        if (emh != null)
        {
            emh.transform.localPosition = new Vector3(0f, 0f, 1f);
            emh.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            emh.transform.localScale = new Vector3(scale, 1f / 1.19f, scale);
            return new WhiteCaneRig { Root = root, Shaft = shaftGroup, Tip = null };
        }

        var grip = Surface("Beyaz baston tutamağı", new Color32(34, 39, 45, 255));
        var shaftMat = Surface("Beyaz baston gövdesi", new Color32(246, 248, 250, 255));
        var redBand = Surface("Beyaz baston kırmızı şeridi", new Color32(214, 54, 48, 255));
        float d = .018f * scale;

        // Unit-length (1m along +Z) segments scaled dynamically to exact hand-to-ground distance.
        Rod(shaftGroup, "Tutamak", new Vector3(0f, 0f, -.03f), new Vector3(0f, 0f, .16f), d * 1.45f, grip);
        Rod(shaftGroup, "Beyaz gövde", new Vector3(0f, 0f, .16f), new Vector3(0f, 0f, .79f), d, shaftMat);
        Rod(shaftGroup, "Kırmızı uyarı bandı", new Vector3(0f, 0f, .79f), new Vector3(0f, 0f, .96f), d * 1.06f, redBand);

        var tip = Part(PrimitiveType.Sphere, "Yuvarlak baston ucu", root, Vector3.forward,
            Vector3.one * (.038f * scale), shaftMat).transform;

        return new WhiteCaneRig { Root = root, Shaft = shaftGroup, Tip = tip };
    }

    private static GuideDogRig BuildGuideDog(Transform parent, bool goldenCoat)
    {
        var dogRoot = Group("Rehber köpek", parent, GuideDogOffset);
        var emhBody = Group("Köpek gövdesi", dogRoot, Vector3.zero);
        var emhDog = RuntimeCustomMeshLoader.InstantiateEmh("RehberKopek", "Rehber köpek modeli", emhBody);
        if (emhDog != null)
        {
            if (!goldenCoat)
            {
                var tint = new MaterialPropertyBlock();
                tint.SetColor("_BaseColor", new Color(.68f, .62f, .56f));
                foreach (var r in emhDog.GetComponentsInChildren<Renderer>(true))
                    r.SetPropertyBlock(tint);
            }
            Transform headPivot = null, tailPivotEmh = null, fl = null, fr = null, rl = null, rr = null;
            foreach (Transform t in emhDog.GetComponentsInChildren<Transform>(true))
            {
                switch (t.name)
                {
                    case "Head": headPivot = t; break;
                    case "Tail": tailPivotEmh = t; break;
                    case "Front_L": fl = t; break;
                    case "Front_R": fr = t; break;
                    case "Rear_L": rl = t; break;
                    case "Rear_R": rr = t; break;
                }
            }
            Vector3 gripOffset = new(0f, .84f, -.18f);
            var grip = Group("Koşum el hedefi", emhBody, gripOffset);
            var emhRig = new GuideDogRig
            {
                Root = dogRoot,
                Body = emhBody,
                Head = headPivot ?? emhBody,
                Tail = tailPivotEmh ?? emhBody,
                HandleGrip = grip,
                BaseBodyY = 0f,
                BaseHeadPitch = 0f,
                BaseTailPitch = 4f,
                HandleLocalInResident = GuideDogOffset + gripOffset
            };
            emhRig.Legs[0] = fl;
            emhRig.Legs[1] = fr;
            emhRig.Legs[2] = rl;
            emhRig.Legs[3] = rr;
            return emhRig;
        }

        var coat = Surface(goldenCoat ? "Altın rehber köpek tüyü" : "Koyu rehber köpek tüyü",
            goldenCoat ? new Color32(208, 165, 98, 255) : new Color32(68, 52, 43, 255));
        var earCoat = Surface(goldenCoat ? "Altın köpek kulağı" : "Koyu köpek kulağı",
            goldenCoat ? new Color32(178, 134, 72, 255) : new Color32(49, 37, 31, 255));
        var noseMat = Surface("Köpek burnu", new Color32(28, 25, 24, 255));
        var vestMat = Surface("Rehber köpek yeleği", new Color32(242, 244, 246, 255));
        var stripeMat = Surface("Rehber köpek reflektör şeridi",
            goldenCoat ? new Color32(236, 132, 42, 255) : new Color32(235, 198, 54, 255));
        var handleMat = Surface("Rehber koşum kolu", new Color32(236, 240, 244, 255));
        var gripMat = Surface("Rehber koşum tutamağı", new Color32(36, 44, 52, 255));

        var body = Group("Köpek gövdesi", dogRoot, new Vector3(0f, .44f, 0f));

        // Stylized retriever torso & chest
        var torso = Part(PrimitiveType.Capsule, "Gövde", body, new Vector3(0f, 0f, -.02f),
            new Vector3(.23f, .28f, .24f), coat);
        torso.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Part(PrimitiveType.Sphere, "Göğüs", body, new Vector3(0f, .01f, .19f), new Vector3(.23f, .23f, .22f), coat);
        Part(PrimitiveType.Sphere, "Kalça", body, new Vector3(0f, -.01f, -.22f), new Vector3(.22f, .22f, .21f), coat);

        // Neck & expressive head
        var neck = Part(PrimitiveType.Cylinder, "Boyun", body, new Vector3(0f, .11f, .24f),
            new Vector3(.13f, .10f, .13f), coat);
        neck.transform.localRotation = Quaternion.Euler(28f, 0f, 0f);

        var head = Group("Köpek başı", body, new Vector3(0f, .20f, .29f));
        Part(PrimitiveType.Sphere, "Kafa", head, new Vector3(0f, .02f, .03f), new Vector3(.17f, .165f, .19f), coat);
        Part(PrimitiveType.Capsule, "Burun köprüsü", head, new Vector3(0f, -.015f, .135f),
            new Vector3(.088f, .078f, .085f), coat).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Part(PrimitiveType.Sphere, "Burun ucu", head, new Vector3(0f, -.005f, .195f), Vector3.one * .042f, noseMat);
        for (int side = -1; side <= 1; side += 2)
        {
            Part(PrimitiveType.Sphere, "Göz", head, new Vector3(side * .048f, .036f, .105f),
                Vector3.one * .022f, noseMat);
            var ear = Part(PrimitiveType.Capsule, "Kulak", head, new Vector3(side * .088f, -.005f, .015f),
                new Vector3(.042f, .072f, .076f), earCoat);
            ear.transform.localRotation = Quaternion.Euler(8f, 0f, side * -18f);
        }

        // Wagging tail
        var tailPivot = Group("Kuyruk kökü", body, new Vector3(0f, .04f, -.30f));
        Rod(tailPivot, "Kuyruk", Vector3.zero, new Vector3(0f, .04f, -.24f), .046f, coat);
        Part(PrimitiveType.Sphere, "Kuyruk ucu", tailPivot, new Vector3(0f, .04f, -.24f), Vector3.one * .048f, coat);

        // High-visibility guide harness & reflective saddle vest
        Part(PrimitiveType.Cube, "Rehber yeleği", body, new Vector3(0f, .025f, .05f),
            new Vector3(.245f, .205f, .24f), vestMat);
        Part(PrimitiveType.Cube, "Yelek reflektör şeridi", body, new Vector3(0f, .025f, .05f),
            new Vector3(.254f, .052f, .248f), stripeMat);
        var chestStrap = Part(PrimitiveType.Cube, "Göğüs kayışı", body, new Vector3(0f, .015f, .225f),
            new Vector3(.235f, .052f, .08f), stripeMat);
        chestStrap.transform.localRotation = Quaternion.Euler(22f, 0f, 0f);

        // Rigid U-shaped guide handle rising back-right toward the handler's left hand.
        Vector3 leftAnchor = new(-.085f, .125f, .08f);
        Vector3 rightAnchor = new(.085f, .125f, .08f);
        Vector3 gripCenter = new(.165f, .44f, -.34f);
        Vector3 gripLeft = gripCenter + new Vector3(-.055f, 0f, .015f);
        Vector3 gripRight = gripCenter + new Vector3(.055f, 0f, -.015f);
        Rod(body, "Sol koşum kolu", leftAnchor, gripLeft, .016f, handleMat);
        Rod(body, "Sağ koşum kolu", rightAnchor, gripRight, .016f, handleMat);
        Rod(body, "Koşum tutma sapı", gripLeft, gripRight, .026f, gripMat);
        var handleGrip = Group("Koşum el hedefi", body, gripCenter);

        // 4 articulated legs
        var rig = new GuideDogRig
        {
            Root = dogRoot,
            Body = body,
            Head = head,
            Tail = tailPivot,
            HandleGrip = handleGrip,
            BaseBodyY = .44f,
            BaseHeadPitch = 4f,
            HandleLocalInResident = GuideDogOffset + new Vector3(0f, .44f, 0f) + gripCenter
        };

        var legMounts = new[]
        {
            new Vector3(-.078f, -.04f, .17f),  // Front-Left
            new Vector3(.078f, -.04f, .17f),   // Front-Right
            new Vector3(-.078f, -.04f, -.20f), // Back-Left
            new Vector3(.078f, -.04f, -.20f)   // Back-Right
        };
        for (int i = 0; i < 4; i++)
        {
            var legPivot = Group("Köpek bacağı", body, legMounts[i]);
            Rod(legPivot, "Bacak", Vector3.zero, new Vector3(0f, -.38f, 0f), .058f, coat);
            Part(PrimitiveType.Sphere, "Pati", legPivot, new Vector3(0f, -.385f, .022f),
                new Vector3(.064f, .042f, .084f), earCoat);
            rig.Legs[i] = legPivot;
        }

        return rig;
    }

    private static ForearmCrutchesRig BuildForearmCrutches(Transform parent, float scale)
    {
        var aluminum = Surface("Koltuk değneği gövdesi", new Color32(182, 192, 198, 255));
        var cuffMat = Surface("Önkol kelepçesi", new Color32(43, 134, 146, 255));
        var rubber = Surface("Koltuk değneği ucu", new Color32(34, 39, 44, 255));

        var rig = new ForearmCrutchesRig();
        float d = .021f * scale;
        bool hasEmh = RuntimeCustomMeshLoader.HasEmh("OnkolDegnegi");
        for (int i = 0; i < 2; i++)
        {
            var root = Group(i == 0 ? "Sol koltuk değneği" : "Sağ koltuk değneği", parent, Vector3.zero);
            var shaft = Group("Değnek gövdesi", root, Vector3.zero);
            if (hasEmh)
            {
                var crutchModel = RuntimeCustomMeshLoader.InstantiateEmh("OnkolDegnegi", "Önkol değneği modeli", shaft);
                if (crutchModel != null)
                {
                    crutchModel.transform.localPosition = new Vector3(0f, 0f, 1f);
                    crutchModel.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                    crutchModel.transform.localScale = new Vector3(scale, 1f / .81f, scale);
                    rig.Roots[i] = root;
                    rig.Shafts[i] = shaft;
                    rig.Tips[i] = null;
                    continue;
                }
            }

            Rod(shaft, "Alt boru", Vector3.zero, Vector3.forward, d, aluminum);

            // Forearm extension & cuff extending upward (-Z in aim space) behind the hand grip.
            Rod(root, "Üst kol desteği", Vector3.zero, new Vector3(0f, -.045f * scale, -.24f * scale), d * 1.05f, aluminum);
            Part(PrimitiveType.Capsule, "Önkol kelepçesi", root, new Vector3(0f, -.055f * scale, -.24f * scale),
                new Vector3(.086f * scale, .036f * scale, .046f * scale), cuffMat);
            Rod(root, "El tutamağı", new Vector3(0f, -.01f * scale, -.01f * scale),
                new Vector3(0f, .095f * scale, .01f * scale), d * 1.25f, rubber);

            var tip = Part(PrimitiveType.Cylinder, "Kauçuk uç", root, Vector3.forward,
                new Vector3(.038f * scale, .018f * scale, .038f * scale), rubber).transform;
            tip.localRotation = Quaternion.Euler(90f, 0f, 0f);

            rig.Roots[i] = root;
            rig.Shafts[i] = shaft;
            rig.Tips[i] = tip;
        }

        return rig;
    }

    private static void PoseSigning(Appearance visual, float time)
    {
        visual.Spine.localPosition = new Vector3(0f, .85f, 0f);
        visual.Spine.localRotation = Quaternion.Euler(2f, Mathf.Sin(time * 1.7f) * 3.5f, 0f);
        visual.Head.localRotation = Quaternion.Euler(Mathf.Sin(time * 2.1f) * 4f, Mathf.Sin(time * 1.3f) * 8f,
            Mathf.Sin(time * 1.9f) * 3f);

        // Smooth alternating two-hand sign language gestures at chest height.
        float leftWave = Mathf.Sin(time * 3.4f);
        float rightWave = Mathf.Sin(time * 3.4f + 1.35f);
        visual.Shoulders[0].localRotation = Quaternion.Euler(-48f + leftWave * 14f, 18f + rightWave * 10f, 16f);
        visual.Elbows[0].localRotation = Quaternion.Euler(-74f + rightWave * 18f, 0f, 0f);
        visual.Shoulders[1].localRotation = Quaternion.Euler(-52f + rightWave * 16f, -18f + leftWave * 10f, -16f);
        visual.Elbows[1].localRotation = Quaternion.Euler(-78f + leftWave * 18f, 0f, 0f);
    }

    private static void UpdateAccessibilityRig(Resident person, float time)
    {
        var visual = person.Visual;
        if (person.Role == ResidentRole.WhiteCaneUser)
        {
            visual.ApplyPose(arms: true, legs: false);
            visual.WhiteCane?.Aim(person.Body.transform, visual.ArmBones[3].Tip, person.Phase, person.WalkBlend, person.Scale);
            visual.ApplyHeadPose();
        }
        else if (person.Role == ResidentRole.GuideDogUser)
        {
            if (visual.GuideDog != null)
            {
                visual.GuideDog.Animate(person.Body.transform, person.Phase, person.WalkBlend, time);
                SetHand(person, 0, visual.GuideDog.HandleLocalInResident);
            }
            visual.ApplyHeadPose();
        }
        else if (person.Role == ResidentRole.DeafCitizen)
        {
            if (visual.Signing)
                visual.ApplyPose(arms: true, legs: false);
            visual.ApplyHeadPose();
        }
        else if (person.Role == ResidentRole.SensorySensitive)
        {
            visual.ApplyHeadPose();
        }
        else if (person.Role == ResidentRole.ForearmCrutchUser)
        {
            visual.ApplyPose(arms: true, legs: false);
            visual.Crutches?.Aim(person.Body.transform,
                new[] { visual.ArmBones[1].Tip, visual.ArmBones[3].Tip },
                person.Phase, person.WalkBlend, person.Scale);
        }
    }

    private static Bounds LocalBounds(Transform root, Bounds worldBounds)
    {
        Vector3 min = worldBounds.min;
        Vector3 max = worldBounds.max;
        Bounds local = new(root.InverseTransformPoint(min), Vector3.zero);
        for (int ix = 0; ix < 2; ix++)
        for (int iy = 0; iy < 2; iy++)
        for (int iz = 0; iz < 2; iz++)
        {
            Vector3 corner = new(ix == 0 ? min.x : max.x, iy == 0 ? min.y : max.y, iz == 0 ? min.z : max.z);
            local.Encapsulate(root.InverseTransformPoint(corner));
        }
        return local;
    }
}
