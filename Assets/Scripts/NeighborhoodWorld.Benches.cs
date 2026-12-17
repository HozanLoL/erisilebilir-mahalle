using System.Collections.Generic;
using UnityEngine;

public static partial class NeighborhoodWorld
{
    internal sealed class BenchSeat
    {
        internal readonly Transform Bench;
        private readonly float offset;
        private object occupant;

        internal BenchSeat(Transform bench, float offset)
        {
            Bench = bench;
            this.offset = offset;
        }

        internal bool Active => Bench != null && Bench.gameObject.activeInHierarchy;
        internal bool Free => Active && occupant == null;
        internal Vector3 Seat => Bench.TransformPoint(offset, .478f, .012f);
        internal Vector3 Approach => Bench.TransformPoint(offset, .015f, -.76f);
        internal Vector3 Facing => -Bench.forward;

        internal bool Take(object visitor)
        {
            if (!Free)
                return false;
            occupant = visitor;
            return true;
        }

        internal void Release(object visitor)
        {
            if (ReferenceEquals(occupant, visitor))
                occupant = null;
        }
    }

    private static readonly List<BenchSeat> benches = new();

    private static void RegisterBench(Transform bench)
    {
        benches.Add(new BenchSeat(bench, -.365f));
        benches.Add(new BenchSeat(bench, .365f));
    }

    private static void ForgetBenches(Transform parent) => benches.RemoveAll(seat => seat.Bench == null || seat.Bench.IsChildOf(parent));

    internal static BenchSeat FindBench(Vector3 from, Vector3? lookDirection, float range)
    {
        BenchSeat result = null;
        float best = range * range;
        foreach (var seat in benches)
        {
            if (!seat.Free)
                continue;
            Vector3 delta = seat.Seat - from;
            if (Mathf.Abs(delta.y) >= 1.15f)
                continue;
            delta.y = 0f;
            float distance = delta.sqrMagnitude;
            if (distance >= best || lookDirection.HasValue &&
                (Vector3.Dot(delta, seat.Facing) > .13f || distance > .12f && Vector3.Dot(delta.normalized, lookDirection.Value) < .67f))
                continue;
            result = seat;
            best = distance;
        }
        return result;
    }
}
