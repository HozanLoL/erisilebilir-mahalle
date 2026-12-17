using UnityEngine;
using UnityEngine.Rendering;
using static NeighborhoodWorld;

public sealed partial class NeighborhoodWeather
{
    private MaterialPropertyBlock climateProperties;
    private ParticleSystem flakes;
    private Material snowMaterial;
    private float snowIntensity;
    private double cityMinutes = NeighborhoodCalendar.StartMinutes;
    private float appliedSnow = -1f;
    private float lampRefresh;
    private NeighborhoodSeason lastSeason;
    private NeighborhoodSeason appliedSeason;

    internal NeighborhoodSeason Season => NeighborhoodCalendar.Season(cityMinutes);
    internal float SnowCover { get; private set; }
    internal float NightWeight { get; private set; }

    internal void SetCalendar(double value, bool restored = false)
    {
        cityMinutes = value;
        if (restored || Season != lastSeason)
        {
            lastSeason = Season;
            if (restored)
            {
                SnowCover = Season == NeighborhoodSeason.Winter ? .55f : 0f;
                snowIntensity = 0f;
                if (flakes != null)
                    flakes.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                lampRefresh = 0f;
            }
            if (!testingStorm)
                clock = 0f;
        }
        if (restored)
            RefreshVisuals();
    }

    private void BuildClimate()
    {
        climateProperties = new MaterialPropertyBlock();
        var shader = Resources.Load<Shader>("MahalleWeather");
        if (shader == null)
            return;
        snowMaterial = new Material(shader) { name = "Kış kar taneleri", color = new Color(.91f, .96f, 1f, .87f) };
        snowMaterial.EnableKeyword("MAHALLE_SNOW");
        flakes = Group("Görüş çevresinde kar", transform, Vector3.zero).gameObject.AddComponent<ParticleSystem>();
        flakes.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = flakes.main;
        main.playOnAwake = false;
        main.loop = true;
        main.maxParticles = 900;
        main.startLifetime = 4.7f;
        main.startSize = new ParticleSystem.MinMaxCurve(.075f, .155f);
        main.startSpeed = 0f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var shape = flakes.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(23f, 3.4f, 23f);
        var speed = flakes.velocityOverLifetime;
        speed.enabled = true;
        speed.space = ParticleSystemSimulationSpace.World;
        speed.x = new ParticleSystem.MinMaxCurve(.34f, .79f);
        speed.y = new ParticleSystem.MinMaxCurve(-2.8f, -1.75f);
        speed.z = new ParticleSystem.MinMaxCurve(-.61f, -.22f);
        var renderer = flakes.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = snowMaterial;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
    }

    private void AdvanceSnow(float precipitation, float delta)
    {
        snowIntensity = Mathf.MoveTowards(snowIntensity, precipitation, .27f * delta);
        float target = Season == NeighborhoodSeason.Winter ? Mathf.Lerp(.2f, 1f, snowIntensity) : 0f;
        SnowCover = Mathf.MoveTowards(SnowCover, target, (target > SnowCover ? .026f : .008f) * delta);
        if (flakes == null)
            return;
        flakes.transform.position = walker.position + Vector3.up * 6.7f;
        var emission = flakes.emission;
        emission.rateOverTime = snowIntensity * 135f;
        if (snowIntensity > .025f && !flakes.isPlaying)
            flakes.Play();
        else if (snowIntensity <= .025f && flakes.isPlaying)
            flakes.Stop(false, ParticleSystemStopBehavior.StopEmitting);
    }

    private void ApplyCalendarLighting(float rain)
    {
        float hours = (float)(cityMinutes % NeighborhoodCalendar.DayMinutes / 60d);
        float angle = (hours - 6f) * Mathf.PI / 12f;
        float sun = Mathf.Sin(angle);
        float light = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.16f, .37f, sun));
        float sunset = Mathf.Clamp01(1f - Mathf.Abs(sun - .055f) * 4.1f);
        NightWeight = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.22f, .17f, sun));
        float precipitation = Mathf.Max(rain, snowIntensity * .65f);
        sunlight.transform.rotation = Quaternion.Euler(Mathf.Max(4f, sun * 63f), Mathf.Lerp(68f, 291f, hours / 24f), 0f);
        sunlight.color = Color.Lerp(new Color(1f, .956f, .85f), new Color(1f, .65f, .39f), sunset * .7f);
        sunlight.intensity = Mathf.Lerp(.085f, lightDay, light) * Mathf.Lerp(1f, .67f, precipitation);
        RenderSettings.ambientSkyColor = Color.Lerp(new Color(.13f, .17f, .27f), new Color32(165, 187, 211, 255), light);
        RenderSettings.ambientEquatorColor = Color.Lerp(new Color(.10f, .12f, .17f), new Color32(137, 155, 161, 255), light);
        RenderSettings.ambientGroundColor = Color.Lerp(new Color(.055f, .063f, .087f), new Color32(106, 99, 85, 255), light);
        RenderSettings.fogColor = Color.Lerp(new Color(.079f, .11f, .175f),
            Color.Lerp(fogDay, new Color(.57f, .66f, .70f), precipitation), light);
        RenderSettings.fogStartDistance = Mathf.Lerp(52f, 25f, precipitation);
        RenderSettings.fogEndDistance = Mathf.Lerp(166f, 109f, precipitation);
        if (sky != null)
        {
            sky.SetColor("_Zenith", Color.Lerp(new Color(.023f, .04f, .10f),
                Color.Lerp(skyDay, new Color(.31f, .38f, .46f), precipitation), light));
            Color warm = Color.Lerp(horizonDay, new Color(.89f, .57f, .35f), sunset * .7f);
            sky.SetColor("_Horizon", Color.Lerp(new Color(.13f, .18f, .28f),
                Color.Lerp(warm, new Color(.62f, .67f, .70f), precipitation), light));
            sky.SetColor("_Cloud", Color.Lerp(new Color(.095f, .13f, .21f), new Color(.95f, .96f, .97f), light));
            sky.SetVector("_SunDirection", -sunlight.transform.forward);
            sky.SetFloat("_SunStrength", light * (1f - precipitation * .65f));
        }

        SetResidentNightWeight(NightWeight);
        lampRefresh -= Time.deltaTime;
        if (lampRefresh <= 0f)
        {
            lampRefresh = .4f;
            UpdateStreetLights(walker.position, NightWeight);
        }
        if (Season != appliedSeason || Mathf.Abs(appliedSnow - SnowCover) >= .025f || appliedSnow < 0f)
        {
            appliedSnow = SnowCover;
            appliedSeason = Season;
            UpdateSeasonSurfaces(Season, SnowCover, climateProperties);
        }
        UpdateSidewalkSnow(SnowCover);
    }
}
