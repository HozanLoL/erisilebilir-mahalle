using UnityEngine;
using UnityEngine.Rendering;
using static NeighborhoodWorld;

public sealed partial class NeighborhoodWeather : MonoBehaviour
{
    private const float WettestDepth = .44f;
    private const float DryInterval = 300f;
    private const float NaturalStormRise = 6f;
    private const float NaturalStormHold = 17f;
    private const float TestStormRise = 3f;
    private const float TestStormHold = 30f;
    private const float StormFade = 7f;
    private static readonly Vector3 Crossing = new(43.9f, 0f, .2f);
    private Transform walker;
    private Light sunlight;
    private Material sky;
    private Material water;
    private Material rainMaterial;
    private ParticleSystem droplets;
    private Transform roadWater;
    private Transform curbWater;
    private Transform gardenWater;
    private AudioSource rainSound;
    private AudioClip rainLoop;
    private Color skyDay;
    private Color horizonDay;
    private Color fogDay;
    private float lightDay;
    private float clock;
    private bool testingStorm;
    private bool drains;
    private bool garden;
    private bool inletClear;

    public float RainIntensity { get; private set; }
    public float WaterDepth { get; private set; }
    public string Conditions => RainIntensity >= .63f ? "Sağanak" : RainIntensity > .08f ? "Yağmur" :
        snowIntensity > .07f ? "Kar yağıyor" : SnowCover > .18f ? "Karlı" : "Açık";
    public bool DrainsInstalled => drains;
    public bool GardenInstalled => garden;

    internal void MoveRainGarden()
    {
        if (gardenWater != null)
            gardenWater.position = GetProjectPoint("rain_garden") + new Vector3(0f, 0f, .8f);
    }

    internal void Build(Transform pedestrian, Light mainLight, Material skyMaterial)
    {
        walker = pedestrian;
        sunlight = mainLight;
        sky = skyMaterial;
        lightDay = mainLight.intensity;
        fogDay = RenderSettings.fogColor;
        if (sky != null)
        {
            skyDay = sky.GetColor("_Zenith");
            horizonDay = sky.GetColor("_Horizon");
        }

        var shader = Resources.Load<Shader>("MahalleWeather");
        if (shader != null)
        {
            water = new Material(shader) { name = "Yağmur suyu yüzeyi", color = new Color(.27f, .44f, .51f, .56f) };
            water.EnableKeyword("MAHALLE_WATER");
            rainMaterial = new Material(shader) { name = "Yağmur damlası", color = new Color(.73f, .83f, .90f, .58f) };
            roadWater = WaterPatch("Dere Caddesi birikintisi", Crossing);
            curbWater = WaterPatch("Kaldırım kenarı birikintisi", new Vector3(48.1f, 0f, -3.63f));
            gardenWater = WaterPatch("Yağmur bahçesi su yüzeyi", GetProjectPoint("rain_garden") + new Vector3(0f, 0f, .80f));
            BuildRain();
        }
        rainSound = gameObject.AddComponent<AudioSource>();
        rainSound.playOnAwake = false;
        rainSound.loop = true;
        rainSound.spatialBlend = 0f;
        rainSound.volume = 0f;
        rainLoop = MakeRainLoop();
        rainSound.clip = rainLoop;
        BuildClimate();
        RefreshVisuals();
    }

    internal void SetUpgrades(bool drainageInstalled, bool gardenInstalled, bool grateCleaned = false)
    {
        drains = drainageInstalled;
        garden = gardenInstalled;
        inletClear = grateCleaned;
    }

    internal void ResetSession()
    {
        WaterDepth = 0f;
        ClearSkies();
    }

    public void StartStorm()
    {
        WaterDepth = 0f;
        RainIntensity = 0f;
        clock = 0f;
        testingStorm = true;
        RefreshVisuals();
    }

    public void ClearSkies()
    {
        clock = 0f;
        testingStorm = false;
        RainIntensity = 0f;
        RefreshVisuals();
    }

    internal void Advance(float delta)
    {
        bool naturalSnow = Season == NeighborhoodSeason.Winter && !testingStorm;
        float dry = testingStorm ? 0f : naturalSnow ? 35f :
            Season == NeighborhoodSeason.Summer ? DryInterval * 1.7f :
            Season == NeighborhoodSeason.Autumn ? DryInterval * .8f : DryInterval;
        float rise = testingStorm ? TestStormRise : NaturalStormRise;
        float peakEnds = dry + rise + (testingStorm ? TestStormHold : NaturalStormHold);
        float stormEnds = peakEnds + StormFade;
        clock += delta;
        if (clock >= stormEnds)
        {
            clock = testingStorm ? 0f : Mathf.Repeat(clock, stormEnds);
            testingStorm = false;
        }

        float target = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(dry, dry + rise, clock)) *
            (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(peakEnds, stormEnds, clock)));
        RainIntensity = Mathf.MoveTowards(RainIntensity, naturalSnow ? 0f : target, .29f * delta);
        AdvanceSnow(naturalSnow ? target : 0f, delta);
        float inflow = .034f * RainIntensity * (garden ? .51f : 1f);
        float outflow = .010f + (drains ? .020f : 0f) + (inletClear ? .010f : 0f);
        WaterDepth = Mathf.Clamp(WaterDepth + (inflow - outflow) * delta, 0f, WettestDepth);
        RefreshVisuals();
    }

    internal float WalkFactor(Vector3 position)
    {
        bool onCrossing = Mathf.Abs(position.x - Crossing.x) < 5f && Mathf.Abs(position.z - Crossing.z) < 3.8f;
        float flood = onCrossing ? Mathf.Lerp(1f, .60f, Mathf.InverseLerp(.11f, .33f, WaterDepth)) : 1f;
        return !SidewalkNetworkHeated && SnowCover > .01f && IsPublicSidewalk(position)
            ? flood * Mathf.Lerp(1f, .71f, SnowCover)
            : flood;
    }

    private void RefreshVisuals()
    {
        float rain = RainIntensity;
        ApplyCalendarLighting(rain);

        if (roadWater != null)
        {
            float spread = Mathf.InverseLerp(.009f, WettestDepth, WaterDepth);
            ShapeWater(roadWater, WaterDepth > .01f, .025f + WaterDepth * .44f,
                Mathf.Lerp(3.0f, 11.2f, spread), Mathf.Lerp(1.9f, 8.2f, spread));
            ShapeWater(curbWater, WaterDepth > .022f, .028f + WaterDepth * .28f,
                Mathf.Lerp(2.6f, 6.1f, spread), Mathf.Lerp(1f, 3.18f, spread));
            ShapeWater(gardenWater, garden && rain > .04f, .045f, 3.43f + rain * 1.39f, 1.5f + rain * .57f);
            droplets.transform.position = walker.position + Vector3.up * 11.5f;
            var emission = droplets.emission;
            emission.rateOverTime = rain * 465f;
            if (rain > .025f && !droplets.isPlaying)
                droplets.Play();
            else if (rain <= .025f && droplets.isPlaying)
                droplets.Stop(false, ParticleSystemStopBehavior.StopEmitting);
        }
        rainSound.volume = rain * .12f;
        if (rain > .025f && !rainSound.isPlaying)
            rainSound.Play();
        else if (rain <= .025f && rainSound.isPlaying)
            rainSound.Stop();
    }

    private Transform WaterPatch(string title, Vector3 position)
    {
        var patch = Primitive(PrimitiveType.Quad, title, transform, position, Vector3.one, water, false).transform;
        patch.localRotation = Quaternion.Euler(90f, 0f, 0f);
        patch.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        return patch;
    }

    private static void ShapeWater(Transform patch, bool visible, float height, float width, float depth)
    {
        patch.gameObject.SetActive(visible);
        if (!visible)
            return;
        Vector3 point = patch.localPosition;
        point.y = height;
        patch.localPosition = point;
        patch.localScale = new Vector3(width, depth, 1f);
    }

    private void BuildRain()
    {
        droplets = Group("Görüş çevresinde yağmur", transform, Vector3.zero).gameObject.AddComponent<ParticleSystem>();
        droplets.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = droplets.main;
        main.playOnAwake = false;
        main.loop = true;
        main.maxParticles = 1050;
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 1f, .67f), Color.white);
        main.startLifetime = new ParticleSystem.MinMaxCurve(.59f, .85f);
        main.startSize = new ParticleSystem.MinMaxCurve(.028f, .05f);
        main.startSpeed = 0f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var shape = droplets.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(25f, 2.8f, 25f);
        var velocity = droplets.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(1.2f, 2.35f);
        velocity.y = new ParticleSystem.MinMaxCurve(-19f, -15.7f);
        velocity.z = new ParticleSystem.MinMaxCurve(-1.65f, -.65f);
        var renderer = droplets.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.velocityScale = .026f;
        renderer.lengthScale = 2.8f;
        renderer.sharedMaterial = rainMaterial;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
    }

    private static AudioClip MakeRainLoop()
    {
        const int rate = 22050;
        var samples = new float[rate * 2];
        var random = new System.Random(51);
        float low = 0f;
        for (int i = 0; i < samples.Length; i++)
        {
            float noise = (float)(random.NextDouble() * 2.0 - 1.0);
            low = Mathf.Lerp(low, noise, .16f);
            float seam = Mathf.Min(1f, Mathf.Min(i, samples.Length - 1 - i) / 180f);
            samples[i] = (low * .47f + noise * .13f) * seam;
        }
        var clip = AudioClip.Create("Caddeye yağan yağmur", samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void OnDestroy()
    {
        if (water != null) Destroy(water);
        if (rainMaterial != null) Destroy(rainMaterial);
        if (snowMaterial != null) Destroy(snowMaterial);
        if (rainLoop != null) Destroy(rainLoop);
    }
}
