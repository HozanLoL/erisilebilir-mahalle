using UnityEngine;

internal sealed partial class NeighborhoodResidents
{
    private static void AlternateOutings(Resident person, params Vector2[] second)
    {
        person.OtherRoutes = new[] { person.Route, second };
    }

    private void AddDistrictWalkers(Transform world)
    {
        var east = AddAnimatedResident("Yelkovan Sokağı yürüyüşçüsü", "Adam1", 1.24f, 1.1f, false,
            new(68.65f, 8.45f), new(68.72f, 14.4f), new(68.76f, 17.7f));
        AlternateOutings(east, new Vector2(68.65f, 8.45f), new Vector2(68.62f, 6.4f),
            new Vector2(66.6f, 5.02f), new Vector2(64.6f, 4.67f));

        var west = AddAnimatedResident("Ihlamur Sokağı yürüyüşçüsü", "Adam2", .76f, .73f, false,
            new(-70.72f, -11.0f), new(-70.68f, -16.65f), new(-70.64f, -23.6f));
        AlternateOutings(west, new Vector2(-70.72f, -11.0f), new Vector2(-70.72f, -24.75f),
            new Vector2(-62.0f, -24.75f));

        var south = AddAnimatedResident("Çamlık Sokağı yürüyüşçüsü", "Adam3", 1.27f, .82f, false,
            new(13.65f, 46.05f), new(20.5f, 46.05f), new(27.6f, 46.05f), new(38.9f, 46.05f));
        AlternateOutings(south, new Vector2(13.65f, 46.05f), new Vector2(7.30f, 46.05f),
            new Vector2(5.0f, 45.2f), new Vector2(4.67f, 41.6f), new Vector2(4.68f, 37.1f));

        var avenue = AddAnimatedResident("Dere Caddesi yürüyüşçüsü", "Adam4", 1.15f, .71f, false,
            new(43.6f, -4.38f), new(49.7f, -4.4f), new(55.1f, -4.42f), new(63.2f, -4.42f));
        AlternateOutings(avenue, new Vector2(43.6f, -4.38f), new Vector2(41.8f, -4.58f),
            new Vector2(40.96f, -7.88f), new Vector2(36.72f, -8.11f), new Vector2(30.1f, -8.11f));

        AddAnimatedResident("Mahalle sakini · Elif", "Woman1", 1.02f, .88f, true,
            new(75.24f, 8.45f), new(75.24f, 14.4f), new(75.24f, 17.7f));
        AddAnimatedResident("Mahalle sakini · Zeynep", "Woman2", .96f, .82f, true,
            new(13.65f, 51.80f), new(20.5f, 51.80f), new(27.6f, 51.80f), new(38.9f, 51.80f));

        AddApartmentVisitor(FindBuilding(world, "Çınar Sitesi"), "Çınar Sitesi sakini",
            "Woman2", Vector3.back, new Vector2(15.25f, 4.61f), 6.3f);
        AddHouseVisitor(FindBuilding(world, "Çamlık bahçe evi"), "Çamlık bahçe evinin sakini",
            "Adam2", Vector3.forward, new Vector2(25.8f, 45.35f), 8.9f);
        AddHouseVisitor(FindBuilding(world, "Bağlar Sokak evi"), "Bağlar Sokağı sakini",
            "Adam3", Vector3.back, new Vector2(81.2f, 27.12f), 11.2f);
        AddApartmentVisitor(FindBuilding(world, "Öğretmenler apartmanı"), "Öğretmenler apartmanı sakini",
            "Adam1", Vector3.back, new Vector2(57.15f, -42.75f), 7.1f);
    }

    private static Transform FindBuilding(Transform parent, string name)
    {
        foreach (Transform child in parent)
        {
            if (!child.gameObject.activeInHierarchy)
                continue;
            if (child.name == name)
                return child;

            Transform found = FindBuilding(child, name);
            if (found != null)
                return found;
        }
        return null;
    }
}
