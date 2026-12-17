using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

internal sealed class GeneratedMunicipality
{
    internal const int LegacyRevision = 1;
    internal const int ExpandedLayoutRevision = 2;
    private const int AccessibilityLayoutRevision = 3;
    internal const int CurrentRevision = 4;
    private const long SeedStride = 1_013_904_223L;
    private const int SeedCycle = int.MaxValue - 1;
    private enum Plan { TownCenter, Courtyards, Hills, Garden }

    internal readonly struct Lot
    {
        internal readonly string Name;
        internal readonly Rect Footprint;
        internal readonly float Sidewalk;
        internal readonly RenewalUse Use;

        internal Lot(string name, Rect footprint, float sidewalk, RenewalUse use) =>
            (Name, Footprint, Sidewalk, Use) = (name, footprint, sidewalk, use);
    }

    internal static readonly string[] DistrictNames = { "Kuzeybatı", "Kuzeydoğu", "Güneybatı", "Güneydoğu" };
    private static readonly string[] LegacyNames =
        { "Akpınar", "Söğütlü", "Güneyyaka", "Çamlıova", "Kavakdere", "Yelkovan", "Göltepe", "Kestanelik", "Işıkova", "İncirkent", "Yoncalı", "Yenibağ", "Korupark", "Kuzeybağ", "Gökçeburun", "Kirazova" };
    // turkiye-il-listesi.xlsx, "Plaka koduna göre" page, districts are generated in the game.
    private static readonly string[] ProvinceNames =
    {
        "Adana", "Adıyaman", "Afyonkarahisar", "Ağrı", "Amasya", "Ankara", "Antalya", "Artvin",
        "Aydın", "Balıkesir", "Bilecik", "Bingöl", "Bitlis", "Bolu", "Burdur", "Bursa",
        "Çanakkale", "Çankırı", "Çorum", "Denizli", "Diyarbakır", "Edirne", "Elazığ", "Erzincan",
        "Erzurum", "Eskişehir", "Gaziantep", "Giresun", "Gümüşhane", "Hakkâri", "Hatay", "Isparta",
        "Mersin", "İstanbul", "İzmir", "Kars", "Kastamonu", "Kayseri", "Kırklareli", "Kırşehir",
        "Kocaeli", "Konya", "Kütahya", "Malatya", "Manisa", "Kahramanmaraş", "Mardin", "Muğla",
        "Muş", "Nevşehir", "Niğde", "Ordu", "Rize", "Sakarya", "Samsun", "Siirt",
        "Sinop", "Sivas", "Tekirdağ", "Tokat", "Trabzon", "Tunceli", "Şanlıurfa", "Uşak",
        "Van", "Yozgat", "Zonguldak", "Aksaray", "Bayburt", "Karaman", "Kırıkkale", "Batman",
        "Şırnak", "Bartın", "Ardahan", "Iğdır", "Yalova", "Karabük", "Kilis", "Osmaniye",
        "Düzce"
    };
    private static readonly (int Width, int Depth, float West, float East, float North, float South)[] Plans =
    {
        (122, 85, -50f, 64f, -37f, 36f),
        (124, 90, -72f, 59f, -46f, 39f),
        (129, 88, -53f, 78f, -38f, 50f),
        (126, 89, -68f, 68f, -37f, 46f)
    };
    private static readonly string[] SiteOptions = { "street_lighting", "water_fountain", "cycle_parking", "recycling", "rest_bench", "quiet_garden", "emergency_board", "tree_grate", "picnic_area", "playground" };

    private static readonly string[] ExtraSiteOptions =
        { "wide_gate", "accessible_parking", "school_pavement", "greenway_access", "ihl_bench", "lookout_rail" };

    internal readonly int LayoutRevision;
    internal readonly Rect Bounds;
    internal readonly List<Rect> Streets = new();
    internal readonly List<CityStreetLink> Links = new();
    internal readonly List<Lot> Lots = new();
    internal readonly Dictionary<string, Vector3> Projects = new();
    internal readonly List<Rect> Woodlands = new();
    internal readonly Rect Plaza;
    internal readonly Rect Park;
    internal readonly Rect WestServiceSpur;
    internal readonly Vector3 WestServiceHouse;
    internal readonly Vector3 Hall;
    internal readonly float HallSidewalk;
    internal readonly Vector3 Spawn;
    internal readonly MunicipalTour Tour;
    internal readonly MunicipalTour InfrastructureTour;
    internal readonly Vector3[] LocalTrafficLoop;
    internal readonly float[] CrossStreets;
    internal readonly float[] ParallelStreets;
    private readonly Vector4[] hills;

    internal static Rect BoundsFor(int seed, int layoutRevision = LegacyRevision)
    {
        if (layoutRevision >= ExpandedLayoutRevision)
        {
            var plan = Plans[(int)PlanFor(seed)];
            float halfWidth = plan.Width + seed / 13 % 7;
            float halfDepth = plan.Depth + seed / 53 % 6;
            return Rect.MinMaxRect(-halfWidth, -halfDepth, halfWidth, halfDepth);
        }
        float width = 122f + seed % 10;
        float depth = 83f + (seed / 11) % 7;
        return Rect.MinMaxRect(-width, -depth, width, depth);
    }

    internal static string NameFor(int seed, int term, int layoutRevision = LegacyRevision)
    {
        if (layoutRevision >= CurrentRevision)
        {
            const int batmanIndex = 72 - 1;
            int order = (term - 1) % ProvinceNames.Length;
            int province = order == 0 ? batmanIndex : order <= batmanIndex ? order - 1 : order;
            return $"{ProvinceNames[province]} · {term}. görev";
        }
        if (layoutRevision < ExpandedLayoutRevision)
            return $"{LegacyNames[(seed & int.MaxValue) % LegacyNames.Length]} · {term}. görev";

        // Recover the career offset from the saved city seed, so certificates can use the same name.
        long career = (seed - 1L - SeedStride * term % SeedCycle + SeedCycle) % SeedCycle;
        int index = (int)((career + (term - 1L) * 31L) % ProvinceNames.Length);
        return $"{ProvinceNames[index]} · {term}. görev";
    }

    internal static int SeedFor(int career, int term) => 1 + (int)(((long)career + SeedStride * term) % SeedCycle);

    private static Plan PlanFor(int seed) => (Plan)((seed & int.MaxValue) % Plans.Length);

    internal GeneratedMunicipality(int seed, int layoutRevision = LegacyRevision)
    {
        LayoutRevision = layoutRevision;
        bool newLayout = layoutRevision >= ExpandedLayoutRevision;
        var form = PlanFor(seed);
        var plan = Plans[(int)form];
        Bounds = BoundsFor(seed, layoutRevision);
        var random = new System.Random(seed);
        CrossStreets = new[] { Bounds.xMin + 10f, (newLayout ? plan.West : -64f) + random.Next(-3, 4), 0f,
            (newLayout ? plan.East : 70f) + (newLayout ? random.Next(-3, 4) : random.Next(0, 5)), Bounds.xMax - 10f };
        ParallelStreets = new[] { Bounds.yMin + 10f, (newLayout ? plan.North : -36f) + random.Next(-3, 4), 0f,
            (newLayout ? plan.South : 38f) + random.Next(newLayout ? -2 : -3, 4), Bounds.yMax - 10f };
        float[] x = CrossStreets;
        float[] z = ParallelStreets;
        var northEnd = new int[5];
        var southEnd = new[] { 4, 4, 4, 4, 4 };
        if (newLayout)
        {
            if (form is Plan.Courtyards or Plan.Garden)
                northEnd[1] = 1;
            if (form is Plan.Hills or Plan.Garden)
                southEnd[1] = 3;
            if (form == Plan.Hills)
                northEnd[3] = 1;
            if (form == Plan.Courtyards)
                southEnd[3] = 3;
        }
        foreach (int line in new[] { 0, 1, 3, 4 })
        {
            Streets.Add(Street(x[0], x[4], z[line], true, 2.4f));
            Streets.Add(Street(z[northEnd[line]], z[southEnd[line]], x[line], false, 2.4f));
        }

        float smallRoadZ = -10.5f - random.Next(0, 4) * .5f;
        float westMiddle = (x[0] + x[1]) * .5f;
        WestServiceSpur = new Rect(westMiddle - 6.5f, smallRoadZ - 1.7f, 13f, 3.4f);
        Streets.Add(Rect.MinMaxRect(x[0], WestServiceSpur.yMin, WestServiceSpur.xMin, WestServiceSpur.yMax));
        Streets.Add(Rect.MinMaxRect(WestServiceSpur.xMax, WestServiceSpur.yMin, x[1], WestServiceSpur.yMax));
        WestServiceHouse = new Vector3(westMiddle + 2.2f, 0f, smallRoadZ - 9.9f);

        float plazaX = 10f + random.Next(0, newLayout ? 4 : 6);
        float walkZ = 20f + random.Next(-2, 3);
        Hall = new Vector3(x[3] - 12.5f, 0f, z[3] - 9.75f);
        HallSidewalk = z[3] - 4.08f;
        float plazaWidth = 35f;
        if (newLayout)
        {
            float desired = form switch { Plan.TownCenter => 36f, Plan.Courtyards => 30f, Plan.Hills => 41f, _ => 33f };
            plazaWidth = Mathf.Min(desired + random.Next(0, 4), Hall.x - 8f - plazaX);
            walkZ += form is Plan.Hills or Plan.Garden ? 3f : -2f;
        }
        Plaza = Rect.MinMaxRect(plazaX, walkZ - 5.5f, plazaX + plazaWidth, walkZ + 6.5f);
        var meet = new Vector2(plazaX + 2.4f, walkZ);
        Spawn = new Vector3(meet.x - .3f, .08f, meet.y - 2.7f);
        var first = new Vector2(plazaX + (newLayout ? plazaWidth * .26f : 9f), walkZ);
        var second = new Vector2(plazaX + (newLayout ? plazaWidth * .57f : 20f), walkZ + 1f);
        var third = new Vector2(plazaX + (newLayout ? plazaWidth * .89f : 31f), walkZ);
        Tour = new MunicipalTour("Belediye Hizmet Meydanı", meet,
            new MunicipalTour.Stop("Meydan aydınlatması", new[] { "ihl_square_light" }, meet, first),
            new MunicipalTour.Stop("Meydan yaya bağlantısı", new[] { "ihl_walk" }, first, second),
            new MunicipalTour.Stop("Pazar bekleme alanı", new[] { "ihl_market" }, second, third));
        Projects.Add("ihl_square_light", new Vector3(first.x, .024f, walkZ - 3.5f));
        Projects.Add("ihl_walk", new Vector3(second.x, .024f, walkZ + 4.55f));
        Projects.Add("ihl_market", new Vector3(third.x, .024f, walkZ - 3.65f));

        float parkMargin = newLayout && form != Plan.Garden ? 13f : 8f;
        float westPark = x[1] + parkMargin + random.Next(0, 4);
        float parkEntry = newLayout && form == Plan.Hills ? 18.1f : 12.6f;
        float parkEast = newLayout && form == Plan.Courtyards ? -12f : -8f;
        Park = Rect.MinMaxRect(westPark, parkEntry, parkEast, z[3] - 4.08f);
        Projects.Add("rain_garden", new Vector3(Park.xMax - 6.4f, 0f, Park.yMax - 5.3f));
        Projects.Add("drainage", new Vector3(43f, 0f, -6.45f));
        float clearDrainX = Mathf.Abs(58.45f - x[3]) < 5.2f ? x[3] - 6.8f : 58.45f;
        Projects.Add("clear_drain", new Vector3(clearDrainX, .12f, -4.67f));
        Projects.Add("winter", new Vector3(Park.xMin + 3f, .024f, Park.yMax - 3.2f));

        bool expandedSites = layoutRevision >= CurrentRevision;
        var choices = new List<string>(SiteOptions);
        if (expandedSites)
            choices.AddRange(ExtraSiteOptions);
        var accessibilitySites = choices.Where(Procurement.IsAccessibilityRequest).ToList();
        var generalSites = choices.Where(id => !Procurement.IsAccessibilityRequest(id)).ToList();
        const int siteCount = 5;
        int generalSite = seed % siteCount;
        int siteIndex = 0;
        for (int row = 0; row < 4; row++)
        for (int column = 0; column < 4; column++)
        {
            if (row == 2 && column is 1 or 2 || row == 1 && column == 0)
                continue;

            float west = x[column], east = x[column + 1];
            float north = z[row], south = z[row + 1];
            float middle = (west + east) * .5f;
            float left = Mathf.Lerp(west + 4.35f, east - 4.35f, .17f);
            float right = east + west - left;
            float topLot = north + (north == 0f ? 16.9f : 9.05f);
            float bottomLot = south - (south == 0f ? 16.9f : 9.05f);
            if (newLayout && bottomLot - topLot < 7.15f)
            {
                float lotMidpoint = (topLot + bottomLot) * .5f;
                topLot = lotMidpoint - 3.575f;
                bottomLot = lotMidpoint + 3.575f;
            }
            string area = DistrictNames[District(new Vector2(middle, (north + south) * .5f))];
            if (row != 1 || column is 0 or 3)
            {
                // Cross streets can stop at a park or hillside. A local E–W street must join two existing streets.
                bool runsAcross = newLayout && (row + column + (int)form) % 2 == 0 &&
                    bottomLot - topLot >= 15f && row >= northEnd[column] && row >= northEnd[column + 1] &&
                    row < southEnd[column] && row < southEnd[column + 1];
                Rect connection = runsAcross ? Street(west, east, (topLot + bottomLot) * .5f, true, 1.65f) :
                    Street(north, south, middle, false, 1.65f);
                int frequency = newLayout && form == Plan.TownCenter ? 2 : newLayout ? 3 : 5;
                Links.Add(new CityStreetLink($"grid-{row}-{column}", $"{area} · {row + 1}/{column + 1} ada bağlantısı",
                    connection, runsAcross, startsOpen: (seed / (17 + row * 9 + column * 3) + row + column) % frequency == 0));
            }

            AddLot(left, topLot, north == 0f ? MainWalkEdge(left, 1f) : north + 4.08f, "A");
            AddLot(right, bottomLot, south == 0f ? MainWalkEdge(right, -1f) : south - 4.08f, "B");
            bool originalSite = column is 0 or 3 && (row == 0 || row == 3) || column == 3 && row == 2;
            bool extraSite = expandedSites && (row == 0 && column is 1 or 2 ||
                row == 1 && column is 1 or 2 || row == 3 && column == 2);
            if (originalSite || extraSite)
            {
                // One general issue per five sites, with the position rotated by the city seed.
                var candidates = layoutRevision < AccessibilityLayoutRevision ? choices :
                    siteIndex % siteCount == generalSite ? generalSites : accessibilitySites;
                int pick = random.Next(candidates.Count);
                string job = candidates[pick];
                candidates.RemoveAt(pick);
                siteIndex++;
                Projects.Add(job, new Vector3(right, 0f, topLot));
            }
            else if (random.Next(3) != 0)
                AddLot(right, topLot, north == 0f ? MainWalkEdge(right, 1f) : north + 4.08f, "C");
            if (random.Next(3) == 0)
                AddLot(left, bottomLot, south == 0f ? MainWalkEdge(left, -1f) : south - 4.08f, "D");

            void AddLot(float centerX, float centerZ, float sidewalk, string code)
            {
                float width = 7.3f + random.Next(0, 5) * .42f;
                float depth = 6.15f + random.Next(0, 5) * .16f;
                int useRoll = random.Next(newLayout ? 8 : 6);
                RenewalUse use = useRoll switch
                {
                    0 => RenewalUse.Park,
                    1 => RenewalUse.Empty,
                    2 or 3 => RenewalUse.House,
                    4 or 5 when newLayout && form == Plan.Garden => RenewalUse.Park,
                    6 or 7 when form is Plan.Courtyards or Plan.Hills => RenewalUse.House,
                    _ => RenewalUse.Apartment
                };
                Lots.Add(new Lot($"{area} {row + 1}{column + 1}-{code}",
                    new Rect(centerX - width * .5f, centerZ - depth * .5f, width, depth), sidewalk, use));
            }
        }

        Woodlands.Add(Rect.MinMaxRect(x[0] + 12f, 4.8f, x[1] - 4.8f, z[3] - 12f));
        Woodlands.Add(Rect.MinMaxRect(x[3] + 5f, z[0] + 11f, x[4] - 5f, z[1] - 11f));
        Woodlands.Add(Rect.MinMaxRect(x[1] + 6f, z[3] + 12f, -7f, z[4] - 12f));
        if (newLayout && form is Plan.Hills or Plan.Garden)
            Woodlands.Add(Rect.MinMaxRect(12f, z[3] + 9f, x[3] - 7f, z[4] - 8f));
        var baseHills = new[]
        {
            new Vector4(westMiddle, z[3] * .48f, 21f, 4f + random.Next(0, 4) + (newLayout && form == Plan.Hills ? 2.8f : 0f)),
            new Vector4((x[3] + x[4]) * .5f, (z[0] + z[1]) * .5f, 21f, newLayout && form == Plan.TownCenter ? 3.4f : 5.2f),
            new Vector4(x[1] * .57f, (z[3] + z[4]) * .5f, 23f, 5.2f + random.Next(0, 3))
        };
        hills = newLayout && form == Plan.Hills
            ? new[] { baseHills[0], baseHills[1], baseHills[2], new Vector4(x[3] * .47f, z[4] + 1.3f, 23.5f, 5.9f) }
            : baseHills;
        LocalTrafficLoop = northEnd[3] == 0
            ? new[] { new Vector3(x[3], .014f, z[1]), new Vector3(x[4], .014f, z[1]),
                new Vector3(x[4], .014f, z[0]), new Vector3(x[3], .014f, z[0]) }
            : new[] { new Vector3(x[1], .014f, z[1]), new Vector3(x[0], .014f, z[1]),
                new Vector3(x[0], .014f, z[0]), new Vector3(x[1], .014f, z[0]) };
        for (int district = 0; district < 4; district++)
        {
            bool west = (district & 1) == 0;
            float axis = district < 2 ? z[0] : z[4];
            Links.Add(new CityStreetLink($"surface-{district}", DistrictNames[district] + " · Çevre yolu kaplaması",
                Street(west ? x[1] + 5f : 8f, west ? -8f : x[3] - 5f, axis, true, 2.4f), true, pavingOnly: true));
        }
        Projects.Add("tactile_nw", new Vector3(-13.4f, .123f, -4.72f));
        Projects.Add("tactile_ne", new Vector3(13.4f, .123f, -4.72f));
        Projects.Add("tactile_sw", new Vector3(-13.4f, .123f, 4.72f));
        Projects.Add("tactile_se", new Vector3(13.4f, .123f, 4.72f));
        InfrastructureTour = MunicipalTour.BuildInfrastructureTour(this);
    }

    internal float Height(float x, float z)
    {
        float height = 0f;
        foreach (var hill in hills)
        {
            float dx = x - hill.x;
            float dz = z - hill.y;
            float shape = Mathf.Max(0f, 1f - (dx * dx + dz * dz) / (hill.z * hill.z));
            height += shape * shape * hill.w;
        }
        return height;
    }

    internal static int District(Vector2 point) => (point.x < 0f ? 0 : 1) + (point.y < 0f ? 0 : 2);

    private static float MainWalkEdge(float x, float side)
    {
        foreach (var stop in NeighborhoodTransit.LegacyStops)
            if (stop.Side == side && x >= stop.Left && x <= stop.Right)
                return side * 8.72f;
        return side * 5.88f;
    }

    internal static Rect Street(float from, float to, float axis, bool horizontal, float half) => horizontal
        ? Rect.MinMaxRect(from, axis - half, to, axis + half)
        : Rect.MinMaxRect(axis - half, from, axis + half, to);
}

internal readonly struct CityStreetLink
{
    internal readonly string Id;
    internal readonly string Name;
    internal readonly Rect Footprint;
    internal readonly bool Horizontal;
    internal readonly bool StartsOpen;
    internal readonly bool PavingOnly;

    internal CityStreetLink(string id, string name, Rect footprint, bool horizontal, bool startsOpen = false, bool pavingOnly = false) =>
        (Id, Name, Footprint, Horizontal, StartsOpen, PavingOnly) = (id, name, footprint, horizontal, startsOpen, pavingOnly);
}
