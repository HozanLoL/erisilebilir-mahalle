using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

public sealed class ProgressLoadResult
{
    public string Status { get; }
    public ProgressState State { get; }
    public bool ImportedFromGodot { get; }

    public ProgressLoadResult(string status, ProgressState state = null, bool importedFromGodot = false)
    {
        Status = status;
        State = state;
        ImportedFromGodot = importedFromGodot;
    }
}

public sealed class ProgressStore
{
    public const int Version = 13;
    public const int CurrentMapLayout = 5;
    internal const string UnityPositionOrigin = "unity_feet";
    private const int FormerGrant = 60;
    private const int LegacyLayoutBudget = Procurement.InitialBudget + Procurement.OriginalProjectCount * Procurement.InspectionReward + FormerGrant;
    private static readonly object FileLock = new object();
    private static readonly Encoding SaveEncoding = new UTF8Encoding(false);
    private static readonly JsonSerializerSettings SaveSettings = new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore };
    private readonly string path;
    private readonly string legacyPath;
    private readonly string formerUnityPath;

    public string LastError { get; private set; }

    public ProgressStore(string path, string legacyPath = null, string formerUnityPath = null)
    {
        this.path = Path.GetFullPath(path);
        this.formerUnityPath = formerUnityPath;
        if (legacyPath == null && Environment.OSVersion.Platform == PlatformID.Win32NT)
        {
            string roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            if (!string.IsNullOrEmpty(roaming)) legacyPath = Path.Combine(roaming, "ErisilebilirMahalleGodot4", "progress.json");
        }
        this.legacyPath = legacyPath;
    }

    public bool HasAnySave()
    {
        lock (FileLock) return CheckpointExists(FindCheckpoint());
    }

    public ProgressLoadResult Load()
    {
        lock (FileLock)
        {
            string source = FindCheckpoint();
            bool useLegacy = source != path && source == legacyPath;
            var primary = ReadFile(source);
            if (IsNewer(primary)) return new ProgressLoadResult("newer_version");

            var state = Decode(primary, out int sourceVersion);
            if (state != null)
            {
                bool imported = useLegacy || !IsUnityPosition(primary);
                bool migrated = source != path || imported || sourceVersion < Version || state.MapLayout < CurrentMapLayout;
                return new ProgressLoadResult(migrated ? "migrated" : "loaded", state, imported);
            }

            var backup = ReadFile(source + ".bak");
            state = Decode(backup, out _);
            if (state != null) return new ProgressLoadResult("backup", state, useLegacy || !IsUnityPosition(backup));
            if (IsNewer(backup)) return new ProgressLoadResult("newer_version");
            return new ProgressLoadResult(CheckpointExists(source) ? "damaged" : "empty");
        }
    }

    private string FindCheckpoint()
    {
        if (CheckpointExists(path))
            return path;
        if (CheckpointExists(formerUnityPath))
            return formerUnityPath;
        return CheckpointExists(legacyPath) ? legacyPath : path;
    }

    public bool Save(ProgressState state) => Write(state, reset: false);
    public bool Reset(ProgressState state) => Write(state, reset: true);

    private bool Write(ProgressState state, bool reset)
    {
        lock (FileLock)
        {
            LastError = null;
            try
            {
                string content = JsonConvert.SerializeObject(state, SaveSettings);
                if (state == null || Decode(Parse(content), out _) == null)
                {
                    LastError = "Kayıt verisi geçersiz.";
                    return false;
                }

                string backupPath = path + ".bak";
                var current = ReadFile(path);
                var backup = ReadFile(backupPath);
                if (!reset && (IsNewer(current) || IsNewer(backup)))
                {
                    LastError = "Bu kayıt daha yeni bir oyun sürümüne ait.";
                    return false;
                }

                Directory.CreateDirectory(Path.GetDirectoryName(path));
                WriteStaged(path, content);
                bool validPrimary = Decode(current, out _) != null;
                if (reset || (!validPrimary && Decode(backup, out _) == null))
                {
                    WriteStaged(backupPath, content);
                    ReplaceStaged(backupPath);
                    ReplaceStaged(path);
                }
                else
                {
                    ReplaceStaged(path, validPrimary ? backupPath : null);
                }
                return true;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is JsonException
                || error is NotSupportedException || error is System.Security.SecurityException)
            {
                LastError = error.Message;
                return false;
            }
        }
    }

    private static void WriteStaged(string destination, string content)
    {
        byte[] bytes = SaveEncoding.GetBytes(content);
        using var stream = new FileStream(destination + ".tmp", FileMode.Create, FileAccess.Write, FileShare.None);
        stream.Write(bytes, 0, bytes.Length);
        stream.Flush(flushToDisk: true);
    }

    private static void ReplaceStaged(string destination, string backup = null)
    {
        string staged = destination + ".tmp";
        if (File.Exists(destination)) File.Replace(staged, destination, backup);
        else File.Move(staged, destination);
    }

    private static bool CheckpointExists(string file) => file != null && (File.Exists(file) || File.Exists(file + ".bak"));

    private static JObject Parse(string content)
    {
        using var source = new StringReader(content);
        using var json = new JsonTextReader(source) { DateParseHandling = DateParseHandling.None, MaxDepth = 32 };
        var result = JObject.Load(json, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
        return json.Read() ? null : result;
    }

    private static JObject ReadFile(string file)
    {
        if (!File.Exists(file)) return null;
        try
        {
            return Parse(File.ReadAllText(file, SaveEncoding));
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is JsonException
            || error is System.Security.SecurityException)
        {
            return null;
        }
    }

    private static bool IsNewer(JObject data)
    {
        var token = data?["version"];
        if (token is JValue raw && raw.Value is BigInteger largeVersion) return largeVersion > Version;
        if (!TryNumber(token, out double version)) return false;
        return version > Version || (version == Version &&
            TryNumber(data["map_layout"], out double layout) && layout > CurrentMapLayout);
    }
    private static bool IsUnityPosition(JObject data) => ReadString(data?["position_origin"]) == UnityPositionOrigin;

    private static ProgressState Decode(JObject data, out int version)
    {
        if (!TryInteger(data?["version"], 1, Version, out version)) return null;
        int layout = 1;
        if (version >= 4 && data["map_layout"] != null &&
            !TryInteger(data["map_layout"], 1, CurrentMapLayout, out layout)) return null;
        if (layout >= 2 && !IsUnityPosition(data)) return null;
        var city = Municipality.Cinar;
        if (version >= 9)
        {
            int latestCity = (int)(version >= 10 ? Municipality.Generated : Municipality.Ihlamur);
            if (!TryInteger(data["municipality"], (int)Municipality.Cinar, latestCity, out int municipality))
                return null;
            city = (Municipality)municipality;
        }
        var state = new ProgressState { MapLayout = layout, City = city, Term = city == Municipality.Ihlamur ? 2 : 1 };
        if (version >= 10 && !TryReadCareer(data, state))
            return null;

        const int beforeRecoveryProjectCount = 13;
        int maximum = version >= 5 ? Procurement.MaximumBudget :
            layout >= 3 ? Procurement.InitialBudget + beforeRecoveryProjectCount * Procurement.InspectionReward + FormerGrant
            : version == 1 ? 100 : version == 2 ? 200 : LegacyLayoutBudget;
        var cityBounds = state.Generated?.Bounds ?? NeighborhoodWorld.BoundsFor(city);
        float xBound = layout >= 4 ? cityBounds.xMax : layout == 3 ? 68f : layout == 2 ? 46f : version == 1 ? 7.8f : version >= 4 ? 17f : 15.8f;
        float zBound = layout >= 4 ? cityBounds.yMax : layout == 3 ? 47f : layout == 2 ? 33f : version == 1 ? 5.8f : version >= 4 ? 19f : 11.8f;
        if (!TryInteger(data["budget"], 0, maximum, out int budget) || !TryReadPosition(data["position"], xBound, zBound, out var position))
            return null;

        state.Budget = budget;
        state.Position = position;
        if (layout >= 2)
        {
            if (TryNumber(data["view_yaw"], out double yaw) && yaw >= 0 && yaw <= 360) state.ViewYaw = (float)yaw;
            if (TryNumber(data["view_pitch"], out double pitch) && Math.Abs(pitch) <= 80) state.ViewPitch = (float)pitch;
        }
        if (version == 1)
        {
            if (!TryBoolean(data["ramp_installed"], out bool ramp)) return null;
            if (ramp) state.Improvements.Add("ramp");
            return state;
        }

        if (!TryReadIds(data["improvements"], state.Improvements) || !TryReadIds(data["inspections"], state.Inspections))
            return null;

        if (version < 5)
        {
            if (!TryBoolean(data["grant_claimed"], out bool grant) ||
                (grant && (state.Inspections.Count < 4 || state.Improvements.Count < 2)))
                return null;
            state.LegacyGrantUnits = grant ? FormerGrant : 0;
        }
        else
        {
            if (data["legacy_grant_units"] != null)
            {
                if (!TryInteger(data["legacy_grant_units"], FormerGrant, FormerGrant, out int legacyGrant))
                    return null;
                state.LegacyGrantUnits = legacyGrant;
            }
            if (!TryReadFinance(data["municipal_finance"] as JObject, state.Finance))
                return null;
            if (version == 5 && state.Improvements.Count == 0)
                state.Finance.TaxSeconds = Procurement.TaxInterval;
        }
        if (version >= 7)
        {
            if (!TryNumber(data["city_minutes"], out double cityMinutes) ||
                cityMinutes < 0 || cityMinutes > NeighborhoodCalendar.MaximumMinutes)
                return null;
            state.CityMinutes = cityMinutes;
        }
        if (version >= 8 && !TryReadRenewal(data["renewal_plan"] as JObject, state, version >= 10))
            return null;
        if (version >= 9 && !TryReadVisit(data["municipal_visit"] as JObject, state))
            return null;
        if (version >= 11 && !TryReadCitizenRequests(data["citizen_requests"] as JObject, state))
            return null;
        if (data["solved_workbook_missions"] is JToken solved)
        {
            if (!TryReadWorkbookMissions(solved, state, version <= 12))
                return null;
        }

        if (state.Inspections.Exists(id => !Procurement.IsProjectAvailable(state, id)) ||
            state.Improvements.Exists(id => !Procurement.IsProjectAvailable(state, id)))
            return null;
        if (version < 4) return state;
        if (!TryReadContracts(data["contracts"], state, version <= 12) || !TryReadHistory(data["contract_history"], state))
            return null;
        return state;
    }

    private static bool TryReadWorkbookMissions(JToken token, ProgressState state, bool legacy)
    {
        if (token is not JArray entries || entries.Count > (legacy ? 102 : AccessibilityCase.InPlayOrder.Length))
            return false;
        foreach (var entry in entries)
        {
            string id = ReadString(entry);
            if (legacy && id != null && !AccessibilityCase.IsKnown(id))
                continue;
            if (!AccessibilityCase.IsKnown(id) || !state.SolvedWorkbookMissions.Add(id))
                return false;
        }
        return true;
    }

    private static bool TryReadCitizenRequests(JObject data, ProgressState state)
    {
        if (data == null || !TryNumber(data["delivery_seconds"], out double seconds) || seconds <= 0 ||
            seconds > CitizenRequestInbox.DeliveryInterval || data["entries"] is not JArray entries ||
            entries.Count > Procurement.ProjectIds.Count + Procurement.RetiredRecoveryProjectCount)
            return false;

        var ids = new HashSet<string>();
        foreach (var item in entries)
        {
            if (item is not JObject entry)
                return false;
            string project = ReadString(entry["project"]);
            if (Procurement.IsRetiredRecoveryProject(project))
                continue;
            if (project == null || !Procurement.Projects.ContainsKey(project) || !Procurement.IsProjectAvailable(state, project) ||
                !ids.Add(project) || !TryNumber(entry["received_at"], out double received) ||
                received < 0 || received > NeighborhoodCalendar.MaximumMinutes || !TryBoolean(entry["read"], out bool read))
                return false;
            state.CitizenRequests.Entries.Add(new CitizenRequest { ProjectId = project, ReceivedAt = (float)received, Read = read });
        }
        state.CitizenRequests.DeliverySeconds = (float)seconds;
        string tracked = ReadString(data["tracked_project"]);
        if (tracked != null && ids.Contains(tracked))
            state.CitizenRequests.TrackedProjectId = tracked;
        return true;
    }

    private static bool TryReadCareer(JObject data, ProgressState state)
    {
        if (!TryInteger(data["career_seed"], 1, int.MaxValue, out int career) ||
            !TryInteger(data["city_seed"], 0, int.MaxValue, out int citySeed) ||
            !TryInteger(data["term"], 1, int.MaxValue - 1, out int term) ||
            !TryInteger(data["opening_budget"], 0, Procurement.MaximumBudget, out int opening) ||
            (state.City == Municipality.Generated) != (citySeed > 0) ||
            (state.City != Municipality.Cinar && term < 2) || data["certificates"] is not JArray certificates || certificates.Count > term)
            return false;

        state.CareerSeed = career;
        state.CitySeed = citySeed;
        state.Term = term;
        state.OpeningBudget = opening;
        if (!TryReadLayoutRevision(data["layout_revision"], out int layoutRevision))
            return false;
        state.LayoutRevision = layoutRevision;
        int previous = 0;
        foreach (var item in certificates)
        {
            if (item is not JObject entry || !TryInteger(entry["term"], previous + 1, term, out int completedTerm) ||
                !TryInteger(entry["city"], (int)Municipality.Cinar, (int)Municipality.Generated, out int city) ||
                !TryInteger(entry["seed"], 0, int.MaxValue, out int seed) || ((Municipality)city == Municipality.Generated) != (seed > 0) ||
                !TryReadLayoutRevision(entry["layout_revision"], out int certificateRevision) ||
                !TryInteger(entry["jobs"], 1, Procurement.ProjectIds.Count + Procurement.RetiredRecoveryProjectCount, out int jobs) ||
                !TryNumber(entry["finished_at"], out double time) || time < 0 || time > NeighborhoodCalendar.MaximumMinutes ||
                !TryInteger(entry["plan_spent"], 0, Procurement.MaximumBudget, out int spent))
                return false;
            state.Certificates.Add(new MunicipalCertificate
            {
                Term = completedTerm, City = (Municipality)city, Seed = seed, Jobs = jobs, FinishedAt = (float)time,
                PlanSpent = spent, LayoutRevision = certificateRevision
            });
            previous = completedTerm;
        }
        return true;
    }

    private static bool TryReadLayoutRevision(JToken value, out int revision)
    {
        revision = GeneratedMunicipality.LegacyRevision;
        return value == null || TryInteger(value, GeneratedMunicipality.LegacyRevision, GeneratedMunicipality.CurrentRevision, out revision);
    }

    private static bool TryReadVisit(JObject data, ProgressState state)
    {
        if (data == null || !TryInteger(data["phase"], (int)VisitPhase.None, (int)VisitPhase.Review, out int phase) ||
            !TryInteger(data["contact"], 0, MunicipalTour.Contacts.Length - 1, out int contact))
            return false;
        int revision = 0;
        if (data["route_revision"] != null && !TryInteger(data["route_revision"], 0, MunicipalVisit.CurrentRouteRevision, out revision))
            return false;
        var tour = MunicipalTour.For(state, contact, revision);
        if (!TryInteger(data["stop"], 0, tour.Stops.Length, out int stop) ||
            !TryInteger(data["approved_stops"], 0, stop, out int approved))
            return false;

        var stage = (VisitPhase)phase;
        if ((stage == VisitPhase.Review) != (stop == tour.Stops.Length) ||
            ((stage is VisitPhase.None or VisitPhase.Meeting) && stop != 0))
            return false;
        int lastWaypoint = stage == VisitPhase.Walking ? tour.Stops[stop].Walk.Length - 1 : 0;
        if (!TryInteger(data["waypoint"], 0, lastWaypoint, out int waypoint))
            return false;

        state.Visit = new MunicipalVisit
        {
            Phase = stage, Contact = contact, Stop = stop, Waypoint = waypoint, ApprovedStops = approved, RouteRevision = revision
        };
        return true;
    }

    private static bool TryReadRenewal(JObject data, ProgressState state, bool citywide)
    {
        if (data == null || !TryInteger(data["roads"], 0, (int)RenewalPlan.AllRoads, out int roads) ||
            !TryInteger(data["spent"], 0, Procurement.MaximumBudget, out int spent) ||
            data["parcels"] is not JArray parcels || parcels.Count != RenewalPlan.ParcelCount)
            return false;

        var plan = new RenewalPlan { Roads = (RenewalRoads)roads, Spent = spent };
        for (int i = 0; i < parcels.Count; i++)
        {
            if (!TryInteger(parcels[i], (int)RenewalUse.Empty, (int)RenewalUse.Park, out int use))
                return false;
            plan.Parcels[i] = (RenewalUse)use;
        }
        if (citywide)
        {
            if (data["land_uses"] is not JObject changes || data["street_changes"] is not JArray links ||
                changes.Count > 128 || links.Count > 40)
                return false;
            foreach (var change in changes.Properties())
            {
                if (change.Name.Length is < 1 or > 96 ||
                    !TryInteger(change.Value, (int)RenewalUse.Empty, (int)RenewalUse.ImprovedFacility, out int use))
                    return false;
                plan.LandUses.Add(change.Name, (RenewalUse)use);
            }
            foreach (var entry in links)
            {
                string id = ReadString(entry);
                if (id == null || id.Length is < 1 or > 32 || !plan.StreetChanges.Add(id))
                    return false;
            }
        }
        state.Renewal = plan;
        return true;
    }

    private static bool TryReadFinance(JObject data, MunicipalFinance finance)
    {
        if (data == null ||
            !TryNumber(data["tax_seconds"], out double taxTime) || taxTime <= 0 || taxTime > Procurement.TaxInterval ||
            !TryInteger(data["tax_collected"], 0, Procurement.MaximumBudget, out int taxCollected) ||
            !TryInteger(data["debt"], 0, Procurement.LargeLoan.Total, out int debt) ||
            !TryInteger(data["installment"], 0, Procurement.LargeLoan.Installment, out int installment) ||
            !TryNumber(data["payment_seconds"], out double paymentTime) || paymentTime < 0 ||
            !TryBoolean(data["overdue"], out bool overdue) || !TryBoolean(data["failed"], out bool failed))
            return false;

        if (debt == 0)
        {
            if (installment != 0 || paymentTime != 0 || overdue || failed)
                return false;
        }
        else
        {
            var offer = installment == Procurement.SmallLoan.Installment ? Procurement.SmallLoan : Procurement.LargeLoan;
            if (installment != offer.Installment || debt > offer.Total || debt % installment != 0 ||
                paymentTime > (overdue ? Procurement.GracePeriod : Procurement.PaymentInterval) ||
                (failed ? !overdue || paymentTime != 0 : paymentTime <= 0))
                return false;
        }

        finance.TaxSeconds = (float)taxTime;
        finance.TaxCollected = taxCollected;
        finance.Debt = debt;
        finance.Installment = installment;
        finance.PaymentSeconds = (float)paymentTime;
        finance.Overdue = overdue;
        finance.Failed = failed;
        return true;
    }

    private static bool TryReadPosition(JToken token, float xBound, float zBound, out float[] position)
    {
        position = null;
        if (!(token is JArray coordinates) || coordinates.Count != 3) return false;
        if (!TryNumber(coordinates[0], out double x) || Math.Abs(x) > xBound
            || !TryNumber(coordinates[1], out double y) || y < 0 || y > 10
            || !TryNumber(coordinates[2], out double z) || Math.Abs(z) > zBound) return false;
        position = new[] { (float)x, (float)y, (float)z };
        return true;
    }

    private static bool TryReadIds(JToken token, List<string> result)
    {
        if (!(token is JArray ids)) return false;
        foreach (var item in ids)
        {
            string id = ReadString(item);
            if (Procurement.IsRetiredRecoveryProject(id))
                continue;
            if (id == null || !Procurement.Projects.ContainsKey(id) || result.Contains(id)) return false;
            result.Add(id);
        }
        return true;
    }

    private static bool TryReadContracts(JToken token, ProgressState state, bool legacy)
    {
        if (!(token is JObject contracts)) return false;
        foreach (var entry in contracts.Properties())
        {
            if (legacy && Procurement.IsRetiredRecoveryProject(entry.Name))
            {
                if (entry.Value is JObject retired && ReadString(retired["stage"]) == Procurement.Construction &&
                    TryInteger(retired["cost"], 0, 200, out int costPaid))
                    state.Budget = Math.Min(Procurement.MaximumBudget, state.Budget + costPaid);
                continue;
            }
            if (!Procurement.Projects.ContainsKey(entry.Name) || !Procurement.IsProjectAvailable(state, entry.Name) ||
                state.Improvements.Contains(entry.Name) || !(entry.Value is JObject data))
                return false;

            string stage = ReadString(data["stage"]);
            if ((stage != Procurement.Tender && stage != Procurement.OffersReady && stage != Procurement.Construction)
                || !TryNumber(data["remaining"], out double remaining) || remaining < 0 || remaining > 120) return false;

            var contract = new ActiveContract { Stage = stage, Remaining = (float)remaining };
            if (stage == Procurement.Construction)
            {
                string offer = ReadString(data["offer"]);
                if (offer == null || !Procurement.Offers.ContainsKey(offer) || !TryInteger(data["cost"], 0, 200, out int cost)
                    || !TryNumber(data["total"], out double total) || total <= 0 || total > 120
                    || !TryBoolean(data["issue_triggered"], out bool issued)) return false;

                contract.Offer = offer;
                contract.Cost = cost;
                contract.Total = (float)total;
                contract.IssueTriggered = issued;
                contract.Issue = ReadString(data["issue"]) ?? Procurement.ConstructionStartedMessage;
            }
            state.Contracts.Add(entry.Name, contract);
        }
        return true;
    }

    private static bool TryReadHistory(JToken token, ProgressState state)
    {
        if (!(token is JObject history)) return false;
        foreach (var entry in history.Properties())
        {
            if (Procurement.IsRetiredRecoveryProject(entry.Name))
                continue;
            if (!state.Improvements.Contains(entry.Name) || !(entry.Value is JObject data)) return false;
            string offer = ReadString(data["offer"]);
            string issue = ReadString(data["issue"]);
            if (offer == null || !Procurement.Offers.ContainsKey(offer) || issue == null || !TryInteger(data["cost"], 0, 200, out int cost))
                return false;
            state.ContractHistory.Add(entry.Name, new CompletedContract { Offer = offer, Cost = cost, Issue = issue });
        }
        return true;
    }

    private static string ReadString(JToken token) => token?.Type == JTokenType.String ? token.Value<string>() : null;

    private static bool TryBoolean(JToken token, out bool value)
    {
        value = false;
        if (token?.Type != JTokenType.Boolean) return false;
        value = token.Value<bool>();
        return true;
    }

    private static bool TryNumber(JToken token, out double value)
    {
        value = 0;
        if (token?.Type != JTokenType.Integer && token?.Type != JTokenType.Float) return false;
        try
        {
            value = token.Value<double>();
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
        catch (Exception error) when (error is InvalidCastException || error is OverflowException)
        {
            return false;
        }
    }

    private static bool TryInteger(JToken token, int minimum, int maximum, out int value)
    {
        value = 0;
        if (!TryNumber(token, out double number) || number < minimum || number > maximum || number != Math.Truncate(number)) return false;
        value = (int)number;
        return true;
    }
}
