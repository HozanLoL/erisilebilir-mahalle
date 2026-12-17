using System.Collections.Generic;
using UnityEngine;

internal sealed partial class NeighborhoodResidents
{
    private enum Drive { Push, Motor, Walker }

    private sealed class MobilityMotion
    {
        public Drive Mode;
        public Transform Frame;
        public Vector3 Origin, HalfSize, Hand, Ankle;
        public readonly List<(Transform Hub, Vector3 Axis, float Offset, float DegreesPerMetre)> Wheels = new();
        public float Cycle;

        public void Roll(float distance, float turnRadians)
        {
            foreach (var wheel in Wheels)
            {
                // During a turn the outer wheel travels farther than the inner one.
                float travel = distance - wheel.Offset * turnRadians;
                wheel.Hub.Rotate(wheel.Axis, travel * wheel.DegreesPerMetre, Space.Self);
            }
        }
    }

    private bool ClearEquipment(Resident person, Vector3 feet, Quaternion facing)
    {
        var size = person.Mobility.HalfSize;
        var center = feet + Vector3.up * (size.y + .07f);
        int count = Physics.OverlapBoxNonAlloc(center, size, obstructions, facing,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
            if (obstructions[i].attachedRigidbody != person.Body)
                return false;
        return true;
    }

    private static void AnimateMobility(Resident person)
    {
        var motion = person.Mobility;
        if (motion.Mode == Drive.Motor)
            return;
        float blend = person.WalkBlend;
        float cycle = motion.Cycle;
        var hand = motion.Hand;
        if (motion.Mode == Drive.Walker)
        {
            // Lift and plant the frame, then advance the feet one at a time.
            float lift = Mathf.Clamp01(cycle * 3f);
            Vector3 offset = new Vector3(0f, .045f * Mathf.Sin(lift * Mathf.PI),
                .30f * (Mathf.SmoothStep(0f, 1f, lift) - cycle - .33f)) * blend;
            motion.Frame.localPosition = motion.Origin + offset;
            hand += offset;
            for (int i = 0; i < 2; i++)
            {
                float swing = Mathf.Clamp01(cycle * 3f - 1f - i);
                var foot = motion.Ankle;
                if (i == 0)
                    foot.x = -foot.x;
                foot.z += (.30f * (Mathf.SmoothStep(0f, 1f, swing) - cycle) + i * .10f) * blend;
                foot.y += .048f * Mathf.Sin(swing * Mathf.PI) * blend;
                SetFoot(person, i, foot);
            }
        }
        else
        {
            float stroke = cycle * Mathf.PI * 2f;
            hand.z += .158f * Mathf.Sin(stroke) * blend;
            hand.y += (.052f * Mathf.Max(0f, -Mathf.Cos(stroke)) - .027f * Mathf.Abs(Mathf.Sin(stroke))) * blend;
        }
        SetHand(person, 0, new Vector3(-hand.x, hand.y, hand.z));
        SetHand(person, 1, hand);
    }
}
