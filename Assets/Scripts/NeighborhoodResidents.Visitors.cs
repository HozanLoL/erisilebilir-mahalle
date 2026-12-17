using UnityEngine;

internal sealed partial class NeighborhoodResidents
{
    private Resident visitor;
    private Vector2? visitorDestination;
    private Vector3 visitorAttention;
    private Vector3 visitorInterest;
    private Quaternion visitorHead;
    private float visitorArrivedAt;
    private float visitorDetourAngle;
    private float visitorDetourTime;
    private float visitorLookOffset;
    private bool visitorAtStop;
    private static readonly float[] VisitorAvoidance = { 0f, 40f, -40f, 72f, -72f };

    internal bool HasVisitor => visitor != null;
    internal Vector3 VisitorPosition => visitor.Feet;

    internal void ReceiveVisitor(int contact, Vector2 point)
    {
        RemoveVisitor();
        visitor = AddResident(MunicipalTour.Contacts[contact].Name, ResidentRole.Adult,
            contact == 0 ? "Woman2" : "Adam1", contact == 0 ? 1.025f : 1.09f, 1.43f, 1.1f, false,
            point, point + Vector2.right);
        visitorHead = Quaternion.identity;
        visitorAttention = visitor.Feet + new Vector3(4f, 0f, 0f);
        visitorInterest = visitor.Feet + new Vector3(4f, 1.25f, 2f);
        visitorLookOffset = contact * 1.6f;
        people.Remove(visitor);
    }

    internal void RemoveVisitor()
    {
        if (visitor != null)
        {
            visitor.Body.gameObject.SetActive(false);
            Destroy(visitor.Body.gameObject);
        }
        visitor = null;
        visitorDestination = null;
        visitorAtStop = false;
        visitorDetourTime = 0f;
    }

    internal void GuideVisitor(Vector2? destination, Vector3 playerPosition, Vector3 landmark, bool atStop)
    {
        if (destination != visitorDestination)
            visitorDetourTime = 0f;
        if (atStop && !visitorAtStop)
            visitorArrivedAt = elapsed;
        visitorDestination = destination;
        visitorAttention = playerPosition;
        visitorInterest = landmark;
        visitorAtStop = atStop;
    }

    private void AdvanceVisitor(float step)
    {
        if (visitor == null)
            return;
        Vector3 gaze = VisitorGaze();
        bool walking = visitorDestination.HasValue;
        Vector3 facing = Vector3.ProjectOnPlane(gaze - visitor.Feet, Vector3.up);
        if (visitorDestination is Vector2 pathPoint)
            facing = new Vector3(pathPoint.x - visitor.Feet.x, 0f, pathPoint.y - visitor.Feet.z);
        float distance = facing.magnitude;
        float moved = 0f;
        if (distance > .045f)
        {
            Vector3 direction = facing / distance;
            var desired = Quaternion.LookRotation(direction);
            var turn = Quaternion.RotateTowards(visitor.Body.rotation, desired, (walking ? 245f : 76f) * step);
            visitor.Body.MoveRotation(turn);
            if (walking && Quaternion.Angle(turn, desired) < 43f)
                moved = WalkVisitor(direction, distance, step);
        }
        Pose(visitor, moved, step);
        AnimateVisitorAttention(gaze, step);
    }

    private Vector3 VisitorGaze()
    {
        float beat = Mathf.Repeat(elapsed + visitorLookOffset, 8.8f);
        float playerRange = HorizontalDistance(visitor.Feet, visitorAttention);
        if (visitorDestination is Vector2 next && beat < 4.6f)
            return new Vector3(next.x, visitor.Feet.y + 1.53f, next.y);
        if (playerRange > .6f && playerRange < 5.4f && beat >= 3.3f && beat < 6.4f)
            return visitorAttention + Vector3.up * 1.42f;

        Vector3 sight = visitorInterest - visitor.Feet;
        sight.y = 0f;
        if (sight.sqrMagnitude < .65f)
            sight = visitor.Body.rotation * Vector3.forward * 2.5f;
        if (beat >= 6.4f)
            sight = Quaternion.Euler(0f, beat < 7.6f ? 34f : -27f, 0f) * sight;
        float subjectHeight = visitorAtStop && beat < 2.7f ? .37f : 1.18f;
        return visitor.Feet + sight + Vector3.up * subjectHeight;
    }

    private float WalkVisitor(Vector3 direction, float gap, float step)
    {
        float arrival = Mathf.InverseLerp(.08f, 1.25f, gap);
        float hurry = Mathf.InverseLerp(2.5f, 7f, HorizontalDistance(visitor.Feet, visitorAttention));
        float speed = Mathf.Lerp(.74f, Mathf.Lerp(visitor.Speed, 2.05f, hurry), arrival);
        float stride = Mathf.Min(gap, speed * step);
        visitorDetourTime = Mathf.Max(0f, visitorDetourTime - step);
        if (visitorDetourTime > 0f && TryVisitorStep(direction, visitorDetourAngle, stride))
            return stride;
        visitorDetourTime = 0f;
        foreach (float angle in VisitorAvoidance)
        {
            if (!TryVisitorStep(direction, angle, stride))
                continue;
            if (angle != 0f)
            {
                visitorDetourAngle = angle;
                visitorDetourTime = Mathf.Min(.58f, gap / speed * .55f);
            }
            return stride;
        }
        return 0f;
    }

    private bool TryVisitorStep(Vector3 direction, float offset, float stride)
    {
        Vector3 heading = offset == 0f ? direction : Quaternion.Euler(0f, offset, 0f) * direction;
        Vector3 next = visitor.Feet + heading * stride;
        next.y = FloorAt(visitor, next);
        if (!TryStep(visitor, ref next, heading))
        {
            if (!TourCrossing(next) || !ClearCapsule(visitor, next, visitor.Radius, visitor.Height))
                return false;
        }
        visitor.Body.MovePosition(next);
        visitor.Feet = next;
        return true;
    }

    private static bool TourCrossing(Vector3 point)
    {
        if (Mathf.Abs(point.x) < 3.56f &&
            (Mathf.Abs(point.z - 5.25f) < .83f || Mathf.Abs(point.z - 35f) < .83f))
            return true;
        if (NeighborhoodWorld.City != Municipality.Ihlamur)
            return false;
        return Mathf.Abs(point.x - 103f) < .83f && Mathf.Abs(point.z - 20f) < 2.56f ||
               Mathf.Abs(point.x - 91f) < 2.56f && Mathf.Abs(point.z - 37f) < .83f;
    }

    private void AnimateVisitorAttention(Vector3 gaze, float step)
    {
        var figure = visitor.Visual;
        Vector3 direction = figure.Spine.InverseTransformDirection(gaze - figure.Head.position);
        float yaw = Mathf.Clamp(Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg, -48f, 48f);
        float horizontal = Mathf.Sqrt(direction.x * direction.x + direction.z * direction.z);
        float pitch = Mathf.Clamp(Mathf.Atan2(-direction.y, horizontal) * Mathf.Rad2Deg, -17f, 23f);
        float gestureTime = elapsed - visitorArrivedAt;
        float note = visitorAtStop ? Mathf.Sin(Mathf.Clamp01((gestureTime - .35f) / 1.75f) * Mathf.PI) : 0f;
        var look = Quaternion.Euler(pitch + note * 5.5f, yaw, Mathf.Sin(elapsed * 1.3f) * 1.5f);
        visitorHead = Quaternion.RotateTowards(visitorHead, look, 133f * step);
        figure.Head.localRotation = visitorHead;
        if (note > .001f)
        {
            figure.Shoulders[0].localRotation = Quaternion.Slerp(figure.Shoulders[0].localRotation,
                Quaternion.Euler(-39f, 0f, 11f), note * .71f);
            figure.Elbows[0].localRotation = Quaternion.Slerp(figure.Elbows[0].localRotation,
                Quaternion.Euler(-71f, 0f, 2f), note * .52f);
        }
    }

    private void AddIhlamurWalkers()
    {
        AddResident("Ihlamur Meydanı yürüyüşçüsü", ResidentRole.Adult, "Woman2",
            1f, 1.28f, .78f, false, new(80.6f, 5.78f), new(87.2f, 5.15f), new(94.5f, 5.15f), new(103.45f, 5.15f));
        var elder = AddResident("Atölye Parkı komşusu", ResidentRole.Elder, "Adam2",
            .95f, .76f, .58f, false, new(103.2f, 44.4f), new(103.2f, 41.2f), new(103.2f, 36.2f), new(105.35f, 35.5f));
        elder.MayRest = true;
        AddResident("Kuzey Adası yürüyüşçüsü", ResidentRole.Adult, "Adam3",
            1.01f, 1.15f, .71f, false, new(27f, -66.4f), new(32.2f, -66.4f), new(39.8f, -66.4f), new(47.2f, -66.4f));
        AddResident("Parka giden ebeveyn", ResidentRole.Stroller, "Woman1",
            .99f, .91f, .52f, false, new(108.45f, 32.45f), new(108.35f, 37.5f), new(108.4f, 41.45f), new(105.35f, 44.1f));
    }
}
