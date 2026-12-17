using System.Collections.Generic;
using UnityEngine;
using static NeighborhoodWorld;

public sealed class NeighborhoodTraffic : MonoBehaviour
{
    public enum SignalPhase
    {
        EastWestGreen, EastWestAmber, ClearanceToNorthSouth,
        NorthSouthGreen, NorthSouthAmber, ClearanceToPedestrians,
        Pedestrians, ClearanceToEastWest
    }

    private enum SignalColor { Red, Amber, Green }
    private const float LaneOffset = 1.62f;
    private const float StopLine = -6.94f;
    private const float LastCrosswalk = 6.32f;
    private const float BrakeRate = 5.1f;
    private const float AccelerateRate = 2.25f;
    private static readonly float[] PhaseSeconds = { 9f, 2.4f, 1.2f, 9f, 2.4f, 1.2f, 7f, 1.2f };
    private static readonly Vector3[] Directions = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };

    private sealed class Vehicle
    {
        public int Lane;
        public Vector3 Direction;
        public Vector3 Lateral;
        public Rigidbody Body;
        public NeighborhoodVehicleModel Model;
        public float Coordinate;
        public float Speed;
        public float DesiredSpeed;
    }

    private sealed class SignalHead
    {
        public int Lane;
        public Renderer Red;
        public Renderer Amber;
        public Renderer Green;
    }

    private readonly List<Vehicle> vehicles = new List<Vehicle>(12);
    private readonly List<SignalHead> heads = new List<SignalHead>(12);
    private CharacterController pedestrian;
    private Material signalOff;
    private Material signalRed;
    private Material signalAmber;
    private Material signalGreen;
    private float phaseTime;
    private GameObject drainageWorksite;
    private readonly List<NeighborhoodTransit> buses = new(NeighborhoodTransit.FleetSize);

    public SignalPhase CurrentPhase { get; private set; }

    public void Build()
    {
        var housing = Surface("Trafik sinyali · Grafit", new Color32(38, 46, 47, 255));
        var pole = Surface("Galvanizli direk", new Color32(99, 111, 108, 255));
        signalOff = Surface("Kapalı sinyal merceği", new Color32(45, 55, 50, 255));
        signalRed = LightLens("Kırmızı", new Color32(230, 42, 36, 255));
        signalAmber = LightLens("Sarı", new Color32(255, 173, 38, 255));
        signalGreen = LightLens("Yeşil", new Color32(60, 215, 117, 255));

        var palette = new[]
        {
            new Color32(184, 189, 182, 255), new Color32(128, 44, 44, 255),
            new Color32(49, 91, 110, 255), new Color32(214, 205, 184, 255),
            new Color32(102, 111, 78, 255), new Color32(42, 57, 66, 255),
            new Color32(174, 164, 149, 255), new Color32(162, 107, 67, 255),
            new Color32(209, 173, 52, 255), new Color32(78, 121, 115, 255),
            new Color32(198, 213, 209, 255), new Color32(111, 136, 168, 255)
        };
        var kinds = new[]
        {
            NeighborhoodVehicleModel.Kind.DeliveryVan, NeighborhoodVehicleModel.Kind.Hatchback, NeighborhoodVehicleModel.Kind.Minibus,
            NeighborhoodVehicleModel.Kind.Pickup, NeighborhoodVehicleModel.Kind.Sedan, NeighborhoodVehicleModel.Kind.DeliveryVan,
            NeighborhoodVehicleModel.Kind.Minibus, NeighborhoodVehicleModel.Kind.Pickup, NeighborhoodVehicleModel.Kind.Taxi,
            NeighborhoodVehicleModel.Kind.Hatchback, NeighborhoodVehicleModel.Kind.DeliveryVan, NeighborhoodVehicleModel.Kind.Sedan
        };
        var parts = new NeighborhoodVehicleModel.SharedParts();
        for (int lane = 0; lane < Directions.Length; lane++)
        {
            Vector3 direction = Directions[lane];
            Vector3 right = Vector3.Cross(Vector3.up, direction);
            BuildSignal(lane, direction, right, housing, pole);
            BuildPedestrianHead(direction, right, housing, pole);
            for (int index = 0; index < 3; index++)
            {
                int number = lane * 3 + index;
                float coordinate = index == 0 ? -19f - lane * 3.8f : index == 1 ? 11f + lane * 5.4f : -48f - lane * 2.6f;
                float speed = 6.35f + (number * 7 % 5) * .34f;
                string type = kinds[number] switch
                {
                    NeighborhoodVehicleModel.Kind.Taxi => "Taksi",
                    NeighborhoodVehicleModel.Kind.Pickup => "Kamyonet",
                    NeighborhoodVehicleModel.Kind.DeliveryVan => "Servis aracı",
                    NeighborhoodVehicleModel.Kind.Minibus => "Minibüs",
                    NeighborhoodVehicleModel.Kind.Hatchback => "Kompakt",
                    _ => "Sedan"
                };
                var car = Group($"Araç {number + 1} · {type}", transform, Vector3.zero);
                car.rotation = Quaternion.LookRotation(direction);
                var model = new NeighborhoodVehicleModel(car, parts, palette[number], kinds[number]);
                var body = car.gameObject.AddComponent<Rigidbody>();
                body.isKinematic = true;
                body.useGravity = false;
                body.interpolation = RigidbodyInterpolation.Interpolate;
                var collider = car.gameObject.AddComponent<BoxCollider>();
                collider.center = new Vector3(0f, model.Height * .5f + .04f, 0f);
                collider.size = new Vector3(model.HalfWidth * 2f, model.Height, model.HalfLength * 2f);

                var vehicle = new Vehicle
                {
                    Lane = lane, Direction = direction, Lateral = right,
                    Body = body, Model = model, Coordinate = coordinate, DesiredSpeed = speed,
                    Speed = index == 0 && lane >= 2 ? 2.8f : speed
                };
                body.position = WorldPosition(vehicle);
                vehicles.Add(vehicle);
            }
        }
        CurrentPhase = SignalPhase.EastWestGreen;
        RefreshLights();
    }

    public void BindPedestrian(CharacterController controller)
    {
        pedestrian = controller;
    }

    internal void BindTransit(NeighborhoodTransit bus) => buses.Add(bus);

    internal bool TransitBayIsClear(NeighborhoodTransit bus, Rect bay)
    {
        foreach (var other in buses)
            if (other != bus && other.Touches(bay))
                return false;
        foreach (var vehicle in vehicles)
        {
            if (vehicle.Lane >= 2 || Mathf.Sign(vehicle.Lateral.z) != Mathf.Sign(bay.center.y))
                continue;
            float center = vehicle.Direction.x * vehicle.Coordinate;
            float length = vehicle.Model.HalfLength;
            if (center + length > bay.xMin - .06f && center - length < bay.xMax + .06f)
                return false;
        }
        return true;
    }

    internal bool TerminalIsBusy(NeighborhoodTransit bus, int direction)
    {
        foreach (var other in buses)
            if (other != bus && other.IsTurning(direction))
                return true;
        return false;
    }

    internal float TransitGap(NeighborhoodTransit bus, float direction, float x, float currentZ, float upcomingZ,
        float halfLength, float halfWidth, float speed)
    {
        float center = x * direction;
        float front = center + halfLength;
        float gap = float.PositiveInfinity;
        if (CurrentPhase != SignalPhase.EastWestGreen && front <= StopLine + .01f)
            gap = StopLine - front;

        if (drainageWorksite != null)
        {
            Rect work = DrainageWorkBounds;
            float boundary = direction > 0f ? work.xMin : -work.xMax;
            bool projectsIntoClosure = Mathf.Min(currentZ, upcomingZ) - halfWidth < work.yMax &&
                Mathf.Max(currentZ, upcomingZ) + halfWidth > work.yMin;
            bool mergingAtClosure = drainageWorksite.activeSelf && !bus.Touches(work) &&
                center - halfLength < boundary + work.width;
            if (projectsIntoClosure && (front <= boundary || mergingAtClosure))
                gap = Mathf.Min(gap, boundary - 1.3f - front);
        }

        int lane = direction > 0f ? 0 : 1;
        float laneZ = lane == 0 ? -LaneOffset : LaneOffset;
        foreach (var vehicle in vehicles)
        {
            if (vehicle.Lane != lane || vehicle.Coordinate <= center)
                continue;
            float lateralGap = Mathf.Min(Mathf.Abs(currentZ - laneZ), Mathf.Abs(upcomingZ - laneZ));
            if (lateralGap < halfWidth + vehicle.Model.HalfWidth + .25f)
                gap = Mathf.Min(gap, vehicle.Coordinate - front - vehicle.Model.HalfLength - 1.8f - speed * .42f);
        }

        foreach (var other in buses)
            if (other != bus)
                gap = Mathf.Min(gap, other.GapForVehicle(direction, x, currentZ, upcomingZ, halfLength, halfWidth, speed));

        if (pedestrian != null && pedestrian.enabled)
        {
            Vector3 feet = pedestrian.transform.position;
            float ahead = feet.x * direction - center;
            if (ahead > -halfLength - pedestrian.radius &&
                Mathf.Min(Mathf.Abs(feet.z - currentZ), Mathf.Abs(feet.z - upcomingZ)) < halfWidth + pedestrian.radius + .21f)
                gap = Mathf.Min(gap, ahead - halfLength - pedestrian.radius - .55f);
        }
        if (front <= StopLine + .01f && front + gap < LastCrosswalk + halfLength * 2f)
            gap = Mathf.Min(gap, StopLine - front);
        return Mathf.Max(0f, gap);
    }

    internal void SetDrainageWorksite(GameObject worksite, bool requested)
    {
        drainageWorksite = requested ? worksite : null;
        if (requested)
            TryCloseDrainageSite();
        else
            worksite.SetActive(false);
    }

    private void TryCloseDrainageSite()
    {
        if (drainageWorksite == null || drainageWorksite.activeSelf)
            return;

        var bounds = DrainageWorkBounds;
        if (BusTouches(bounds))
            return;
        foreach (var vehicle in vehicles)
        {
            if (vehicle.Lane >= 2)
                continue;
            float x = vehicle.Direction.x * vehicle.Coordinate;
            if (x + vehicle.Model.HalfLength > bounds.xMin - .15f &&
                x - vehicle.Model.HalfLength < bounds.xMax + .15f)
                return;
        }

        if (pedestrian != null && pedestrian.enabled)
        {
            var feet = pedestrian.transform.position;
            float margin = pedestrian.radius + .12f;
            if (feet.x + margin > bounds.xMin && feet.x - margin < bounds.xMax &&
                feet.z + margin > bounds.yMin && feet.z - margin < bounds.yMax)
                return;
        }
        drainageWorksite.SetActive(true);
    }

    private void FixedUpdate() => Advance(Time.fixedDeltaTime);

    private void Advance(float delta)
    {
        phaseTime += delta;
        if (phaseTime >= PhaseSeconds[(int)CurrentPhase] &&
            (!IsClearance(CurrentPhase) || IntersectionIsClear()))
        {
            CurrentPhase = (SignalPhase)(((int)CurrentPhase + 1) % PhaseSeconds.Length);
            phaseTime = 0f;
            RefreshLights();
        }

        foreach (var bus in buses)
            bus.Advance(delta);

        foreach (var vehicle in vehicles)
            AdvanceVehicle(vehicle, delta);

        TryCloseDrainageSite();
    }

    private void AdvanceVehicle(Vehicle vehicle, float delta)
    {
        float gap = float.PositiveInfinity;
        float stopGap = StopLine - vehicle.Model.HalfLength - vehicle.Coordinate;
        SignalColor light = VehicleSignal(vehicle.Lane);
        bool closeOnAmber = light == SignalColor.Amber && stopGap < 3.2f &&
            vehicle.Speed > 2.8f && stopGap < vehicle.Speed * vehicle.Speed / (2f * BrakeRate);
        if (light != SignalColor.Green && stopGap >= -.01f && !closeOnAmber)
            gap = Mathf.Max(0f, stopGap);

        if (drainageWorksite != null && vehicle.Lane < 2)
        {
            float closureEdge = vehicle.Direction.x > 0f ? DrainageWorkBounds.xMin : -DrainageWorkBounds.xMax;
            float front = vehicle.Coordinate + vehicle.Model.HalfLength;
            if (front <= closureEdge)
                gap = Mathf.Min(gap, Mathf.Max(0f, closureEdge - 1.15f - front));
        }

        foreach (var other in vehicles)
        {
            if (other.Lane == vehicle.Lane && other.Coordinate > vehicle.Coordinate)
                gap = Mathf.Min(gap, other.Coordinate - vehicle.Coordinate -
                    vehicle.Model.HalfLength - other.Model.HalfLength - 1.55f - vehicle.Speed * .48f);
        }

        if (vehicle.Lane < 2)
        {
            float laneZ = vehicle.Lateral.z * LaneOffset;
            foreach (var bus in buses)
            {
                gap = Mathf.Min(gap, bus.QueueGapAtBay(vehicle.Direction, vehicle.Coordinate, vehicle.Model.HalfLength));
                gap = Mathf.Min(gap, bus.GapForVehicle(vehicle.Direction.x, vehicle.Direction.x * vehicle.Coordinate,
                    laneZ, laneZ, vehicle.Model.HalfLength, vehicle.Model.HalfWidth, vehicle.Speed));
            }
        }

        if (pedestrian != null && pedestrian.enabled)
        {
            Vector3 position = pedestrian.transform.position;
            float ahead = Vector3.Dot(position, vehicle.Direction) - vehicle.Coordinate;
            float lateral = Mathf.Abs(Vector3.Dot(position, vehicle.Lateral) - LaneOffset);
            if (ahead > -vehicle.Model.HalfLength - pedestrian.radius && lateral < vehicle.Model.HalfWidth + pedestrian.radius + .34f)
                gap = Mathf.Min(gap, ahead - vehicle.Model.HalfLength - pedestrian.radius - .68f);
        }
        float bumper = vehicle.Coordinate + vehicle.Model.HalfLength;
        if (bumper <= StopLine + .01f && bumper + gap < LastCrosswalk + vehicle.Model.HalfLength * 2f)
            gap = Mathf.Min(gap, StopLine - bumper);

        float distanceAvailable = Mathf.Max(0f, gap);
        float targetSpeed = Mathf.Min(vehicle.DesiredSpeed, Mathf.Sqrt(2f * BrakeRate * distanceAvailable));
        bool slowing = targetSpeed < vehicle.Speed - .25f;
        vehicle.Speed = Mathf.MoveTowards(vehicle.Speed, targetSpeed, (slowing ? BrakeRate : AccelerateRate) * delta);
        float advance = Mathf.Min(vehicle.Speed * delta, distanceAvailable);
        if (advance < vehicle.Speed * delta)
            vehicle.Speed = advance / delta;
        vehicle.Coordinate += advance;
        vehicle.Model.SetMotion(advance, slowing || vehicle.Speed < .25f);

        float routeEnd = vehicle.Lane < 2 ? MapHalfWidth + 22f : MapHalfDepth + 22f;
        if (vehicle.Coordinate > routeEnd)
        {
            Vector3 spawn = -vehicle.Direction * routeEnd + vehicle.Lateral * LaneOffset;
            float length = vehicle.Model.HalfLength;
            float width = vehicle.Model.HalfWidth;
            if (vehicle.Lane < 2 && BusTouches(
                Rect.MinMaxRect(spawn.x - length, spawn.z - width, spawn.x + length, spawn.z + width)))
            {
                vehicle.Coordinate = routeEnd;
                vehicle.Speed = 0f;
                vehicle.Body.MovePosition(WorldPosition(vehicle));
                return;
            }

            vehicle.Coordinate = -routeEnd;
            vehicle.Body.position = WorldPosition(vehicle);
            return;
        }
        if (advance > 0f)
            vehicle.Body.MovePosition(WorldPosition(vehicle));
    }

    private static Vector3 WorldPosition(Vehicle vehicle) =>
        vehicle.Direction * vehicle.Coordinate + vehicle.Lateral * LaneOffset + Vector3.up * .017f;

    private bool BusTouches(Rect footprint)
    {
        foreach (var bus in buses)
            if (bus.Touches(footprint))
                return true;
        return false;
    }

    private SignalColor VehicleSignal(int lane)
    {
        return CurrentPhase switch
        {
            SignalPhase.EastWestGreen when lane < 2 => SignalColor.Green,
            SignalPhase.EastWestAmber when lane < 2 => SignalColor.Amber,
            SignalPhase.NorthSouthGreen when lane >= 2 => SignalColor.Green,
            SignalPhase.NorthSouthAmber when lane >= 2 => SignalColor.Amber,
            _ => SignalColor.Red
        };
    }

    private static bool IsClearance(SignalPhase phase) =>
        phase == SignalPhase.ClearanceToNorthSouth || phase == SignalPhase.ClearanceToPedestrians ||
        phase == SignalPhase.ClearanceToEastWest;

    private bool IntersectionIsClear()
    {
        foreach (var bus in buses)
            if (bus.InIntersection)
                return false;
        foreach (var vehicle in vehicles)
        {
            if (vehicle.Coordinate + vehicle.Model.HalfLength > StopLine + .05f &&
                vehicle.Coordinate - vehicle.Model.HalfLength < LastCrosswalk)
                return false;
        }
        return true;
    }

    private void RefreshLights()
    {
        foreach (var head in heads)
        {
            var color = head.Lane < 0
                ? (CurrentPhase == SignalPhase.Pedestrians ? SignalColor.Green : SignalColor.Red)
                : VehicleSignal(head.Lane);
            head.Red.sharedMaterial = color == SignalColor.Red ? signalRed : signalOff;
            if (head.Amber != null)
                head.Amber.sharedMaterial = color == SignalColor.Amber ? signalAmber : signalOff;
            head.Green.sharedMaterial = color == SignalColor.Green ? signalGreen : signalOff;
        }
    }

    private void BuildSignal(int lane, Vector3 direction, Vector3 right, Material housing, Material pole)
    {
        // Far-side head is seen behind the stop line; the near head covers closer vehicles.
        BuildVehicleHead("Trafik ışığı", lane, direction * 6.63f + right * 3.94f, direction, 3.6f, housing, pole);
        BuildVehicleHead("Trafik ışığı · Yakın başlık", lane, direction * -7.05f + right * 3.94f, direction, 2.72f, housing, pole);
    }

    private void BuildVehicleHead(string label, int lane, Vector3 position, Vector3 direction,
        float height, Material housing, Material pole)
    {
        var post = Group(label, transform, position + Vector3.up * .12f);
        post.rotation = Quaternion.LookRotation(direction);
        var model = RuntimeCustomMeshLoader.InstantiateEmh("TrafikIsigi", label, post);
        if (model != null)
        {
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            model.transform.localScale = Vector3.one * (height / 3.55f);
            Box("Sinyal direği çarpışması", post, new Vector3(0f, height * .48f, 0f), new Vector3(.20f, height * .96f, .20f), null, true);
            Renderer red = null, amber = null, green = null;
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.name == "Red") red = r;
                else if (r.name == "Amber") amber = r;
                else if (r.name == "Green") green = r;
            }
            if (red != null && green != null)
            {
                heads.Add(new SignalHead { Lane = lane, Red = red, Amber = amber, Green = green });
                return;
            }
        }
        Primitive(PrimitiveType.Cylinder, "Sinyal direği", post, Vector3.up * (height * .48f),
            new Vector3(.097f, height * .48f, .097f), pole, true);
        Box("Sinyal başlığı", post, new Vector3(0f, height, 0f), new Vector3(.36f, .86f, .21f), housing);
        Box("Siperlik", post, new Vector3(0f, height + .445f, -.092f), new Vector3(.38f, .065f, .37f), housing);
        heads.Add(new SignalHead
        {
            Lane = lane,
            Red = AddLens(post, height + .25f, housing),
            Amber = AddLens(post, height, housing),
            Green = AddLens(post, height - .25f, housing)
        });
    }

    private void BuildPedestrianHead(Vector3 direction, Vector3 right, Material housing, Material pole)
    {
        const float height = 2.05f;
        var post = Group("Yaya geçidi sinyali", transform, direction * 5.64f + right * 4.28f + Vector3.up * .12f);
        post.rotation = Quaternion.LookRotation(right);
        var model = RuntimeCustomMeshLoader.InstantiateEmh("YayaSinyali", "Yaya geçidi sinyali", post);
        if (model != null)
        {
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Box("Yaya sinyal direği çarpışması", post, new Vector3(0f, 1.0f, 0f), new Vector3(.18f, 2.0f, .18f), null, true);
            Renderer red = null, green = null;
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.name == "Red") red = r;
                else if (r.name == "Green") green = r;
            }
            if (red != null && green != null)
            {
                heads.Add(new SignalHead { Lane = -1, Red = red, Green = green });
                return;
            }
        }
        Primitive(PrimitiveType.Cylinder, "Yaya sinyal direği", post, Vector3.up * .95f,
            new Vector3(.069f, .95f, .069f), pole, true);
        Box("Yaya sinyal başlığı", post, Vector3.up * height, new Vector3(.27f, .52f, .18f), housing);
        heads.Add(new SignalHead
        {
            Lane = -1,
            Red = AddLens(post, height + .118f, housing, .76f),
            Green = AddLens(post, height - .118f, housing, .76f)
        });
    }

    private Renderer AddLens(Transform post, float y, Material housing, float scale = 1f)
    {
        var holder = Group("Renkli sinyal merceği", post, new Vector3(0f, y, -.131f));
        var rim = Primitive(PrimitiveType.Cylinder, "Mercek çerçevesi", holder, Vector3.zero,
            new Vector3(.224f * scale, .038f, .224f * scale), housing, false);
        rim.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        var lens = Primitive(PrimitiveType.Cylinder, "Sinyal", holder, Vector3.back * .041f,
            new Vector3(.17f * scale, .011f, .17f * scale), signalOff, false);
        lens.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        return lens.GetComponent<Renderer>();
    }

    private static Material LightLens(string label, Color color)
    {
        var material = Surface(label + " sinyal merceği", color);
        material.SetFloat("_Smoothness", .6f);
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", color * .65f);
        return material;
    }
}
