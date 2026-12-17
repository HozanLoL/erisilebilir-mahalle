using System;
using System.Collections.Generic;
using Newtonsoft.Json;

[Flags]
internal enum RenewalRoads { None = 0, NorthSouth = 1, EastWest = 2 }

internal enum RenewalUse { Empty, House, Apartment, Park, Facility, ImprovedFacility }

[JsonObject(MemberSerialization.OptIn)]
internal sealed class RenewalPlan
{
    internal const int ParcelCount = 4;
    internal const RenewalRoads AllRoads = RenewalRoads.NorthSouth | RenewalRoads.EastWest;

    [JsonProperty("roads")] internal RenewalRoads Roads { get; set; }
    [JsonProperty("parcels")] internal RenewalUse[] Parcels { get; set; } =
        new[] { RenewalUse.House, RenewalUse.Empty, RenewalUse.Park, RenewalUse.Apartment };
    [JsonProperty("spent")] internal int Spent { get; set; }
    [JsonProperty("land_uses")] internal Dictionary<string, RenewalUse> LandUses { get; } = new();
    [JsonProperty("street_changes")] internal HashSet<string> StreetChanges { get; } = new();

    internal RenewalUse UseOf(RenewalParcel parcel) => parcel.LegacyIndex >= 0 ? Parcels[parcel.LegacyIndex] :
        LandUses.TryGetValue(parcel.Id, out var use) && parcel.Supports(use) ? use : parcel.DefaultUse;

    internal bool IsOpen(CityStreetLink link) => link.Id switch
    {
        "baglar-ns" => (Roads & RenewalRoads.NorthSouth) != 0,
        "baglar-ew" => (Roads & RenewalRoads.EastWest) != 0,
        _ => link.StartsOpen != StreetChanges.Contains(link.Id)
    };
}
