using System;
using UnityEngine;

public static partial class NeighborhoodWorld
{
    private const float SidewalkInnerEdge = -5.9f;
    private static Transform hospitalRamp;
    private static Vector3 hospitalWorkCenter;
    private static Vector3 courtWorkCenter;
    private static float courtLandingFront;

    private static void AddHospital(Transform parent, Material paving, Material backing)
    {
        var hospital = AddModel(BuildingModels + "Hastane", parent, new Vector3(20f, SidewalkHeight, -18.5f),
            new Vector3(20f, 13f, 17f), 0f);
        hospital.name = "Hastane";
        var bounds = RenderBounds(hospital.GetComponentsInChildren<Renderer>());
        if (TryMeshBounds(hospital, "Entry landing", out var landing))
        {
            var foundation = MeshBounds(hospital, "Plinth");
            var door = MeshBounds(hospital, "Automatic glass door frame");
            AddEntranceBodyColliders(hospital, bounds, foundation, landing, door.max.z + .03f);
            AddSurfaceColliders(hospital, "Entry landing", "Entry step", "canopy post", "Emergency canopy square post",
                "Main entrance canopy", "Emergency canopy roof", "Emergency canopy fascia", "Emergency sliding door");
            MountHospitalSign(hospital, backing);
        }
        else
        {
            var foundation = bounds;
            foundation.max = new Vector3(bounds.max.x, bounds.max.y, bounds.max.z - bounds.size.z * .115f);
            landing = new Bounds(new Vector3(bounds.center.x, SidewalkHeight + .14f, bounds.max.z - .45f),
                new Vector3(3.4f, .28f, .90f));
            AddEntranceBodyColliders(hospital, bounds, foundation, landing, foundation.max.z);
        }
        Buildings.Add(Rect.MinMaxRect(bounds.min.x, bounds.min.z, bounds.max.x, bounds.max.z));
        RegisterFacility(hospital.name, Buildings[^1], SidewalkInnerEdge);

        float apronJoin = landing.max.z - .035f;
        AddRaisedPaving(parent, "Hastane temel zemini", bounds.center.x, bounds.min.z, apronJoin, bounds.size.x + .24f, paving);
        AddRaisedPaving(parent, "Hastane yaya bağlantısı", landing.center.x, apronJoin, SidewalkInnerEdge, 5f, paving);

        hospitalRamp = AddModel(AccessModels + "01-Bina-Giris-Rampasi", parent, Vector3.zero,
            new Vector3(1.78f, 1.42f, 4.84f), 0f);
        var rampLanding = MeshBounds(hospitalRamp, "Top landing");
        var bottom = MeshBounds(hospitalRamp, "Contrast transition strip");
        float rise = landing.max.y - SidewalkHeight;
        hospitalRamp.localScale = new Vector3(1f, rise / (rampLanding.max.y - bottom.max.y), 1f);
        rampLanding = MeshBounds(hospitalRamp, "Top landing");
        // Seat the upper platform slightly into the existing stoop to close the joint.
        hospitalRamp.position += new Vector3(landing.center.x - rampLanding.center.x,
            landing.max.y - rampLanding.max.y, apronJoin - rampLanding.min.z);
        AddSurfaceColliders(hospitalRamp, "Broom finished ramp deck", "Top landing", "Wheel edge curb", "Continuous round handrail");

        var rampBounds = RenderBounds(hospitalRamp.GetComponentsInChildren<Renderer>());
        hospitalWorkCenter = new Vector3(landing.center.x, SidewalkHeight, landing.max.z + .99f);
        ProjectPoints["ramp"] = new Vector3(landing.center.x, SidewalkHeight, rampBounds.max.z + .93f);
    }

    private static void MountHospitalSign(Transform hospital, Material backing)
    {
        if (!TryMeshBounds(hospital, "Main entrance canopy", out var fascia))
            return;
        const string title = "MAHALLE HASTANESİ";
        var position = new Vector3(fascia.center.x, fascia.center.y, fascia.max.z + .008f);
        var board = Group(title, hospital, hospital.InverseTransformPoint(position));
        board.localRotation = Quaternion.Euler(0f, 180f, 0f);
        float width = fascia.size.x - .16f;
        float height = fascia.size.y - .025f;
        Box("Sundurma tabelası", board, Vector3.zero, new Vector3(width, height, .018f), backing);
        AddSignText(board, title, new Vector3(0f, 0f, -.012f), .05f, width - .18f, height - .04f);

        foreach (var renderer in hospital.GetComponentsInChildren<MeshRenderer>())
        {
            if (renderer.name == "Entrance HOSPITAL lettering")
            {
                renderer.enabled = false;
                break;
            }
        }
    }

    private static Bounds AddCourt(Transform parent, Material paving)
    {
        var court = AddModel(BuildingModels + "Mahalle-Ofis", parent, new Vector3(-20f, 0f, -18.5f),
            new Vector3(17.5f, 16f, 16.2f), 0f);
        court.name = "Adliye Sarayı";
        var bounds = RenderBounds(court.GetComponentsInChildren<Renderer>());
        Bounds landing, foundation;
        if (TryMeshBounds(court, "Level lobby landing", out landing))
        {
            foundation = MeshBounds(court, "Concrete foundation");
            var door = MeshBounds(court, "Lobby door frame");
            AddEntranceBodyColliders(court, bounds, foundation, landing, door.max.z + .04f);
            AddSurfaceColliders(court, "Level lobby landing", "Cantilevered entrance canopy");
        }
        else
        {
            foundation = bounds;
            foundation.max = new Vector3(bounds.max.x, bounds.max.y, bounds.max.z - bounds.size.z * .105f);
            landing = new Bounds(new Vector3(bounds.center.x, SidewalkHeight + .12f, bounds.max.z - .40f),
                new Vector3(3.8f, .24f, .80f));
            AddEntranceBodyColliders(court, bounds, foundation, landing, foundation.max.z);
        }
        Buildings.Add(Rect.MinMaxRect(bounds.min.x, bounds.min.z, bounds.max.x, bounds.max.z));
        RegisterFacility(court.name, Buildings[^1], SidewalkInnerEdge);

        courtLandingFront = landing.max.z;
        AddRaisedPaving(parent, "Adliye yaya bağlantısı", landing.center.x, courtLandingFront - .04f, SidewalkInnerEdge, 5.2f, paving);
        ProjectPoints["tactile"] = new Vector3(landing.center.x, SidewalkHeight, -7.2f);
        courtWorkCenter = new Vector3(landing.center.x, SidewalkHeight, courtLandingFront + .99f);

        var lift = AddModel(AccessModels + "08-Dis-Cephe-Asansoru", parent, Vector3.zero, new Vector3(3f, 9f, 2.5f), 90f);
        if (TryMeshBounds(lift, "Landing door transom", out var doorHead))
        {
            var shaft = MeshBounds(lift, "Steel shaft upright");
            lift.position += new Vector3(foundation.min.x - doorHead.max.x + .02f, -shaft.min.y,
                foundation.center.z - doorHead.center.z);
        }
        else
        {
            var liftBounds = RenderBounds(lift.GetComponentsInChildren<Renderer>());
            lift.position += new Vector3(foundation.min.x - liftBounds.max.x + .05f, -liftBounds.min.y,
                foundation.center.z - liftBounds.center.z);
        }
        AddModelCollider(lift, "Donatı çarpışma hacmi", minimumHeight: 0f);
        return bounds;
    }

    private static void BuildCourtTactile(Transform parent)
    {
        const float tileWidth = .33f;
        const float start = SidewalkInnerEdge + .15f;
        float end = courtLandingFront + tileWidth * .5f;
        int tiles = Mathf.Max(2, Mathf.CeilToInt((start - end) / tileWidth) + 1);
        for (int i = 0; i < tiles; i++)
        {
            bool terminal = i == 0 || i == tiles - 1;
            string model = terminal ? "06-Noktali-Uyari-Karosu" : "05-Yon-Cizgili-Karo";
            float z = Mathf.Lerp(start, end, (float)i / (tiles - 1));
            AddModel(AccessModels + model, parent,
                new Vector3(0f, -.022f, z - parent.position.z), new Vector3(tileWidth, .04f, tileWidth), 0f);
        }
    }

    private static void AddRaisedPaving(Transform parent, string name, float x, float fromZ, float toZ, float width, Material paving)
    {
        float z = (fromZ + toZ) * .5f;
        float depth = toZ - fromZ;
        Box(name + " tabanı", parent, new Vector3(x, SidewalkHeight * .5f, z), new Vector3(width, SidewalkHeight, depth), paving, true);
        GroundPanel(name, parent, x, z, width, depth, SidewalkHeight + .003f, paving, 1.18f);
    }

    private static void AddEntranceBodyColliders(Transform building, Bounds envelope, Bounds foundation, Bounds landing, float doorZ)
    {
        float left = foundation.min.x - .10f;
        float right = foundation.max.x + .10f;
        float facadeZ = foundation.max.z + .10f;
        float bottom = envelope.min.y - .03f;
        Vector3 min = new(left, bottom, envelope.min.z);
        Vector3 max = new(right, envelope.max.y, doorZ);
        AddWorldBox("Bina çarpışma hacmi", building, min, max);

        min.z = doorZ;
        max.z = facadeZ;
        max.x = landing.min.x;
        AddWorldBox("Sol cephe çarpışması", building, min, max);

        min.x = landing.max.x;
        max.x = right;
        AddWorldBox("Sağ cephe çarpışması", building, min, max);
    }

    private static void AddWorldBox(string name, Transform parent, Vector3 min, Vector3 max)
    {
        var size = max - min;
        if (size.x > 0f && size.y > 0f && size.z > 0f)
            Box(name, parent, parent.InverseTransformPoint((min + max) * .5f), size, null, true);
    }

    private static bool TryMeshBounds(Transform model, string part, out Bounds bounds)
    {
        foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
        {
            if (renderer.name == part)
            {
                bounds = renderer.bounds;
                return true;
            }
        }
        bounds = default;
        return false;
    }

    private static Bounds MeshBounds(Transform model, string part)
    {
        if (TryMeshBounds(model, part, out var bounds))
            return bounds;
        throw new InvalidOperationException($"{model.name} modelinde '{part}' geometrisi bulunamadı.");
    }
}
