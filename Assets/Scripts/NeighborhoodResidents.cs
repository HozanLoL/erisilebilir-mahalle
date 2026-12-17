using System.Collections.Generic;
using UnityEngine;
using static NeighborhoodWorld;

internal sealed partial class NeighborhoodResidents : MonoBehaviour
{
    private sealed class Resident
    {
        public Rigidbody Body;
        public string DisplayName;
        public MobilityMotion Mobility;
        public Appearance Visual;
        public Animation WalkAnimation;
        public Transform ModelPivot;
        public bool ActivityPose;
        public ResidentRole Role;
        public Vector2[] Route;
        public Vector2[][] OtherRoutes;
        public Entrance Door;
        public Vector3 Feet;
        public float Speed;
        public float Scale;
        public float Radius;
        public float Height;
        public float NightThreshold;
        public float Phase;
        public float WalkBlend;
        public float Pause;
        public float BlockedFor;
        public float KickTime;
        public float IndoorSeconds = 7.4f;
        public int Next;
        public int Direction = 1;
        public int Outing;
        public bool Inside;
        public bool Loop;
        public bool VenueWalk;
        public bool VenueArrived;
        public bool ActivityDirected;
        public bool MayRest;
        public BenchSeat Bench;
        public float RestTime;
        public float BenchTime;
        public bool BusCommuter;
    }

    private readonly List<Resident> people = new();
    private Resident speaking;
    private readonly List<Entrance> entrances = new();
    private readonly RaycastHit[] floorHits = new RaycastHit[16];
    private readonly Collider[] obstructions = new Collider[24];
    private float nightWeight;
    private float elapsed;
    private Transform playBall;
    private Resident leftChild;
    private Resident rightChild;
    private Vector2 ballDestination;
    private float kickCooldown;

    internal void SetNightWeight(float night) => nightWeight = Mathf.Clamp01(night);

    internal bool TryFindNearbyCitizen(Vector3 position, float maxDistance, out string name, out Vector3 citizenPosition)
    {
        name = null;
        citizenPosition = default;
        float nearestSquared = maxDistance * maxDistance;
        foreach (Resident person in people)
        {
            if (person.Role == ResidentRole.Child || person.Body == null || !person.Body.gameObject.activeInHierarchy)
                continue;
            if (person.BusCommuter && IsCommuterInTransit(person))
                continue;

            Vector3 offset = person.Body.position - position;
            offset.y = 0f;
            float distanceSquared = offset.sqrMagnitude;
            if (distanceSquared >= nearestSquared)
                continue;

            nearestSquared = distanceSquared;
            name = person.DisplayName;
            citizenPosition = person.Body.position;
        }

        return name != null;
    }

    internal static NeighborhoodResidents Build(Transform world)
    {
        var group = Group("Mahalle sakinleri", world, Vector3.zero);
        var crowd = group.gameObject.AddComponent<NeighborhoodResidents>();
        if (GeneratedLayout != null)
            crowd.PopulateMunicipality(GeneratedLayout);
        else
            crowd.Populate(world);
        crowd.BuildAccessTeam();
        crowd.BuildAccessibilityCitizens();
        crowd.BuildBusCommuters();
        return crowd;
    }

    private void Populate(Transform world)
    {
        var ece = AddResident("Birlikte yürüyen çift · Ece", ResidentRole.Adult, "Woman1",
            1.02f, 1.19f, 1.1f, false,
            new(-17f, -4.36f), new(-23.5f, -4.36f), new(-23.8f, -7.45f), new(-31.35f, -7.45f));
        var deniz = AddResident("Birlikte yürüyen çift · Deniz", ResidentRole.Adult, "Adam4",
            .96f, 1.18f, .78f, false,
            new(-18f, -5.02f), new(-24.2f, -5.02f), new(-24.5f, -8.15f), new(-31.6f, -8.15f));
        AlternateOutings(ece, new Vector2(-17f, -4.36f),
            new Vector2(-19.75f, -4.38f), new Vector2(-19.75f, -8.4f));
        AlternateOutings(deniz, new Vector2(-8.59f, -5.02f), new Vector2(-15.7f, -5.03f),
            new Vector2(-20.37f, -4.96f), new Vector2(-20.37f, -8.37f));
        AddResident("Bebek arabalı ebeveyn", ResidentRole.Stroller, "Woman2",
            .97f, .85f, .61f, false,
            new(-15.15f, 19.25f), new(-15.6f, 21.25f), new(-16.95f, 23.2f), new(-17.85f, 25.25f),
            new(-18.25f, 27.35f), new(-17.85f, 29.25f), new(-16.9f, 31.2f), new(-16.65f, 34.05f));
        var elder = AddResident("Parkta yürüyen yaşlı komşu", ResidentRole.Elder, "Adam2",
            .91f, .67f, .68f, false,
            new(-27.8f, 35.02f), new(-29.6f, 35f), new(-32.5f, 35.25f), new(-34.9f, 36.22f), new(-36.8f, 36.91f));
        elder.MayRest = true;

        leftChild = AddResident("Parkta oynayan çocuk", ResidentRole.Child, "Adam3",
            .68f, 1.83f, .34f, true,
            new(-27.8f, 28.2f), new(-25.9f, 27.58f), new(-23.66f, 27.98f), new(-23.48f, 29.42f), new(-25.43f, 29.26f));
        rightChild = AddResident("Parkta oynayan ikinci çocuk", ResidentRole.Child, "Adam4",
            .61f, 1.94f, .34f, true,
            new(-22.52f, 28.19f), new(-21.33f, 27.75f), new(-18.70f, 27.98f), new(-19.28f, 29.67f), new(-21.2f, 29.24f));
        var ball = Surface("Park topu", new Color32(227, 143, 63, 255));
        ballDestination = new Vector2(-23.46f, 28.31f);
        playBall = Part(PrimitiveType.Sphere, "Çocukların oyun topu", transform, new Vector3(ballDestination.x, .13f, ballDestination.y),
            Vector3.one * .24f, ball).transform;

        AddHospitalVisitor(world, "Woman2");
        AddHomeVisitor(world, "Adam3");
        AddDistrictWalkers(world);
        BuildParkActivities(world);
        if (City == Municipality.Ihlamur)
            AddIhlamurWalkers();
    }

    private Resident AddAnimatedResident(string name, string modelId, float speed, float nightThreshold,
        bool loop, params Vector2[] route) =>
        AddResident(name, ResidentRole.Adult, modelId, 1f, speed, nightThreshold, loop, route);

    private Resident AddResident(string name, ResidentRole role, string modelId, float scale, float speed,
        float nightThreshold, bool loop, params Vector2[] route)
    {
        string folder = modelId.StartsWith("Woman", System.StringComparison.Ordinal) ? "FemaleWalkers" : "MaleWalkers";
        string resource = $"NeighborhoodModels/{folder}/{modelId}";
        var prefab = Resources.Load<GameObject>(resource);
        if (prefab == null)
            throw new System.InvalidOperationException($"Vatandaş modeli bulunamadı: {resource}");

        Vector3 first = Point(route[0]);
        var root = Group(name, transform, first);
        var body = root.gameObject.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        var capsule = root.gameObject.AddComponent<CapsuleCollider>();
        capsule.height = 1.74f * scale;
        capsule.radius = .27f * scale;
        capsule.center = Vector3.up * (capsule.height * .5f);
        if (role == ResidentRole.Stroller)
        {
            var stroller = root.gameObject.AddComponent<BoxCollider>();
            stroller.center = new Vector3(0f, .40f, .73f) * scale;
            stroller.size = new Vector3(.51f, .75f, .79f) * scale;
        }
        else if (role == ResidentRole.GuideDogUser)
        {
            var dogCollider = root.gameObject.AddComponent<BoxCollider>();
            dogCollider.center = new Vector3(GuideDogOffset.x, .34f, GuideDogOffset.z) * scale;
            dogCollider.size = new Vector3(.34f, .68f, .92f) * scale;
        }

        var pivot = Group("Vatandaş modeli", root, Vector3.zero);
        var model = Object.Instantiate(prefab, pivot, false);
        var renderers = model.GetComponentsInChildren<Renderer>(true);
        Bounds bounds = renderers[0].bounds;
        foreach (var renderer in renderers)
        {
            bounds.Encapsulate(renderer.bounds);
            var materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
                materials[i] = ToUrp(materials[i], opaque: true);
            renderer.sharedMaterials = materials;
        }

        model.transform.localScale *= 1.72f * scale / Mathf.Max(.01f, bounds.size.y);
        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        model.transform.position += first - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);

        var animation = model.GetComponent<Animation>() ?? model.AddComponent<Animation>();
        animation.playAutomatically = false;
        var clips = Resources.LoadAll<AnimationClip>(resource);
        var clip = System.Array.Find(clips, candidate => candidate.name == "Walk");
        if (clip == null && clips.Length > 0)
            clip = clips[0];
        if (clip == null)
            throw new System.InvalidOperationException($"Yürüyüş animasyonu bulunamadı: {resource}");

        animation.AddClip(clip, "Walk");
        animation.clip = clip;
        animation["Walk"].wrapMode = WrapMode.Loop;
        animation["Walk"].speed = 0f;
        animation.Play("Walk");

        Vector3 facing = route.Length > 1 ? Point(route[1]) - first : Vector3.zero;
        facing.y = 0f;
        if (facing.sqrMagnitude > .01f)
            body.rotation = Quaternion.LookRotation(facing);
        var person = new Resident
        {
            DisplayName = ResidentName(modelId, role, name),
            Body = body, Visual = MakeAppearance(root, role, model.transform, scale),
            WalkAnimation = animation, ModelPivot = pivot, Role = role, Route = route,
            Feet = first, Speed = speed, Scale = scale, Radius = capsule.radius, Height = capsule.height,
            NightThreshold = nightThreshold, Phase = people.Count * 1.34f, Next = 1, Loop = loop
        };
        first.y = FloorAt(person, first);
        person.Feet = first;
        body.position = first;
        Pose(person, 0f, 0f);
        people.Add(person);
        return person;
    }

    private static Vector3 Point(Vector2 xz) => new(xz.x, SampleTerrainHeight(xz.x, xz.y), xz.y);

    private void FixedUpdate()
    {
        if (people.Count == 0)
            return;

        float step = Time.fixedDeltaTime;
        elapsed += step;
        foreach (Entrance door in entrances)
            door.WantsOpen = false;
        foreach (Resident person in people)
            Advance(person, step);
        foreach (Entrance door in entrances)
            door.Animate(step);

        UpdateBusCommuters(step);
        AdvanceVisitor(step);
        if (playBall != null)
            UpdateParkActivities(step);
    }

    private void LateUpdate()
    {
        SyncRidingCommuters();
        foreach (var person in people)
            ApplyActivityPose(person);
        if (visitor != null)
        {
            visitor.Visual.ApplyHeadPose();
            if (visitorAtStop)
                visitor.Visual.ApplyPose(arms: true, legs: false);
        }
    }

    private void ApplyActivityPose(Resident person)
    {
        if (!person.Body.gameObject.activeInHierarchy)
            return;

        if (person.Role == ResidentRole.MobilityAidUser)
        {
            AnimateMobility(person);
            person.Visual.Head.localRotation = Quaternion.Euler(2f, 10f * Mathf.Sin(elapsed * .65f + person.Phase), 0f);
            person.Visual.ApplyHeadPose();
            return;
        }

        person.ModelPivot.localPosition = person.ActivityPose
            ? Vector3.up * ((person.Visual.Spine.localPosition.y - .85f) * person.Scale)
            : Vector3.zero;
        if (person.ActivityPose)
        {
            person.Visual.ApplyPose(arms: true, legs: true);
            if (person.Role == ResidentRole.ForearmCrutchUser)
                person.Visual.Crutches?.Aim(person.Body.transform,
                    new[] { person.Visual.ArmBones[1].Tip, person.Visual.ArmBones[3].Tip },
                    0f, 0f, person.Scale);
        }
        else if (person.Role is ResidentRole.Stroller or ResidentRole.Elder)
            person.Visual.ApplyPose(arms: true, legs: false);
        else if (person.Role is ResidentRole.WhiteCaneUser or ResidentRole.GuideDogUser or
            ResidentRole.DeafCitizen or ResidentRole.SensorySensitive or ResidentRole.ForearmCrutchUser)
            UpdateAccessibilityRig(person, elapsed);
    }

    private static void SetActivityPose(Resident person)
    {
        person.ActivityPose = true;
        person.WalkAnimation["Walk"].speed = 0f;
    }

    private void MovePlayBall(float step)
    {
        Vector3 position = playBall.position;
        Vector2 current = new(position.x, position.z);
        float gap = Vector2.Distance(current, ballDestination);
        kickCooldown = Mathf.Max(0f, kickCooldown - step);
        if (gap < .02f && kickCooldown == 0f)
        {
            Resident player = current.x < -23f ? leftChild : rightChild;
            if (HorizontalDistance(position, player.Feet) < .63f)
            {
                player.KickTime = .30f;
                ballDestination = current.x < -23f ? new Vector2(-22.39f, 28.37f) : new Vector2(-23.46f, 28.31f);
                kickCooldown = 1.15f;
            }
        }

        var next = Vector2.MoveTowards(current, ballDestination, step * Mathf.Clamp(gap * 3.2f, .22f, 2.6f));
        playBall.position = new Vector3(next.x, SampleTerrainHeight(next.x, next.y) + .12f, next.y);
        Vector3 delta = playBall.position - position;
        if (delta.sqrMagnitude > .000001f)
            playBall.Rotate(Vector3.Cross(Vector3.up, delta).normalized, delta.magnitude / .12f * Mathf.Rad2Deg, Space.World);
    }

    private void Advance(Resident person, float step)
    {
        if (person.BusCommuter)
            return;
        if (person == speaking)
        {
            person.Visual.Signing = person.Role == ResidentRole.DeafCitizen;
            if (!person.ActivityPose)
                Pose(person, 0f, step);
            return;
        }

        bool allowed = nightWeight < person.NightThreshold;
        if (person.Inside)
        {
            if (allowed)
                WaitInside(person, step);
            return;
        }

        GameObject actor = person.Body.gameObject;
        if (actor.activeSelf != allowed)
            actor.SetActive(allowed);
        if (!allowed)
        {
            if (person.Bench != null)
                FinishRest(person);
            return;
        }
        if (person.Bench != null)
        {
            UpdateRest(person, step);
            return;
        }
        if (person.ActivityDirected || person.VenueArrived)
            return;

        Entrance entrance = person.Door;
        if (entrance != null && HorizontalDistance(person.Feet, entrance.Center) < 1.12f)
            entrance.WantsOpen = true;

        if (person.Pause > 0f)
        {
            person.Pause -= step;
            person.Visual.Signing = person.Role == ResidentRole.DeafCitizen;
            Pose(person, 0f, step);
            return;
        }
        person.Visual.Signing = false;

        Vector2 point = person.Route[person.Next];
        Vector3 target = new Vector3(point.x, person.Feet.y, point.y);
        Vector3 towards = target - person.Feet;
        if (towards.sqrMagnitude < .036f * .036f)
        {
            NextWaypoint(person);
            return;
        }

        var direction = towards.normalized;
        var goalRotation = Quaternion.LookRotation(direction);
        var mobility = person.Mobility;
        float turnSpeed = mobility == null ? 325f : mobility.Mode == Drive.Walker ? 90f : 128f;
        var adjustedRotation = Quaternion.RotateTowards(person.Body.rotation, goalRotation, step * turnSpeed);
        if (mobility != null)
            mobility.Roll(0f, Mathf.DeltaAngle(person.Body.rotation.eulerAngles.y, adjustedRotation.eulerAngles.y) * Mathf.Deg2Rad);
        person.Body.MoveRotation(adjustedRotation);
        if (Quaternion.Angle(adjustedRotation, goalRotation) > (mobility == null ? 48f : 8f))
        {
            Pose(person, 0f, step);
            return;
        }
        var proposed = person.Feet + Vector3.ClampMagnitude(towards, person.Speed * step);
        proposed.y = FloorAt(person, proposed);
        if (entrance != null && entrance.IsDoorway(proposed))
            proposed.y = entrance.Center.y;

        if (!TryStep(person, ref proposed, direction))
        {
            person.BlockedFor += step;
            Pose(person, 0f, step);
            if (!person.VenueWalk && person.BlockedFor > 2.1f)
            {
                person.Direction *= -1;
                person.Next = Mathf.Clamp(person.Next + person.Direction, 0, person.Route.Length - 1);
                person.BlockedFor = 0f;
                person.Pause = .15f;
            }
            return;
        }

        person.BlockedFor = 0f;
        float travelled = HorizontalDistance(person.Feet, proposed);
        person.Body.MovePosition(proposed);
        person.Feet = proposed;
        Pose(person, travelled, step);
    }

    private void NextWaypoint(Resident person)
    {
        int next = person.Next + person.Direction;
        if (next >= 0 && next < person.Route.Length)
        {
            person.Next = next;
            return;
        }

        if (person.Door != null && next >= person.Route.Length)
        {
            person.Inside = true;
            person.Pause = person.IndoorSeconds;
            person.Body.gameObject.SetActive(false);
            return;
        }

        if (person.VenueWalk)
        {
            person.VenueArrived = true;
            Pose(person, 0f, 1f);
            return;
        }

        if (person.OtherRoutes != null && next < 0)
        {
            person.Outing = (person.Outing + 1) % person.OtherRoutes.Length;
            person.Route = person.OtherRoutes[person.Outing];
            person.Direction = 1;
            person.Next = 1;
            person.Pause = .65f + person.Outing * .22f;
            return;
        }

        if (person.Loop)
        {
            person.Next = next < 0 ? person.Route.Length - 1 : 0;
            return;
        }

        person.Direction *= -1;
        person.Next += person.Direction;
        person.Pause = person.Door == null ? .8f : 1.6f;
        if (next >= person.Route.Length)
            OfferRest(person);
    }

    private void WaitInside(Resident person, float step)
    {
        person.Pause -= step;
        if (person.Pause < .64f)
            person.Door.WantsOpen = true;
        if (person.Pause > 0f || person.Door.Open < .76f)
            return;

        Vector3 landing = person.Door.Center + person.Door.Outward * .28f;
        if (!CanStep(person, landing, person.Door.Outward))
            return;

        person.Inside = false;
        person.Direction = -1;
        person.Next = person.Route.Length - 2;
        person.Feet = landing;
        person.Body.position = landing;
        person.Body.rotation = Quaternion.LookRotation(person.Door.Outward);
        person.Body.gameObject.SetActive(true);
    }

    private void Pose(Resident person, float distance, float step)
    {
        float movement = distance > .0001f ? 1f : 0f;
        person.WalkBlend = Mathf.MoveTowards(person.WalkBlend, movement, step * 6f);
        if (person.Role == ResidentRole.MobilityAidUser)
        {
            var motion = person.Mobility;
            if (motion != null && distance > 0f)
            {
                motion.Roll(distance, 0f);
                float cycleLength = motion.Mode == Drive.Walker ? .30f : 1.42f;
                motion.Cycle = Mathf.Repeat(motion.Cycle + distance / cycleLength, 1f);
            }
            return;
        }

        person.Phase += distance * (person.Role == ResidentRole.Child ? 9.2f : 5.9f);
        person.KickTime = Mathf.Max(0f, person.KickTime - step);
        person.ActivityPose = false;
        person.WalkAnimation["Walk"].speed = person.WalkBlend;
        person.Visual.Pose(person.Role, person.Phase, person.WalkBlend, elapsed + person.Phase * .14f,
            Mathf.Sin(person.KickTime / .30f * Mathf.PI));
    }

    private float FloorAt(Resident person, Vector3 target)
    {
        float ground = SampleTerrainHeight(target.x, target.z);
        float reach = Mathf.Max(ground + .19f, person.Feet.y + .157f);
        Vector3 from = new(target.x, reach + .04f, target.z);
        int count = Physics.RaycastNonAlloc(from, Vector3.down, floorHits, reach - ground + .22f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            var hit = floorHits[i];
            if (hit.collider.attachedRigidbody == null && hit.point.y <= reach && hit.normal.y > .67f)
                ground = Mathf.Max(ground, hit.point.y);
        }
        return ground;
    }

    private bool CanStep(Resident person, Vector3 next, Vector3 facing)
    {
        Vector2 position = new(next.x, next.z);
        foreach (Rect road in RoadFootprints)
        {
            if (road.Contains(position))
                return false;
        }

        if (person.Mobility != null)
            return Mathf.Abs(person.Feet.y - next.y) <= .055f &&
                ClearEquipment(person, next, Quaternion.LookRotation(facing));

        if (!ClearCapsule(person, next, person.Radius, person.Height))
            return false;
        if (person.Role == ResidentRole.GuideDogUser)
        {
            Vector3 dogFeet = next + Quaternion.LookRotation(facing) * (GuideDogOffset * person.Scale);
            Vector2 dogPoint = new(dogFeet.x, dogFeet.z);
            foreach (Rect road in RoadFootprints)
            {
                if (road.Contains(dogPoint))
                    return false;
            }
            return ClearCapsule(person, dogFeet, .21f * person.Scale, .68f * person.Scale);
        }
        return person.Role != ResidentRole.Stroller || ClearCapsule(person, next + facing * .78f, .235f, .77f);
    }

    private bool TryStep(Resident person, ref Vector3 next, Vector3 facing)
    {
        if (CanStep(person, next, facing))
            return true;

        if (person.Mobility != null)
            return false;

        // The capsule reaches a stair nosing before its center crosses the edge of the tread.
        Vector3 edge = facing * (person.Radius * .95f);
        float tread = Mathf.Max(FloorAt(person, next + edge), FloorAt(person, next - edge));
        if (tread <= next.y + .008f || tread > person.Feet.y + .157f)
            return false;

        next.y = tread;
        return CanStep(person, next, facing);
    }

    private bool ClearCapsule(Resident person, Vector3 feet, float radius, float height)
    {
        Vector3 bottom = feet + Vector3.up * (radius + .08f);
        Vector3 top = feet + Vector3.up * Mathf.Max(height - radius, radius + .08f);
        int count = Physics.OverlapCapsuleNonAlloc(bottom, top, radius, obstructions,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Collider collider = obstructions[i];
            if (collider.attachedRigidbody == person.Body)
                continue;
            if (person.Door != null && person.Door.Open > .67f && person.Door.IsDoorway(feet) &&
                collider.transform.IsChildOf(person.Door.Building))
                continue;
            return false;
        }
        return true;
    }

    private static float HorizontalDistance(Vector3 a, Vector3 b)
    {
        var offset = a - b;
        offset.y = 0f;
        return offset.magnitude;
    }
}
