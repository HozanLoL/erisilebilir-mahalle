using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json;

public sealed partial class ProgressState
{
    [JsonProperty("solved_workbook_missions")] internal HashSet<string> SolvedWorkbookMissions { get; } = new();
}

internal sealed partial class AccessibilityCase
{
    private static readonly CompareInfo Turkish = CultureInfo.GetCultureInfo("tr-TR").CompareInfo;
    internal static readonly AccessibilityCase[] InPlayOrder = ReadWorkbookCases();
    private static readonly Dictionary<string, AccessibilityCase> ById = InPlayOrder.ToDictionary(item => item.Id);

    internal readonly int Number;
    internal readonly string Id, Title, Person, Place, Groups, Barrier, Problem, Solution, OtherChoice, Outcome;

    internal bool HasFieldProject => !Id.StartsWith("erisim_oneri_", StringComparison.Ordinal);
    internal string FieldProject => HasFieldProject ? Id : Id switch
    {
        "erisim_oneri_001" or "erisim_oneri_002" or "erisim_oneri_005" or "erisim_oneri_007" or "erisim_oneri_008" => "boarding",
        "erisim_oneri_039" => "playground",
        _ => null
    };

    private AccessibilityCase(int number, string id, string title, string person, string place, string groups,
        string barrier, string problem, string solution, string otherChoice, string outcome)
    {
        (Number, Id, Title, Person, Place, Groups, Barrier, Problem, Solution, OtherChoice, Outcome) =
            (number, id, title, person, place, groups, barrier, problem, solution, otherChoice, outcome);
    }

    internal static bool IsKnown(string id) => id != null && ById.ContainsKey(id);
    internal static bool TryFind(string id, out AccessibilityCase mission) => ById.TryGetValue(id, out mission);

    internal bool Matches(string query) => string.IsNullOrWhiteSpace(query) || query == Number.ToString(CultureInfo.InvariantCulture) ||
        Contains(Title, query) || Contains(Place, query) || Contains(Problem, query) || Contains(Solution, query) || Contains(Groups, query);

    private static bool Contains(string value, string text) => Turkish.IndexOf(value, text,
        CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
}
