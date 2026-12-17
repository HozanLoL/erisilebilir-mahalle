using UnityEngine;

public static partial class NeighborhoodWorld
{
    internal static Rect WestServiceSpurBounds => GeneratedLayout?.WestServiceSpur ?? Rect.MinMaxRect(-67.2f, -10.15f, -57.8f, -6.75f);
    private static readonly Vector3 WestServiceHouseCenter = new(-56f, 0f, -18f);

    private static void BuildWestServiceSpur(Transform world, Material asphalt)
    {
        var bounds = WestServiceSpurBounds;
        GroundPanel("Batı servis yolu", world, bounds.center.x, bounds.center.y,
            bounds.width, bounds.height, .019f, asphalt, 1.7f);
    }
}
