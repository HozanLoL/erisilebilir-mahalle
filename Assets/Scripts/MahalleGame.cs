using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;

public sealed partial class MahalleGame : MonoBehaviour
{
    private const float WalkSpeed = 3.15f;
    private const float RunSpeed = 5.35f;
    private const float WalkAcceleration = 22f;
    private const float EyeHeight = 1.62f;
    private const float MouseSensitivity = 2.05f;
    private const float InteractionDistance = 4.1f;
    private const float AutosaveInterval = 5f;
    private const float StepLength = 1.55f;
    private const float LegacyMapScale = 2.5f;

    private Procurement procurement;
    private ProgressStore store;
    private Transform cityWorld;
    private CharacterController player;
    private Camera view;
    private NeighborhoodWeather weather;
    private Material runtimeSky;
    private AudioSource footstepSource;
    private AudioClip footstep;
    private Vector3 planarVelocity;
    private float lookYaw;
    private float lookPitch;
    private float verticalSpeed;
    private float checkpointTime;
    private float stepDistance;
    private float stridePhase;
    private float walkBlend;
    private float eyeLevel;
    private bool sessionActive;
    private bool mapView;
    private bool stormNoticeShown;
    private bool cursorCaptured;
    private bool simulationPaused;
    private float masterVolume;
    private int lookFinger = -1;

    private void Awake()
    {
        if (Application.isMobilePlatform)
        {
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeRight = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.orientation = ScreenOrientation.LandscapeLeft;
        }

        procurement = new Procurement();
        BuildCity(procurement.State);

        CreatePlayer();
        PlacePlayer(NeighborhoodWorld.SpawnPosition);
        NeighborhoodWorld.BindPedestrian(player);
        CreateView();
        store = CreateProgressStore();
        LoadControls();
        LoadAudioSettings();
        LoadAccessibilityOptions();
        CreateInterface();
        OpenStart();
        PositionCamera(true);
    }

    private void CreatePlayer()
    {
        var entity = new GameObject("Oyuncu");
        entity.transform.SetParent(transform);
        entity.transform.SetPositionAndRotation(NeighborhoodWorld.SpawnPosition, NeighborhoodWorld.SpawnRotation);
        player = entity.AddComponent<CharacterController>();
        player.height = 1.8f;
        player.radius = 0.33f;
        player.center = Vector3.up * (player.height / 2f);
        player.skinWidth = 0.035f;
        player.stepOffset = 0.18f;
        player.slopeLimit = 38f;
        player.minMoveDistance = 0f;

        lookYaw = NeighborhoodWorld.SpawnRotation.eulerAngles.y;
        eyeLevel = player.transform.position.y + EyeHeight;
        footstepSource = entity.AddComponent<AudioSource>();
        footstepSource.playOnAwake = false;
        footstepSource.volume = .32f;
        footstep = CreateFootstep();
    }

    private void CreateView()
    {
        var cameraObject = new GameObject("Mahalle kamerası");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.SetParent(transform);
        view = cameraObject.AddComponent<Camera>();
        view.clearFlags = CameraClearFlags.Skybox;
        view.backgroundColor = new Color32(180, 207, 222, 255);
        view.fieldOfView = 62f;
        view.nearClipPlane = .035f;
        view.farClipPlane = 230f;
        cameraObject.AddComponent<AudioListener>();

        var sunObject = new GameObject("Güneş");
        sunObject.transform.SetParent(transform);
        sunObject.transform.rotation = Quaternion.Euler(43f, -43f, 0f);
        var sun = sunObject.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color32(255, 241, 216, 255);
        sun.intensity = 1.27f;
        sun.shadows = LightShadows.Soft;
        RenderSettings.sun = sun;
        var skyShader = Resources.Load<Shader>("NeighborhoodSky");
        if (skyShader != null && skyShader.isSupported)
        {
            runtimeSky = new Material(skyShader);
            runtimeSky.SetVector("_SunDirection", -sun.transform.forward);
            RenderSettings.skybox = runtimeSky;
        }
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color32(165, 187, 211, 255);
        RenderSettings.ambientEquatorColor = new Color32(137, 155, 161, 255);
        RenderSettings.ambientGroundColor = new Color32(106, 99, 85, 255);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color32(190, 214, 224, 255);
        RenderSettings.fogStartDistance = 47f;
        RenderSettings.fogEndDistance = 156f;
        weather = NeighborhoodWorld.Group("Mahalle hava durumu", transform, Vector3.zero).gameObject.AddComponent<NeighborhoodWeather>();
        weather.Build(player.transform, sun, runtimeSky);
    }

    private void Update()
    {
        ReadInterfaceKeys();
        RefreshCursorCapture();
        UpdateEmpathyAndAccessibilityHud(Time.unscaledDeltaTime);
        if (!sessionActive || simulationPaused)
            return;

        float delta = Time.deltaTime;
        if (!AdvanceFinance(delta))
            return;
        procurement.State.CityMinutes = NeighborhoodCalendar.Advance(procurement.State.CityMinutes, Time.unscaledDeltaTime);
        weather.SetCalendar(procurement.State.CityMinutes);
        weather.Advance(delta);
        bool storm = weather.RainIntensity >= .64f;
        if (storm && !stormNoticeShown)
            ShowNotice("Sağanak başladı. Dere Caddesi’ndeki su seviyesini takip et.");
        stormNoticeShown = storm;
        UpdateWeatherInterface();
        if (procurement.State.Contracts.Count > 0)
        {
            bool hadService = procurement.HasDeliveredService;
            var changes = procurement.Tick(delta);
            if (changes.Count > 0)
            {
                ApplyWorldStages();
                bool certificate = procurement.AwardCertificate();
                var lastChange = changes[changes.Count - 1];
                string stdSuffix = lastChange.Kind == "completed"
                    ? " · " + AccessibilityStandards.ForProject(lastChange.ProjectId).Code
                    : "";
                ShowNotice(certificate ? "Şehir işleri tamamlandı. Başarı belgen Belediyecilik ekranında hazır." :
                    !hadService && procurement.HasDeliveredService
                    ? "İlk belediye işi tamamlandı. Mahalle vergisi tahsilatı başladı." + stdSuffix
                    : lastChange.Message + stdSuffix, lastChange.Kind == "completed" ? 5.5f : 4f);
                SaveProgress();
                if (screen == ScreenPage.Project || screen == ScreenPage.Missions ||
                    screen == ScreenPage.Impact || screen == ScreenPage.Report || screen == ScreenPage.Visits || screen == ScreenPage.Career)
                    RefreshPanel();
            }
            UpdateProjectTimer();
        }
        if (procurement.AdvanceCitizenRequests(delta, storm))
            UpdateCitizenRequestViews();

        bool riding = NeighborhoodWorld.IsOnTransit(player);
        if (seated != null && !seated.Active)
            StandFromBench();
        if (screen == ScreenPage.Playing && !mapView)
            UpdateLookInput();
        if (screen == ScreenPage.Playing && !mapView && !riding && seated == null)
        {
            var direction = touchEnabled && touchMovement.sqrMagnitude > .0001f
                ? touchMovement
                : new Vector2(Held(2) - Held(3), Held(0) - Held(1));
            bool running = empathyMode != EmpathyExperienceMode.Wheelchair &&
                (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl));
            MovePlayer(direction, running, delta);
        }
        else
        {
            planarVelocity = Vector3.zero;
            walkBlend = Mathf.MoveTowards(walkBlend, 0f, delta * 6f);
        }

        AdvanceVisit();

        checkpointTime += delta;
        if (checkpointTime >= AutosaveInterval)
        {
            checkpointTime = 0f;
            SaveProgress();
        }

        UpdatePlayInterface();
    }

    private void LateUpdate()
    {
        if (view == null)
            return;

        PositionCamera(false);
        UpdateMapPosition();
    }

    private void MovePlayer(Vector2 direction, bool running, float delta)
    {
        direction = Vector2.ClampMagnitude(direction, 1f);
        float speed = (running ? RunSpeed : WalkSpeed) * CurrentMoveSpeedMultiplier * weather.WalkFactor(player.transform.position);
        var desired = player.transform.rotation * new Vector3(direction.x * speed, 0f, direction.y * speed);
        planarVelocity = Vector3.MoveTowards(planarVelocity, desired, delta * WalkAcceleration);
        verticalSpeed = player.isGrounded ? -1.7f : Mathf.Max(-26f, verticalSpeed - 18f * delta);
        Vector3 start = player.transform.position;
        bool grounded = (player.Move((planarVelocity + Vector3.up * verticalSpeed) * delta) & CollisionFlags.Below) != 0;
        if (grounded)
            verticalSpeed = -1.7f;
        if (player.transform.position.y < -1f)
        {
            PlacePlayer(CurrentSpawn);
            return;
        }

        Vector3 travelled = player.transform.position - start;
        travelled.y = 0f;
        UpdateStride(grounded ? travelled.magnitude : 0f, delta);
    }

    private void PositionCamera(bool immediate)
    {
        Vector3 feet = player.transform.position;
        float height = feet.y + CurrentEyeHeight;
        if (seated != null && seated.Active)
        {
            feet = seated.Seat + seated.Facing * .045f;
            height = feet.y + .71f;
        }
        eyeLevel = immediate ? height : Mathf.Lerp(eyeLevel, height, 1f - Mathf.Exp(-19f * Time.unscaledDeltaTime));
        eyeLevel = Mathf.Clamp(eyeLevel, height - .12f, height + .12f);
        float bob = Mathf.Cos(stridePhase) * .014f * walkBlend * CurrentBobMultiplier;
        view.transform.SetPositionAndRotation(new Vector3(feet.x, eyeLevel + bob, feet.z),
            Quaternion.Euler(lookPitch, lookYaw, 0f));
    }

    private void ToggleMap()
    {
        if (screen != ScreenPage.Playing)
            return;
        mapView = !mapView;
        RefreshMapVisibility();
        UpdateMapPosition();
        UpdatePlayInterface();
        RefreshCursorCapture();
    }

    private void ShowCityMap()
    {
        mapView = true;
        SetScreen(ScreenPage.Playing);
        UpdateMapPosition();
    }

    private void ApplyLookDelta(Vector2 rotationDegrees)
    {
        lookYaw = Mathf.Repeat(lookYaw + rotationDegrees.x, 360f);
        lookPitch = Mathf.Clamp(lookPitch - rotationDegrees.y, -80f, 80f);
        player.transform.rotation = Quaternion.Euler(0f, lookYaw, 0f);
    }

    private bool ShouldCaptureCursor() =>
        sessionActive && screen == ScreenPage.Playing && !mapView && !touchEnabled;

    private void RefreshCursorCapture()
    {
        bool capture = Application.isFocused && ShouldCaptureCursor();
        if (cursorCaptured != capture || (capture && Cursor.lockState != CursorLockMode.Locked))
        {
            cursorCaptured = capture;
            Cursor.lockState = capture ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !capture;
        }
        if (screen != ScreenPage.Playing || mapView)
        {
            lookFinger = -1;
            ResetTouchJoystick();
        }
    }

    private void UpdateLookInput()
    {
        if (!Application.isFocused)
            return;

        if (cursorCaptured || (touchEnabled && Input.GetMouseButton(1)))
        {
            var mouse = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
            if (mouse.sqrMagnitude > .000001f)
                ApplyLookDelta(mouse * MouseSensitivity);
        }

        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch finger = Input.GetTouch(i);
            if (finger.phase == TouchPhase.Began && lookFinger < 0 && finger.position.x >= Screen.width * .44f &&
                (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject(finger.fingerId)))
                lookFinger = finger.fingerId;
            if (finger.fingerId != lookFinger)
                continue;
            if (finger.phase == TouchPhase.Moved)
            {
                float degreesPerPixel = 145f / Mathf.Max(480, Screen.height);
                ApplyLookDelta(finger.deltaPosition * degreesPerPixel);
            }
            else if (finger.phase == TouchPhase.Ended || finger.phase == TouchPhase.Canceled)
                lookFinger = -1;
        }
        if (Input.touchCount == 0)
            lookFinger = -1;
    }

    private void UpdateStride(float distance, float delta)
    {
        walkBlend = Mathf.MoveTowards(walkBlend, distance > .0005f ? 1f : 0f, delta * 7f);
        stridePhase = Mathf.Repeat(stridePhase + distance * Mathf.PI * 2f / StepLength, Mathf.PI * 2f);
        stepDistance += distance;
        if (stepDistance >= StepLength)
        {
            stepDistance %= StepLength;
            footstepSource.pitch = UnityEngine.Random.Range(.91f, 1.11f);
            footstepSource.PlayOneShot(footstep);
        }
    }

    private static AudioClip CreateFootstep()
    {
        const int sampleRate = 22050;
        var samples = new float[sampleRate / 5];
        var random = new System.Random(172);
        float previous = 0f;
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / (float)sampleRate;
            float noise = (float)(random.NextDouble() * 2.0 - 1.0);
            previous = Mathf.Lerp(previous, noise, .40f);
            float attack = Mathf.Min(1f, t * 230f);
            float tap = Mathf.Sin(2f * Mathf.PI * (100f * t - 100f * t * t)) * Mathf.Exp(-t * 46f);
            float grit = previous * Mathf.Exp(-t * 31f);
            samples[i] = attack * (tap * .39f + grit * .41f);
        }
        var clip = AudioClip.Create("Asfalt adımı", samples.Length, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void StartNewGame()
    {
        procurement = new Procurement();
        BeginPlaying(NeighborhoodWorld.SpawnPosition);
        SaveProgress(true);
        SetScreen(ScreenPage.Tutorial);
    }

    private void ContinueGame()
    {
        var result = store.Load();
        if (result.State == null)
        {
            OpenStart();
            return;
        }

        procurement = new Procurement(result.State);
        bool migratedLayout = result.State.MapLayout != ProgressStore.CurrentMapLayout;
        BeginPlaying(ResolveSavedPosition(result));
        saveText.text = result.Status == "backup" ? "Yedekten yüklendi" : "Kayıt yüklendi";
        if (migratedLayout || result.Status == "migrated" || result.Status == "backup")
        {
            SaveProgress();
            if (saveText.text != "Kayıt yazılamadı")
                saveText.text = result.ImportedFromGodot ? "Godot kaydı aktarıldı" :
                    result.Status == "backup" ? "Yedekten kurtarıldı" : "Kayıt aktarıldı";
        }
    }

    private static Vector3 ResolveSavedPosition(ProgressLoadResult result)
    {
        float[] position = result.State.Position;
        bool legacyLayout = result.State.MapLayout < 2;
        float scale = legacyLayout ? LegacyMapScale : 1f;
        float feet = legacyLayout && result.ImportedFromGodot ? Mathf.Max(0f, position[1] - .8f) : position[1];
        return new Vector3(position[0] * scale, feet, position[2] * scale);
    }

    private void BeginPlaying(Vector3 position)
    {
        accessMapProject = null;
        NeighborhoodWorld.ExitTransit(player);
        ReleasePlayerBench();
        ResetVisitRuntime();
        if (NeighborhoodWorld.City != procurement.State.City || NeighborhoodWorld.CitySeed != procurement.State.CitySeed ||
            NeighborhoodWorld.GeneratedLayout?.LayoutRevision != procurement.State.Generated?.LayoutRevision)
        {
            cityWorld.gameObject.SetActive(false);
            Destroy(cityWorld.gameObject);
            BuildCity(procurement.State);
            NeighborhoodWorld.BindPedestrian(player);
            RefreshTownMap();
            weather.MoveRainGarden();
            Resources.UnloadUnusedAssets();
        }
        sessionActive = true;
        checkpointTime = 0f;
        stormNoticeShown = false;
        weather.ResetSession();
        mapView = false;
        noticeUntil = 0f;
        lookYaw = procurement.State.ViewYaw ?? NeighborhoodWorld.SpawnRotation.eulerAngles.y;
        lookPitch = procurement.State.ViewPitch ?? 0f;
        ApplyLookDelta(Vector2.zero);
        if (NeighborhoodWorld.ApplyRenewalPlan(procurement.State.Renewal))
        {
            RefreshTownMap();
            NeighborhoodWorld.RefreshResidents();
        }
        procurement.SeedCitizenRequests();
        ApplyWorldStages();
        weather.SetCalendar(procurement.State.CityMinutes, restored: true);
        PlacePlayer(position);
        PositionCamera(true);
        UpdateHud();
        if (procurement.State.Finance.Failed)
            EndInBankruptcy();
        else
            SetScreen(ScreenPage.Playing);
        if (procurement.AwardCertificate())
            SaveProgress();
    }

    private Vector3 CurrentSpawn => NeighborhoodWorld.GeneratedLayout?.Spawn ?? NeighborhoodWorld.SpawnFor(NeighborhoodWorld.City);

    private void BuildCity(ProgressState state)
    {
        cityWorld = NeighborhoodWorld.Group("Belediye sahası", transform, Vector3.zero);
        NeighborhoodWorld.Build(cityWorld, state);
    }

    private void PlacePlayer(Vector3 preferred)
    {
        ReleasePlayerBench();
        player.enabled = false;
        Physics.SyncTransforms();
        if (!TryStandingPosition(preferred, out Vector3 position))
        {
            bool found = false;
            for (float radius = .5f; radius <= 3f && !found; radius += .5f)
            {
                for (int sector = 0; sector < 12 && !found; sector++)
                {
                    float angle = sector * (2f * Mathf.PI / 12f);
                    var candidate = preferred + radius * new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    found = TryStandingPosition(candidate, out position);
                }
            }
            if (!found)
                position = CurrentSpawn;
        }
        player.transform.position = position;
        player.enabled = true;
        verticalSpeed = 0f;
        planarVelocity = Vector3.zero;
        stepDistance = 0f;
        stridePhase = 0f;
        walkBlend = 0f;
        eyeLevel = position.y + EyeHeight;
    }

    private bool TryStandingPosition(Vector3 point, out Vector3 position)
    {
        position = point;
        // Search only accessible ground height so a saved position cannot place the player on a roof.
        if (!NeighborhoodWorld.MapBounds.Contains(new Vector2(point.x, point.z)))
            return false;
        float grade = NeighborhoodWorld.SampleTerrainHeight(point.x, point.z);
        float castHeight = grade + Mathf.Clamp(point.y - grade + .35f, .36f, 1.15f);
        var rayStart = new Vector3(point.x, castHeight, point.z);
        if (!Physics.Raycast(rayStart, Vector3.down, out RaycastHit floor, castHeight - grade + .14f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
            floor.rigidbody != null || Vector3.Angle(floor.normal, Vector3.up) > player.slopeLimit)
            return false;

        position = floor.point + Vector3.up * .035f;
        return !Physics.CheckCapsule(position + Vector3.up * (player.radius + .08f),
            position + Vector3.up * (player.height - player.radius),
            player.radius - .04f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    }

    private string NearestProject()
    {
        string nearest = null;
        float bestDistance = InteractionDistance * InteractionDistance;
        Vector3 facing = Vector3.ProjectOnPlane(view.transform.forward, Vector3.up).normalized;
        foreach (string id in Procurement.ProjectIds)
        {
            if (!Procurement.IsProjectAvailable(procurement.State, id))
                continue;
            var delta = NeighborhoodWorld.GetProjectPoint(id) - player.transform.position;
            delta.y = 0f;
            float distance = delta.sqrMagnitude;
            bool completed = procurement.State.Improvements.Contains(id);
            if (distance >= bestDistance || completed && distance > 2.8f ||
                distance > .64f && Vector3.Dot(facing, delta.normalized) < (completed ? .92f : .58f))
                continue;
            nearest = id;
            bestDistance = distance;
        }
        return nearest;
    }

    private void ApplyWorldStages()
    {
        var state = procurement.State;
        foreach (string id in Procurement.ProjectIds)
        {
            bool announced = state.Contracts.TryGetValue(id, out var active);
            bool construction = announced && active.Stage == Procurement.Construction;
            NeighborhoodWorld.SetProjectStage(id, construction, state.Improvements.Contains(id), announced,
                Procurement.IsProjectAvailable(state, id));
        }
        weather.SetUpgrades(procurement.State.Improvements.Contains("drainage"),
            procurement.State.Improvements.Contains("rain_garden"), procurement.State.Improvements.Contains("clear_drain"));
        NeighborhoodWorld.SetSidewalkHeating(state.Improvements.Contains("winter"));
        UpdateCitizenRequestViews();
        UpdateHud();
    }

    private bool SaveProgress(bool reset = false)
    {
        if (!sessionActive)
            return false;

        Vector3 position = NeighborhoodWorld.TransitCheckpoint(player);
        procurement.State.Position = new[] { position.x, Mathf.Max(0f, position.y), position.z };
        procurement.State.MapLayout = ProgressStore.CurrentMapLayout;
        procurement.State.ViewYaw = lookYaw;
        procurement.State.ViewPitch = lookPitch;
        bool written = reset ? store.Reset(procurement.State) : store.Save(procurement.State);
        saveText.text = written ? "Bu cihaza kaydedildi" : "Kayıt yazılamadı";
        return written;
    }

    private void ReturnToStart()
    {
        SaveProgress();
        NeighborhoodWorld.ExitTransit(player);
        ResetVisitRuntime();
        sessionActive = false;
        weather.ResetSession();
        mapView = false;
        PlacePlayer(CurrentSpawn);
        lookYaw = NeighborhoodWorld.SpawnRotation.eulerAngles.y;
        lookPitch = 0f;
        ApplyLookDelta(Vector2.zero);
        OpenStart();
        RefreshCursorCapture();
        PositionCamera(true);
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused)
        {
                lookFinger = -1;
            SaveProgress();
        }
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused)
        {
                lookFinger = -1;
        }
        RefreshCursorCapture();
    }

    private void OnApplicationQuit()
    {
        SaveProgress();
    }

    private void SetSimulationPaused(bool paused)
    {
        if (simulationPaused == paused)
            return;

        simulationPaused = paused;
        Time.timeScale = paused ? 0f : 1f;
        AudioListener.pause = paused;
    }

    private void OnDestroy()
    {
        SetSimulationPaused(false);
        if (cursorCaptured)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        if (runtimeSky != null)
            Destroy(runtimeSky);
        if (footstep != null)
            Destroy(footstep);
        if (mapTerrainTexture != null)
            Destroy(mapTerrainTexture);
        if (mapHeadingSprite != null)
        {
            Destroy(mapHeadingSprite.texture);
            Destroy(mapHeadingSprite);
        }
    }
}
