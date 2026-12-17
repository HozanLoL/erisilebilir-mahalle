using UnityEngine;
using static NeighborhoodWorld;

internal sealed partial class NeighborhoodResidents
{
    private static void OfferRest(Resident person)
    {
        if (!person.MayRest)
            return;
        var seat = FindBench(person.Feet, null, 2.7f);
        if (seat != null && seat.Take(person))
        {
            person.Bench = seat;
            person.RestTime = -1f;
            person.BenchTime = 0f;
        }
    }

    private void UpdateRest(Resident person, float step)
    {
        var seat = person.Bench;
        if (!seat.Active)
        {
            FinishRest(person);
            return;
        }

        Vector3 approach = seat.Approach;
        approach.y = FloorAt(person, approach);
        if (person.RestTime < 0f)
        {
            person.BenchTime += step;
            Vector3 flat = Vector3.ProjectOnPlane(approach - person.Feet, Vector3.up);
            if (flat.sqrMagnitude < .055f * .055f)
            {
                person.RestTime = 0f;
                return;
            }
            Vector3 direction = flat.normalized;
            Vector3 next = person.Feet + Vector3.ClampMagnitude(flat, person.Speed * step);
            next.y = FloorAt(person, next);
            if (!TryStep(person, ref next, direction))
            {
                Pose(person, 0f, step);
                if (person.BenchTime > 4.5f)
                    FinishRest(person);
                return;
            }

            var turn = Quaternion.RotateTowards(person.Body.rotation, Quaternion.LookRotation(direction), step * 310f);
            float distance = HorizontalDistance(person.Feet, next);
            person.Feet = next;
            person.Body.MovePosition(next);
            person.Body.MoveRotation(turn);
            Pose(person, distance, step);
            return;
        }

        const float rest = 7f;
        const float transition = .65f;
        person.RestTime += step;
        if (person.RestTime >= rest + transition && !CanStep(person, approach, seat.Facing))
            person.RestTime = rest;
        if (person.RestTime >= rest + transition)
        {
            FinishRest(person);
            return;
        }

        float blend = Mathf.SmoothStep(0f, 1f, Mathf.Min(person.RestTime, rest + transition - person.RestTime) / transition);
        Vector3 seatedFeet = seat.Seat;
        seatedFeet.y = approach.y;
        person.Feet = Vector3.Lerp(approach, seatedFeet, blend);
        person.Body.MovePosition(person.Feet);
        person.Body.MoveRotation(Quaternion.RotateTowards(person.Body.rotation, Quaternion.LookRotation(seat.Facing), step * 400f));
        SetActivityPose(person);
        person.Visual.SitOnBench(blend, (seat.Seat.y - approach.y) / person.Scale + .105f, elapsed);
    }

    private void FinishRest(Resident person)
    {
        var seat = person.Bench;
        if (person.RestTime >= 0f && seat.Bench != null)
        {
            Vector3 approach = seat.Approach;
            approach.y = FloorAt(person, approach);
            person.Feet = approach;
            person.Body.position = approach;
        }
        seat.Release(person);
        person.Bench = null;
        person.Pause = .16f;
        Pose(person, 0f, 1f);
    }
}
