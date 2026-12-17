using Newtonsoft.Json;
using UnityEngine;

internal enum Municipality { Cinar, Ihlamur, Generated }
internal enum VisitPhase { None, Meeting, Walking, Review }

[JsonObject(MemberSerialization.OptIn)]
internal sealed class MunicipalVisit
{
    internal const int PassMark = 2;
    internal const int CurrentRouteRevision = 1;

    [JsonProperty("phase")] internal VisitPhase Phase { get; set; }
    [JsonProperty("contact")] internal int Contact { get; set; }
    [JsonProperty("route_revision", DefaultValueHandling = DefaultValueHandling.Ignore)] internal int RouteRevision { get; set; }
    [JsonProperty("stop")] internal int Stop { get; set; }
    [JsonProperty("waypoint")] internal int Waypoint { get; set; }
    [JsonProperty("approved_stops")] internal int ApprovedStops { get; set; }

    internal bool InProgress => Phase is VisitPhase.Meeting or VisitPhase.Walking;
    internal bool Approved => Phase == VisitPhase.Review && ApprovedStops >= PassMark;
}

internal sealed class MunicipalTour
{
    internal readonly struct Contact
    {
        internal readonly string Name;
        internal readonly string Role;

        internal Contact(string name, string role) => (Name, Role) = (name, role);
    }

    internal sealed class Stop
    {
        internal readonly string Name;
        internal readonly string[] Projects;
        internal readonly Vector2[] Walk;
        internal Vector2 Point => Walk[^1];

        internal Stop(string name, string[] projects, params Vector2[] walk) => (Name, Projects, Walk) = (name, projects, walk);
    }

    internal static readonly Contact[] Contacts =
    {
        new("Selin Kaya", "Bakanlık temsilcisi · yaya erişimi"),
        new("Murat Demir", "Bakanlık temsilcisi · altyapı")
    };

    private static readonly MunicipalTour Cinar = new("Çınar Parkı girişi", new(-17.4f, 8.75f),
        new Stop("Çınar Parkı Durağı", new[] { "shelter" },
            new(-17.4f, 8.75f), new(-22.5f, 8.75f), new(-23.25f, 11.25f), new(-30.2f, 11.25f)),
        new Stop("Çınar Parkı giriş meydanı", new[] { "shade", "wide_gate" },
            new(-30.2f, 11.25f), new(-23f, 11.25f), new(-22.1f, 12.6f), new(-18.1f, 12.6f), new(-18.05f, 14.1f),
            new(-16.9f, 15.8f), new(-14.25f, 16.35f)),
        new Stop("Çocuk oyun alanı", new[] { "playground", "rest_bench" },
            new(-14.25f, 16.35f), new(-14.8f, 18.9f), new(-15.6f, 21.25f), new(-16.95f, 23.2f),
            new(-17.85f, 25.25f), new(-18.25f, 27.35f), new(-17.85f, 29.25f), new(-16.9f, 31.2f), new(-16.65f, 34.1f)));

    private static readonly MunicipalTour Ihlamur = new("Ihlamur Hizmet Meydanı", new(84.9f, 10.65f),
        new Stop("Hizmet Meydanı", new[] { "ihl_square_light" },
            new(84.9f, 10.65f), new(88.3f, 10.6f)),
        new Stop("Meydan yaya bağlantısı", new[] { "ihl_walk" },
            new(88.3f, 10.6f), new(92.8f, 12.3f), new(96.3f, 12.3f)),
        new Stop("Ihlamur pazar girişi", new[] { "ihl_market" },
            new(96.3f, 12.3f), new(102.7f, 12.3f), new(105.6f, 10.5f)));

    private static readonly MunicipalTour CinarAccessTour = new(Cinar.MeetingName, Cinar.Meeting,
        Cinar.Stops[0], Cinar.Stops[1],
        new Stop("Su Parkı erişilebilir yürüyüş yolu", new[] { "quiet_garden", "rain_garden" },
            new(-14.25f, 16.35f), new(-14.8f, 18.9f), new(-15.6f, 21.25f), new(-16.95f, 23.2f),
            new(-17.85f, 25.25f), new(-18.25f, 27.35f), new(-17.85f, 29.25f), new(-16.9f, 31.2f),
            new(-16.65f, 34.1f), new(-14.5f, 35f), new(-4.9f, 35f), new(4.9f, 35f),
            new(9.2f, 35f), new(12.45f, 34.65f)));

    private static readonly MunicipalTour CinarUtilityTour = new("Dere Caddesi bakım cebi", new(42.1f, -8.55f),
        new Stop("Dere Caddesi su tahliyesi", new[] { "drainage", "clear_drain" },
            new(42.1f, -8.55f), new(44.8f, -7.8f), new(45.3f, -6.6f)),
        new Stop("İlçe Sağlık Müdürlüğü girişi", new[] { "wayfinding", "accessible_parking" },
            new(45.3f, -6.6f), new(51f, -4.8f), new(55.75f, -4.8f), new(55.75f, -8.25f), new(60.4f, -8.25f)),
        new Stop("Hastane yaklaşımı", new[] { "ramp" },
            new(60.4f, -8.25f), new(55.75f, -8.25f), new(55.75f, -4.8f), new(43.25f, -4.8f),
            new(41.2f, -7.29f), new(20.55f, -7.29f), new(19.95f, -6.45f)));

    private static readonly MunicipalTour IhlamurUtilityTour = new("Atölye Parkı yürüyüş yolu", new(103f, 40.15f),
        new Stop("Atölye Parkı bisiklet girişi", new[] { "ihl_cycle" },
            new(103f, 40.15f), new(102.6f, 38.1f), new(103.2f, 36.45f)),
        new Stop("Atölye Caddesi dinlenme cebi", new[] { "ihl_bench" },
            new(103.2f, 36.45f), new(96.8f, 37f), new(94.2f, 37f), new(87.85f, 37f),
            new(87.85f, 33.05f), new(87.5f, 32.7f)),
        new Stop("Hizmet Meydanı yaya bağlantısı", new[] { "ihl_walk", "ihl_market" },
            new(87.5f, 32.7f), new(87.85f, 37f), new(94.2f, 37f), new(97.9f, 36.8f), new(97.85f, 23.32f),
            new(103f, 23.32f), new(103f, 16.7f), new(102.6f, 12.2f), new(97.5f, 12.37f)));

    internal readonly string MeetingName;
    internal readonly Vector2 Meeting;
    internal readonly Stop[] Stops;

    internal MunicipalTour(string meetingName, Vector2 meeting, params Stop[] stops) =>
        (MeetingName, Meeting, Stops) = (meetingName, meeting, stops);

    internal static MunicipalTour For(Municipality city) => city == Municipality.Ihlamur ? Ihlamur : Cinar;
    internal static MunicipalTour For(ProgressState state) => For(state, state.Visit.Contact, state.Visit.RouteRevision);

    internal static MunicipalTour For(ProgressState state, int contact, int revision)
    {
        var layout = state.Generated;
        if (revision == 0)
            return layout?.Tour ?? For(state.City);
        if (contact == 0)
            return layout?.Tour ?? (state.City == Municipality.Ihlamur ? Ihlamur : CinarAccessTour);
        return layout?.InfrastructureTour ?? (state.City == Municipality.Ihlamur ? IhlamurUtilityTour : CinarUtilityTour);
    }

    internal static MunicipalTour BuildInfrastructureTour(GeneratedMunicipality layout)
    {
        var park = layout.Park;
        var plaza = layout.Plaza;
        float walk = park.yMin + 2.4f;
        var meet = new Vector2(park.xMin + 10f, walk + .38f);
        var winter = new Vector2(park.xMin + 4.25f, park.yMax - 4.5f);
        var garden = new Vector2(park.xMax - 4.1f, park.yMax - 5.3f);
        var plazaWalk = layout.Tour.Stops[1].Point;
        var plazaEntry = new Vector2(plaza.xMin + 2.4f, plaza.yMin + .55f);

        return new MunicipalTour("Kent Parkı ana yürüyüş yolu", meet,
            new Stop("Kent Parkı kış bakım hattı", new[] { "winter" },
                meet, new(park.xMin + 4.25f, walk), winter),
            new Stop("Kent Parkı yağmur bahçesi", new[] { "rain_garden" },
                winter, new(park.xMin + 4.25f, walk), new(park.xMax - 2.4f, walk),
                new(park.xMax - 2.4f, garden.y), garden),
            new Stop("Belediye Meydanı yaya bağlantısı", new[] { "ihl_walk", "ihl_square_light" },
                garden, new(park.xMax - 2.4f, garden.y), new(park.xMax - 2.4f, walk),
                new(park.xMax - 2.4f, 5.25f), new(-4.9f, 5.25f), new(4.9f, 5.25f),
                new(plazaEntry.x, 5.8f), plazaEntry, new(plazaEntry.x, plazaWalk.y), plazaWalk));
    }

    internal static string CityName(Municipality city) => city == Municipality.Ihlamur ? "Ihlamur Şehri" : "Batman";
}
