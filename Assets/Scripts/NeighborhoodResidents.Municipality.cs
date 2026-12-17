using UnityEngine;
using static NeighborhoodWorld;

internal sealed partial class NeighborhoodResidents
{
    private void PopulateMunicipality(GeneratedMunicipality layout)
    {
        var park = layout.Park;
        float walk = park.yMin + 2.45f;
        var elder = AddResident("Kent Parkı komşusu", ResidentRole.Elder,
            "Adam2", .93f, .72f, .74f, false,
            new(park.xMin + 6.6f, walk), new(park.xMin + 14f, walk), new(park.xMax - 6.8f, walk));
        elder.MayRest = true;
        AddResident("Bebek arabalı kent sakini", ResidentRole.Stroller,
            "Woman1", .98f, .87f, .51f, false,
            new(park.xMax - 4f, walk + .40f), new(park.center.x, walk + .40f), new(park.xMin + 8f, walk + .40f));
        AddResident("Parkta yürüyen çocuk", ResidentRole.Child,
            "Adam3", .67f, 1.65f, .37f, false,
            new(park.xMin + 11f, walk - .3f), new(park.xMin + 17f, walk - .40f), new(park.xMin + 20f, walk + 1.1f));

        var plaza = layout.Plaza;
        AddAnimatedResident("Meydan sakini · kadın", "Woman2", 1.18f, .73f, false,
            new(plaza.xMin + 4f, plaza.yMin + 1.7f), new(plaza.xMin + 16f, plaza.yMin + 1.7f),
            new(plaza.xMax - 6.4f, plaza.yMin + 1.7f));
        AddAnimatedResident("Sabah yürüyüşü · Leyla", "Woman1", 1.17f, 1.03f, false,
            new(plaza.xMin + 7f, plaza.yMin + 2.45f), new(plaza.xMin + 15f, plaza.yMin + 2.45f),
            new(plaza.xMin + 24f, plaza.yMin + 2.95f));

        float menWalk = Mathf.Lerp(plaza.yMin + 3.5f, plaza.yMax - 3.5f, .5f);
        AddAnimatedResident("Meydan sakini · 1", "Adam1", 1.18f, .9f, true,
            new(plaza.xMin + 3f, menWalk), new(plaza.center.x, menWalk), new(plaza.xMax - 3f, menWalk));
        AddAnimatedResident("Meydan sakini · 2", "Adam2", 1.12f, .95f, true,
            new(plaza.xMax - 3f, menWalk + .8f), new(plaza.center.x, menWalk + .8f), new(plaza.xMin + 3f, menWalk + .8f));
        AddAnimatedResident("Meydan sakini · 3", "Adam3", 1.22f, .88f, true,
            new(plaza.xMin + 3f, menWalk + 1.6f), new(plaza.center.x, menWalk + 1.6f), new(plaza.xMax - 3f, menWalk + 1.6f));
        AddAnimatedResident("Meydan sakini · 4", "Adam4", 1.15f, .92f, true,
            new(plaza.xMax - 3f, menWalk + 2.4f), new(plaza.center.x, menWalk + 2.4f), new(plaza.xMin + 3f, menWalk + 2.4f));

        var seenDistrict = new bool[4];
        foreach (var parcel in ZoningParcels)
        {
            if (parcel.Building == null || seenDistrict[parcel.District])
                continue;
            seenDistrict[parcel.District] = true;
            Vector3 outward = parcel.Sidewalk < parcel.Lot.center.y ? Vector3.back : Vector3.forward;
            var sidewalk = new Vector2(parcel.Lot.center.x, parcel.Sidewalk);
            string model = (parcel.District & 1) == 0 ? "Adam4" : "Woman2";
            if (parcel.CurrentUse == RenewalUse.House)
                AddHouseVisitor(parcel.Building, "Eve dönen kent sakini", model, outward, sidewalk, 8.5f);
            else
                AddApartmentVisitor(parcel.Building, "Apartman sakini", model, outward, sidewalk, 9.2f);
        }
    }
}
