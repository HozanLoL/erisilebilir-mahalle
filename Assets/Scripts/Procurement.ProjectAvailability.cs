using System.Linq;

public sealed partial class Procurement
{
    internal const int RetiredRecoveryProjectCount = 2;
    public bool HasDeliveredService => State.Improvements.Count > 0;
    public int AvailableProjectCount => ProjectIds.Count(id => IsProjectAvailable(State, id));

    internal static bool IsRetiredRecoveryProject(string id) => id is "quake_road" or "quake_building";

    internal static bool IsIhlamurProject(string id) => id is
        "ihl_square_light" or "ihl_walk" or "ihl_market" or "ihl_cycle" or "ihl_bench";

    public static bool IsProjectAvailable(ProgressState state, string id) =>
        id != null && Projects.ContainsKey(id) &&
        (state.Generated is GeneratedMunicipality layout ? layout.Projects.ContainsKey(id) :
            !IsIhlamurProject(id) || state.City == Municipality.Ihlamur);
}
