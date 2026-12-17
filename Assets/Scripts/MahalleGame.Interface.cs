using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed partial class MahalleGame
{
    private enum ScreenPage
    {
        Start, ConfirmNew, Tutorial, Playing, Project, Offers, Missions, Impact, Report, Settings, AudioSettings, AccessibilityOptions, Pause,
        Weather, Phone, Bank, Bankruptcy, Visits, Assignment, Career, Certificate,
        CitizenRequests, CitizenRequestDetails, CitizenConversation, UpdateAvailable, UpdateRequired, AccessibilityCase, AccessibilityList
    }

    private static readonly Color Ink = new Color32(244, 249, 246, 255);
    private static readonly Color Secondary = new Color32(174, 199, 196, 255);
    private static readonly Color Paper = new Color32(25, 39, 45, 255);
    private static readonly Color PanelShade = new Color32(43, 62, 67, 255);
    private static readonly Color Mint = new Color32(137, 232, 200, 255);
    private static readonly Color ContrastInk = new Color32(15, 40, 38, 255);
    private static readonly Color HudColor = new Color32(21, 36, 42, 243);
    private const int AccessBindingIndex = 5;
    private static readonly string[] BindingNames = { "İleri", "Geri", "Sağ", "Sol", "Etkileşim", "Erişim görevleri" };
    private static readonly string[] GodotControls = { "forward", "back", "right", "left", "interact" };
    private static readonly KeyCode[] DefaultKeys = { KeyCode.W, KeyCode.S, KeyCode.D, KeyCode.A, KeyCode.E, KeyCode.F2 };
    private static readonly KeyCode[] BindableKeys = ((KeyCode[])Enum.GetValues(typeof(KeyCode)))
        .Where(key => key != KeyCode.M && key != KeyCode.P && (key >= KeyCode.Space && key <= KeyCode.Z ||
                      key >= KeyCode.Keypad0 && key <= KeyCode.F15 ||
                      key == KeyCode.Tab || key == KeyCode.Return || key == KeyCode.Backspace || key == KeyCode.Delete))
        .ToArray();

    private readonly KeyCode[] keys = new KeyCode[DefaultKeys.Length];
    private readonly List<RectTransform> panelElements = new List<RectTransform>();
    private ScreenPage screen;
    private ScreenPage audioBack;
    private const string MasterVolumeKey = "Audio.MasterVolume";
    private string selectedId;
    private string notice;
    private float noticeUntil;
    private int pendingBinding = -1;
    private bool touchEnabled;
    private Font font;
    private RectTransform canvasRect;
    private RectTransform playRoot;
    private RectTransform modal;
    private RectTransform paper;
    private RectTransform touch;
    private RectTransform joystickBase;
    private RectTransform joystickKnob;
    private RectTransform reticle;
    private RectTransform interactionPrompt;
    private RectTransform noticeRoot;
    private RectTransform miniMapDock;
    private RectTransform mapOverlay;
    private NeighborhoodMapGraphic miniMap;
    private NeighborhoodMapGraphic fullMap;
    private Texture2D mapTerrainTexture;
    private Sprite mapHeadingSprite;
    private Text titleText;
    private Text bodyText;
    private Text footerText;
    private Text budgetText;
    private Text saveText;
    private Text mapButtonText;
    private Text mapTitle;
    private Text mapRequestLabel;
    private UnityEngine.UI.Image mapRequestLegend;
    private UnityEngine.UI.Button clearRequestMarker;
    private int ledgerPage;
    private Text promptText;
    private Text interactText;
    private Text noticeText;
    private Text stageText;
    private Text settingsHint;
    private Button interactButton;
    private Vector2 touchMovement;
    private string conversationResident;
    private CitizenRequest conversationRequest;

    private void CreateInterface()
    {
        font = Resources.Load<Font>("Typography/DejaVuSans") ??
            Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var canvasObject = new GameObject("Mahalle arayüzü", typeof(RectTransform),
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1200f, 760f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        canvasRect = (RectTransform)canvasObject.transform;

        if (FindAnyObjectByType<EventSystem>() == null)
            new GameObject("Etkileşim sistemi", typeof(EventSystem), typeof(StandaloneInputModule))
                .transform.SetParent(transform, false);

        playRoot = Stretch("Oyun arayüzü", canvasRect);
        var stats = Panel("Bütçe", Box("Bütçe", playRoot, 24, 24, 175, 83, Vector2.up), HudColor);
        stats.GetComponent<Image>().raycastTarget = false;
        Mark(stats, "Bütçe şeridi", 0, 0, 3, 83, Mint);
        Label(stats, "BÜTÇE", 15, 7, 120, 20, 13, Secondary, true);
        budgetText = Label(stats, "", 15, 25, 145, 32, 23, Ink, true);
        saveText = Label(stats, "", 15, 58, 149, 20, 12, Mint);
        CreateAccessibilityHud();

        var tools = Box("Mahalle menüsü", playRoot, -24, 24, 234, 42, Vector2.one);
        MakeButton(tools, "P   Telefon", 0, 0, 108, 42, OpenPhone, false, true);
        MakeButton(tools, "Esc   Menü", 116, 0, 118, 42, () => SetScreen(ScreenPage.Pause), false, true);
        var weatherCard = Panel("Takvim ve hava", Box("Takvim ve hava", playRoot, -24, 77, 234, 58, Vector2.one), HudColor);
        weatherCard.GetComponent<Image>().raycastTarget = false;
        calendarHud = Label(weatherCard, "İlkbahar 1 · 08:00", 9, 3, 216, 26, 14, Ink, true, TextAnchor.MiddleRight);
        weatherHud = Label(weatherCard, "Hava açık", 9, 29, 216, 24, 14, Secondary, false, TextAnchor.MiddleRight);
        CreateTourHud();

        reticle = Box("Reticle", playRoot, 0, 0, 24, 24, new Vector2(.5f, .5f));
        foreach (var bar in new[] { new Rect(11, 2, 2, 6), new Rect(11, 16, 2, 6), new Rect(2, 11, 6, 2), new Rect(16, 11, 6, 2) })
        {
            Mark(reticle, "Nişangâh kenarı", bar.x - 1, bar.y - 1, bar.width + 2, bar.height + 2, new Color32(19, 33, 36, 190));
            Mark(reticle, "Nişangâh çizgisi", bar.x, bar.y, bar.width, bar.height, Ink);
        }

        interactionPrompt = Panel("Yakındaki etkileşim", Box("Yakındaki etkileşim", playRoot, 0, 43, 378, 50,
            new Vector2(.5f, .5f), new Vector2(.5f, 1f)), HudColor);
        interactionPrompt.GetComponent<Image>().raycastTarget = false;
        Mark(interactionPrompt, "Etkileşim şeridi", 0, 0, 3, 50, Mint);
        promptText = Label(interactionPrompt, "", 14, 0, 215, 50, 14, Ink, true);
        interactButton = MakeButton(interactionPrompt, "İncele", 234, 8, 135, 34, Interact, true, true);
        interactText = interactButton.GetComponentInChildren<Text>();

        noticeRoot = Panel("Saha bildirimi", Box("Saha bildirimi", playRoot, 0, -26, 544, 44,
            new Vector2(.5f, 0), new Vector2(.5f, 0)), HudColor);
        noticeRoot.GetComponent<Image>().raycastTarget = false;
        Mark(noticeRoot, "Bildirim vurgu çizgisi", 0, 0, 3, 44, Mint);
        noticeText = Label(noticeRoot, "", 14, 0, 516, 44, 15, Ink);

        touch = Box("Dokunmatik hareket", playRoot, 24, -24, 184, 184, Vector2.zero, Vector2.zero);
        var joystick = Panel("Joystick tabanı", Box("Joystick tabanı", touch, 0, 0, 176, 176,
            new Vector2(.5f, .5f)), new Color32(28, 47, 54, 190));
        joystickBase = (RectTransform)joystick.transform;
        joystickKnob = (RectTransform)Panel("Joystick başparmak", Box("Joystick başparmak", joystickBase,
            0, 0, 70, 70, new Vector2(.5f, .5f)), new Color32(137, 232, 200, 235)).transform;
        joystickKnob.GetComponent<Image>().raycastTarget = false;
        var joystickEvents = joystick.gameObject.AddComponent<EventTrigger>();
        AddJoystickEvent(joystickEvents, EventTriggerType.PointerDown, SetTouchJoystick);
        AddJoystickEvent(joystickEvents, EventTriggerType.Drag, SetTouchJoystick);
        AddJoystickEvent(joystickEvents, EventTriggerType.PointerUp, EndTouchJoystick);
        AddJoystickEvent(joystickEvents, EventTriggerType.Cancel, EndTouchJoystick);
        CreateMap(playRoot);

        modal = Panel("Arka plan", Stretch("Arka plan", canvasRect), new Color32(12, 23, 30, 182));
        paper = Panel("Bilgi kartı", Box("Bilgi kartı", modal, 0, 0, 810, 548,
            new Vector2(.5f, .5f), new Vector2(.5f, .5f)), Paper);
        var accent = Panel("Üst şerit", Box("Üst şerit", paper, 0, 0, 810, 3, Vector2.up), Mint);
        accent.GetComponent<Image>().raycastTarget = false;
        titleText = Label(paper, "", 36, 26, 738, 70, 37, Ink, true);
        titleText.resizeTextForBestFit = true;
        titleText.resizeTextMinSize = 24;
        titleText.resizeTextMaxSize = 37;
        bodyText = Label(paper, "", 36, 108, 738, 334, 19, Ink, false, TextAnchor.UpperLeft);
        bodyText.resizeTextForBestFit = true;
        bodyText.resizeTextMinSize = 13;
        bodyText.resizeTextMaxSize = 22;
        footerText = Label(paper, "", 36, 452, 738, 26, 16, Secondary);
        CreateEmpathyAndAccessibilityOverlays();
    }

    private void CreateMap(RectTransform parent)
    {
        mapTerrainTexture = NeighborhoodMapGraphic.CreateMapTexture();
        mapHeadingSprite = NeighborhoodMapGraphic.CreateHeadingSprite();
        var dock = Panel("MiniMap", Box("MiniMap", parent, -24, -24, 228, 194,
            new Vector2(1, 0)), HudColor);
        miniMapDock = dock;
        dock.GetComponent<Image>().raycastTarget = false;
        var button = MakeButton(dock, "Harita   M", 10, 8, 208, 28, ToggleMap, false, true);
        mapButtonText = button.GetComponentInChildren<Text>();
        miniMap = MapGraphic("MiniMapTerrain", dock, 10, 40, 208, 149, false);
        Label(dock, "▲ K", 182, 44, 34, 23, 12, Ink, true, TextAnchor.MiddleCenter);

        mapOverlay = Panel("MapOverlay", Stretch("MapOverlay", parent), new Color32(10, 23, 27, 185));
        var sheet = Panel("Harita kartı", Box("Harita kartı", mapOverlay, 0, 0, 806, 557,
            new Vector2(.5f, .5f)), Paper);
        Mark(sheet, "Harita şeridi", 0, 0, 806, 3, Mint);
        mapTitle = Label(sheet, NeighborhoodWorld.CityName, 24, 17, 480, 43, 28, Ink, true);
        MakeButton(sheet, "M   Kapat", 654, 21, 128, 36, ToggleMap);
        fullMap = MapGraphic("FullMapTerrain", sheet, 89, 71, 628, 441, true);
        Label(sheet, "▲ KUZEY", 624, 77, 82, 22, 12, Ink, true, TextAnchor.MiddleCenter);
        Mark(sheet, "Durak simgesi", 89, 533, 10, 10, NeighborhoodMapGraphic.StopColor);
        Label(sheet, $"D4 · {NeighborhoodWorld.TransitStopsForMap.Count} durak", 106, 526, 119, 24, 13, Secondary);
        mapRequestLegend = Mark(sheet, "Talep simgesi", 230, 533, 9, 9, NeighborhoodMapGraphic.RequestColor);
        mapRequestLabel = Label(sheet, "", 246, 526, 185, 24, 13, Ink);
        mapRequestLabel.resizeTextForBestFit = true;
        mapRequestLabel.resizeTextMinSize = 10;
        mapRequestLabel.resizeTextMaxSize = 13;
        clearRequestMarker = MakeButton(sheet, "İşareti kaldır", 435, 524, 112, 28, ClearTrackedCitizenRequest);
        mapTourText = Label(sheet, "", 555, 526, 162, 24, 13, new Color32(255, 195, 104, 255), false, TextAnchor.MiddleRight);
        mapTourText.resizeTextForBestFit = true;
        mapTourText.resizeTextMinSize = 10;
        mapTourText.resizeTextMaxSize = 13;
    }

    private void RefreshTownMap()
    {
        var oldTexture = mapTerrainTexture;
        mapTerrainTexture = NeighborhoodMapGraphic.CreateMapTexture();
        miniMap.texture = mapTerrainTexture;
        fullMap.texture = mapTerrainTexture;
        miniMap.RepositionStops();
        fullMap.RepositionStops();
        mapTitle.text = NeighborhoodWorld.CityName;
        if (oldTexture != null)
            Destroy(oldTexture);
    }

    private void RefreshCitizenRequestMarker()
    {
        string project = accessMapProject ?? procurement.State.CitizenRequests.TrackedProjectId;
        Vector3? point = project == null ? null : NeighborhoodWorld.GetProjectPoint(project);
        miniMap.SetRequestMarker(point);
        fullMap.SetRequestMarker(point);
        mapRequestLegend.gameObject.SetActive(point.HasValue);
        mapRequestLabel.gameObject.SetActive(point.HasValue);
        clearRequestMarker.gameObject.SetActive(point.HasValue);
        if (point.HasValue)
            mapRequestLabel.text = (accessMapProject != null ? "Erişim görevi · " : "Talep · ") + procurement.PlaceName(project);
    }

    private NeighborhoodMapGraphic MapGraphic(string name, RectTransform parent, float x, float y, float width,
        float height, bool overview)
    {
        var graph = Box(name, parent, x, y, width, height, Vector2.up).gameObject.AddComponent<NeighborhoodMapGraphic>();
        graph.Initialize(mapTerrainTexture, mapHeadingSprite, overview ? font : null);
        return graph;
    }

    private void RefreshMapVisibility()
    {
        bool playing = screen == ScreenPage.Playing;
        miniMapDock.gameObject.SetActive(playing && !mapView);
        mapOverlay.gameObject.SetActive(playing && mapView);
        RefreshCitizenRequestMarker();
        reticle.gameObject.SetActive(playing && !mapView);
        mapButtonText.text = "Harita   M";
        if (!playing || mapView)
        {
            interactionPrompt.gameObject.SetActive(false);
            ResetTouchJoystick();
        }
        touch.gameObject.SetActive(playing && touchEnabled && !mapView);
    }

    private void UpdateMapPosition()
    {
        if (screen != ScreenPage.Playing)
            return;
        Vector3 position = player.transform.position;
        float heading = view.transform.eulerAngles.y;
        miniMap.SetPlayer(position, heading);
        if (mapView)
            fullMap.SetPlayer(position, heading);
    }

    private void OpenStart()
    {
        SetScreen(ScreenPage.Start);
    }

    private void SetScreen(ScreenPage page)
    {
        bool phone = IsPhonePage(page);
        paper.gameObject.SetActive(!phone);
        if (!IsAccessScreen(screen) && IsAccessScreen(page))
            accessWasPaused = simulationPaused;
        else if (IsAccessScreen(screen) && !IsAccessScreen(page))
            SetSimulationPaused(accessWasPaused);
        if (screen == ScreenPage.CitizenConversation && page != screen)
            NeighborhoodWorld.ResidentCrowd.SetSpeaker(null);
        screen = page;
        if (page is ScreenPage.Pause or ScreenPage.Tutorial or ScreenPage.AccessibilityOptions || IsAccessScreen(page))
            SetSimulationPaused(true);
        else if (page is ScreenPage.Playing or ScreenPage.Start or ScreenPage.Bankruptcy)
            SetSimulationPaused(false);
        pendingBinding = -1;
        bool playing = page == ScreenPage.Playing;
        if (EventSystem.current != null)
        {
            EventSystem.current.sendNavigationEvents = !playing;
            EventSystem.current.SetSelectedGameObject(null);
        }

        playRoot.gameObject.SetActive(playing);
        modal.gameObject.SetActive(!playing);
        RefreshMapVisibility();
        if (playing)
        {
            ClearPhonePanel();
            UpdateHud();
            UpdatePlayInterface();
        }
        else
            RefreshPanel();
        RefreshCursorCapture();
    }

    private void RefreshPanel()
    {
        if (screen == ScreenPage.Playing)
            return;
        foreach (var element in panelElements)
        {
            element.gameObject.SetActive(false);
            Destroy(element.gameObject);
        }
        panelElements.Clear();
        bodyText.text = "";
        footerText.text = "";
        stageText = null;
        weatherReadout = null;
        ClearPhonePanel();
        if (IsPhonePage(screen))
        {
            DrawPhone();
            return;
        }
        float panelHeight = screen switch
        {
            ScreenPage.Start => 370f,
            ScreenPage.ConfirmNew => 298f,
            ScreenPage.Tutorial => 490f,
            ScreenPage.Pause => 480f,
            ScreenPage.AudioSettings => 335f,
            ScreenPage.AccessibilityOptions => 572f,
            ScreenPage.Settings => 592f,
            ScreenPage.Career => 564f,
            ScreenPage.Certificate => 538f,
            ScreenPage.AccessibilityCase => 615f,
            ScreenPage.Project => 592f,
            _ => 548f
        };
        paper.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, panelHeight);
        bodyText.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, panelHeight - 214f);
        footerText.rectTransform.anchoredPosition = new Vector2(36, 96f - panelHeight);
        ApplyAccessibilityVisualTheme();

        switch (screen)
        {
            case ScreenPage.Start: DrawStart(); break;
            case ScreenPage.ConfirmNew:
                titleText.text = "Yeni oyun başlatılsın mı?";
                bodyText.text = "Yeni oyun bu Unity projesindeki mahalle ilerlemesini sıfırlar. Tuş ve dokunmatik kontrol ayarların korunur.";
                PanelButton("Yeni oyun", 552, 222, StartNewGame, true);
                PanelButton("Vazgeç", 36, 170, OpenStart);
                break;
            case ScreenPage.Tutorial:
                titleText.text = "Mahallede herkes yoluna devam edebilsin";
                bodyText.text = "<b>İlk görevin</b>\nElif tekerlekli sandalye kullanıyor ve basamak yüzünden hastaneye giremiyor. Ona hangi değişiklik yardım eder?\n\n" +
                    (touchEnabled ? "<b>Mahallede gezin</b>\nSol joystickle yürü, sağda sürükleyerek etrafa bak. Bir engelin yanına gelince İncele’ye dokun.\n\n" :
                        $"<b>Mahallede gezin</b>\n{keys[0]}, {keys[3]}, {keys[1]} ve {keys[2]} ile yürü. Fareyle etrafa bak. Bir engelin yanında {keys[4]} ile incele.\n\n") +
                    "İlk saha incelemesi bütçene 10 birim ekler. Harita sana yolu, telefondaki talepler kimin yardıma ihtiyacı olduğunu gösterir. F3 ile Empati modunu deneyebilirsin.";
                PanelButton("İlk erişim görevi", 494, 280, () => OpenAccessibilityCase(ScreenPage.Playing), true);
                PanelButton("Mahalleye çık", 36, 234, ClosePanel);
                break;
            case ScreenPage.Project: DrawProject(); break;
            case ScreenPage.Offers: DrawOffers(); break;
            case ScreenPage.Missions: DrawMissions(); break;
            case ScreenPage.Impact: DrawImpact(); break;
            case ScreenPage.Report: DrawReport(); break;
            case ScreenPage.Settings: DrawSettings(); break;
            case ScreenPage.AudioSettings: DrawAudioSettings(); break;
            case ScreenPage.AccessibilityOptions: DrawAccessibilityOptions(); break;
            case ScreenPage.Pause: DrawPause(); break;
            case ScreenPage.AccessibilityList: DrawAccessibilityList(); break;
            case ScreenPage.AccessibilityCase: DrawAccessibilityCase(); break;
            case ScreenPage.Weather: DrawWeather(); break;
            case ScreenPage.Assignment: DrawAssignment(); break;
            case ScreenPage.Career: DrawCareer(); break;
            case ScreenPage.Certificate: DrawCertificate(); break;
            case ScreenPage.Bankruptcy: DrawBankruptcy(); break;
            case ScreenPage.CitizenConversation: DrawCitizenConversation(); break;
            case ScreenPage.UpdateAvailable:
            case ScreenPage.UpdateRequired: DrawAndroidUpdate(); break;
        }
        var events = EventSystem.current;
        if (events != null)
        {
            events.sendNavigationEvents = pendingBinding < 0;
            if (screen != ScreenPage.AudioSettings)
            {
                var next = paper.GetComponentsInChildren<Button>().FirstOrDefault(button => button.interactable);
                if (next != null)
                    events.SetSelectedGameObject(next.gameObject);
            }
        }
    }

    private void DrawStart()
    {
        var result = store.Load();
        titleText.text = "Erişilebilir Mahalle";
        bodyText.text = "<b>Mahallede dolaş, erişim sorunlarını incele ve bütçenle çözüm üret.</b>\n\n" +
            "Sokaklardaki sorunları yerinde bul. Teklifleri değerlendir, şantiyeleri takip et ve çalışmaların mahalleyi nasıl değiştirdiğini gör.";
        footerText.text = result.Status switch
        {
            "damaged" => "Kayıt ve yedeği okunamadı.",
            "newer_version" => "Kayıt daha yeni bir sürümde oluşturulmuş.",
            "backup" => "Geçerli yedek kayıt bulundu.",
            "empty" => "İlerlemen bu cihazda saklanır.",
            _ when result.ImportedFromGodot => "Bu cihazda aktarılabilecek bir Godot kaydı bulundu.",
            _ => "Mahalle ilerlemen bu cihazda kayıtlı."
        };
        PanelButton("Erişilebilirlik", 224, 178, OpenAccessibilityOptions);
        PanelButton("Ses ayarları", 412, 178, OpenAudioSettings);
        var resume = PanelButton("Devam et", 600, 174, ContinueGame, true);
        resume.interactable = result.State != null;
        PanelButton("Yeni oyun", 36, 178, () =>
        {
            if (store.HasAnySave())
                SetScreen(ScreenPage.ConfirmNew);
            else
                StartNewGame();
        }, result.State == null);
    }

    private void Interact()
    {
        if (screen != ScreenPage.Playing || mapView)
            return;

        if (seated != null)
        {
            StandFromBench();
            return;
        }
        if (NeighborhoodWorld.IsOnTransit(player))
        {
            TryTransit();
            return;
        }
        if (InteractVisit() || TryTransit())
            return;
        selectedId = NearestProject();
        if (TryGetInteractionCitizen(out string residentName, out Vector3 residentPosition) &&
            (selectedId == null || IsCloserToCitizen(residentPosition, selectedId)))
        {
            OpenCitizenConversation(residentName, residentPosition);
            return;
        }
        if ((selectedId == null || procurement.State.Improvements.Contains(selectedId)) && InteractWithBench())
            return;
        if (selectedId != null)
            SetScreen(ScreenPage.Project);
    }

    private void DrawProject()
    {
        var project = Procurement.Projects[selectedId];
        bool inspected = procurement.State.Inspections.Contains(selectedId);
        bool completed = procurement.State.Improvements.Contains(selectedId);
        procurement.State.Contracts.TryGetValue(selectedId, out var contract);
        titleText.text = procurement.ProjectTitle(selectedId);
        string issueHeading = Procurement.IsAccessibilityRequest(selectedId) ? "Erişilebilirlik sorunu" : "Sorun";
        string standardInfo = "\n\n" + FormatStandardSummary(selectedId);
        bodyText.text = $"<b>{issueHeading}</b>\n{project.Issue}\n\n<b>Çözüm · {project.Cost} birim yaklaşık maliyet</b>\n{project.Effect}{standardInfo}";
        bool hasMission = AccessibilityCase.TryFind(selectedId, out var mission);
        if (hasMission)
            bodyText.text = completed ? $"<b>Engel kaldırıldı</b>\n{mission.Outcome}\n\n{project.Effect}{standardInfo}" :
                $"<b>Engelli bir vatandaş burada ne yaşıyor?</b>\n{mission.Problem}\n\n<b>Çözüm · {project.Cost} birim yaklaşık maliyet</b>\n{project.Effect}{standardInfo}";
        if (hasMission)
        {
            var playMission = MakeButton(paper, "Bu görevi oyna", 36, 355, 195, 41,
                () => OpenAccessibilityCase(ScreenPage.Project, mission));
            panelElements.Add((RectTransform)playMission.transform);
        }
        if (selectedId == "drainage" || selectedId == "rain_garden")
        {
            var test = MakeButton(paper, "Yağmur testi", hasMission ? 245 : 36, 355, 161, 41, () => SetScreen(ScreenPage.Weather));
            panelElements.Add((RectTransform)test.transform);
        }
        stageText = AddPanelLabel("", 36, 405, 738, 76, 16, ActiveSecondary);
        UpdateProjectTimer();
        footerText.text = $"Kalan bütçe  {procurement.State.Budget} birim";
        PanelButton("Kapat", 36, 137, ClosePanel);
        var inspect = PanelButton(inspected ? "İnceleme kaydedildi" : "İncelemeyi kaydet (+10)", 187, 268, () =>
        {
            if (procurement.Inspect(selectedId))
                CommitAndRefresh();
        });
        inspect.interactable = !inspected;

        string action = contract?.Stage == "offers" ? "Teklifleri değerlendir" : "İhaleye çıkar";
        var advance = PanelButton(action, 469, 305, () =>
        {
            if (procurement.State.Contracts.TryGetValue(selectedId, out var active) && active.Stage == "offers")
                SetScreen(ScreenPage.Offers);
            else if (procurement.OpenTender(selectedId))
                CommitAndRefresh();
        }, true);
        advance.interactable = inspected && !completed && (contract == null || contract.Stage == "offers");
    }

    private void UpdateProjectTimer()
    {
        if (screen != ScreenPage.Project || stageText == null)
            return;

        string status;
        if (procurement.State.Improvements.Contains(selectedId))
        {
            var project = Procurement.Projects[selectedId];
            var cost = procurement.State.ContractHistory.TryGetValue(selectedId, out var history)
                ? history.Cost : project.Cost;
            status = $"Çalışma tamamlandı. Sözleşme bedeli {cost} birim.";
        }
        else if (procurement.State.Contracts.TryGetValue(selectedId, out var active))
        {
            int seconds = Mathf.CeilToInt(active.Remaining);
            status = active.Stage switch
            {
                "tender" => $"Saha ekibi ölçüm yapıyor. İlanın bitmesine {seconds} sn kaldı.",
                "offers" => "Keşif tamamlanıyor. Teklifler hazır ve bir yüklenici seçebilirsin.",
                _ when selectedId == "drainage" => $"Dere Caddesi’nde araç geçişi kapalı · {seconds} sn\n{active.Issue}",
                _ => $"Şantiye çalışıyor · {seconds} sn\n{active.Issue}"
            };
        }
        else
            status = procurement.State.Inspections.Contains(selectedId)
                ? "İnceleme tamamlandı. Projeyi ihaleye çıkarabilirsin."
                : "İlk inceleme 10 birim kazandırır.";

        if (stageText.text != status)
            stageText.text = status;
    }

    private void DrawOffers()
    {
        var project = Procurement.Projects[selectedId];
        titleText.text = "Teklifleri değerlendir";
        bodyText.text = $"<b>{procurement.ProjectTitle(selectedId)}</b>\nYaklaşık maliyet {project.Cost} birim. Seçtiğin bedel sözleşme anında bütçeden düşer. Saha sorunu yapım süresini uzatabilir.";
        int column = 0;
        foreach (string offerId in Procurement.OfferIds)
        {
            var bid = Procurement.Offers[offerId];
            int cost = Procurement.OfferCost(selectedId, offerId);
            int left = 36 + column * 250;
            var card = Box(bid.Title, paper, left, 195, 238, 238, Vector2.up);
            Panel(bid.Title, card, ActiveShade);
            panelElements.Add(card);
            Label(card, bid.Title, 12, 10, 214, 35, 17, ActiveInk, true);
            Label(card, $"{cost} birim", 12, 45, 214, 39, 27, ActiveAccent, true);
            Label(card, $"Yapım süresi {bid.Duration:0} sn\n{bid.Note}", 12, 92, 214, 93,
                16, ActiveInk, false, TextAnchor.UpperLeft);
            var award = MakeButton(card, cost <= procurement.State.Budget ? "Teklifi seç" : "Bütçe yetersiz",
                12, 184, 214, 42, () => Award(offerId), true);
            award.interactable = cost <= procurement.State.Budget;
            column++;
        }
        footerText.text = $"Kalan bütçe  {procurement.State.Budget} birim";
        PanelButton("Projeye dön", 36, 175, () => SetScreen(ScreenPage.Project));
    }

    private void Award(string offerId)
    {
        if (!procurement.Award(selectedId, offerId))
            return;

        ApplyWorldStages();
        PlacePlayer(player.transform.position);
        SaveProgress();
        ShowNotice(selectedId == "drainage" ? "Dere Caddesi · çalışma kesimi trafiğe kapatılıyor. Kaldırım açık." :
            procurement.PlaceName(selectedId) + " · ekip çalışmaya başladı.");
        SetScreen(ScreenPage.Playing);
    }

    private void DrawMissions()
    {
        const int pageSize = 10;
        titleText.text = "Saha kayıtları";
        var state = procurement.State;
        var inspected = Procurement.ProjectIds.Where(state.Inspections.Contains).ToArray();
        ledgerPage = Mathf.Clamp(ledgerPage, 0, Mathf.Max(0, (inspected.Length - 1) / pageSize));
        bodyText.text = inspected.Length == 0 ? "İlk saha incelemeni yaptığında kaydını burada görebilirsin." :
            "Yerinde incelediğin çalışmalar";
        var page = inspected.Skip(ledgerPage * pageSize).Take(pageSize).ToArray();
        for (int index = 0; index < page.Length; index++)
        {
            string id = page[index];
            string mark = state.Improvements.Contains(id) ? "Tamamlandı" :
                state.Contracts.TryGetValue(id, out var active) ? active.Stage switch
                {
                    Procurement.Construction => "Şantiyede",
                    Procurement.OffersReady => "Teklifler hazır",
                    _ => "İhale açık"
                } : "İncelendi";
            AddPanelLabel(procurement.PlaceName(id) + "  ·  " + mark,
                index < 5 ? 37 : 419, 151 + index % 5 * 33, 352, 29, 15, ActiveInk);
        }
        if (ledgerPage > 0)
            PanelButton("Önceki kayıtlar", 36, 183, () => { ledgerPage--; RefreshPanel(); }, y: 349);
        if ((ledgerPage + 1) * pageSize < inspected.Length)
            PanelButton("Sonraki kayıtlar", 591, 183, () => { ledgerPage++; RefreshPanel(); }, y: 349);
        footerText.text = procurement.HasDeliveredService
            ? $"Her {Procurement.TaxInterval:0} saniyede {Procurement.TaxRevenue} birim mahalle vergisi gelir."
            : "Vergi geliri için ilk belediye işini tamamlat.";
        PanelButton("Kapat", 36, 145, ClosePanel);
        PanelButton("Telefonu aç", 544, 230, OpenPhone, true);
    }

    private void DrawImpact()
    {
        titleText.text = "Mahallede yolculuklar";
        var lines = new List<string>();
        foreach (var person in procurement.CityPeople)
        {
            var impact = procurement.Impact(person);
            string remaining = impact.Remaining.Count == 0
                ? "Gerekli uygulamalar tamamlandı."
                : "Bekleyen uygulamalar · " + ShortNames(impact.Remaining);
            lines.Add($"<b>{person.Name} · {impact.Level}</b>\n{person.Journey}. {person.Context}\n{remaining}");
        }
        bodyText.text = string.Join("\n\n", lines);
        footerText.text = procurement.CanEvaluate
            ? "Plan değerlendirmesi hazır. Yolculuklar kurgu örnekleridir."
            : "Rapor için merkezdeki beş inceleme ve üç tamamlanan uygulama gerekir.";
        PanelButton("Kapat", 36, 145, ClosePanel);
        var report = PanelButton("Planı değerlendir", 544, 230, () => SetScreen(ScreenPage.Report), true);
        report.interactable = procurement.CanEvaluate;
    }

    private void DrawReport()
    {
        var report = procurement.Report();
        var pending = report.Remaining.Where(procurement.State.Inspections.Contains).ToArray();
        titleText.text = "Mahalle planı değerlendirmesi";
        string difference = report.Difference >= 0
            ? $"Yaklaşık maliyete göre tasarruf  {report.Difference}"
            : $"Yaklaşık maliyetin üzerindeki tutar  {-report.Difference}";
        bodyText.text = $"<b>Tamamlanan uygulamalar · {report.Completed.Count}</b>\n{ReportNames(report.Completed)}\n\n" +
            $"<b>İncelenen açık işler · {pending.Length}</b>\n{ReportNames(pending)}\n\n" +
            $"<b>Bütçe</b>\nToplam kaynak {report.Earned}   ·   Sözleşmeler {report.Spent}   ·   Bütçe {report.Budget}\n{difference}\n\n" +
            $"<b>Yolculuklar</b>\nDestekleniyor {report.Supported}   ·   Kısmi {report.Partial}   ·   Bekliyor {report.Waiting}";
        footerText.text = "Değerlendirme uygulamaları ve kalan ihtiyaçları birlikte gösterir.";
        PanelButton("Etki ekranına dön", 36, 222, () => SetScreen(ScreenPage.Impact));
        PanelButton("Mahalleye dön", 544, 230, ClosePanel, true);
    }

    private static string ShortNames(IEnumerable<string> ids)
    {
        string text = string.Join(", ", ids.Select(id => Procurement.Projects[id].ShortName));
        return string.IsNullOrEmpty(text) ? "Yok" : text;
    }

    private static string ReportNames(IReadOnlyList<string> ids) =>
        ShortNames(ids.Take(5)) + (ids.Count > 5 ? $" ve {ids.Count - 5} başka çalışma" : "");

    private void DrawPause()
    {
        titleText.text = "Oyun duraklatıldı";
        MenuButton("Erişim görevleri", 36, 142, () => OpenAccessibilityCase(ScreenPage.Pause));
        MenuButton("Saha kayıtları", 285, 142, () => SetScreen(ScreenPage.Missions));
        MenuButton("Etki", 534, 142, () => SetScreen(ScreenPage.Impact));
        MenuButton("Vatandaş talepleri", 36, 200, OpenCitizenRequests);
        MenuButton("Telefon", 285, 200, OpenPhone);
        MenuButton("Belediyecilik", 534, 200, OpenCareer);
        MenuButton("Kontroller", 36, 258, () => SetScreen(ScreenPage.Settings));
        MenuButton("Takvim ve hava", 285, 258, () => SetScreen(ScreenPage.Weather));
        MenuButton("Ses ayarları", 534, 258, OpenAudioSettings);
        var accBtn = MakeButton(paper, "Erişilebilirlik & Empati Modu (F3)  ·  " + EmpathyModeLabel(empathyMode),
            36, 318, 738, 49, OpenAccessibilityOptions, true);
        panelElements.Add((RectTransform)accBtn.transform);
        PanelButton("Ana menü", 36, 170, ReturnToStart);
        PanelButton("Oyundan çık", 218, 170, QuitGame);
        PanelButton("Mahalleye dön", 534, 240, ClosePanel, true);
    }

    private static void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void MenuButton(string title, float x, float y, Action onClick)
    {
        var button = MakeButton(paper, title, x, y, 240, 49, onClick);
        panelElements.Add((RectTransform)button.transform);
    }

    private void DrawSettings()
    {
        titleText.text = "Kontroller";
        for (int i = 0; i < keys.Length; i++)
        {
            int binding = i;
            int row = 108 + i * 49;
            AddPanelLabel(BindingNames[i], 38, row, 394, 42, 19, ActiveInk);
            var button = MakeButton(paper, keys[i].ToString(), 502, row, 272, 39, () =>
            {
                pendingBinding = binding;
                if (EventSystem.current != null)
                    EventSystem.current.sendNavigationEvents = false;
                settingsHint.text = BindingNames[binding] + " için bir tuşa bas. Esc ile vazgeç.";
            });
            panelElements.Add((RectTransform)button.transform);
        }
        var touchButton = MakeButton(paper, touchEnabled ? "Joystick açık" : "Joystick kapalı", 36, 416, 350, 45, () =>
        {
            touchEnabled = !touchEnabled;
            SaveControls();
            RefreshPanel();
        });
        panelElements.Add((RectTransform)touchButton.transform);
        var resetKeys = MakeButton(paper, "Varsayılan tuşlar", 420, 416, 354, 45, () =>
        {
            Array.Copy(DefaultKeys, keys, keys.Length);
            pendingBinding = -1;
            SaveControls();
            RefreshPanel();
        });
        panelElements.Add((RectTransform)resetKeys.transform);
        settingsHint = footerText;
        settingsHint.text = controlsSaveError ?? "Koşmak için Ctrl’ye basılı tut. F3 empati modunu, F4 performans ölçeri açar.";
        PanelButton("Ana menü", 36, 198, ReturnToStart);
        PanelButton("Mahalleye dön", 544, 230, ClosePanel, true);
    }

    private void LoadAudioSettings()
    {
        float saved = PlayerPrefs.GetFloat(MasterVolumeKey, 1f);
        masterVolume = float.IsFinite(saved) ? Mathf.Clamp01(saved) : 1f;
        AudioListener.volume = empathyMode == EmpathyExperienceMode.DeafVisual ? 0f : masterVolume;
    }

    private void OpenAudioSettings()
    {
        audioBack = screen;
        SetScreen(ScreenPage.AudioSettings);
    }

    private void DrawAudioSettings()
    {
        titleText.text = "Ses ayarları";
        AddPanelLabel("Genel ses düzeyi", 36, 113, 440, 42, 20, ActiveInk);
        var readout = AddPanelLabel("", 668, 113, 106, 42, 20, ActiveAccent);
        readout.alignment = TextAnchor.MiddleRight;

        var track = Box("Ses düzeyi", paper, 36, 165, 738, 52, Vector2.up);
        panelElements.Add(track);
        var hitArea = track.gameObject.AddComponent<Image>();
        hitArea.color = Color.clear;
        Mark(track, "Ses çizgisi", 16, 19, 706, 14, ActiveShade);
        var handleArea = Box("Ses aralığı", track, 16, 0, 706, 52, Vector2.up);
        var handle = Panel("Ses düğmesi", Box("Ses düğmesi", handleArea, 0, 0, 28, -16, new Vector2(0f, .5f), Vector2.one * .5f), ActiveAccent);
        var slider = track.gameObject.AddComponent<Slider>();
        slider.handleRect = handle;
        slider.targetGraphic = handle.GetComponent<Image>();
        slider.wholeNumbers = true;
        slider.maxValue = 100f;
        slider.SetValueWithoutNotify(Mathf.RoundToInt(masterVolume * 100f));
        readout.text = $"%{slider.value:0}";
        slider.onValueChanged.AddListener(value =>
        {
            masterVolume = value / 100f;
            AudioListener.volume = empathyMode == EmpathyExperienceMode.DeafVisual ? 0f : masterVolume;
            readout.text = $"%{value:0}";
            PlayerPrefs.SetFloat(MasterVolumeKey, masterVolume);
            PlayerPrefs.Save();
        });

        PanelButton("Geri", 36, 160, () => SetScreen(audioBack));
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(slider.gameObject);
    }

    private void ClosePanel()
    {
        if (sessionActive && !procurement.State.Finance.Failed)
            SetScreen(ScreenPage.Playing);
        else
            OpenStart();
    }

    private void CommitAndRefresh()
    {
        ApplyWorldStages();
        SaveProgress();
        RefreshPanel();
    }

    private void ShowNotice(string message, float seconds = 4f)
    {
        notice = message;
        noticeUntil = Time.time + seconds;
    }

    private void UpdateHud()
    {
        budgetText.text = procurement.State.Budget + " birim";
    }

    private void UpdatePlayInterface()
    {
        if (screen != ScreenPage.Playing)
            return;
        UpdateAccessibilityHud();

        string transitLabel = null;
        string transitAction = null;
        bool riding = NeighborhoodWorld.IsOnTransit(player);
        bool looking = !mapView && seated == null;
        string visitPlace = null;
        string visitAction = null;
        bool visitPrompt = looking && !riding && TryVisitPrompt(out visitPlace, out visitAction);
        bool transitPrompt = looking && NeighborhoodWorld.TryGetTransitPrompt(player, out transitLabel, out transitAction);
        string nearest = looking && !riding ? NearestProject() : null;
        string residentName = null;
        Vector3 residentPosition = default;
        bool residentPrompt = looking && !riding && TryGetInteractionCitizen(out residentName, out residentPosition);
        bool standPrompt = !mapView && seated != null;
        if (residentPrompt && nearest != null)
            residentPrompt = IsCloserToCitizen(residentPosition, nearest);
        bool sitPrompt = !residentPrompt && looking && !riding &&
            (nearest == null || procurement.State.Improvements.Contains(nearest)) && FindPlayerBench() != null;
        if ((nearest != null || sitPrompt || residentPrompt) && !riding)
            transitPrompt &= !string.IsNullOrEmpty(transitAction);
        interactionPrompt.gameObject.SetActive(visitPrompt || transitPrompt || standPrompt || sitPrompt || nearest != null || residentPrompt);
        if (interactionPrompt.gameObject.activeSelf)
        {
            promptText.text = visitPrompt ? visitPlace : transitPrompt ? transitLabel : standPrompt ? "Bank" :
                residentPrompt ? residentName : sitPrompt ? "Bank" : procurement.PlaceName(nearest);
            promptText.color = Ink;
            if (!visitPrompt && !transitPrompt && !standPrompt && !residentPrompt && !sitPrompt &&
                nearest != null && AccessibilityCase.TryFind(nearest, out var story))
            {
                bool completed = procurement.State.Improvements.Contains(nearest);
                promptText.text = completed ? "Engel kaldırıldı" : story.Title;
                promptText.color = completed ? Mint : BarrierColor;
            }
            string action = visitPrompt ? visitAction : transitPrompt ? transitAction : standPrompt ? "Kalk" :
                residentPrompt ? "Selamlaş" : sitPrompt ? "Otur" : "İncele";
            interactButton.interactable = !string.IsNullOrEmpty(action);
            interactText.text = string.IsNullOrEmpty(action) ? "Hat D4" : touchEnabled ? action : $"{keys[4]}   {action}";
        }

        bool hasNotice = !mapView && Time.time < noticeUntil;
        noticeRoot.gameObject.SetActive(hasNotice);
        if (hasNotice)
            noticeText.text = notice;
        UpdateVisitDisplay();
    }

    private bool TryGetInteractionCitizen(out string residentName, out Vector3 residentPosition) =>
        NeighborhoodWorld.TryFindNearbyCitizen(player.transform.position, 3.25f, out residentName, out residentPosition);

    private bool IsCloserToCitizen(Vector3 residentPosition, string projectId)
    {
        Vector3 projectOffset = NeighborhoodWorld.GetProjectPoint(projectId) - player.transform.position;
        Vector3 residentOffset = residentPosition - player.transform.position;
        projectOffset.y = 0f;
        residentOffset.y = 0f;
        return residentOffset.sqrMagnitude < projectOffset.sqrMagnitude;
    }

    private void OpenCitizenConversation(string residentName, Vector3 residentPosition)
    {
        conversationResident = residentName;
        NeighborhoodWorld.ResidentCrowd.SetSpeaker(residentName);
        conversationRequest = FindCitizenConcern(residentPosition);
        if (conversationRequest != null)
        {
            accessMapProject = null;
            bool changed = !conversationRequest.Read ||
                procurement.State.CitizenRequests.TrackedProjectId != conversationRequest.ProjectId;
            conversationRequest.Read = true;
            procurement.State.CitizenRequests.TrackedProjectId = conversationRequest.ProjectId;
            if (changed)
                SaveProgress();
        }
        SetScreen(ScreenPage.CitizenConversation);
    }

    private CitizenRequest FindCitizenConcern(Vector3 residentPosition)
    {
        CitizenRequest nearest = null;
        float nearestDistance = float.PositiveInfinity;
        foreach (CitizenRequest request in procurement.State.CitizenRequests.Entries)
        {
            if (procurement.State.Improvements.Contains(request.ProjectId))
                continue;
            Vector3 offset = NeighborhoodWorld.GetProjectPoint(request.ProjectId) - residentPosition;
            offset.y = 0f;
            float distance = offset.sqrMagnitude;
            if (distance >= nearestDistance)
                continue;
            nearestDistance = distance;
            nearest = request;
        }
        return nearest;
    }

    private void DrawCitizenConversation()
    {
        titleText.text = conversationResident + " ile sohbet";
        string speakerNote = NeighborhoodWorld.ResidentCrowd.SpeakerCommunicationNote();
        string speakerHeader = string.IsNullOrEmpty(speakerNote)
            ? $"<b>{conversationResident}</b>"
            : $"<b>{conversationResident}</b> <i>({speakerNote})</i>";
        if (conversationRequest == null)
        {
            bodyText.text = $"<b>Sen</b>\nMerhaba! Mahallede çözülmesini istediğin bir sorun var mı?\n\n" +
                $"{speakerHeader}\nŞu an bildiğim bir sorun yok. Yeni bir engelle karşılaşırsam sana haber veririm.";
            footerText.text = "Yeni bir ihtiyaç bildirildiğinde vatandaşlardan dinleyebilirsin.";
            PanelButton("Mahalleye dön", 544, 230, ClosePanel, true);
            return;
        }

        string project = conversationRequest.ProjectId;
        string story = NeighborhoodWorld.ResidentCrowd.TellConcern(project);
        bodyText.text = $"<b>Sen</b>\nMerhaba! Mahallede çözülmesini istediğin bir sorun var mı?\n\n" +
            $"{speakerHeader}\n“{story}”\n\n" +
            $"<b>Bildirilen konu</b>\n{procurement.PlaceName(project)} · {Procurement.Projects[project].ShortName}";
        footerText.text = "Talebi işaretledin. Sorunun yaşandığı yeri haritada görebilirsin.";
        PanelButton("Mahalleye dön", 36, 230, ClosePanel);
        PanelButton("Haritada göster", 544, 230, ShowCityMap, true);
    }

    private static void AddJoystickEvent(EventTrigger trigger, EventTriggerType eventType,
        System.Action<BaseEventData> callback)
    {
        var entry = new EventTrigger.Entry { eventID = eventType };
        entry.callback.AddListener(data => callback(data));
        trigger.triggers.Add(entry);
    }

    private void SetTouchJoystick(BaseEventData eventData)
    {
        if (eventData is not PointerEventData pointer || joystickBase == null || joystickKnob == null ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(joystickBase, pointer.position, null, out Vector2 local))
            return;

        float radius = Mathf.Max(1f, (Mathf.Min(joystickBase.rect.width, joystickBase.rect.height) -
            Mathf.Max(joystickKnob.rect.width, joystickKnob.rect.height)) * .5f);
        touchMovement = Vector2.ClampMagnitude(local / radius, 1f);
        joystickKnob.anchoredPosition = touchMovement * radius;
    }

    private void EndTouchJoystick(BaseEventData eventData) => ResetTouchJoystick();

    private void ResetTouchJoystick()
    {
        touchMovement = Vector2.zero;
        if (joystickKnob != null)
            joystickKnob.anchoredPosition = Vector2.zero;
    }

    private int Held(int index) => Input.GetKey(keys[index]) ? 1 : 0;

    private void ReadInterfaceKeys()
    {
        if (screen == ScreenPage.UpdateRequired)
            return;
        if (pendingBinding >= 0)
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                pendingBinding = -1;
                settingsHint.text = "Tuş değişikliği iptal edildi.";
                if (EventSystem.current != null)
                    EventSystem.current.sendNavigationEvents = true;
                return;
            }
            if (Input.GetKeyDown(KeyCode.M) || Input.GetKeyDown(KeyCode.P))
            {
                settingsHint.text = "M haritaya, P telefona ayrılmış. Başka bir tuşa bas.";
                return;
            }
            if (Input.GetKeyDown(KeyCode.LeftControl) || Input.GetKeyDown(KeyCode.RightControl))
            {
                settingsHint.text = "Ctrl koşmaya ayrılmış. Başka bir tuşa bas.";
                return;
            }
            foreach (KeyCode key in BindableKeys)
            {
                if (!Input.GetKeyDown(key))
                    continue;
                int existing = Array.IndexOf(keys, key);
                if (existing >= 0 && existing != pendingBinding)
                {
                    settingsHint.text = key + " başka bir işlem için kullanılıyor.";
                    return;
                }
                keys[pendingBinding] = key;
                pendingBinding = -1;
                SaveControls();
                RefreshPanel();
                return;
            }
            return;
        }
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (screen == ScreenPage.Playing && mapView)
                ToggleMap();
            else if (screen == ScreenPage.Playing)
                SetScreen(ScreenPage.Pause);
            else if (screen == ScreenPage.Offers)
                SetScreen(ScreenPage.Project);
            else if (screen == ScreenPage.Report)
                SetScreen(ScreenPage.Impact);
            else if (screen == ScreenPage.AccessibilityList)
                CloseAccessibilityList();
            else if (screen == ScreenPage.AccessibilityCase)
                ReturnFromAccessibility();
            else if (screen == ScreenPage.AudioSettings)
                SetScreen(audioBack);
            else if (screen == ScreenPage.AccessibilityOptions)
                SetScreen(accessOptionsBack);
            else if (screen == ScreenPage.Weather)
                SetScreen(ScreenPage.Pause);
            else if (screen == ScreenPage.Assignment)
                SetScreen(assignmentBack);
            else if (screen == ScreenPage.Certificate)
                SetScreen(ScreenPage.Career);
            else if (screen == ScreenPage.Career)
                SetScreen(careerBack);
            else if (screen == ScreenPage.CitizenRequestDetails)
                SetScreen(ScreenPage.CitizenRequests);
            else if (screen is ScreenPage.Bank or ScreenPage.Visits or ScreenPage.CitizenRequests)
                SetScreen(ScreenPage.Phone);
            else if (screen != ScreenPage.Start)
                ClosePanel();
            return;
        }
        if (screen == ScreenPage.Playing && !mapView && Input.GetKeyDown(keys[AccessBindingIndex]))
        {
            OpenAccessibilityCase(ScreenPage.Playing);
            return;
        }
        if (screen == ScreenPage.Playing && !mapView && Input.GetKeyDown(KeyCode.F3))
        {
            CycleEmpathyMode();
            return;
        }
        if (screen == ScreenPage.Playing && Input.GetKeyDown(KeyCode.F4))
        {
            perfHudEnabled = !perfHudEnabled;
            SaveAccessibilityOptions();
            ApplyAccessibilityVisualTheme();
            ShowNotice(perfHudEnabled ? "Canlı FPS / Bellek performans ölçer açıldı (F4)." : "Performans ölçer kapatıldı.", 2.5f);
            return;
        }
        if (Input.GetKeyDown(KeyCode.P) && sessionActive && !procurement.State.Finance.Failed)
        {
            if (IsPhonePage(screen))
                ClosePanel();
            else if (screen == ScreenPage.Playing || screen == ScreenPage.Pause)
                OpenPhone();
            return;
        }
        if (screen != ScreenPage.Playing)
            return;
        if (Input.GetKeyDown(KeyCode.M))
            ToggleMap();
        else if (!mapView && Input.GetKeyDown(keys[4]))
            Interact();
    }

    private void LoadControls()
    {
        if (TryLoadPortableControls())
            return;
        bool hasUnityControls = false;
        for (int i = 0; i < keys.Length; i++)
        {
            hasUnityControls |= PlayerPrefs.HasKey("Control." + i);
            var fallback = i == AccessBindingIndex ? AvailableAccessKey(keys) : DefaultKeys[i];
            var candidate = (KeyCode)PlayerPrefs.GetInt("Control." + i, (int)fallback);
            keys[i] = Array.IndexOf(BindableKeys, candidate) >= 0 ? candidate : fallback;
        }
        if (keys.Distinct().Count() != keys.Length)
            Array.Copy(DefaultKeys, keys, keys.Length);
        touchEnabled = PlayerPrefs.GetInt("Control.Touch", Application.isMobilePlatform ? 1 : 0) != 0;
        if (!hasUnityControls && Environment.OSVersion.Platform == PlatformID.Win32NT)
            ImportGodotControls();
    }

    private void ImportGodotControls()
    {
        string roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        if (string.IsNullOrEmpty(roaming))
            return;
        string path = Path.Combine(roaming, "ErisilebilirMahalleGodot4", "controls.cfg");
        if (!File.Exists(path))
            return;

        try
        {
            var imported = (KeyCode[])DefaultKeys.Clone();
            bool inKeys = false;
            foreach (string line in File.ReadLines(path))
            {
                string entry = line.Trim();
                if (entry.StartsWith("[", StringComparison.Ordinal))
                    inKeys = entry.Equals("[keys]", StringComparison.Ordinal);
                int equals = entry.IndexOf('=');
                if (!inKeys || equals < 1)
                    continue;
                int index = Array.IndexOf(GodotControls, entry.Substring(0, equals).Trim());
                if (index < 0 || !int.TryParse(entry.Substring(equals + 1), out int code))
                    continue;
                var key = ConvertGodotKey(code);
                if (Array.IndexOf(BindableKeys, key) >= 0)
                    imported[index] = key;
            }
            imported[AccessBindingIndex] = AvailableAccessKey(imported);
            if (imported.Distinct().Count() == keys.Length)
                Array.Copy(imported, keys, keys.Length);
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            // The existing Unity control defaults remain usable when the old settings cannot be read.
        }
    }

    private static KeyCode AvailableAccessKey(KeyCode[] bindings) => BindableKeys.First(key =>
        key >= KeyCode.F2 && key <= KeyCode.F15 && !bindings.Take(AccessBindingIndex).Contains(key));

    private static KeyCode ConvertGodotKey(int code)
    {
        const int special = 1 << 22;
        if (code >= 'A' && code <= 'Z')
            return KeyCode.A + (code - 'A');
        if (code >= ' ' && code <= '~')
            return (KeyCode)code;
        if (code >= special + 28 && code <= special + 42)
            return KeyCode.F1 + (code - special - 28);
        if (code >= special + 134 && code <= special + 143)
            return KeyCode.Keypad0 + (code - special - 134);
        return (code - special) switch
        {
            2 => KeyCode.Tab,
            4 => KeyCode.Backspace,
            5 => KeyCode.Return,
            6 => KeyCode.KeypadEnter,
            7 => KeyCode.Insert,
            8 => KeyCode.Delete,
            13 => KeyCode.Home,
            14 => KeyCode.End,
            15 => KeyCode.LeftArrow,
            16 => KeyCode.UpArrow,
            17 => KeyCode.RightArrow,
            18 => KeyCode.DownArrow,
            19 => KeyCode.PageUp,
            20 => KeyCode.PageDown,
            129 => KeyCode.KeypadMultiply,
            130 => KeyCode.KeypadDivide,
            131 => KeyCode.KeypadMinus,
            132 => KeyCode.KeypadPeriod,
            133 => KeyCode.KeypadPlus,
            _ => KeyCode.None
        };
    }

    private void SaveControls()
    {
        if (portableSaveDirectory != null)
        {
            SavePortableControls();
            return;
        }
        for (int i = 0; i < keys.Length; i++)
            PlayerPrefs.SetInt("Control." + i, (int)keys[i]);
        PlayerPrefs.SetInt("Control.Touch", touchEnabled ? 1 : 0);
        PlayerPrefs.Save();
    }

    private Button PanelButton(string label, float left, float width, Action action, bool primary = false, float? y = null)
    {
        var button = MakeButton(paper, label, left, y ?? paper.sizeDelta.y - 63f, width, 46, action, primary);
        panelElements.Add((RectTransform)button.transform);
        return button;
    }

    private Text AddPanelLabel(string value, float x, float y, float width, float height, int size, Color color)
    {
        var text = Label(paper, value, x, y, width, height, size, color);
        panelElements.Add(text.rectTransform);
        return text;
    }

    private Button MakeButton(RectTransform parent, string value, float x, float y, float width, float height,
        Action action, bool primary = false, bool onDark = false)
    {
        Color color = primary ? ActiveAccent : ActiveShade;
        var rect = Panel(value, Box(value, parent, x, y, width, height, Vector2.up), color);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = rect.GetComponent<Image>();
        var states = button.colors;
        states.normalColor = Color.white;
        states.highlightedColor = new Color(1f, 1f, 1f, .83f);
        states.selectedColor = new Color(.76f, 1f, .92f);
        states.pressedColor = new Color(.67f, .84f, .78f);
        states.disabledColor = new Color(1f, 1f, 1f, .45f);
        button.colors = states;
        var navigation = button.navigation;
        navigation.mode = Navigation.Mode.Automatic;
        button.navigation = navigation;
        if (action != null)
            button.onClick.AddListener(() => action());
        int baseSize = (onDark ? 15 : 16) + (largeTextEnabled ? 2 : 0);
        var text = Label(rect, value, 4, 0, width - 8, height, baseSize,
            primary ? ActiveContrastInk : ActiveInk, true, TextAnchor.MiddleCenter);
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 12;
        text.resizeTextMaxSize = text.fontSize;
        return button;
    }

    private Text Label(RectTransform parent, string value, float x, float y, float width, float height, int size,
        Color color, bool bold = false, TextAnchor align = TextAnchor.MiddleLeft)
    {
        var rect = Box(value.Length > 0 ? value : "Metin", parent, x, y, width, height, Vector2.up);
        var label = rect.gameObject.AddComponent<Text>();
        label.font = font;
        label.fontSize = size;
        label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        label.color = color;
        label.alignment = align;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Truncate;
        label.supportRichText = true;
        label.raycastTarget = false;
        label.text = value;
        return label;
    }

    private static RectTransform Panel(string name, RectTransform rect, Color color)
    {
        rect.name = name;
        rect.gameObject.AddComponent<Image>().color = color;
        return rect;
    }

    private static Image Mark(RectTransform parent, string name, float x, float y, float width, float height, Color color)
    {
        var image = Box(name, parent, x, y, width, height, Vector2.up).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static RectTransform Box(string name, RectTransform parent, float x, float y, float width,
        float height, Vector2 anchor, Vector2? pivot = null)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = pivot ?? anchor;
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
        return rect;
    }

    private static RectTransform Stretch(string name, RectTransform parent)
    {
        var rect = Box(name, parent, 0, 0, 0, 0, Vector2.zero);
        rect.anchorMax = Vector2.one;
        return rect;
    }
}
