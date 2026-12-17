using System.Collections.Generic;
using UnityEngine;
using static NeighborhoodWorld;

internal sealed partial class NeighborhoodResidents
{
    internal const int BusCommuterTotal = 9;
    internal const int BusCommuterDisabledCount = 5;

    private enum CommuterState
    {
        WaitingAtStop,
        Boarding,
        Riding,
        Disembarking,
        StrollingAtStop
    }

    private sealed class BusCommuter
    {
        public Resident Person;
        public Collider[] Colliders;
        public bool UsesRamp;
        public bool IsWheelchair;
        public CommuterState State;
        public int StopIndex;
        public int LastSeenStop = -1;
        public int StopsRemaining;
        public int SlotIndex = -1;
        public NeighborhoodTransit Bus;
        public float Progress;
        public float StateTimer;
        public float BoardDelay;
        public float WaitOffsetX;
        public Vector3 StartLocal;
        public Vector3 TargetLocal;
        public Vector3 StrollTarget;
        public Vector3 RideLocalPos;
        public Quaternion RideLocalRot;
    }

    private readonly List<BusCommuter> busCommuters = new(BusCommuterTotal);

    private void BuildBusCommuters()
    {
        busCommuters.Clear();
        var stops = NeighborhoodTransit.Stops;
        if (stops == null || stops.Length == 0)
            return;

        // Pick prominent bay stops first so commuters are immediately visible at main D4 stops in every city.
        var bayStops = new List<int>(stops.Length);
        for (int i = 0; i < stops.Length; i++)
            if (stops[i].HasBay)
                bayStops.Add(i);
        if (bayStops.Count == 0)
            for (int i = 0; i < stops.Length; i++)
                bayStops.Add(i);

        int StopAt(int k) => bayStops[k % bayStops.Count];

        var tire = Surface("Yolcu sandalye lastiği", new Color32(38, 43, 49, 255));
        var metal = Surface("Yolcu sandalye çerçevesi", new Color32(155, 170, 179, 255));

        // 4 sağlıklı (normal) D4 otobüs yolcusu (ön kapıdan biner/iner)
        SpawnWalkingCommuter("Burak", ResidentRole.Adult, "Adam1", 1.0f, 1.15f, StopAt(0), usesRamp: false, waitOffsetX: -.62f, delay: .25f);
        SpawnWalkingCommuter("Selma", ResidentRole.Adult, "Woman1", .98f, 1.12f, StopAt(1), usesRamp: false, waitOffsetX: .58f, delay: .20f);
        SpawnWalkingCommuter("Gökhan", ResidentRole.Adult, "Adam3", 1.01f, 1.16f, StopAt(2), usesRamp: false, waitOffsetX: -.58f, delay: .30f);
        SpawnWalkingCommuter("Nehir", ResidentRole.Adult, "Woman2", .97f, 1.14f, StopAt(3), usesRamp: false, waitOffsetX: .55f, delay: .25f);

        // 5 engelli D4 otobüs yolcusu (tekerlekli sandalye, beyaz baston, işitme cihazlı, koltuk değnekli)
        SpawnWheelchairCommuter("Aylin", "Woman1", "ManuelSandalye", Drive.Push, 1.05f,
            new Color32(34, 146, 172, 255), 1.23f, new(0f, .76f, -.103f), new(.112f, .357f, .455f), new(.32f, .78f, -.045f),
            StopAt(0), tire, metal, waitOffsetX: .0f, delay: .45f);
        SpawnWheelchairCommuter("Tarık", "Adam4", "AkuluSandalye", Drive.Motor, 1.15f,
            new Color32(58, 126, 198, 255), 1.57f, new(0f, .695f, -.198f), new(.115f, .397f, .384f), new(.275f, 1f, .135f),
            StopAt(2), tire, metal, waitOffsetX: .0f, delay: .50f);

        SpawnWalkingCommuter("Kerem", ResidentRole.WhiteCaneUser, "Adam2", 1.0f, .90f, StopAt(1), usesRamp: true, waitOffsetX: .65f, delay: .85f);
        SpawnWalkingCommuter("Zeynep", ResidentRole.DeafCitizen, "Woman2", .98f, 1.06f, StopAt(3), usesRamp: false, waitOffsetX: -.62f, delay: .75f);
        SpawnWalkingCommuter("Hakan", ResidentRole.ForearmCrutchUser, "Adam4", 1.0f, .78f, StopAt(0), usesRamp: true, waitOffsetX: -.78f, delay: 1.45f);
    }

    private void SpawnWalkingCommuter(string name, ResidentRole role, string modelId, float scale, float speed,
        int stopIndex, bool usesRamp, float waitOffsetX, float delay)
    {
        Vector3 waitPos = StopWaitPoint(stopIndex, usesRamp, waitOffsetX);
        Vector2 p0 = new(waitPos.x, waitPos.z);
        Vector2 p1 = p0 + new Vector2(NeighborhoodTransit.Stops[stopIndex].Direction * .5f, 0f);
        var person = AddResident(name, role, modelId, scale, speed, 1.25f, false, p0, p1);
        RegisterCommuter(person, stopIndex, usesRamp, isWheelchair: false, waitOffsetX, delay);
    }

    private void SpawnWheelchairCommuter(string name, string character, string asset, Drive drive, float speed,
        Color32 color, float height, Vector3 hips, Vector3 ankle, Vector3 hand, int stopIndex,
        Material tire, Material metal, float waitOffsetX, float delay)
    {
        Vector3 waitPos = StopWaitPoint(stopIndex, usesRamp: true, waitOffsetX);
        Vector2 p0 = new(waitPos.x, waitPos.z);
        Vector2 p1 = p0 + new Vector2(NeighborhoodTransit.Stops[stopIndex].Direction * .5f, 0f);
        var person = AddMobilityUser(name, character, asset, drive, speed, color, height, hips, ankle, hand,
            new[] { p0, p1 }, tire, metal);
        person.NightThreshold = 1.25f;
        RegisterCommuter(person, stopIndex, usesRamp: true, isWheelchair: true, waitOffsetX, delay);
    }

    private void RegisterCommuter(Resident person, int stopIndex, bool usesRamp, bool isWheelchair,
        float waitOffsetX, float delay)
    {
        person.BusCommuter = true;
        Vector3 waitPos = StopWaitPoint(stopIndex, usesRamp, waitOffsetX);
        waitPos.y = FloorAt(person, waitPos);
        person.Feet = waitPos;
        person.Body.position = waitPos;
        person.Body.rotation = StopFacing(stopIndex);

        var commuter = new BusCommuter
        {
            Person = person,
            Colliders = person.Body.GetComponentsInChildren<Collider>(true),
            UsesRamp = usesRamp,
            IsWheelchair = isWheelchair,
            State = CommuterState.WaitingAtStop,
            StopIndex = stopIndex,
            WaitOffsetX = waitOffsetX,
            BoardDelay = delay,
            StateTimer = delay
        };
        busCommuters.Add(commuter);
    }

    private static Vector3 StopWaitPoint(int stopIndex, bool usesRamp, float offsetX)
    {
        var stop = NeighborhoodTransit.Stops[stopIndex];
        Vector3 anchor = usesRamp ? stop.RampPlatform : stop.Platform;
        // Stand slightly back from the yellow curb mark so the deployed ramp and player have full clearance.
        float backZ = usesRamp ? .72f : .48f;
        return new Vector3(anchor.x + offsetX, anchor.y, anchor.z + stop.Side * backZ);
    }

    private static Quaternion StopFacing(int stopIndex)
    {
        var stop = NeighborhoodTransit.Stops[stopIndex];
        return Quaternion.LookRotation(new Vector3(0f, 0f, -stop.Side));
    }

    private bool IsCommuterInTransit(Resident person)
    {
        for (int i = 0; i < busCommuters.Count; i++)
        {
            var c = busCommuters[i];
            if (c.Person == person)
                return c.State is CommuterState.Boarding or CommuterState.Riding or CommuterState.Disembarking;
        }
        return false;
    }

    private void UpdateBusCommuters(float step)
    {
        if (busCommuters.Count == 0)
            return;
        var activeBuses = NeighborhoodWorld.ActiveBuses;
        if (activeBuses == null || activeBuses.Count == 0)
            return;

        for (int i = 0; i < busCommuters.Count; i++)
        {
            var c = busCommuters[i];
            var person = c.Person;
            if (person == null || person.Body == null)
                continue;

            if (person == speaking && c.State is CommuterState.WaitingAtStop or CommuterState.StrollingAtStop)
            {
                person.Visual.Signing = person.Role == ResidentRole.DeafCitizen;
                Pose(person, 0f, step);
                continue;
            }

            switch (c.State)
            {
                case CommuterState.WaitingAtStop:
                    UpdateWaitingCommuter(c, activeBuses, step);
                    break;
                case CommuterState.Boarding:
                    UpdateBoardingCommuter(c, step);
                    break;
                case CommuterState.Riding:
                    UpdateRidingCommuter(c, step);
                    break;
                case CommuterState.Disembarking:
                    UpdateDisembarkingCommuter(c, step);
                    break;
                case CommuterState.StrollingAtStop:
                    UpdateStrollingCommuter(c, step);
                    break;
            }
        }
    }

    private void UpdateWaitingCommuter(BusCommuter c, IReadOnlyList<NeighborhoodTransit> activeBuses, float step)
    {
        var person = c.Person;
        person.Visual.Signing = false;
        Quaternion faceRoad = StopFacing(c.StopIndex);
        person.Body.MoveRotation(Quaternion.RotateTowards(person.Body.rotation, faceRoad, 160f * step));
        Pose(person, 0f, step);

        if (c.StateTimer > 0f)
        {
            c.StateTimer -= step;
            return;
        }

        for (int b = 0; b < activeBuses.Count; b++)
        {
            var bus = activeBuses[b];
            if (bus == null || !bus.DoorsOpen || bus.StoppedAtIndex != c.StopIndex)
                continue;
            if (bus.RemainingDwell < 2.4f)
                continue;
            if (c.UsesRamp && !bus.RampDeployed)
                continue;
            if (!bus.TryReserveNpcSlot(c.IsWheelchair, out int slot))
                continue;

            c.Bus = bus;
            c.SlotIndex = slot;
            c.LastSeenStop = c.StopIndex;
            c.StopsRemaining = 1 + (Mathf.Abs(person.DisplayName.GetHashCode() + bus.StoppedAtIndex) % 2);
            c.Progress = 0f;
            c.StartLocal = bus.VehicleTransform.InverseTransformPoint(person.Feet);
            c.TargetLocal = bus.NpcSlotLocalPosition(slot);
            c.RideLocalPos = c.StartLocal;
            c.RideLocalRot = Quaternion.Inverse(bus.VehicleTransform.rotation) * person.Body.rotation;
            c.State = CommuterState.Boarding;
            SetCommuterColliders(c, false);
            bus.ExtendDwellForNpc(c.UsesRamp ? 3.2f : 2.6f);
            return;
        }
    }

    private void UpdateBoardingCommuter(BusCommuter c, float step)
    {
        if (c.Bus == null)
        {
            ResetCommuterToStop(c, c.StopIndex);
            return;
        }

        float duration = c.UsesRamp ? 2.05f : 1.55f;
        float prev = c.Progress;
        c.Progress = Mathf.Min(1f, c.Progress + step / duration);
        if (c.Progress < 1f)
            c.Bus.ExtendDwellForNpc(1.65f);

        Vector3 prevPos = EvaluateCommuterPath(c, prev, boarding: true);
        Vector3 nextPos = EvaluateCommuterPath(c, c.Progress, boarding: true);
        Vector3 delta = nextPos - prevPos;
        float moved = new Vector2(delta.x, delta.z).magnitude;

        c.RideLocalPos = nextPos;
        Vector3 flatDir = new(delta.x, 0f, delta.z);
        if (flatDir.sqrMagnitude > .00001f)
            c.RideLocalRot = Quaternion.RotateTowards(c.RideLocalRot, Quaternion.LookRotation(flatDir), 360f * step);

        ApplyCommuterMotionAnim(c, moved, step);

        if (c.Progress >= 1f)
        {
            c.RideLocalPos = c.TargetLocal;
            c.RideLocalRot = c.Bus.NpcSlotLocalRotation(c.SlotIndex);
            c.State = CommuterState.Riding;
            c.StateTimer = 0f;
        }
    }

    private void UpdateRidingCommuter(BusCommuter c, float step)
    {
        if (c.Bus == null)
        {
            ResetCommuterToStop(c, c.StopIndex);
            return;
        }

        c.RideLocalPos = c.Bus.NpcSlotLocalPosition(c.SlotIndex);
        c.RideLocalRot = Quaternion.RotateTowards(c.RideLocalRot, c.Bus.NpcSlotLocalRotation(c.SlotIndex), 220f * step);
        ApplyCommuterMotionAnim(c, 0f, step);

        int stoppedAt = c.Bus.StoppedAtIndex;
        if (c.Bus.DoorsOpen && stoppedAt >= 0)
        {
            if (stoppedAt != c.LastSeenStop)
            {
                c.LastSeenStop = stoppedAt;
                c.StopsRemaining--;
            }

            if (c.StopsRemaining <= 0 && c.Bus.RemainingDwell > 2.2f && (!c.UsesRamp || c.Bus.RampDeployed))
            {
                c.StopIndex = stoppedAt;
                c.StartLocal = c.RideLocalPos;
                Vector3 exitWorld = StopWaitPoint(stoppedAt, c.UsesRamp, c.WaitOffsetX);
                c.TargetLocal = c.Bus.VehicleTransform.InverseTransformPoint(exitWorld);
                c.Progress = 0f;
                c.State = CommuterState.Disembarking;
                c.Bus.ExtendDwellForNpc(c.UsesRamp ? 3.2f : 2.6f);
            }
        }
    }

    private void UpdateDisembarkingCommuter(BusCommuter c, float step)
    {
        if (c.Bus == null)
        {
            ResetCommuterToStop(c, c.StopIndex);
            return;
        }

        float duration = c.UsesRamp ? 2.05f : 1.55f;
        float prev = c.Progress;
        c.Progress = Mathf.Min(1f, c.Progress + step / duration);
        if (c.Progress < 1f)
            c.Bus.ExtendDwellForNpc(1.65f);

        Vector3 prevPos = EvaluateCommuterPath(c, prev, boarding: false);
        Vector3 nextPos = EvaluateCommuterPath(c, c.Progress, boarding: false);
        Vector3 delta = nextPos - prevPos;
        float moved = new Vector2(delta.x, delta.z).magnitude;

        c.RideLocalPos = nextPos;
        Vector3 flatDir = new(delta.x, 0f, delta.z);
        if (flatDir.sqrMagnitude > .00001f)
            c.RideLocalRot = Quaternion.RotateTowards(c.RideLocalRot, Quaternion.LookRotation(flatDir), 360f * step);

        ApplyCommuterMotionAnim(c, moved, step);

        if (c.Progress >= 1f)
        {
            Vector3 worldExit = c.Bus.VehicleTransform.TransformPoint(c.TargetLocal);
            worldExit.y = FloorAt(c.Person, worldExit);
            c.Bus.ReleaseNpcSlot(c.SlotIndex);
            c.Bus = null;
            c.SlotIndex = -1;
            c.Person.Feet = worldExit;
            c.Person.Body.position = worldExit;
            SetCommuterColliders(c, true);

            // Walk a short stretch along the stop sidewalk before returning to wait for the next D4 bus.
            var stop = NeighborhoodTransit.Stops[c.StopIndex];
            float strollDelta = (c.UsesRamp ? -1.8f : 1.9f) * stop.Direction;
            c.StrollTarget = new Vector3(worldExit.x + strollDelta, worldExit.y, worldExit.z);
            c.State = CommuterState.StrollingAtStop;
            c.StateTimer = 7.5f + (Mathf.Abs(c.Person.DisplayName.GetHashCode()) % 5);
        }
    }

    private void UpdateStrollingCommuter(BusCommuter c, float step)
    {
        var person = c.Person;
        c.StateTimer -= step;
        Vector3 goal = c.StateTimer > 3.2f ? c.StrollTarget : StopWaitPoint(c.StopIndex, c.UsesRamp, c.WaitOffsetX);
        goal.y = FloorAt(person, goal);
        Vector3 delta = goal - person.Feet;
        delta.y = 0f;
        float dist = delta.magnitude;
        float moved = 0f;
        if (dist > .06f)
        {
            Vector3 dir = delta / dist;
            person.Body.MoveRotation(Quaternion.RotateTowards(person.Body.rotation, Quaternion.LookRotation(dir), 220f * step));
            moved = Mathf.Min(dist, person.Speed * .72f * step);
            Vector3 next = person.Feet + dir * moved;
            next.y = FloorAt(person, next);
            person.Feet = next;
            person.Body.MovePosition(next);
        }
        else if (c.StateTimer <= 0f)
        {
            c.State = CommuterState.WaitingAtStop;
            c.StateTimer = c.BoardDelay;
        }
        ApplyCommuterMotionAnim(c, moved, step);
    }

    private void SyncRidingCommuters()
    {
        for (int i = 0; i < busCommuters.Count; i++)
        {
            var c = busCommuters[i];
            if (c.Bus == null || c.Person?.Body == null)
                continue;
            if (c.State is not (CommuterState.Boarding or CommuterState.Riding or CommuterState.Disembarking))
                continue;

            var busTf = c.Bus.VehicleTransform;
            Vector3 worldPos = busTf.TransformPoint(c.RideLocalPos);
            Quaternion worldRot = busTf.rotation * c.RideLocalRot;
            c.Person.Feet = worldPos;
            c.Person.Body.transform.SetPositionAndRotation(worldPos, worldRot);
        }
    }

    private static Vector3 EvaluateCommuterPath(BusCommuter c, float t, bool boarding)
    {
        float doorX = c.UsesRamp ? NeighborhoodTransit.RampDoorLocalX : NeighborhoodTransit.FrontDoorLocalX;
        Vector3 p0, p1, p2, p3, p4;
        if (c.UsesRamp)
        {
            // Smooth sidewalk -> ramp foot -> ramp threshold -> middle doorway -> wheelchair bay / cabin slot.
            p0 = boarding ? c.StartLocal : c.TargetLocal;
            p1 = new Vector3(doorX, .15f, 2.28f);
            p2 = new Vector3(doorX, .39f, 1.32f);
            p3 = new Vector3(doorX, .44f, .55f);
            p4 = boarding ? c.TargetLocal : c.StartLocal;
        }
        else
        {
            // Smooth sidewalk -> front step -> front doorway -> aisle -> cabin slot.
            p0 = boarding ? c.StartLocal : c.TargetLocal;
            p1 = new Vector3(doorX, .30f, 1.42f);
            p2 = new Vector3(doorX, .44f, .64f);
            Vector3 slotRef = boarding ? c.TargetLocal : c.StartLocal;
            p3 = new Vector3(Mathf.Lerp(doorX, slotRef.x, .45f), .44f, .06f);
            p4 = slotRef;
        }

        float u = boarding ? t : 1f - t;
        if (u < .24f)
            return Vector3.Lerp(p0, p1, Mathf.SmoothStep(0f, 1f, u / .24f));
        if (u < .52f)
            return Vector3.Lerp(p1, p2, Mathf.SmoothStep(0f, 1f, (u - .24f) / .28f));
        if (u < .74f)
            return Vector3.Lerp(p2, p3, Mathf.SmoothStep(0f, 1f, (u - .52f) / .22f));
        return Vector3.Lerp(p3, p4, Mathf.SmoothStep(0f, 1f, (u - .74f) / .26f));
    }

    private void ApplyCommuterMotionAnim(BusCommuter c, float moved, float step)
    {
        var person = c.Person;
        if (person.Mobility != null)
        {
            if (moved > .0001f)
                person.Mobility.Roll(moved, 0f);
            Pose(person, moved, step);
        }
        else
        {
            Pose(person, moved, step);
        }
    }

    private void ResetCommuterToStop(BusCommuter c, int stopIndex)
    {
        if (c.Bus != null)
            c.Bus.ReleaseNpcSlot(c.SlotIndex);
        c.Bus = null;
        c.SlotIndex = -1;
        c.StopIndex = stopIndex;
        c.State = CommuterState.WaitingAtStop;
        c.StateTimer = c.BoardDelay;
        Vector3 pos = StopWaitPoint(stopIndex, c.UsesRamp, c.WaitOffsetX);
        pos.y = FloorAt(c.Person, pos);
        c.Person.Feet = pos;
        c.Person.Body.position = pos;
        c.Person.Body.rotation = StopFacing(stopIndex);
        SetCommuterColliders(c, true);
    }

    private static void SetCommuterColliders(BusCommuter c, bool enabled)
    {
        if (c.Colliders == null)
            return;
        for (int i = 0; i < c.Colliders.Length; i++)
            if (c.Colliders[i] != null)
                c.Colliders[i].enabled = enabled;
    }
}
