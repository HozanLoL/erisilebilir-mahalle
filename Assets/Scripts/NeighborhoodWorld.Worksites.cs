using UnityEngine;

public static partial class NeighborhoodWorld
{
    internal static readonly Rect DrainageWorkBounds = Rect.MinMaxRect(39.65f, -3.14f, 46.35f, 3.14f);

    private static Vector3 WorkCenter(string project, Vector3 marker)
    {
        return project switch
        {
            "ramp" => hospitalWorkCenter,
            "tactile" => courtWorkCenter,
            "wayfinding" => civicEntranceWorkPoint,
            "drainage" => new Vector3(DrainageWorkBounds.center.x, .022f, DrainageWorkBounds.center.y),
            "shade" => marker + new Vector3(.55f, 0f, 1.05f),
            "playground" => marker + new Vector3(0f, 0f, 2.25f),
            _ => marker
        };
    }

    private static GameObject BuildDrainageRoadWarnings(Transform site)
    {
        var warnings = Group("Dere Caddesi geçici yol kapatma uyarıları", site, -site.position);
        var board = Surface("Yol çalışması ikaz levhası", new Color32(181, 60, 37, 255));
        var metal = Surface("Geçici levha ayağı", new Color32(66, 74, 71, 255));
        foreach (float direction in new[] { -1f, 1f })
        {
            float edge = direction < 0f ? DrainageWorkBounds.xMin : DrainageWorkBounds.xMax;
            var sign = Group("Yol çalışması · Kaldırım açık", warnings,
                new Vector3(edge + direction * 4.65f, SidewalkHeight, direction * 3.68f));
            sign.localRotation = Quaternion.Euler(0f, direction * -90f, 0f);
            Box("Ayak", sign, new Vector3(0f, .036f, 0f), new Vector3(.66f, .071f, .35f), metal);
            Box("Dikme", sign, new Vector3(0f, .55f, 0f), new Vector3(.057f, 1.1f, .057f), metal);
            Box("Geçici levha", sign, new Vector3(0f, 1.06f, 0f), new Vector3(.87f, .44f, .051f), board);
            AddSignText(sign, "YOL ÇALIŞMASI", new Vector3(0f, 1.142f, -.028f), .027f, .73f, .11f);
            AddSignText(sign, "KALDIRIM AÇIK", new Vector3(0f, .985f, -.028f), .024f, .72f, .105f);
        }
        warnings.gameObject.SetActive(false);
        return warnings.gameObject;
    }
}
