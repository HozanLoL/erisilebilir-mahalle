using System.Collections.Generic;
using UnityEngine;
using static NeighborhoodWorld;

internal sealed class NeighborhoodDistrictTraffic : MonoBehaviour
{
    private const float CruiseSpeed = 2.7f;
    private const float CornerSize = 2.15f;
    private readonly List<Vector3> route = new();
    private readonly List<float> stations = new();
    private readonly List<LocalCar> cars = new();
    private CharacterController pedestrian;
    private float routeLength;

    private sealed class LocalCar
    {
        public Rigidbody Body;
        public NeighborhoodVehicleModel Model;
        public float Distance;
        public float Speed;
    }

    internal void Build(Vector3[] corners)
    {
        for (int i = 0; i < corners.Length; i++)
        {
            Vector3 corner = corners[i];
            Vector3 before = corner + (corners[(i + corners.Length - 1) % corners.Length] - corner).normalized * CornerSize;
            Vector3 after = corner + (corners[(i + 1) % corners.Length] - corner).normalized * CornerSize;
            for (int sample = 0; sample <= 9; sample++)
            {
                float blend = sample / 9f;
                route.Add(Vector3.Lerp(Vector3.Lerp(before, corner, blend), Vector3.Lerp(corner, after, blend), blend));
            }
        }
        route.Add(route[0]);
        stations.Add(0f);
        for (int i = 1; i < route.Count; i++)
        {
            routeLength += Vector3.Distance(route[i - 1], route[i]);
            stations.Add(routeLength);
        }
        var parts = new NeighborhoodVehicleModel.SharedParts();
        MakeCar("Ihlamur sokağı sedanı", parts, NeighborhoodVehicleModel.Kind.Sedan, new Color32(131, 147, 163, 255), routeLength * .18f);
        MakeCar("Ihlamur sokağı kompakt aracı", parts, NeighborhoodVehicleModel.Kind.Hatchback, new Color32(149, 77, 54, 255), routeLength * .68f);
    }

    internal void BindPedestrian(CharacterController character) => pedestrian = character;

    private void MakeCar(string label, NeighborhoodVehicleModel.SharedParts parts,
        NeighborhoodVehicleModel.Kind kind, Color paint, float distance)
    {
        var chassis = Group(label, transform, Vector3.zero);
        var build = new NeighborhoodVehicleModel(chassis, parts, paint, kind);
        chassis.SetPositionAndRotation(PositionAt(distance), RotationAt(distance));
        var bounds = chassis.gameObject.AddComponent<BoxCollider>();
        bounds.center = Vector3.up * (build.Height * .52f);
        bounds.size = new Vector3(build.HalfWidth * 2f, build.Height * .89f, build.HalfLength * 2f);
        var rigidbody = chassis.gameObject.AddComponent<Rigidbody>();
        rigidbody.isKinematic = true;
        rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
        cars.Add(new LocalCar { Body = rigidbody, Distance = distance, Model = build, Speed = CruiseSpeed });
    }

    private void FixedUpdate()
    {
        if (cars.Count != 2)
            return;
        for (int i = 0; i < cars.Count; i++)
        {
            LocalCar car = cars[i];
            float headway = Mathf.Repeat(cars[1 - i].Distance - car.Distance, routeLength);
            float target = headway < 6.35f || MustYield(car) ? 0f : CruiseSpeed;
            car.Speed = Mathf.MoveTowards(car.Speed, target, (target == 0f ? 7.3f : 1.5f) * Time.fixedDeltaTime);
            float delta = car.Speed * Time.fixedDeltaTime;
            car.Distance = Mathf.Repeat(car.Distance + delta, routeLength);
            car.Body.MovePosition(PositionAt(car.Distance));
            car.Body.MoveRotation(RotationAt(car.Distance));
            car.Model.SetMotion(delta, target == 0f);
        }
    }

    private bool MustYield(LocalCar car)
    {
        if (pedestrian == null || !pedestrian.enabled)
            return false;
        Vector3 relative = pedestrian.transform.position - car.Body.position;
        if (Mathf.Abs(relative.y) > 1.5f)
            return false;
        Vector3 heading = car.Body.rotation * Vector3.forward;
        float ahead = Vector3.Dot(relative, heading);
        float lateral = Vector3.Dot(relative, Vector3.Cross(Vector3.up, heading));
        return ahead > -.45f && ahead < car.Model.HalfLength + 3f &&
            Mathf.Abs(lateral) < car.Model.HalfWidth + pedestrian.radius + .43f;
    }

    private Vector3 PositionAt(float distance)
    {
        distance = Mathf.Repeat(distance, routeLength);
        for (int i = 1; i < stations.Count; i++)
            if (distance <= stations[i])
                return Vector3.Lerp(route[i - 1], route[i], Mathf.InverseLerp(stations[i - 1], stations[i], distance));
        return route[0];
    }

    private Quaternion RotationAt(float distance)
        => Quaternion.LookRotation(PositionAt(distance + .22f) - PositionAt(distance - .22f));
}
