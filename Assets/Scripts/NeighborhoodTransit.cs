using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-100)]
public sealed class NeighborhoodTransit : MonoBehaviour
{
    private enum Leg { Westbound, WestTurn, Eastbound, EastTurn }

    internal const float BusLength = 11.15f;
    internal const float BusWidth = 2.71f;
    internal const float BusHeight = 3.14f;
    internal const int FleetSize = 3;
    internal const float WestStopX = -31.4f;
    internal const float EastStopX = 52.5f;
    internal const float WestBayHalfLength = 10f;
    internal const float EastBayHalfLength = 11.4f;
    internal const float StopZ = 5.20f;
    internal const float BoardingCurbZ = 6.9f;
    private const float LaneZ = 1.62f;
    private const float ServiceSpeed = 7f;
    private const float TurnRadius = 5.5f;
    private const float DwellSeconds = 13f;
    private const float FrontDoorOffset = 4.45f;
    private const float MiddleDoorOffset = -.37f;
    private const float BoardingDuration = .82f;

    internal readonly struct Stop
    {
        internal readonly string Name;
        internal readonly float X;
        internal readonly float HalfBayLength;
        internal readonly int Direction;
        internal float Side => -Direction;
        internal bool HasBay => HalfBayLength > 0f;
        internal float Curb => HasBay ? BoardingCurbZ : 3.4f;
        internal float Left => X - HalfBayLength;
        internal float Right => X + HalfBayLength;
        internal Vector3 Platform => new(X + Direction * FrontDoorOffset, .12f, Side * (Curb + .42f));
        internal Vector3 RampPlatform => new(X + Direction * MiddleDoorOffset, .12f, Side * (Curb + .48f));
        internal Rect Bay => Rect.MinMaxRect(Left, Side > 0f ? 3.4f : -BoardingCurbZ,
            Right, Side > 0f ? BoardingCurbZ : -3.4f);
        internal Vector3 Shelter => new(Mathf.Clamp(X - Direction * 2.65f, NeighborhoodWorld.MapBounds.xMin + 3.35f,
            NeighborhoodWorld.MapBounds.xMax - 3.35f), .12f, Side * (HasBay ? 9.15f : 6.33f));
        internal Rect ShelterFootprint => HasBay ? new Rect(X - 6.9f, Side * 9.19f - 1.25f, 13.8f, 2.5f) :
            new Rect(Shelter.x - 5.4f, Shelter.z - 1.28f, 10.8f, 2.56f);

        internal Stop(string name, float x, float halfBayLength, int direction)
        {
            Name = name;
            X = x;
            HalfBayLength = halfBayLength;
            Direction = direction;
        }
    }

    internal static readonly Stop[] LegacyStops =
    {
        new("Çınar Parkı Durağı", WestStopX, WestBayHalfLength, -1),
        new("Çınar Okulu Durağı", -34.5f, 9.5f, 1),
        new("Hastane Durağı", 30.5f, 9.5f, 1),
        new("Doğu Durağı", EastStopX, EastBayHalfLength, -1)
    };
    internal static Stop[] Stops { get; private set; } = LegacyStops;

    internal static void SetMunicipality(bool generated)
    {
        var core = generated ? new[]
        {
            new Stop("Kent Parkı Durağı", WestStopX, WestBayHalfLength, -1),
            new Stop("Batı Mahallesi Durağı", -34.5f, 9.5f, 1),
            new Stop("Merkez Bulvarı Durağı", 30.5f, 9.5f, 1),
            new Stop("Doğu Mahallesi Durağı", EastStopX, EastBayHalfLength, -1)
        } : LegacyStops;
        var stops = new List<Stop>(core);
        if (NeighborhoodWorld.GeneratedLayout is GeneratedMunicipality plan)
        {
            AddOuterStop("Batı Konutları Durağı", -1, 1, plan);
            AddOuterStop("Batı Çevre Durağı", -1, -1, plan);
            AddOuterStop("Doğu Konutları Durağı", 1, 1, plan);
            AddOuterStop("Doğu Çevre Durağı", 1, -1, plan);
        }
        else if (NeighborhoodWorld.City == Municipality.Ihlamur)
        {
            AddStop("Çevre Konutları Durağı", -93f, 1);
            AddStop("Batı Çevre Durağı", -93f, -1);
            AddStop("Ihlamur Belediyesi Durağı", 92.8f, 1);
            AddStop("Ihlamur Meydanı Durağı", 91.1f, -1);
        }
        else
        {
            AddStop("Batı Konutları Durağı", -62.6f, 1);
            AddStop("Ihlamur Sokağı Durağı", -63.4f, -1);
            AddStop("Yelkovan Durağı", 62.1f, 1);
            AddStop("Bağlar Sokağı Durağı", 80.1f, -1);
        }
        stops.Sort((a, b) => a.Direction == b.Direction ? (a.X * a.Direction).CompareTo(b.X * b.Direction)
            : a.Direction.CompareTo(b.Direction));
        Stops = stops.ToArray();

        void AddStop(string name, float x, int direction) => stops.Add(new Stop(name, x, 0f, direction));

        void AddOuterStop(string name, int side, int direction, GeneratedMunicipality layout)
        {
            float boundary = side < 0 ? -layout.Bounds.xMin : layout.Bounds.xMax;
            float best = float.PositiveInfinity;
            float selected = 0f;
            for (float distance = 69f; distance <= boundary - 8f; distance += .5f)
            {
                float x = distance * side;
                float quality = Mathf.Abs(distance - boundary * .75f);
                if (quality >= best || BlocksStreet(x, direction, layout))
                    continue;
                best = quality;
                selected = x;
            }
            if (float.IsFinite(best))
                AddStop(name, selected, direction);
        }

        static bool BlocksStreet(float x, int direction, GeneratedMunicipality layout)
        {
            float curbside = -direction * 6f;
            float clearance = BusLength * .5f + .9f;
            Rect frontage = Rect.MinMaxRect(x - clearance, Mathf.Min(0f, curbside) - .3f,
                x + clearance, Mathf.Max(0f, curbside) + .3f);
            foreach (Rect street in layout.Streets)
                if (street.height > street.width && frontage.Overlaps(street))
                    return true;
            foreach (var link in layout.Links)
                if (!link.PavingOnly && frontage.Overlaps(link.Footprint))
                    return true;
            return false;
        }
    }
    private static readonly Vector3 RideFeet = new(-1.7f, .47f, 0f);
    internal static readonly Vector3[] NpcCabinSlots =
    {
        new(.38f, .44f, -.04f),   // 0: Wheelchair bay right inside ramped middle door
        new(2.35f, .46f, -.18f),  // 1: Wide-open rear bay (no seats)
        new(-3.35f, .44f, .02f),  // 2: Front aisle
        new(-2.55f, .44f, -.06f), // 3: Front-mid aisle (ahead of player)
        new(-.75f, .44f, .04f),   // 4: Mid-front aisle (behind player)
        new(1.35f, .45f, .04f),   // 5: Mid-rear aisle
        new(2.65f, .46f, .24f),   // 6: Wide-open rear bay right
        new(3.45f, .48f, -.02f),  // 7: Rear aisle
    };
    private readonly bool[] npcSlotUsed = new bool[8];

    private NeighborhoodTraffic traffic;
    private Stop[] route;
    private Rigidbody body;
    private (Transform Wheel, Quaternion InitialRotation, Vector3 Axle)[] wheels;
    private (Transform Leaf, Vector3 Closed, Vector3 Open)[] doors;
    private Transform rampEsik;
    private Transform rampPanel;
    private BoxCollider rampCollider;
    private float rampSideSign = 1f;
    private float doorProgress;
    private float rampProgress;
    private bool doorsTargetOpen;
    private bool boardedViaRamp;
    private CharacterController passenger;
    private int lastBoarded;
    private Vector3 boardingStart;
    private float boardingProgress;
    private int stoppedAt = -1;
    private int departingStop = -1;
    private Rect bayReservation;
    private bool bayClear;
    private int nextStop;
    private float dwell;
    private float x;
    private float turnTravel;
    private float speed;
    private float wheelAngle;
    private Leg leg;
    private Vector3 position;
    private Quaternion rotation;

    public bool DoorsOpen => stoppedAt >= 0 && dwell > 0f;
    public bool RampDeployed => DoorsOpen && rampProgress > .72f;
    public string CurrentStop => DoorsOpen ? route[stoppedAt].Name : "";
    public float FacingYaw => Quaternion.LookRotation(rotation * Vector3.left).eulerAngles.y;
    internal int StoppedAtIndex => stoppedAt;
    internal float RemainingDwell => dwell;
    internal Transform VehicleTransform => body != null ? body.transform : transform;
    internal static float FrontDoorLocalX => -FrontDoorOffset;
    internal static float RampDoorLocalX => -MiddleDoorOffset;

    internal bool TryReserveNpcSlot(bool wheelchair, out int slotIndex)
    {
        if (wheelchair)
        {
            for (int i = 0; i <= 1; i++)
                if (!npcSlotUsed[i])
                {
                    npcSlotUsed[i] = true;
                    slotIndex = i;
                    return true;
                }
            slotIndex = -1;
            return false;
        }
        for (int i = 2; i < npcSlotUsed.Length; i++)
            if (!npcSlotUsed[i])
            {
                npcSlotUsed[i] = true;
                slotIndex = i;
                return true;
            }
        slotIndex = -1;
        return false;
    }

    internal void ReleaseNpcSlot(int slotIndex)
    {
        if (slotIndex >= 0 && slotIndex < npcSlotUsed.Length)
            npcSlotUsed[slotIndex] = false;
    }

    internal Vector3 NpcSlotLocalPosition(int slotIndex) =>
        slotIndex >= 0 && slotIndex < NpcCabinSlots.Length ? NpcCabinSlots[slotIndex] : NpcCabinSlots[2];

    internal Quaternion NpcSlotLocalRotation(int slotIndex)
    {
        // Face forward (-X in bus local space), with slight natural stance angle for standing riders.
        float yaw = slotIndex <= 1 ? -90f : (slotIndex % 2 == 0 ? -96f : -84f);
        return Quaternion.Euler(0f, yaw, 0f);
    }

    internal void ExtendDwellForNpc(float minSeconds)
    {
        if (stoppedAt >= 0 && dwell > 0f)
            dwell = Mathf.Max(dwell, minSeconds);
    }

    internal static Vector3 PlatformPoint(int index) => Stops[index].Platform;
    internal float HalfLength => BusLength * .5f;
    private float HalfWidth => BusWidth * .5f;
    private float Terminal => NeighborhoodWorld.MapHalfWidth + 44f;

    internal static int StartingStop(int vehicle)
    {
        float target = vehicle switch { 0 => EastStopX, 1 => -70f, _ => WestStopX };
        int direction = vehicle == 1 ? 1 : -1;
        int chosen = 0;
        float distance = float.PositiveInfinity;
        for (int index = 0; index < Stops.Length; index++)
            if (Stops[index].Direction == direction && Mathf.Abs(Stops[index].X - target) < distance)
            {
                chosen = index;
                distance = Mathf.Abs(Stops[index].X - target);
            }
        return chosen;
    }

    internal void Initialize(NeighborhoodTraffic road, Rigidbody bus, List<Transform> wheelHubs, List<Transform> leaves,
        int vehicle, Transform esik = null, Transform panel = null, BoxCollider rampCol = null, float sideSign = 1f)
    {
        traffic = road;
        route = Stops;
        body = bus;
        rampEsik = esik;
        rampPanel = panel;
        rampCollider = rampCol;
        rampSideSign = sideSign;
        wheels = new (Transform, Quaternion, Vector3)[wheelHubs.Count];
        for (int i = 0; i < wheelHubs.Count; i++)
        {
            var wheel = wheelHubs[i];
            Vector3 axle = wheel.parent.InverseTransformDirection(bus.transform.forward);
            wheels[i] = (wheel, wheel.localRotation, axle);
        }

        doors = new (Transform, Vector3, Vector3)[leaves.Count];
        // Each door pair is sorted by its FBX name. Slide the leaves apart along the bus body.
        for (int i = 0; i < leaves.Count; i += 2)
        {
            var first = leaves[i];
            var second = leaves[i + 1];
            Vector3 lengthAxis = bus.transform.right;
            float direction = Mathf.Sign(Vector3.Dot(first.position - second.position, lengthAxis));
            Vector3 travel = lengthAxis * (.66f * direction);
            doors[i] = (first, first.localPosition, first.localPosition + first.parent.InverseTransformVector(travel));
            doors[i + 1] = (second, second.localPosition, second.localPosition - second.parent.InverseTransformVector(travel));
        }
        stoppedAt = StartingStop(vehicle);
        nextStop = (stoppedAt + 1) % route.Length;
        var stop = route[stoppedAt];
        leg = stop.Direction < 0 ? Leg.Westbound : Leg.Eastbound;
        x = stop.X;
        dwell = DwellSeconds - 2.4f * vehicle;
        position = new Vector3(x, .012f, stop.Side * (stop.HasBay ? StopZ : LaneZ));
        rotation = RotationFor(stop.Direction);
        body.position = position;
        body.rotation = rotation;
        SetDoors(true, immediate: true);
    }

    internal bool IsPassenger(CharacterController player) => passenger != null && passenger == player;

    internal Vector3 Checkpoint(CharacterController player) =>
        IsPassenger(player) ? (boardedViaRamp ? route[lastBoarded].RampPlatform : route[lastBoarded].Platform) + Vector3.up * .035f
            : player.transform.position;

    internal bool Prompt(CharacterController player, out string label, out string action)
    {
        if (IsPassenger(player))
        {
            label = DoorsOpen ? route[stoppedAt].Name : $"Sonraki durak · {route[nextStop].Name}";
            action = DoorsOpen ? (boardedViaRamp ? "Rampalı kapıdan in" : "Otobüsten in") : "";
            return true;
        }

        if (DoorsOpen && TryCanBoard(player, stoppedAt, out bool viaRamp))
        {
            label = route[stoppedAt].Name;
            action = viaRamp ? "Rampalı kapıdan bin" : "Otobüse bin";
            return true;
        }

        label = null;
        action = null;
        return false;
    }

    internal static bool WaitingPrompt(CharacterController player, out string label, out string action)
    {
        foreach (var stop in Stops)
        {
            if (!CanReachStop(player, stop) && !CanReachRamp(player, stop))
                continue;
            label = $"D4 · {stop.Name}";
            action = "";
            return true;
        }

        label = null;
        action = null;
        return false;
    }

    internal bool Interact(CharacterController player)
    {
        if (IsPassenger(player))
        {
            if (!DoorsOpen)
                return false;
            Disembark(stoppedAt);
            return true;
        }

        if (passenger != null || !DoorsOpen || !TryCanBoard(player, stoppedAt, out bool viaRamp))
            return false;
        lastBoarded = stoppedAt;
        boardedViaRamp = viaRamp;
        passenger = player;
        boardingStart = body.transform.InverseTransformPoint(player.transform.position);
        boardingProgress = 0f;
        dwell = Mathf.Max(dwell, BoardingDuration + 1.25f);
        passenger.enabled = false;
        PositionPassenger();
        return true;
    }

    internal void Exit(CharacterController player)
    {
        if (IsPassenger(player))
            Disembark(DoorsOpen ? stoppedAt : lastBoarded);
    }

    private bool TryCanBoard(CharacterController player, int index, out bool viaRamp)
    {
        var stop = route[index];
        if (CanReachRamp(player, stop))
        {
            viaRamp = true;
            return true;
        }
        viaRamp = false;
        return CanReachStop(player, stop);
    }

    private static bool CanReachStop(CharacterController player, Stop stop)
    {
        Vector3 delta = player.transform.position - stop.Platform;
        return Mathf.Abs(delta.y) < .75f && Mathf.Abs(delta.x) <= .95f && Mathf.Abs(delta.z) <= 1.25f &&
            player.transform.position.z * stop.Side > stop.Curb - .04f;
    }

    private static bool CanReachRamp(CharacterController player, Stop stop)
    {
        Vector3 delta = player.transform.position - stop.RampPlatform;
        return Mathf.Abs(delta.y) < .85f && Mathf.Abs(delta.x) <= 1.25f && Mathf.Abs(delta.z) <= 1.75f &&
            player.transform.position.z * stop.Side > stop.Curb - .65f;
    }

    private void Disembark(int index)
    {
        var player = passenger;
        passenger = null;
        var exitPoint = boardedViaRamp ? route[index].RampPlatform : route[index].Platform;
        player.transform.position = exitPoint + Vector3.up * .035f;
        Physics.SyncTransforms();
        player.enabled = true;
    }

    private void LateUpdate() => PositionPassenger();

    private void PositionPassenger()
    {
        if (passenger == null)
            return;

        boardingProgress = Mathf.Min(1f, boardingProgress + Time.deltaTime / BoardingDuration);
        float doorX = boardedViaRamp ? -MiddleDoorOffset : -FrontDoorOffset;
        Vector3 rampEntry = new(doorX, .38f, 1.38f);
        Vector3 doorway = new(doorX, RideFeet.y, .75f);
        Vector3 feet;
        if (boardedViaRamp)
        {
            if (boardingProgress < .38f)
                feet = Vector3.Lerp(boardingStart, rampEntry, boardingProgress / .38f);
            else if (boardingProgress < .68f)
                feet = Vector3.Lerp(rampEntry, doorway, (boardingProgress - .38f) / .30f);
            else
                feet = Vector3.Lerp(doorway, RideFeet, (boardingProgress - .68f) / .32f);
        }
        else
        {
            feet = boardingProgress < .55f
                ? Vector3.Lerp(boardingStart, doorway, boardingProgress / .55f)
                : Vector3.Lerp(doorway, RideFeet, (boardingProgress - .55f) / .45f);
        }
        passenger.transform.position = body.transform.TransformPoint(feet);
    }

    private void SetDoors(bool open, bool immediate = false)
    {
        doorsTargetOpen = open;
        if (immediate)
        {
            doorProgress = open ? 1f : 0f;
            rampProgress = open ? 1f : 0f;
            ApplyDoorsAndRamp();
        }
    }

    private void UpdateDoorsAndRamp(float delta)
    {
        bool wantRampOpen = doorsTargetOpen && (!DoorsOpen || dwell > 1.05f);
        if (wantRampOpen)
        {
            doorProgress = Mathf.MoveTowards(doorProgress, 1f, delta * 2.4f);
            if (doorProgress > .25f)
                rampProgress = Mathf.MoveTowards(rampProgress, 1f, delta * .95f);
        }
        else
        {
            rampProgress = Mathf.MoveTowards(rampProgress, 0f, delta * 1.25f);
            if (rampProgress < .35f)
                doorProgress = Mathf.MoveTowards(doorProgress, 0f, delta * 2.2f);
        }
        ApplyDoorsAndRamp();
    }

    private void ApplyDoorsAndRamp()
    {
        if (doors != null)
        {
            float d = Mathf.SmoothStep(0f, 1f, doorProgress);
            foreach (var door in doors)
                door.Leaf.localPosition = Vector3.Lerp(door.Closed, door.Open, d);
        }

        if (rampEsik != null)
        {
            // Phase 1 (0..0.62): hydraulic slide outward from under chassis.
            float slide = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .62f, rampProgress));
            // Phase 2 (0.58..1.0): threshold lifts flush to bus floor & ramp tilts cleanly onto 0.12m sidewalk.
            float deploy = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.58f, 1f, rampProgress));
            float xPos = Mathf.Lerp(-rampSideSign * .066f, rampSideSign * 1.376f, slide);
            float zPos = Mathf.Lerp(.209f, .360f, deploy);
            rampEsik.localPosition = new Vector3(xPos, .40f, zPos);

            if (rampPanel != null)
                rampPanel.localRotation = Quaternion.Euler(Mathf.Lerp(0f, 9.6f, deploy), 0f, 0f);
            if (rampCollider != null)
                rampCollider.enabled = rampProgress > .72f;
        }
    }

    internal bool Touches(Rect footprint)
    {
        var extents = Extents;
        return position.x + extents.x > footprint.xMin - .12f &&
            position.x - extents.x < footprint.xMax + .12f &&
            position.z + extents.y > footprint.yMin - .12f &&
            position.z - extents.y < footprint.yMax + .12f;
    }

    internal bool InIntersection => Mathf.Abs(position.x) - Extents.x < 6.4f &&
        Mathf.Abs(position.z) - Extents.y < 3.4f;

    internal float GapForVehicle(float sign, float center, float currentZ, float upcomingZ, float length, float width, float velocity)
    {
        // Straight running is kept inside its own side of the road by the steering limit.
        // Yielding to a bus in the opposite lane's turning envelope can lock both queues.
        if (sign < 0f ? leg != Leg.Westbound : leg != Leg.Eastbound)
            return float.PositiveInfinity;
        var extents = Extents;
        float lateralGap = Mathf.Max(position.z - Mathf.Max(currentZ, upcomingZ), Mathf.Min(currentZ, upcomingZ) - position.z);
        if (sign == 0f || lateralGap > extents.y + width + .25f)
            return float.PositiveInfinity;
        float ahead = (position.x - center) * sign;
        if (ahead <= 0f)
            return float.PositiveInfinity;
        return ahead - length - extents.x - 2f - velocity * .45f;
    }

    internal bool IsTurning(int direction) => leg == (direction < 0 ? Leg.WestTurn : Leg.EastTurn);

    private Vector2 Extents
    {
        get
        {
            Vector3 facing = rotation * Vector3.left;
            return new Vector2(Mathf.Abs(facing.x) * HalfLength + Mathf.Abs(facing.z) * HalfWidth,
                Mathf.Abs(facing.z) * HalfLength + Mathf.Abs(facing.x) * HalfWidth);
        }
    }

    internal void Advance(float delta)
    {
        if (body == null)
            return;
        if (dwell > 0f)
        {
            dwell = Mathf.Max(0f, dwell - delta);
            UpdateDoorsAndRamp(delta);
            if (dwell == 0f)
            {
                var stop = route[stoppedAt];
                if (stop.HasBay)
                {
                    ReserveDeparture(stop);
                    if (!bayClear)
                    {
                        dwell = .23f;
                        return;
                    }
                    departingStop = stoppedAt;
                }
                stoppedAt = -1;
                SetDoors(false, immediate: true);
            }
            return;
        }
        if (rampProgress > 0f || doorProgress > 0f)
            UpdateDoorsAndRamp(delta);

        Vector3 previous = position;
        if (leg == Leg.WestTurn || leg == Leg.EastTurn)
            AdvanceTurn(delta);
        else
            AdvanceStraight(delta);
        if ((position - previous).sqrMagnitude <= .0000001f)
            return;

        var direction = (position - previous).normalized;
        rotation = Quaternion.LookRotation(direction, Vector3.up) * Quaternion.Euler(0f, 90f, 0f);
        if (Mathf.Abs(x) < Terminal - 9f)
        {
            int sign = direction.x > 0f ? 1 : -1;
            float offset = Mathf.Abs(position.z);
            // Bound both ends of the angled hull inside its traffic lane and platform edge.
            float clearance = Mathf.Min(BoardingCurbZ - offset - .10f, offset - .12f) - HalfWidth;
            float limit = Mathf.Asin(Mathf.Clamp01(clearance / HalfLength)) * Mathf.Rad2Deg;
            float steering = Vector3.SignedAngle(Vector3.right * sign, direction, Vector3.up);
            rotation = Quaternion.AngleAxis(Mathf.Clamp(steering, -limit, limit), Vector3.up) * RotationFor(sign);
        }
        if (stoppedAt >= 0)
            rotation = RotationFor(route[stoppedAt].Direction);
        body.MovePosition(position);
        body.MoveRotation(rotation);
        wheelAngle = Mathf.Repeat(wheelAngle + Vector3.Distance(position, previous) / .47f * Mathf.Rad2Deg, 360f);
        foreach (var wheel in wheels)
            wheel.Wheel.localRotation = Quaternion.AngleAxis(wheelAngle, wheel.Axle) * wheel.InitialRotation;
    }

    private void AdvanceStraight(float delta)
    {
        int direction = leg == Leg.Westbound ? -1 : 1;
        var upcoming = route[nextStop];
        bool serviceStop = upcoming.Direction == direction;
        float destination = serviceStop ? upcoming.X : direction * Terminal;
        float gap = Mathf.Min(Mathf.Max(0f, (destination - x) * direction),
            BayManeuverGap(serviceStop, upcoming));
        if (!serviceStop && traffic.TerminalIsBusy(this, direction))
            gap = Mathf.Min(gap, Mathf.Max(0f, (destination - x) * direction - BusLength - 2f));
        var extents = Extents;
        float upcomingZ = RoadZ(x + direction * 1.4f, direction);
        gap = Mathf.Min(gap, traffic.TransitGap(this, direction, x, position.z, upcomingZ, extents.x, extents.y, speed));
        float speedLimit = departingStop >= 0 || serviceStop && Mathf.Abs(destination - x) < 15f ? 4.5f : ServiceSpeed;
        float target = Mathf.Min(speedLimit, Mathf.Sqrt(2f * 2.6f * Mathf.Max(0f, gap)));
        speed = Mathf.MoveTowards(speed, target, (target < speed ? 3.8f : 1.75f) * delta);
        float advance = Mathf.Min(speed * delta, Mathf.Max(0f, gap));
        x += direction * advance;
        position = new Vector3(x, .012f, RoadZ(x, direction));
        if (Mathf.Abs(destination - x) >= .008f)
            return;

        x = destination;
        if (serviceStop)
        {
            speed = 0f;
            ClearBayReservation();
            stoppedAt = nextStop;
            nextStop = (nextStop + 1) % route.Length;
            dwell = DwellSeconds;
            position = new Vector3(x, .012f, upcoming.Side * (upcoming.HasBay ? StopZ : LaneZ));
            SetDoors(true);
            return;
        }

        leg = direction < 0 ? Leg.WestTurn : Leg.EastTurn;
        turnTravel = 0f;
    }

    internal float QueueGapAtBay(Vector3 direction, float coordinate, float halfLength)
    {
        if (bayReservation.width <= 0f || direction.x != -Mathf.Sign(bayReservation.center.y))
            return float.PositiveInfinity;
        float entry = direction.x > 0f ? bayReservation.xMin : -bayReservation.xMax;
        float front = coordinate + halfLength;
        return front <= entry ? Mathf.Max(0f, entry - front - 1.1f) : float.PositiveInfinity;
    }

    private float BayManeuverGap(bool approaching, Stop destination)
    {
        if (departingStop >= 0)
        {
            var stop = route[departingStop];
            if ((x - stop.X) * stop.Direction >= 11.6f)
            {
                departingStop = -1;
                ClearBayReservation();
            }
            else
            {
                ReserveDeparture(stop);
                return bayClear ? float.PositiveInfinity : 0f;
            }
        }

        float remaining = (destination.X - x) * destination.Direction;
        if (approaching && destination.HasBay && remaining <= 25f)
        {
            ReserveBay(destination, -12.7f, 7.2f);
            if (!bayClear)
                return Mathf.Max(0f, remaining - 18.85f);
        }
        return float.PositiveInfinity;
    }

    private void ReserveDeparture(Stop stop) => ReserveBay(stop, -7f, 15.6f);

    private void ReserveBay(Stop stop, float behind, float ahead)
    {
        if (bayReservation.width <= 0f)
        {
            float from = stop.X + behind * stop.Direction;
            float to = stop.X + ahead * stop.Direction;
            bayReservation = Rect.MinMaxRect(Mathf.Min(from, to), stop.Side > 0f ? 0f : -3.4f,
                Mathf.Max(from, to), stop.Side > 0f ? 3.4f : 0f);
        }
        if (!bayClear)
            bayClear = traffic.TransitBayIsClear(this, bayReservation);
    }

    private void ClearBayReservation()
    {
        bayReservation = default;
        bayClear = false;
    }

    private float RoadZ(float roadX, int direction)
    {
        float outer = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Terminal - 9f, Terminal, Mathf.Abs(roadX)));
        float lateral = Mathf.Lerp(LaneZ, TurnRadius, outer);
        foreach (var stop in route)
        {
            if (!stop.HasBay || stop.Direction != direction)
                continue;
            float taper = Mathf.Min(9.1f, stop.HalfBayLength - 1.4f);
            float approach = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(.25f, taper, Mathf.Abs(roadX - stop.X)));
            lateral = Mathf.Max(lateral, Mathf.Lerp(LaneZ, StopZ, approach));
        }
        return -direction * lateral;
    }

    private static Quaternion RotationFor(int direction) => Quaternion.Euler(0f, direction > 0 ? 180f : 0f, 0f);

    private void AdvanceTurn(float delta)
    {
        bool west = leg == Leg.WestTurn;
        speed = Mathf.MoveTowards(speed, 3.6f, delta * 2f);
        turnTravel = Mathf.Min(turnTravel + speed * delta, Mathf.PI * TurnRadius);
        float angle = (west ? Mathf.PI * .5f : -Mathf.PI * .5f) + turnTravel / TurnRadius;
        position = new Vector3(x + TurnRadius * Mathf.Cos(angle), .012f, TurnRadius * Mathf.Sin(angle));
        if (turnTravel < Mathf.PI * TurnRadius)
            return;
        leg = west ? Leg.Eastbound : Leg.Westbound;
    }
}
