using System.Collections.Generic;
using UnityEngine;

internal sealed class RenewalParcel
{
    internal string Id;
    internal string Name;
    internal Rect Lot;
    internal float Sidewalk;
    internal int LegacyIndex = -1;
    internal RenewalUse DefaultUse;
    internal RenewalUse CurrentUse;
    internal Transform Original;
    internal Transform OriginalApproach;
    internal Transform Development;
    internal Rect? ActiveFootprint;
    internal Transform Building;

    internal int District => GeneratedMunicipality.District(Lot.center);
    internal bool Civic => DefaultUse == RenewalUse.Facility;
    internal bool Supports(RenewalUse use) => Civic ? use is RenewalUse.Facility or RenewalUse.ImprovedFacility :
        use is >= RenewalUse.Empty and <= RenewalUse.Park;
    internal Vector3 ViewPosition => new(Lot.center.x, .15f, Sidewalk);
    internal float ViewYaw => Sidewalk < Lot.center.y ? 0f : 180f;
}

public static partial class NeighborhoodWorld
{
    internal static readonly Rect[] RenewalParcels =
    {
        new(51.34f, 29.34f, 5.2f, 4.6f), new(62.48f, 29.34f, 5.2f, 4.6f),
        new(51.34f, 40.06f, 5.2f, 4.6f), new(62.48f, 40.06f, 5.2f, 4.6f)
    };

    private static readonly List<RenewalParcel> zoningParcels = new();
    private static readonly List<CityStreetLink> zoningLinks = new();
    private static Transform zoningRoot;
    private static Material parcelPaving, parcelSoil, parcelTimber, parcelSteel, parcelLeaf, parcelFacade;
    internal static IReadOnlyList<RenewalParcel> ZoningParcels => zoningParcels;
    internal static IReadOnlyList<CityStreetLink> ZoningLinks => zoningLinks;

    private static void ResetZoning()
    {
        zoningParcels.Clear();
        zoningLinks.Clear();
        if (GeneratedLayout != null)
            zoningLinks.AddRange(GeneratedLayout.Links);
        else
        {
            zoningLinks.Add(new CityStreetLink("baglar-ns", "Bağlar kuzey–güney", NorthSouthRenewalRoad, false));
            zoningLinks.Add(new CityStreetLink("baglar-ew", "Bağlar doğu–batı", EastWestRenewalRoad, true));
            for (int district = 0; district < 4; district++)
            {
                bool west = (district & 1) == 0;
                float axis = district < 2 ? NorthLocalStreet : SouthLocalStreet;
                zoningLinks.Add(new CityStreetLink($"surface-{district}", GeneratedMunicipality.DistrictNames[district] + " · Çevre yolu kaplaması",
                    GeneratedMunicipality.Street(west ? -48f : 8f, west ? -8f : 42f, axis, true, 2.4f), true, pavingOnly: true));
            }
        }
    }

    private static void PrepareZoning(Transform world, Material paving)
    {
        zoningRoot = Group("Şehir imar parselleri", world, Vector3.zero);
        parcelPaving = paving;
        parcelSoil = Grain("Boş parsel sıkıştırılmış toprağı", new Color32(134, 113, 84, 255), 16, 56);
        parcelTimber = Surface("Kent mobilyası", new Color32(132, 89, 57, 255));
        parcelSteel = Surface("Parsel donatısı", new Color32(64, 79, 71, 255));
        parcelLeaf = Surface("Parsel bitkileri", new Color32(91, 119, 73, 255));
        parcelFacade = Surface("Yenilenen kamu tesisi cephe kaplaması", new Color32(41, 103, 99, 255));
    }

    private static void BuildRenewalDistrict()
    {
        var baseline = new RenewalPlan();
        for (int index = 0; index < RenewalParcels.Length; index++)
        {
            bool north = index < 2;
            float sidewalk = north ? EastQuarterNorth + LocalRoadHalfWidth + LocalFootway : SouthLocalStreet - LocalRoadHalfWidth - LocalFootway;
            BuildZoningLot($"baglar-{index + 1}", $"Bağlar Adası · Parsel {index + 1}", RenewalParcels[index],
                sidewalk, baseline.Parcels[index], index);
        }
    }

    private static void RegisterResidentialLot(string name, Transform building, Transform approach, Rect area, float sidewalk, bool house)
    {
        var use = house ? RenewalUse.House : RenewalUse.Apartment;
        zoningParcels.Add(new RenewalParcel
        {
            Id = "home:" + name, Name = name, Lot = area, Sidewalk = sidewalk, DefaultUse = use, CurrentUse = use,
            Original = building, OriginalApproach = approach, ActiveFootprint = area, Building = building
        });
    }

    private static void RegisterFacility(string name, Rect area, float sidewalk)
    {
        zoningParcels.Add(new RenewalParcel
        {
            Id = "facility:" + name, Name = name, Lot = area, Sidewalk = sidewalk,
            DefaultUse = RenewalUse.Facility, CurrentUse = RenewalUse.Facility
        });
    }

    private static void BuildZoningLot(string id, string name, Rect area, float sidewalk, RenewalUse use, int legacyIndex = -1)
    {
        var parcel = new RenewalParcel { Id = id, Name = name, Lot = area, Sidewalk = sidewalk, DefaultUse = use, LegacyIndex = legacyIndex };
        zoningParcels.Add(parcel);
        ReplaceParcel(parcel, use);
        var connection = Rect.MinMaxRect(area.center.x - 1.2f, Mathf.Min(sidewalk, area.center.y),
            area.center.x + 1.2f, Mathf.Max(sidewalk, area.center.y));
        terrainPads.Add(Inflate(area, .4f));
        terrainPads.Add(connection);
    }

    internal static bool ApplyRenewalPlan(RenewalPlan plan)
    {
        bool changed = RebuildStreetNetwork(plan);
        foreach (var parcel in zoningParcels)
        {
            RenewalUse use = plan.UseOf(parcel);
            if (parcel.CurrentUse == use)
                continue;

            ReplaceParcel(parcel, use);
            changed = true;
        }
        return changed;
    }

    private static void ReplaceParcel(RenewalParcel parcel, RenewalUse use)
    {
        if (parcel.Development != null)
        {
            parcel.Development.gameObject.SetActive(false);
            ForgetBenches(parcel.Development);
            if (Application.isPlaying)
                Object.Destroy(parcel.Development.gameObject);
            else
                Object.DestroyImmediate(parcel.Development.gameObject);
        }
        parcel.Development = null;
        parcel.CurrentUse = use;
        Rect lot = parcel.Lot;

        if (parcel.Civic)
        {
            if (use == RenewalUse.ImprovedFacility)
            {
                var facade = Group(parcel.Name + " cephe yenilemesi", zoningRoot, Vector3.zero);
                float front = Mathf.Sign(parcel.Sidewalk - lot.center.y);
                float z = front > 0f ? lot.yMax : lot.yMin;
                var band = Group("Yenilenen giriş cephesi", facade, new Vector3(lot.center.x, 2.8f, z + front * .10f));
                if (front > 0f)
                    band.localRotation = Quaternion.Euler(0f, 180f, 0f);
                Box("Cephe saçak bandı", band, Vector3.zero, new Vector3(Mathf.Min(lot.width * .63f, 7f), .26f, .20f), parcelFacade);
                AddSignText(band, "YENİLENEN KAMU TESİSİ", new Vector3(0f, 0f, -.104f), .032f, 3.8f, .19f);
                parcel.Development = facade;
            }
            return;
        }

        if (parcel.ActiveFootprint is Rect previous)
            Buildings.Remove(previous);
        parcel.ActiveFootprint = null;
        parcel.Building = null;
        if (parcel.Original != null)
        {
            bool restored = use == parcel.DefaultUse;
            parcel.Original.gameObject.SetActive(restored);
            parcel.OriginalApproach.gameObject.SetActive(restored);
            if (restored)
            {
                parcel.ActiveFootprint = lot;
                parcel.Building = parcel.Original;
                Buildings.Add(lot);
                return;
            }
        }

        var content = Group(parcel.Name + " · imar uygulaması", zoningRoot, Vector3.zero);
        parcel.Development = content;
        if (use == RenewalUse.Empty)
        {
            GroundPanel("Boş parsel zemini", content, lot.center.x, lot.center.y, lot.width, lot.height, .023f, parcelSoil, 1.18f);
            return;
        }

        bool facesNorth = parcel.Sidewalk < lot.center.y;
        if (use == RenewalUse.Park)
        {
            float benchZ = lot.center.y + (facesNorth ? .64f : -.64f);
            GroundPanel("Cep parkı taş zemini", content, lot.center.x, lot.center.y, lot.width, lot.height, .023f, parcelPaving, 1.18f);
            float edge = facesNorth ? lot.yMin : lot.yMax;
            AddConnectingPaving(content, "Cep parkı girişi", lot.center.x, parcel.Sidewalk, edge, 2.15f, parcelPaving);
            AddBench(content, new Vector3(lot.center.x, .026f, benchZ), facesNorth ? 0f : 180f, parcelTimber, parcelSteel);
            foreach (float side in new[] { -1f, 1f })
            {
                var planter = new Vector3(lot.center.x + side * Mathf.Min(1.73f, lot.width * .36f), .026f, benchZ);
                if (RuntimeCustomMeshLoader.HasEmh("BitkiKasasi"))
                {
                    var box = AddEmhModel("BitkiKasasi", "Cep parkı bitki sandığı", content, planter,
                        new Vector3(.78f, .52f, .64f), 0f);
                    AddModelCollider(box, "Bitki sandığı çarpışması", .45f);
                }
                else
                {
                    var fallback = planter + Vector3.up * .114f;
                    Box("Cep parkı bitki sandığı", content, fallback, new Vector3(.65f, .28f, .63f), parcelTimber, true);
                    Sphere("Cep parkı çalısı", content, fallback + Vector3.up * .28f, new Vector3(.43f, .47f, .45f), parcelLeaf);
                }
            }
            return;
        }

        bool house = use == RenewalUse.House;
        parcel.Building = PlaceResidence(content, parcel.Name, house ? "Mustakil-Ev" : "Pastel-Apartman",
            new Vector3(lot.center.x, 0f, lot.center.y), new Vector3(lot.width - .12f, house ? 6.3f : 21f, lot.height - .14f),
            facesNorth ? 180f : 0f, parcel.Sidewalk, parcelPaving);
        parcel.ActiveFootprint = Buildings[^1];
    }

    private static void FinishZoning()
    {
        if (GeneratedLayout == null)
        {
            foreach (var point in new[] { new Vector2(-29f, -54.5f), new Vector2(34.5f, -54.5f),
                         new Vector2(-43f, 54.6f), new Vector2(54f, 54.8f) })
            {
                var lot = new Rect(point.x - 3.45f, point.y - 2.95f, 6.9f, 5.9f);
                bool touchesStreet = false;
                foreach (var walk in streetFootways)
                    touchesStreet |= walk.Overlaps(lot);
                if (!touchesStreet && PlanAreaClear(lot, includeGreen: true))
                {
                    int district = GeneratedMunicipality.District(point);
                    float sidewalk = point.y < 0f ? -50.08f : 53.08f;
                    BuildZoningLot($"vacant-{district}", GeneratedMunicipality.DistrictNames[district] + " · Yeni parsel",
                        lot, sidewalk, RenewalUse.Empty);
                }
            }
            FindAuthoredLinks();
        }
        foreach (var link in zoningLinks)
            terrainPads.Add(Inflate(link.Footprint, 1.4f));
    }

    private static bool PlanAreaClear(Rect area, bool includeGreen)
    {
        foreach (var parcel in zoningParcels)
            if (Inflate(parcel.Lot, .3f).Overlaps(area))
                return false;
        foreach (Rect building in Buildings)
            if (Inflate(building, .3f).Overlaps(area))
                return false;
        foreach (var site in ProjectPoints)
        {
            if (City != Municipality.Ihlamur && Procurement.IsIhlamurProject(site.Key))
                continue;
            if (area.Overlaps(new Rect(site.Value.x - 3.2f, site.Value.z - 3.05f, 6.4f, 6.1f)))
                return false;
        }
        if (includeGreen && (area.Overlaps(Rect.MinMaxRect(-48f, 11f, -8.5f, 41.4f)) ||
            area.Overlaps(Rect.MinMaxRect(6.8f, 30f, 22.9f, 41f)) ||
            City == Municipality.Ihlamur && area.Overlaps(IhlamurParkBounds)))
            return false;
        return true;
    }

    private static void FindAuthoredLinks()
    {
        Physics.SyncTransforms();
        var obstacles = new Collider[48];
        for (int district = 0; district < 4; district++)
        {
            bool west = (district & 1) == 0;
            bool north = district < 2;
            float minX = west ? WestLocalStreet : 0f;
            float maxX = west ? 0f : EastLocalStreet;
            float minZ = north ? NorthLocalStreet : 0f;
            float maxZ = north ? 0f : SouthLocalStreet;
            int count = 0;
            for (int pass = 0; pass < 2 && count < 3; pass++)
            {
                bool horizontal = pass == 0;
                float a = horizontal ? minX : minZ;
                float b = horizontal ? maxX : maxZ;
                float firstAxis = horizontal ? minZ : minX;
                float lastAxis = horizontal ? maxZ : maxX;
                for (float axis = firstAxis + 7f; axis <= lastAxis - 7f && count < 3; axis += 2.5f)
                {
                    var joins = new List<float>();
                    float? roadStart = null;
                    for (float p = a; p <= b; p += .5f)
                    {
                        var point = horizontal ? new Vector2(p, axis) : new Vector2(axis, p);
                        bool onRoad = false;
                        foreach (var road in Roads)
                            if (road.Contains(point)) { onRoad = true; break; }
                        if (onRoad)
                            roadStart ??= p;
                        else if (roadStart is float startOfRoad)
                        {
                            joins.Add((startOfRoad + p - .5f) * .5f);
                            roadStart = null;
                        }
                    }
                    if (roadStart is float lastRoad)
                        joins.Add((lastRoad + b) * .5f);
                    for (int j = 1; j < joins.Count && count < 3; j++)
                    {
                        float start = joins[j - 1], end = joins[j];
                        if (end - start < 9f)
                            continue;
                        var path = GeneratedMunicipality.Street(start, end, axis, horizontal, 1.65f);
                        var interior = GeneratedMunicipality.Street(start + 2.5f, end - 2.5f, axis, horizontal, 2.61f);
                        if (!PlanAreaClear(interior, includeGreen: true) || OverlapsOldLayout(interior) ||
                            !StreetJoinsRoad(start, axis, horizontal) || !StreetJoinsRoad(end, axis, horizontal))
                            continue;
                        Bounds bounds = new(new Vector3(interior.center.x, .88f, interior.center.y),
                            new Vector3(interior.width, 1.33f, interior.height));
                        if (HasStreetObstacle(bounds))
                            continue;
                        string name = GeneratedMunicipality.DistrictNames[district] + $" · Bağlantı {count + 1}";
                        zoningLinks.Add(new CityStreetLink($"link-{district}-{count}", name, path, horizontal));
                        count++;
                    }
                }
            }
        }

        bool OverlapsOldLayout(Rect area)
        {
            foreach (var existing in zoningLinks)
                if (!existing.PavingOnly && Inflate(existing.Footprint, .85f).Overlaps(area))
                    return true;
            foreach (var stop in NeighborhoodTransit.Stops)
                if (Inflate(stop.Bay, 3.5f).Overlaps(area))
                    return true;
            return false;
        }

        bool StreetJoinsRoad(float p, float axis, bool horizontal)
        {
            var point = horizontal ? new Vector2(p, axis) : new Vector2(axis, p);
            foreach (var road in Roads)
                if (road.Contains(point))
                    return true;
            return false;
        }

        bool HasStreetObstacle(Bounds area)
        {
            int hits = Physics.OverlapBoxNonAlloc(area.center, area.extents, obstacles, Quaternion.identity,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int index = 0; index < hits; index++)
                if (obstacles[index].transform.IsChildOf(townRoot))
                    return true;
            return false;
        }
    }
}
