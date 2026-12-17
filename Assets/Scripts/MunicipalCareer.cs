using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

[JsonObject(MemberSerialization.OptIn)]
internal sealed class MunicipalCertificate
{
    [JsonProperty("term")] internal int Term { get; set; }
    [JsonProperty("city")] internal Municipality City { get; set; }
    [JsonProperty("seed")] internal int Seed { get; set; }
    [JsonProperty("layout_revision")] internal int LayoutRevision { get; set; } = GeneratedMunicipality.LegacyRevision;
    [JsonProperty("jobs")] internal int Jobs { get; set; }
    [JsonProperty("finished_at")] internal float FinishedAt { get; set; }
    [JsonProperty("plan_spent")] internal int PlanSpent { get; set; }
    internal string Name => City == Municipality.Generated ? GeneratedMunicipality.NameFor(Seed, Term, LayoutRevision) : MunicipalTour.CityName(City);
}

public sealed partial class ProgressState
{
    [JsonProperty("career_seed")] internal int CareerSeed { get; set; } = 1 + (Guid.NewGuid().GetHashCode() & 0x3fffffff);
    [JsonProperty("city_seed")] internal int CitySeed { get; set; }
    [JsonProperty("layout_revision")] internal int LayoutRevision { get; set; } = GeneratedMunicipality.LegacyRevision;
    [JsonProperty("term")] internal int Term { get; set; } = 1;
    [JsonProperty("opening_budget")] internal int OpeningBudget { get; set; } = Procurement.InitialBudget;
    [JsonProperty("certificates")] internal List<MunicipalCertificate> Certificates { get; } = new();

    private GeneratedMunicipality generated;
    internal GeneratedMunicipality Generated => City == Municipality.Generated ? generated ??= new GeneratedMunicipality(CitySeed, LayoutRevision) : null;
    internal string CityName => City == Municipality.Generated ? GeneratedMunicipality.NameFor(CitySeed, Term, LayoutRevision) : MunicipalTour.CityName(City);
    internal int NextCitySeed => GeneratedMunicipality.SeedFor(CareerSeed, Term + 1);
    internal string NextCityName => GeneratedMunicipality.NameFor(NextCitySeed, Term + 1, GeneratedMunicipality.CurrentRevision);
}

public sealed partial class Procurement
{
    private static readonly IReadOnlyList<PersonDefinition> TownPeople = Array.AsReadOnly(new[]
    {
        new PersonDefinition("Elif", "Hizmet Meydanı’ndan belediye binasına", "Tekerlekli sandalye kullanıyor.", "ihl_walk"),
        new PersonDefinition("Mert", "Meydandan pazar bekleme cebine", "Az görüyor ve akşam güvenli bir yaya hattı arıyor.", "ihl_square_light", "ihl_market"),
        new PersonDefinition("Nermin", "Park girişi ve ana cadde arasında", "Yağmurdan sonra kaygan ve su dolu yollarda yürümekte zorlanıyor.", "drainage", "clear_drain", "rain_garden")
    });

    internal int RequiredCityJobs => State.Generated?.Projects.Count ??
        ProjectIds.Count(id => !IsIhlamurProject(id) || State.City == Municipality.Ihlamur);
    internal int CompletedCityJobs => State.Improvements.Count;
    internal bool CityFinished => CompletedCityJobs == RequiredCityJobs ||
        State.Certificates.Exists(item => item.Term == State.Term && item.City == State.City && item.Seed == State.CitySeed);
    internal bool CanAcceptAssignment => CityFinished && State.Visit.Approved && !State.Finance.Failed;
    internal IReadOnlyList<PersonDefinition> CityPeople => State.Generated != null ? TownPeople : People;

    internal bool AwardCertificate()
    {
        if (!CityFinished || State.Finance.Failed || State.Certificates.Exists(item => item.Term == State.Term))
            return false;
        State.Certificates.Add(new MunicipalCertificate
        {
            Term = State.Term, City = State.City, Seed = State.CitySeed, Jobs = CompletedCityJobs,
            LayoutRevision = State.LayoutRevision, FinishedAt = (float)State.CityMinutes, PlanSpent = State.Renewal.Spent
        });
        return true;
    }

    internal Procurement NextMunicipality()
    {
        if (!CanAcceptAssignment)
            return null;

        var next = new ProgressState
        {
            CareerSeed = State.CareerSeed, Term = State.Term + 1, City = Municipality.Generated, CitySeed = State.NextCitySeed,
            LayoutRevision = GeneratedMunicipality.CurrentRevision,
            Budget = State.Budget, OpeningBudget = State.Budget,
            CityMinutes = NeighborhoodCalendar.StartMinutes + State.NextCitySeed % 4 * NeighborhoodCalendar.DaysPerSeason * NeighborhoodCalendar.DayMinutes,
            ViewYaw = 63f, ViewPitch = 0f
        };
        var spawn = next.Generated.Spawn;
        next.Position = new[] { spawn.x, spawn.y, spawn.z };
        next.Finance.Debt = State.Finance.Debt;
        next.Finance.Installment = State.Finance.Installment;
        next.Finance.PaymentSeconds = State.Finance.PaymentSeconds;
        next.Finance.Overdue = State.Finance.Overdue;
        next.Certificates.AddRange(State.Certificates);
        next.SolvedWorkbookMissions.UnionWith(State.SolvedWorkbookMissions);
        return new Procurement(next);
    }

    internal string PlaceName(string id) => State.City == Municipality.Generated ? id switch
    {
        "ihl_square_light" => "Hizmet Meydanı batı girişi",
        "ihl_walk" => "Meydan yaya bağlantısı",
        "ihl_market" => "Pazar bekleme alanı",
        "rain_garden" => "Kent Parkı yağmur bahçesi",
        "clear_drain" => "Ana cadde doğu mazgalı",
        "drainage" => "Ana cadde su hattı",
        "rest_bench" => "Mahalle dinlenme cebi",
        "emergency_board" => "Mahalle toplanma alanı",
        "playground" => "Mahalle çocuk oyun alanı",
        "wide_gate" => "Mahalle parkı girişi",
        "accessible_parking" => "Mahalle otoparkı",
        "school_pavement" => "Mahalle yaya yolu",
        "greenway_access" => "Mahalle yeşil yolu",
        "ihl_bench" => "Mahalle yürüyüş yolu",
        _ => Projects[id].Place
    } : Projects[id].Place;

    internal string ProjectTitle(string id) => $"{PlaceName(id)} · {Projects[id].ShortName}";
}
