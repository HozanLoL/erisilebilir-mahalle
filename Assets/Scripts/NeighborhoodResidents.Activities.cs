using System.Collections.Generic;
using UnityEngine;
using static NeighborhoodWorld;

internal sealed partial class NeighborhoodResidents
{
    private enum ParkActivity { Ball, ToSwings, Swings, ToCourt, Volleyball, Return }

    private sealed class SwingSeat
    {
        public Transform Pivot;
        public Transform Seat;
        public Vector2 Approach;
    }

    private static readonly Vector2 CourtCenter = new(-42f, 28.5f);
    private readonly SwingSeat[] swings = new SwingSeat[2];
    private Vector2[] leftBallRoute;
    private Vector2[] rightBallRoute;
    private ParkActivity activity;
    private float activityTime;
    private Transform volleyball;
    private float courtY;

    private void BuildParkActivities(Transform world)
    {
        leftBallRoute = leftChild.Route;
        rightBallRoute = rightChild.Route;
        var swing = FindBuilding(world, "Çift salıncak");
        if (swing != null)
            AttachSwings(swing);

        var park = Group("Çınar Parkı voleybol alanı", world, new Vector3(CourtCenter.x, 0f, CourtCenter.y));
        courtY = SampleTerrainHeight(CourtCenter.x, CourtCenter.y);
        park.position += Vector3.up * courtY;
        var court = Surface("Voleybol saha kaplaması", new Color32(74, 132, 119, 255));
        var edge = Surface("Voleybol çizgisi", new Color32(230, 222, 189, 255));
        var rope = Surface("Voleybol file ipi", new Color32(39, 57, 56, 255));
        var pole = Surface("Voleybol direği", new Color32(61, 70, 72, 255));
        Box("Voleybol zemini", park, Vector3.up * .012f, new Vector3(11.55f, .019f, 7.68f), court);
        for (int side = -1; side <= 1; side += 2)
        {
            Box("Saha dip çizgisi", park, new Vector3(side * 5.61f, .025f, 0f), new Vector3(.07f, .007f, 7.48f), edge);
            Box("Saha yan çizgisi", park, new Vector3(0f, .025f, side * 3.73f), new Vector3(11.28f, .007f, .07f), edge);
            Box("Hücum çizgisi", park, new Vector3(side * 1.92f, .025f, 0f), new Vector3(.063f, .007f, 7.48f), edge);
            Box("File direği", park, new Vector3(0f, .875f, side * 3.94f), new Vector3(.10f, 1.75f, .10f), pole, true);
        }
        Box("File üst bandı", park, new Vector3(0f, 1.69f, 0f), new Vector3(.045f, .057f, 7.82f), edge);
        Box("File alt bandı", park, new Vector3(0f, 1.09f, 0f), new Vector3(.032f, .035f, 7.82f), edge);
        Box("File temas yüzeyi", park, new Vector3(0f, 1.38f, 0f), new Vector3(.055f, .62f, 7.82f), null, true);
        for (int i = 1; i <= 3; i++)
        {
            float y = 1.09f + i * .15f;
            Rod(park, "File yatay ipi", new Vector3(0f, y, -3.91f), new Vector3(0f, y, 3.91f), .011f, rope);
        }
        for (int i = -24; i <= 24; i++)
        {
            float z = i * .158f;
            Rod(park, "File dikey ipi", new Vector3(0f, 1.09f, z), new Vector3(0f, 1.68f, z), .010f, rope);
        }

        Transform ballModel = null;
        var ballEmh = RuntimeCustomMeshLoader.InstantiateEmh("VoleybolTopu", "Park voleybol topu modeli", park);
        if (ballEmh != null)
        {
            var holder = Group("Park voleybol topu", park, Vector3.up * 1.45f);
            ballEmh.transform.SetParent(holder, false);
            var renderers = ballEmh.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length > 0)
            {
                Bounds bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                    bounds.Encapsulate(renderers[i].bounds);
                float diameter = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                ballEmh.transform.localScale = Vector3.one * (.22f / Mathf.Max(.001f, diameter));
            }
            ballModel = holder;
        }
        else
        {
            var ballPrefab = Resources.Load<GameObject>("NeighborhoodModels/VoleybolTopu");
            if (ballPrefab != null)
            {
                var holder = Group("Park voleybol topu", park, Vector3.up * 1.45f);
                var ballInstance = Object.Instantiate(ballPrefab, holder);
                var renderers = ballInstance.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length > 0)
                {
                    Bounds bounds = renderers[0].bounds;
                    for (int i = 1; i < renderers.Length; i++)
                        bounds.Encapsulate(renderers[i].bounds);
                    float diameter = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                    ballInstance.transform.localScale = Vector3.one * (.22f / Mathf.Max(.001f, diameter));
                }
                ballModel = holder;
            }
            else
            {
                var ball = Surface("Kum beji voleybol topu", new Color32(238, 218, 162, 255));
                ballModel = Part(PrimitiveType.Sphere, "Park voleybol topu", park, Vector3.up * 1.45f,
                    Vector3.one * .22f, ball).transform;
            }
        }
        volleyball = ballModel;
        volleyball.gameObject.SetActive(false);
    }

    private void AttachSwings(Transform swing)
    {
        var emhPivots = new List<Transform>(2);
        foreach (Transform part in swing.GetComponentsInChildren<Transform>(true))
        {
            if (part.name is "Swing-1" or "Swing1")
                emhPivots.Add(part);
        }
        if (emhPivots.Count == swings.Length)
        {
            emhPivots.Sort((a, b) => a.position.x.CompareTo(b.position.x));
            for (int i = 0; i < swings.Length; i++)
            {
                var pivot = emhPivots[i];
                var seat = Group("Salıncak oturma hedefi", pivot, new Vector3(0f, -1.64f, 0f));
                swings[i] = new SwingSeat { Pivot = pivot, Seat = seat, Approach = new Vector2(seat.position.x, seat.position.z + .56f) };
            }
            return;
        }

        var seats = new List<Transform>(2);
        var chains = new List<Transform>(4);
        foreach (Transform part in swing)
        {
            if (part.name == "Kauçuk salıncak oturağı")
                seats.Add(part);
            else if (part.name == "Salıncak zinciri")
                chains.Add(part);
        }
        seats.Sort((a, b) => a.localPosition.x.CompareTo(b.localPosition.x));
        if (seats.Count != swings.Length)
            return;

        for (int i = 0; i < swings.Length; i++)
        {
            Transform seat = seats[i];
            float along = seat.localPosition.x;
            var pivot = Group("Hareketli salıncak askısı", swing, new Vector3(along, 2.09f, 0f));
            seat.SetParent(pivot, true);
            foreach (Transform chain in chains)
            {
                if (chain.parent == swing && Mathf.Abs(chain.localPosition.x - along) < .33f)
                    chain.SetParent(pivot, true);
            }
            swings[i] = new SwingSeat { Pivot = pivot, Seat = seat, Approach = new Vector2(seat.position.x, seat.position.z + .56f) };
        }
    }

    private void UpdateParkActivities(float step)
    {
        bool daylight = nightWeight < .34f;
        SetShown(playBall, daylight && activity is ParkActivity.Ball or ParkActivity.ToSwings);
        SetShown(volleyball, daylight && activity == ParkActivity.Volleyball);
        if (!daylight)
        {
            foreach (SwingSeat swing in swings)
            {
                if (swing != null)
                    swing.Pivot.localRotation = Quaternion.identity;
            }
            return;
        }

        activityTime += step;
        switch (activity)
        {
            case ParkActivity.Ball:
                MovePlayBall(step);
                if (activityTime > 10.5f && swings[0] != null)
                    EnterActivity(ParkActivity.ToSwings);
                break;
            case ParkActivity.ToSwings:
                JoinSwingWalk(leftChild, 0, leftBallRoute[0]);
                JoinSwingWalk(rightChild, 1, rightBallRoute[0]);
                if (leftChild.VenueArrived && rightChild.VenueArrived)
                {
                    leftChild.ActivityDirected = rightChild.ActivityDirected = true;
                    EnterActivity(ParkActivity.Swings);
                }
                break;
            case ParkActivity.Swings:
                PoseSwing(leftChild, swings[0], 0f);
                PoseSwing(rightChild, swings[1], 1.2f);
                if (activityTime >= 10.8f)
                    WalkToVolleyball();
                break;
            case ParkActivity.ToCourt:
                if (leftChild.VenueArrived && rightChild.VenueArrived)
                {
                    leftChild.ActivityDirected = rightChild.ActivityDirected = true;
                    EnterActivity(ParkActivity.Volleyball);
                }
                break;
            case ParkActivity.Volleyball:
                PlayVolleyball(step);
                if (activityTime >= 12.4f)
                    ReturnFromVolleyball();
                break;
            case ParkActivity.Return:
                if (leftChild.VenueArrived && rightChild.VenueArrived)
                {
                    ResumeBallRoute(leftChild, leftBallRoute);
                    ResumeBallRoute(rightChild, rightBallRoute);
                    EnterActivity(ParkActivity.Ball);
                }
                break;
        }
    }

    private void EnterActivity(ParkActivity next)
    {
        activity = next;
        activityTime = 0f;
    }

    private static void SetShown(Transform item, bool shown)
    {
        if (item.gameObject.activeSelf != shown)
            item.gameObject.SetActive(shown);
    }

    private void JoinSwingWalk(Resident child, int seat, Vector2 exit)
    {
        if (child.VenueWalk || Vector2.Distance(new Vector2(child.Feet.x, child.Feet.z), exit) > .32f)
            return;

        var approach = swings[seat].Approach;
        if (seat == 0)
        {
            SendToVenue(child, new(-30.46f, 29.18f), new(-30.48f, 33.31f), new(approach.x, 33.34f), approach);
        }
        else
        {
            SendToVenue(child, new(-22.84f, 29.32f), new(-22.88f, 33.42f), new(approach.x, 33.42f), approach);
        }
    }

    private void PoseSwing(Resident child, SwingSeat swing, float offset)
    {
        float settle = Mathf.Min(Mathf.SmoothStep(0f, 1f, activityTime / .68f),
            Mathf.SmoothStep(0f, 1f, (10.8f - activityTime) / .68f));
        float wave = Mathf.Sin(activityTime * 2.65f + offset) * settle;
        swing.Pivot.localRotation = Quaternion.Euler(wave * 29f, 0f, 0f);
        Vector3 mounted = swing.Seat.position + swing.Seat.up * .03f - Vector3.up * (child.Scale * .823f);
        var standing = Point(swing.Approach);
        child.Feet = Vector3.Lerp(standing, mounted, settle);
        child.Body.MovePosition(child.Feet);
        child.Body.MoveRotation(Quaternion.LookRotation(swing.Pivot.parent.forward));
        SetActivityPose(child);
        child.Visual.SitOnSwing(settle, wave);
    }

    private void WalkToVolleyball()
    {
        foreach (SwingSeat swing in swings)
            swing.Pivot.localRotation = Quaternion.identity;
        SendToVenue(leftChild, new(swings[0].Approach.x, 33.35f), new(-29.7f, 34.98f), new(-34.85f, 36.2f), new(-36.92f, 35.53f),
            new(-37.14f, 33.23f), new(-40.42f, 33.24f), new(-40.42f, 23.42f), new(-45.35f, 23.42f), new(-45.35f, 28.5f));
        SendToVenue(rightChild, new(swings[1].Approach.x, 33.42f), new(-22.88f, 33.42f), new(-22.84f, 29.32f),
            new(-22.52f, 28.19f), new(-22.27f, 26.03f), new(-28.45f, 25.99f), new(-38.65f, 26f), new(-38.65f, 28.5f));
        rightChild.Pause = .46f;
        EnterActivity(ParkActivity.ToCourt);
    }

    private void PlayVolleyball(float step)
    {
        const float flight = 1.26f;
        float count = activityTime / flight;
        int pass = Mathf.FloorToInt(count);
        float time = count - pass;
        bool leftServes = pass % 2 == 0;
        float fromZ = VolleyZ(pass);
        float toZ = VolleyZ(pass + 1);
        Vector3 from = new(CourtCenter.x + (leftServes ? -3.15f : 3.15f), courtY + 1.03f, fromZ);
        Vector3 to = new(CourtCenter.x + (leftServes ? 3.15f : -3.15f), courtY + 1.03f, toZ);
        volleyball.position = Vector3.Lerp(from, to, time) + Vector3.up * (4f * time * (1f - time) * 1.28f);
        volleyball.localRotation = Quaternion.Euler(activityTime * 99f, 22f, activityTime * 61f);

        PoseVolleyballPlayer(leftChild, true, leftServes, fromZ, toZ, time, step);
        PoseVolleyballPlayer(rightChild, false, !leftServes, fromZ, toZ, time, step);
    }

    private static float VolleyZ(int pass) => CourtCenter.y + Mathf.Sin(pass * 1.16f) * 1.02f;

    private void PoseVolleyballPlayer(Resident child, bool left, bool sends, float fromZ, float toZ, float time, float step)
    {
        Vector3 goal = new(CourtCenter.x + (left ? -3.35f : 3.35f), child.Feet.y, sends ? fromZ : toZ);
        var proposed = Vector3.MoveTowards(child.Feet, goal, step * 1.72f);
        var facing = left ? Vector3.right : Vector3.left;
        proposed.y = FloorAt(child, proposed);
        float travel = 0f;
        if (TryStep(child, ref proposed, facing))
        {
            travel = HorizontalDistance(child.Feet, proposed);
            child.Feet = proposed;
            child.Body.MovePosition(proposed);
        }
        child.Body.MoveRotation(Quaternion.RotateTowards(child.Body.rotation, Quaternion.LookRotation(facing), step * 440f));
        Pose(child, travel, step);
        float reach = sends ? 1f - Mathf.SmoothStep(0f, 1f, time / .28f) : Mathf.SmoothStep(0f, 1f, (time - .69f) / .28f);
        if (reach > .01f)
        {
            SetActivityPose(child);
            child.Visual.ReachForVolleyball(reach);
        }
    }

    private void ReturnFromVolleyball()
    {
        SendToVenue(leftChild, new(-45.35f, 23.42f), new(-40.42f, 23.42f), new(-40.42f, 33.24f), new(-37.1f, 33.3f),
            new(-36.92f, 35.53f), new(-34.85f, 36.2f), new(-30.45f, 34.6f), new(-30.5f, 29.2f), leftBallRoute[0]);
        SendToVenue(rightChild, new(-38.65f, 26f), new(-28.45f, 25.99f), new(-22.27f, 26.03f), rightBallRoute[0]);
        EnterActivity(ParkActivity.Return);
    }

    private static void SendToVenue(Resident person, params Vector2[] route)
    {
        person.Route = route;
        person.Next = 0;
        person.Direction = 1;
        person.Pause = 0f;
        person.ActivityDirected = false;
        person.VenueWalk = true;
        person.VenueArrived = false;
        person.BlockedFor = 0f;
    }

    private static void ResumeBallRoute(Resident person, Vector2[] route)
    {
        SendToVenue(person, route);
        person.VenueWalk = false;
        person.Next = 1;
    }
}
