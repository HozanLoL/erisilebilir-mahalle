using System.Collections.Generic;
using UnityEngine;

public static partial class NeighborhoodWorld
{
    private const int NearbyLightCount = 5;
    private static readonly List<Renderer> seasonalLeaves = new();
    private static readonly List<Renderer> streetBulbs = new();
    private static readonly Light[] nearbyStreetLights = new Light[NearbyLightCount];
    private static readonly Renderer[] closestBulbs = new Renderer[NearbyLightCount];
    private static readonly float[] bulbDistances = new float[NearbyLightCount];
    private static Renderer seasonalTerrain;
    private static Texture2D summerGround;
    private static Texture2D autumnGround;
    private static Texture2D winterGround;
    private static Texture2D springGround;
    private static bool lampsOn;

    private static readonly int SeasonBaseMap = Shader.PropertyToID("_BaseMap");
    private static readonly int SeasonBaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly int BulbEmission = Shader.PropertyToID("_EmissionColor");

    private static void ResetSeasonSurfaces()
    {
        seasonalLeaves.Clear();
        streetBulbs.Clear();
        seasonalTerrain = null;
        lampsOn = false;
    }

    private static void BuildSeasonLights(Transform world)
    {
        var group = Group("Gece aydınlatması", world, Vector3.zero);
        for (int index = 0; index < nearbyStreetLights.Length; index++)
        {
            var lamp = Group("Gece sokak ışığı", group, Vector3.zero).gameObject.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, .78f, .49f);
            lamp.intensity = 1.65f;
            lamp.range = 9.4f;
            lamp.shadows = LightShadows.None;
            lamp.enabled = false;
            nearbyStreetLights[index] = lamp;
        }
    }

    private static void RegisterSeasonTerrain(Renderer terrain)
    {
        seasonalTerrain = terrain;
        springGround = (Texture2D)terrain.sharedMaterial.GetTexture(SeasonBaseMap);
        summerGround = (Texture2D)Grain("Yaz çayırı", new Color32(131, 132, 77, 255), 19, 27).GetTexture(SeasonBaseMap);
        autumnGround = (Texture2D)Grain("Sonbahar çayırı", new Color32(114, 115, 76, 255), 22, 20).GetTexture(SeasonBaseMap);
        winterGround = (Texture2D)Grain("Karla örtülü arazi", new Color32(185, 197, 203, 255), 12, 43).GetTexture(SeasonBaseMap);
    }

    internal static void UpdateSeasonSurfaces(NeighborhoodSeason season, float snow, MaterialPropertyBlock values)
    {
        if (seasonalTerrain == null)
            return;

        Texture ground = season switch
        {
            NeighborhoodSeason.Summer => summerGround,
            NeighborhoodSeason.Autumn => autumnGround,
            NeighborhoodSeason.Winter when snow > .25f => winterGround,
            _ => springGround
        };
        values.Clear();
        values.SetTexture(SeasonBaseMap, ground);
        seasonalTerrain.SetPropertyBlock(values);

        Color leaves = season switch
        {
            NeighborhoodSeason.Summer => new Color(.86f, .96f, .63f),
            NeighborhoodSeason.Autumn => new Color(.71f, .42f, .16f),
            NeighborhoodSeason.Winter => Color.Lerp(new Color(.46f, .53f, .39f), new Color(.72f, .77f, .78f), snow * .72f),
            _ => Color.white
        };
        foreach (var leaf in seasonalLeaves)
        {
            if (leaf == null)
                continue;
            bool sharedAtlas = leaf.sharedMaterial == RuntimeCustomMeshLoader.GetSharedEmMaterial();
            Color original = leaf.sharedMaterial.color;
            Color color = sharedAtlas
                ? (season is NeighborhoodSeason.Spring ? Color.white : Color.Lerp(Color.white, leaves, .36f))
                : (season is NeighborhoodSeason.Spring or NeighborhoodSeason.Summer
                    ? original * leaves
                    : Color.Lerp(original, leaves, .66f));
            values.Clear();
            values.SetColor(SeasonBaseColor, color);
            leaf.SetPropertyBlock(values);
        }
    }

    internal static void UpdateStreetLights(Vector3 observer, float night)
    {
        bool enabled = night > .34f;
        if (enabled != lampsOn)
        {
            lampsOn = enabled;
            var values = new MaterialPropertyBlock();
            foreach (var bulb in streetBulbs)
            {
                bulb.sharedMaterial.EnableKeyword("_EMISSION");
                values.SetColor(BulbEmission, enabled ? new Color(1.55f, .94f, .42f) : Color.black);
                bulb.SetPropertyBlock(values);
            }
        }

        for (int index = 0; index < NearbyLightCount; index++)
        {
            bulbDistances[index] = 32f * 32f;
            closestBulbs[index] = null;
        }
        if (enabled)
        {
            foreach (var bulb in streetBulbs)
            {
                if (!bulb.gameObject.activeInHierarchy)
                    continue;
                float distance = (observer - bulb.transform.position).sqrMagnitude;
                for (int index = 0; index < NearbyLightCount; index++)
                {
                    if (distance >= bulbDistances[index])
                        continue;
                    for (int later = NearbyLightCount - 1; later > index; later--)
                    {
                        bulbDistances[later] = bulbDistances[later - 1];
                        closestBulbs[later] = closestBulbs[later - 1];
                    }
                    bulbDistances[index] = distance;
                    closestBulbs[index] = bulb;
                    break;
                }
            }
        }
        for (int index = 0; index < NearbyLightCount; index++)
        {
            var lamp = nearbyStreetLights[index];
            if (lamp == null)
                continue;
            var bulb = closestBulbs[index];
            lamp.enabled = bulb != null;
            if (bulb == null)
                continue;
            lamp.intensity = 1.65f * night;
            lamp.transform.position = bulb.transform.position + Vector3.down * .18f;
        }
    }
}
