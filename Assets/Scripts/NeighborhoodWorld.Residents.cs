using UnityEngine;

public static partial class NeighborhoodWorld
{
    private static NeighborhoodResidents residents;
    internal static NeighborhoodResidents ResidentCrowd => residents;

    internal static bool TryFindNearbyCitizen(Vector3 position, float maxDistance, out string name,
        out Vector3 citizenPosition)
    {
        if (residents != null)
            return residents.TryFindNearbyCitizen(position, maxDistance, out name, out citizenPosition);

        name = null;
        citizenPosition = default;
        return false;
    }

    public static void SetResidentNightWeight(float night)
    {
        if (residents != null)
            residents.SetNightWeight(night);
    }

    private static void BuildResidents(Transform world)
    {
        Physics.SyncTransforms();
        residents = NeighborhoodResidents.Build(world);
    }

    internal static void RefreshResidents()
    {
        if (residents == null)
            return;
        residents.gameObject.SetActive(false);
        Object.Destroy(residents.gameObject);
        BuildResidents(townRoot);
    }
}
