using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static NeighborhoodWorld;

internal sealed class NeighborhoodVehicleModel
{
    internal enum Kind { Sedan, Hatchback, Taxi, Pickup, DeliveryVan, Minibus }

    internal sealed class SharedParts
    {
        public readonly Mesh Body = BuildBody(false);
        public readonly Mesh VanBody = BuildBody(true);
        public readonly Mesh RimCutouts = BuildRimCutouts();
        public readonly Material Rubber = Finish("Lastik", new Color32(31, 34, 32, 255), .13f);
        public readonly Material Trim = Finish("Otomobil trim", new Color32(36, 45, 45, 255), .26f);
        public readonly Material Glass = Finish("Dumanlı otomobil camı", new Color32(69, 98, 107, 255), .88f);
        public readonly Material FrontGlass = Finish("Ön ve arka cam", new Color32(61, 85, 94, 255), .94f);
        public readonly Material Alloy = Finish("Fırçalı alaşım", new Color32(154, 167, 166, 255), .65f, .36f);
        public readonly Material Lamp = Finish("Far lensi", new Color32(232, 230, 201, 255), .74f);
        public readonly Material Tail = Finish("Arka stop", new Color32(138, 37, 36, 255), .66f);
        public readonly Material Brake = Finish("Fren ışığı", new Color32(235, 45, 40, 255), .68f);
        public readonly Material Plate = Finish("Açık plaka", new Color32(226, 225, 208, 255), .30f);

        public SharedParts()
        {
            Brake.EnableKeyword("_EMISSION");
            Brake.SetColor("_EmissionColor", new Color(.58f, .035f, .028f));
        }
    }

    private const float TireRadius = .319f;
    private readonly Transform[] wheels = new Transform[4];
    private readonly Renderer[] brakeLights = new Renderer[2];
    private readonly SharedParts parts;
    private bool brakesOn;
    private float wheelAngle;
    private readonly float wheelRadius;

    public float HalfLength { get; }
    public float HalfWidth { get; }
    public float Height { get; }

    public NeighborhoodVehicleModel(Transform chassis, SharedParts parts, Color paintColor, Kind kind)
    {
        this.parts = parts;
        string emhName = kind switch
        {
            Kind.Hatchback => "Kompakt",
            Kind.Taxi => "Taksi",
            Kind.Pickup => "Kamyonet",
            Kind.DeliveryVan => "ServisAraci",
            Kind.Minibus => "Minibus",
            _ => "Sedan"
        };
        var emh = RuntimeCustomMeshLoader.InstantiateEmh(emhName, emhName, chassis);
        if (emh != null)
        {
            const float fit = .90f;
            emh.transform.localScale = Vector3.one * fit;
            var (halfLen, halfWid, height, wRad) = kind switch
            {
                Kind.Hatchback => (2.03f * fit, 1.09f * fit, 1.60f * fit, .315f * fit),
                Kind.Pickup => (2.53f * fit, 1.17f * fit, 1.77f * fit, .355f * fit),
                Kind.DeliveryVan => (2.59f * fit, 1.17f * fit, 2.24f * fit, .360f * fit),
                Kind.Minibus => (3.26f * fit, 1.24f * fit, 2.78f * fit, .385f * fit),
                _ => (2.22f * fit, 1.11f * fit, 1.57f * fit, .325f * fit)
            };
            HalfLength = halfLen;
            HalfWidth = halfWid;
            Height = height;
            wheelRadius = wRad;

            foreach (Transform t in emh.GetComponentsInChildren<Transform>(true))
            {
                switch (t.name)
                {
                    case "Wheel_Front_L": wheels[0] = t; break;
                    case "Wheel_Front_R": wheels[1] = t; break;
                    case "Wheel_Rear_L": wheels[2] = t; break;
                    case "Wheel_Rear_R": wheels[3] = t; break;
                }
            }
            for (int side = -1; side <= 1; side += 2)
            {
                var lamp = Box("Fren lambası", chassis,
                    new Vector3(side * (HalfWidth - .26f), .72f * fit, -HalfLength + .04f),
                    new Vector3(.26f * fit, .085f * fit, .04f), parts.Tail);
                brakeLights[side < 0 ? 0 : 1] = lamp.GetComponent<Renderer>();
            }
            return;
        }

        var scale = kind switch
        {
            Kind.Pickup => new Vector3(1.07f, 1.08f, 1.15f),
            Kind.DeliveryVan => new Vector3(1.08f, 1.04f, 1.17f),
            Kind.Minibus => new Vector3(1.18f, 1.25f, 1.48f),
            Kind.Hatchback => new Vector3(1f, 1.02f, .92f),
            _ => Vector3.one
        };
        bool van = kind == Kind.DeliveryVan || kind == Kind.Minibus;
        HalfLength = 2.18f * scale.z;
        HalfWidth = (van ? .97f : .93f) * scale.x;
        Height = (van ? 2.08f : 1.48f) * scale.y;
        wheelRadius = TireRadius * scale.y;
        var shape = Group("Araç gövdesi ve donatısı", chassis, Vector3.zero);
        shape.localScale = scale;
        var paint = Finish("Otomobil boyası", paintColor, .54f, .11f);
        AddMesh(shape, "Gövde panelleri", van ? parts.VanBody : parts.Body, paint, castShadow: true);
        if (van)
            AddVanWindows(shape, kind == Kind.Minibus);
        else
            AddCabin(shape, paint, kind);
        AddBumpers(shape, parts);
        AddSideDetails(shape, paint, van);
        AddWheels(chassis, scale);
        if (kind == Kind.Taxi)
        {
            Box("Taksi tavan levhası", shape, new Vector3(0f, 1.49f, .18f), new Vector3(.42f, .15f, .21f), parts.Lamp);
            foreach (float side in new[] { -1f, 1f })
            for (int stripe = -3; stripe <= 3; stripe++)
                Box("Taksi işareti", shape, new Vector3(side * .888f, .67f, stripe * .14f),
                    new Vector3(.021f, .072f, .075f), parts.Trim);
        }
        if (kind == Kind.Pickup)
        {
            Box("Açık yük kasası", shape, new Vector3(0f, .843f, -1.22f), new Vector3(1.35f, .064f, 1.53f), parts.Trim);
            foreach (float side in new[] { -1f, 1f })
                Box("Kasa yan paneli", shape, new Vector3(side * .742f, .93f, -1.19f),
                    new Vector3(.091f, .19f, 1.68f), paint);
            Box("Kasa arka kapağı", shape, new Vector3(0f, .924f, -1.99f), new Vector3(1.52f, .19f, .123f), paint);
        }
        if (kind == Kind.Minibus || kind == Kind.DeliveryVan)
            Box("Yükleme tamponu", shape, new Vector3(0f, .356f, -2.09f), new Vector3(1.43f, .093f, .21f), parts.Trim);
    }

    public void SetMotion(float distance, bool braking)
    {
        if (distance > 0f)
        {
            wheelAngle = Mathf.Repeat(wheelAngle + distance / wheelRadius * Mathf.Rad2Deg, 360f);
            foreach (var wheel in wheels)
                if (wheel != null)
                    wheel.localRotation = Quaternion.Euler(wheelAngle, 0f, 0f);
        }
        if (brakesOn == braking)
            return;

        brakesOn = braking;
        foreach (var lamp in brakeLights)
            if (lamp != null)
                lamp.sharedMaterial = braking ? parts.Brake : parts.Tail;
    }

    private void AddCabin(Transform chassis, Material paint, Kind kind)
    {
        float backRoof = kind == Kind.Pickup ? -.23f : kind == Kind.Hatchback ? -.92f : -.68f;
        float backGlass = kind == Kind.Pickup ? -.38f : kind == Kind.Hatchback ? -1.44f : -1.60f;
        float roof = kind == Kind.Hatchback ? 1.46f : 1.39f;
        const float frontRoof = .42f;
        const float width = .60f;
        var frontLeft = new Vector3(-width, roof, frontRoof);
        var frontRight = new Vector3(width, roof, frontRoof);
        var rearLeft = new Vector3(-width + .01f, roof - .032f, backRoof);
        var rearRight = new Vector3(width - .01f, roof - .032f, backRoof);
        AddPanel(chassis, "Tavan", frontLeft, frontRight, rearRight, rearLeft, Vector3.up, paint, true);
        AddPanel(chassis, "Ön cam", new Vector3(-.735f, .856f, 1.05f), new Vector3(.735f, .856f, 1.05f),
            frontRight, frontLeft, Vector3.forward, parts.FrontGlass);
        AddPanel(chassis, "Arka cam", new Vector3(.718f, .845f, backGlass), new Vector3(-.718f, .845f, backGlass),
            rearLeft, rearRight, Vector3.back, parts.FrontGlass);

        for (int side = -1; side <= 1; side += 2)
        {
            var outward = Vector3.right * side;
            var beltFront = new Vector3(side * .738f, .857f, 1.055f);
            var beltRear = new Vector3(side * .721f, .846f, backGlass);
            Vector3 roofFront = side < 0 ? frontLeft : frontRight;
            Vector3 roofRear = side < 0 ? rearLeft : rearRight;
            AddPanel(chassis, "Kabin kapı çerçevesi", beltFront, beltRear, roofRear, roofFront, outward, paint, true);
            var windowNormal = Vector3.Cross(beltRear - beltFront, roofRear - beltFront).normalized;
            if (Vector3.Dot(windowNormal, outward) < 0f)
                windowNormal = -windowNormal;
            Vector3 Glass(float along, float height)
            {
                var sill = Vector3.Lerp(beltFront, beltRear, along);
                var top = Vector3.Lerp(roofFront, roofRear, along);
                return Vector3.Lerp(sill, top, height) + windowNormal * .012f;
            }
            AddPanel(chassis, "Ön yan cam", Glass(.064f, .12f), Glass(.501f, .12f),
                Glass(.491f, .89f), Glass(.061f, .89f), outward, parts.Glass);
            if (kind != Kind.Pickup)
                AddPanel(chassis, "Arka yan cam", Glass(.535f, .12f), Glass(.918f, .12f),
                    Glass(.918f, .89f), Glass(.527f, .89f), outward, parts.Glass);
        }
    }

    private void AddVanWindows(Transform shape, bool passenger)
    {
        var windshieldBottom = new Vector3(0f, 1.17f, 1.47f);
        var windshieldTop = new Vector3(0f, 1.94f, .95f);
        var bottom = Vector3.Lerp(windshieldBottom, windshieldTop, .10f);
        var top = Vector3.Lerp(windshieldBottom, windshieldTop, .91f);
        var offset = new Vector3(0f, .009f, .015f);
        AddPanel(shape, "Servis ön camı", bottom + offset + Vector3.left * .64f, bottom + offset + Vector3.right * .64f,
            top + offset + Vector3.right * .61f, top + offset + Vector3.left * .61f, Vector3.forward, parts.FrontGlass);

        for (int side = -1; side <= 1; side += 2)
        {
            var outward = Vector3.right * side;
            float x = side * .925f;
            AddPanel(shape, "Sürücü kapısı camı", new Vector3(x, 1.12f, 1.30f), new Vector3(x, 1.12f, .18f),
                new Vector3(x, 1.79f, .18f), new Vector3(x, 1.77f, .98f), outward, parts.Glass);
            Box("Servis kapı kolu", shape, new Vector3(side * .921f, 1.02f, .32f), new Vector3(.035f, .029f, .146f), parts.Trim);
            if (!passenger)
                continue;
            for (int row = 0; row < 2; row++)
            {
                float start = .055f - row * .91f;
                float finish = start - .82f;
                AddPanel(shape, "Minibüs yolcu camı", new Vector3(x, 1.12f, start), new Vector3(x, 1.12f, finish),
                    new Vector3(x, 1.79f, finish), new Vector3(x, 1.79f, start), outward, parts.Glass);
            }
        }
        if (passenger)
            AddPanel(shape, "Minibüs arka camı", new Vector3(.61f, 1.16f, -2.123f), new Vector3(-.61f, 1.16f, -2.123f),
                new Vector3(-.60f, 1.78f, -2.123f), new Vector3(.60f, 1.78f, -2.123f), Vector3.back, parts.FrontGlass);
    }
    private void AddBumpers(Transform chassis, SharedParts materials)
    {
        Box("Ön alt ızgara", chassis, new Vector3(0f, .451f, 2.119f), new Vector3(1.20f, .124f, .068f), materials.Trim);
        Box("Ön üst ızgara", chassis, new Vector3(0f, .672f, 2.128f), new Vector3(.58f, .095f, .056f), materials.Trim);
        Box("Arka tampon çıtası", chassis, new Vector3(0f, .409f, -2.091f), new Vector3(1.33f, .110f, .075f), materials.Trim);
        Box("Ön plaka", chassis, new Vector3(0f, .550f, 2.163f), new Vector3(.42f, .106f, .021f), materials.Plate);
        Box("Arka plaka", chassis, new Vector3(0f, .571f, -2.139f), new Vector3(.42f, .106f, .021f), materials.Plate);

        for (int side = -1; side <= 1; side += 2)
        {
            var front = Box("Far", chassis, new Vector3(side * .576f, .679f, 2.123f),
                new Vector3(.388f, .104f, .060f), materials.Lamp);
            front.transform.localRotation = Quaternion.Euler(0f, side * 10f, side * 3f);
            var rear = Box("Fren lambası", chassis, new Vector3(side * .594f, .686f, -2.093f),
                new Vector3(.363f, .104f, .052f), materials.Tail);
            rear.transform.localRotation = Quaternion.Euler(0f, side * -9f, 0f);
            brakeLights[side < 0 ? 0 : 1] = rear.GetComponent<Renderer>();
        }
    }

    private void AddSideDetails(Transform chassis, Material paint, bool van)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            Box("Ayna kolu", chassis, new Vector3(side * .806f, van ? 1.22f : .949f, van ? 1.16f : .755f), new Vector3(.162f, .045f, .072f), parts.Trim);
            var mirror = Primitive(PrimitiveType.Sphere, "Yan ayna", chassis, new Vector3(side * .938f, van ? 1.25f : .976f, van ? 1.16f : .757f),
                new Vector3(.210f, .132f, .252f), paint, false);
            mirror.transform.localRotation = Quaternion.Euler(0f, -side * 12f, 0f);
            Box("Ön kapı kolu", chassis, new Vector3(side * .868f, .745f, .06f), new Vector3(.027f, .028f, .147f), parts.Trim);
            Box("Arka kapı kolu", chassis, new Vector3(side * .867f, .741f, -.80f), new Vector3(.027f, .028f, .147f), parts.Trim);
            Box("Marşpiyel", chassis, new Vector3(side * .839f, .361f, 0f), new Vector3(.074f, .061f, 1.92f), parts.Trim);
        }
    }

    private void AddWheels(Transform chassis, Vector3 scale)
    {
        int index = 0;
        foreach (float z in new[] { -1.31f, 1.34f })
        for (int side = -1; side <= 1; side += 2)
        {
            var axle = Group("Tekerlek", chassis, Vector3.Scale(new Vector3(side * .785f, TireRadius, z), scale));
            axle.localScale = Vector3.one * scale.y;
            wheels[index++] = axle;
            var tire = Primitive(PrimitiveType.Cylinder, "Kauçuk sırt", axle, Vector3.zero,
                new Vector3(TireRadius * 2f, .108f, TireRadius * 2f), parts.Rubber, false);
            tire.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            var rim = Primitive(PrimitiveType.Cylinder, "Alaşım jant", axle, Vector3.right * (side * .112f),
                new Vector3(.445f, .016f, .445f), parts.Alloy, false);
            rim.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            var hub = Primitive(PrimitiveType.Cylinder, "Jant göbeği", axle, Vector3.right * (side * .132f),
                new Vector3(.185f, .009f, .185f), parts.Trim, false);
            hub.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            var cutouts = AddMesh(axle, "Jant girintileri", parts.RimCutouts, parts.Trim, false);
            if (side < 0)
                cutouts.localRotation = Quaternion.Euler(0f, 180f, 0f);
        }
    }

    private static Mesh BuildRimCutouts()
    {
        var vertices = new List<Vector3>(20);
        var triangles = new List<int>(30);
        for (int spoke = 0; spoke < 5; spoke++)
        {
            var rotation = Quaternion.Euler(spoke * 72f, 0f, 0f);
            int index = vertices.Count;
            vertices.Add(rotation * new Vector3(.134f, .099f, -.013f));
            vertices.Add(rotation * new Vector3(.134f, .196f, -.033f));
            vertices.Add(rotation * new Vector3(.134f, .196f, .033f));
            vertices.Add(rotation * new Vector3(.134f, .099f, .013f));
            triangles.AddRange(new[] { index, index + 1, index + 2, index, index + 2, index + 3 });
        }
        var mesh = new Mesh { name = "Jant kesitleri" };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        return mesh;
    }

    private static Mesh BuildBody(bool van)
    {
        // The cross-sections vary through the bumpers, arches, shoulder and bonnet.
        Vector4[] sections = van ? new Vector4[]
        {
            new(-2.12f, .85f, .36f, 1.91f), new(-2.04f, .90f, .32f, 2.00f),
            new(-1.79f, .918f, .319f, 2.07f), new(-.72f, .92f, .32f, 2.08f),
            new(.65f, .92f, .32f, 2.07f), new(.95f, .912f, .32f, 1.94f),
            new(1.47f, .904f, .32f, 1.17f), new(1.75f, .886f, .31f, .985f),
            new(2.02f, .814f, .32f, .92f), new(2.15f, .72f, .367f, .86f)
        } : new Vector4[]
        {
            new(-2.12f, .71f, .36f, .734f), new(-2.02f, .821f, .32f, .790f),
            new(-1.68f, .882f, .329f, .845f), new(-1.29f, .897f, .330f, .866f),
            new(-.61f, .893f, .328f, .866f), new(.41f, .89f, .328f, .875f),
            new(1.02f, .892f, .32f, .856f), new(1.64f, .876f, .304f, .795f),
            new(2.01f, .807f, .315f, .748f), new(2.15f, .704f, .367f, .708f)
        };
        const int points = 8;
        var vertices = new List<Vector3>(sections.Length * points + 2);
        var indices = new List<int>();
        foreach (var section in sections)
        {
            float z = section.x;
            float width = section.y;
            float bottom = section.z;
            float top = section.w;
            vertices.Add(new Vector3(-width * .78f, bottom, z));
            vertices.Add(new Vector3(-width, bottom + .112f, z));
            vertices.Add(new Vector3(-width * .97f, top - .092f, z));
            vertices.Add(new Vector3(-width * .79f, top, z));
            vertices.Add(new Vector3(width * .79f, top, z));
            vertices.Add(new Vector3(width * .97f, top - .092f, z));
            vertices.Add(new Vector3(width, bottom + .112f, z));
            vertices.Add(new Vector3(width * .78f, bottom, z));
        }
        for (int ring = 0; ring < sections.Length - 1; ring++)
        for (int edge = 0; edge < points; edge++)
        {
            int a = ring * points + edge;
            int b = ring * points + (edge + 1) % points;
            indices.AddRange(new[] { a, a + points, b + points, a, b + points, b });
        }
        int back = vertices.Count;
        int front = back + 1;
        int lastRing = back - points;
        vertices.Add(new Vector3(0f, .54f, sections[0].x));
        vertices.Add(new Vector3(0f, .54f, sections[sections.Length - 1].x));
        for (int edge = 0; edge < points; edge++)
        {
            int next = (edge + 1) % points;
            indices.AddRange(new[] { back, edge, next, front, lastRing + next, lastRing + edge });
        }
        var result = new Mesh { name = van ? "Kapalı servis gövdesi" : "Otomobil gövde biçimi" };
        result.SetVertices(vertices);
        result.SetTriangles(indices, 0);
        result.RecalculateNormals();
        return result;
    }

    private static void AddPanel(Transform parent, string label, Vector3 a, Vector3 b, Vector3 c, Vector3 d,
        Vector3 outward, Material material, bool shadow = false)
    {
        var mesh = new Mesh { name = label, vertices = new[] { a, b, c, d } };
        mesh.triangles = Vector3.Dot(Vector3.Cross(b - a, c - a), outward) >= 0f
            ? new[] { 0, 1, 2, 0, 2, 3 }
            : new[] { 0, 2, 1, 0, 3, 2 };
        mesh.RecalculateNormals();
        AddMesh(parent, label, mesh, material, shadow);
    }

    private static Transform AddMesh(Transform parent, string label, Mesh mesh, Material material, bool castShadow)
    {
        var piece = Group(label, parent, Vector3.zero);
        piece.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = piece.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = castShadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
        return piece;
    }

    private static Material Finish(string name, Color color, float smoothness, float metallic = 0f)
    {
        var material = Surface(name, color);
        material.SetFloat("_Smoothness", smoothness);
        material.SetFloat("_Metallic", metallic);
        return material;
    }
}
