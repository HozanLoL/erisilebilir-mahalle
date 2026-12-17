using System;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class MahalleGame
{
    public enum EmpathyExperienceMode
    {
        Normal,
        Wheelchair,
        LowVision,
        DeafVisual
    }

    private const float WheelchairEyeHeight = 1.15f;
    private const float WheelchairStepOffset = 0.035f;
    private const float NormalStepOffset = 0.18f;
    private const float WheelchairSpeedCap = 2.45f;

    private const string PrefLargeText = "Access.LargeText";
    private const string PrefHighContrast = "Access.HighContrast";
    private const string PrefSimpleHints = "Access.SimpleHints";
    private const string PrefVisualCaptions = "Access.VisualCaptions";
    private const string PrefPerfHud = "Access.PerfHud";

    private EmpathyExperienceMode empathyMode = EmpathyExperienceMode.Normal;
    private bool largeTextEnabled;
    private bool highContrastEnabled;
    private bool simpleHintsEnabled = true;
    private bool visualCaptionsEnabled;
    private bool perfHudEnabled;
    private ScreenPage accessOptionsBack;

    private RawImage lowVisionOverlay;
    private Texture2D lowVisionTexture;
    private RectTransform empathyHudBadge;
    private Text empathyHudText;
    private RectTransform captionHudRoot;
    private Text captionHudText;
    private RectTransform simpleHintRoot;
    private Text simpleHintText;
    private RectTransform perfHudRoot;
    private Text perfHudText;
    private float perfAccum;
    private int perfFrames;
    private float perfSampleTimer;
    private float lastVisualCaptionCheck;

    private static readonly Color HighContrastPaper = new Color32(8, 12, 16, 255);
    private static readonly Color HighContrastHud = new Color32(6, 10, 14, 250);
    private static readonly Color HighContrastAccent = new Color32(255, 216, 77, 255);
    private static readonly Color HighContrastShade = new Color32(28, 36, 44, 255);
    private static readonly Color HighContrastText = Color.white;
    private static readonly Color HighContrastSecondary = new Color32(240, 232, 180, 255);
    private static readonly Color HighContrastOnAccent = new Color32(8, 10, 12, 255);

    private Color ActivePaper => highContrastEnabled ? HighContrastPaper : Paper;
    private Color ActiveHud => highContrastEnabled ? HighContrastHud : HudColor;
    private Color ActiveAccent => highContrastEnabled ? HighContrastAccent : Mint;
    private Color ActiveShade => highContrastEnabled ? HighContrastShade : PanelShade;
    private Color ActiveInk => highContrastEnabled ? HighContrastText : Ink;
    private Color ActiveSecondary => highContrastEnabled ? HighContrastSecondary : Secondary;
    private Color ActiveContrastInk => highContrastEnabled ? HighContrastOnAccent : ContrastInk;

    private void LoadAccessibilityOptions()
    {
        largeTextEnabled = PlayerPrefs.GetInt(PrefLargeText, 0) != 0;
        highContrastEnabled = PlayerPrefs.GetInt(PrefHighContrast, 0) != 0;
        simpleHintsEnabled = PlayerPrefs.GetInt(PrefSimpleHints, 1) != 0;
        visualCaptionsEnabled = PlayerPrefs.GetInt(PrefVisualCaptions, 0) != 0;
        perfHudEnabled = PlayerPrefs.GetInt(PrefPerfHud, 0) != 0;
    }

    private void SaveAccessibilityOptions()
    {
        PlayerPrefs.SetInt(PrefLargeText, largeTextEnabled ? 1 : 0);
        PlayerPrefs.SetInt(PrefHighContrast, highContrastEnabled ? 1 : 0);
        PlayerPrefs.SetInt(PrefSimpleHints, simpleHintsEnabled ? 1 : 0);
        PlayerPrefs.SetInt(PrefVisualCaptions, visualCaptionsEnabled ? 1 : 0);
        PlayerPrefs.SetInt(PrefPerfHud, perfHudEnabled ? 1 : 0);
        PlayerPrefs.Save();
    }

    private void CreateEmpathyAndAccessibilityOverlays()
    {
        // Low-vision peripheral vignette & mild contrast veil (placed behind HUD so menus remain readable).
        var veilObj = Box("Az görme simülasyonu", playRoot, 0, 0, 0, 0, Vector2.zero);
        veilObj.anchorMax = Vector2.one;
        veilObj.SetAsFirstSibling();
        lowVisionOverlay = veilObj.gameObject.AddComponent<RawImage>();
        lowVisionTexture = BuildLowVisionTexture();
        lowVisionOverlay.texture = lowVisionTexture;
        lowVisionOverlay.raycastTarget = false;
        lowVisionOverlay.gameObject.SetActive(false);

        // Active empathy mode pill at top center
        empathyHudBadge = Panel("Empati modu göstergesi", Box("Empati modu göstergesi", playRoot, 0, 24, 340, 38,
            new Vector2(.5f, 1f), new Vector2(.5f, 1f)), ActiveHud);
        empathyHudBadge.GetComponent<Image>().raycastTarget = false;
        Mark(empathyHudBadge, "Empati şeridi", 0, 0, 4, 38, ActiveAccent);
        empathyHudText = Label(empathyHudBadge, "", 12, 0, 320, 38, 13, ActiveInk, true, TextAnchor.MiddleCenter);
        empathyHudText.resizeTextForBestFit = true;
        empathyHudText.resizeTextMinSize = 11;
        empathyHudText.resizeTextMaxSize = 14;
        empathyHudBadge.gameObject.SetActive(false);

        // Visual sound captions bar (for DeafVisual mode or VisualCaptions setting)
        captionHudRoot = Panel("Görsel ses uyarısı", Box("Görsel ses uyarısı", playRoot, 0, -78, 520, 36,
            new Vector2(.5f, 0f), new Vector2(.5f, 0f)), ActiveHud);
        captionHudRoot.GetComponent<Image>().raycastTarget = false;
        Mark(captionHudRoot, "Ses uyarı şeridi", 0, 0, 4, 36, ActiveAccent);
        captionHudText = Label(captionHudRoot, "", 14, 0, 496, 36, 14, ActiveInk, true, TextAnchor.MiddleCenter);
        captionHudText.resizeTextForBestFit = true;
        captionHudText.resizeTextMinSize = 11;
        captionHudText.resizeTextMaxSize = 15;
        captionHudRoot.gameObject.SetActive(false);

        // Child-friendly simple hint strip under top-left budget/access cards
        simpleHintRoot = Panel("Çocuk rehber ipucu", Box("Çocuk rehber ipucu", playRoot, 24, 114, 464, 34, Vector2.up), ActiveHud);
        simpleHintRoot.GetComponent<Image>().raycastTarget = false;
        Mark(simpleHintRoot, "İpucu şeridi", 0, 0, 3, 34, ActiveAccent);
        simpleHintText = Label(simpleHintRoot, "", 12, 0, 444, 34, 13, ActiveSecondary, false, TextAnchor.MiddleLeft);
        simpleHintText.resizeTextForBestFit = true;
        simpleHintText.resizeTextMinSize = 11;
        simpleHintText.resizeTextMaxSize = 14;

        // Live FPS & memory performance HUD (toggle with F4 or Accessibility menu)
        perfHudRoot = Panel("Performans ölçer", Box("Performans ölçer", playRoot, 24, -24, 248, 34,
            Vector2.zero, Vector2.zero), ActiveHud);
        perfHudRoot.GetComponent<Image>().raycastTarget = false;
        perfHudText = Label(perfHudRoot, "FPS: --  ·  RAM: -- MB", 10, 0, 228, 34, 12, ActiveAccent, true, TextAnchor.MiddleLeft);
        perfHudRoot.gameObject.SetActive(perfHudEnabled);

        ApplyAccessibilityVisualTheme();
        ApplyEmpathyMode(EmpathyExperienceMode.Normal, silent: true);
    }

    private static Texture2D BuildLowVisionTexture()
    {
        const int size = 256;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false)
        {
            name = "Az görme vinyeti",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        var pixels = new Color32[size * size];
        float half = (size - 1) * .5f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float nx = (x - half) / half;
            float ny = (y - half) / half;
            float r = Mathf.Sqrt(nx * nx + ny * ny);
            // Keep center clear (~28% radius), softly haze mid-ring, strongly darken periphery.
            float innerHaze = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.16f, 0.52f, r)) * 0.34f;
            float tunnel = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.42f, 0.96f, r)) * 0.62f;
            byte alpha = (byte)Mathf.Clamp(Mathf.RoundToInt((innerHaze + tunnel) * 255f), 0, 246);
            pixels[y * size + x] = new Color32(18, 22, 26, alpha);
        }
        tex.SetPixels32(pixels);
        tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
        return tex;
    }

    private void CycleEmpathyMode()
    {
        var next = (EmpathyExperienceMode)(((int)empathyMode + 1) % 4);
        ApplyEmpathyMode(next, silent: false);
    }

    private void ApplyEmpathyMode(EmpathyExperienceMode mode, bool silent)
    {
        empathyMode = mode;
        if (player != null)
        {
            player.stepOffset = mode == EmpathyExperienceMode.Wheelchair ? WheelchairStepOffset : NormalStepOffset;
            player.slopeLimit = mode == EmpathyExperienceMode.Wheelchair ? 18f : 38f;
        }

        AudioListener.volume = mode == EmpathyExperienceMode.DeafVisual ? 0f : masterVolume;

        if (lowVisionOverlay != null)
            lowVisionOverlay.gameObject.SetActive(mode == EmpathyExperienceMode.LowVision);

        if (empathyHudBadge != null)
        {
            bool active = mode != EmpathyExperienceMode.Normal;
            empathyHudBadge.gameObject.SetActive(active);
            if (active)
                empathyHudText.text = $"{EmpathyModeLabel(mode)}   ·   F3 ile değiştir";
        }

        if (!silent)
        {
            string msg = mode switch
            {
                EmpathyExperienceMode.Wheelchair => "Empati modu: Tekerlekli sandalye (1,15 m göz hizası · yüksek bordür engeli etkin).",
                EmpathyExperienceMode.LowVision => "Empati modu: Az görme (dar görüş alanı · yüksek kontrast ve sarı kılavuz izleri önem kazanır).",
                EmpathyExperienceMode.DeafVisual => "Empati modu: İşitme engelli deneyimi (ses kapatıldı · görsel ses uyarı şeridi etkin).",
                _ => "Standart belediye görevlisi görünümüne dönüldü."
            };
            ShowNotice(msg, 4.5f);
        }
    }

    public static string EmpathyModeLabel(EmpathyExperienceMode mode) => mode switch
    {
        EmpathyExperienceMode.Wheelchair => "♿ Tekerlekli Sandalye Bakışı",
        EmpathyExperienceMode.LowVision => "👁 Az Görme Deneyimi",
        EmpathyExperienceMode.DeafVisual => "🔇 İşitme Engelli · Görsel Uyarı",
        _ => "Standart Görünüm"
    };

    private float CurrentEyeHeight => empathyMode == EmpathyExperienceMode.Wheelchair ? WheelchairEyeHeight : EyeHeight;
    private float CurrentMoveSpeedMultiplier => empathyMode == EmpathyExperienceMode.Wheelchair ? (WheelchairSpeedCap / WalkSpeed) : 1f;
    private float CurrentBobMultiplier => empathyMode == EmpathyExperienceMode.Wheelchair ? 0.2f : 1f;

    private void ApplyAccessibilityVisualTheme()
    {
        if (paper != null)
            paper.GetComponent<Image>().color = ActivePaper;
        if (titleText != null)
        {
            titleText.color = ActiveInk;
            titleText.resizeTextMaxSize = largeTextEnabled ? 40 : 37;
        }
        if (bodyText != null)
        {
            bodyText.color = ActiveInk;
            bodyText.fontSize = largeTextEnabled ? 22 : 19;
        }
        if (footerText != null)
        {
            footerText.color = ActiveSecondary;
            footerText.fontSize = largeTextEnabled ? 18 : 16;
        }
        if (noticeRoot != null)
            noticeRoot.GetComponent<Image>().color = ActiveHud;
        if (noticeText != null)
        {
            noticeText.color = ActiveInk;
            noticeText.fontSize = largeTextEnabled ? 18 : 15;
        }
        if (interactionPrompt != null)
            interactionPrompt.GetComponent<Image>().color = ActiveHud;
        if (promptText != null)
        {
            promptText.color = ActiveInk;
            promptText.fontSize = largeTextEnabled ? 17 : 14;
        }
        if (empathyHudBadge != null)
            empathyHudBadge.GetComponent<Image>().color = ActiveHud;
        if (captionHudRoot != null)
            captionHudRoot.GetComponent<Image>().color = ActiveHud;
        if (simpleHintRoot != null)
        {
            simpleHintRoot.GetComponent<Image>().color = ActiveHud;
            simpleHintRoot.gameObject.SetActive(simpleHintsEnabled);
        }
        if (perfHudRoot != null)
        {
            perfHudRoot.GetComponent<Image>().color = ActiveHud;
            perfHudRoot.gameObject.SetActive(perfHudEnabled);
        }
    }

    private void UpdateEmpathyAndAccessibilityHud(float unscaledDelta)
    {
        // Performance HUD sampling (F4)
        if (perfHudRoot != null && perfHudRoot.gameObject.activeSelf)
        {
            perfAccum += unscaledDelta;
            perfFrames++;
            perfSampleTimer += unscaledDelta;
            if (perfSampleTimer >= 0.4f && perfAccum > 0f)
            {
                float fps = perfFrames / perfAccum;
                long mb = GC.GetTotalMemory(false) / (1024L * 1024L);
                string tag = empathyMode == EmpathyExperienceMode.Normal ? "Normal" : empathyMode.ToString();
                perfHudText.text = $"FPS: {fps:0}  ·  Bel: {mb} MB  ·  {tag}";
                perfAccum = 0f;
                perfFrames = 0;
                perfSampleTimer = 0f;
            }
        }

        if (screen != ScreenPage.Playing)
            return;

        // Simple child-friendly guidance strip
        if (simpleHintRoot != null)
        {
            bool showHint = simpleHintsEnabled && !mapView;
            simpleHintRoot.gameObject.SetActive(showHint);
            if (showHint)
            {
                simpleHintText.text = empathyMode switch
                {
                    EmpathyExperienceMode.Wheelchair => "İpucu: Yüksek kaldırım kenarları yerine kenar rampalarından ve düz yollardan ilerle (F3: mod değiştir).",
                    EmpathyExperienceMode.LowVision => "İpucu: Sarı kılavuz çizgilerini ve yaya geçidi boyalarını izleyerek yolunu bul (F3: mod değiştir).",
                    EmpathyExperienceMode.DeafVisual => "İpucu: Sesler kapalı; alt şeritteki görsel ses uyarılarını ve ışıklı panoları takip et (F3: mod değiştir).",
                    _ => procurement.State.Inspections.Count == 0
                        ? "İpucu: M ile haritaya bak, P ile talepleri aç, sorunun yanına gidip E ile incele (F3: Empati modu)."
                        : procurement.State.Improvements.Count == 0
                            ? "İpucu: İncelediğin projeyi E ile açıp ihaleye çıkar; tamamlanınca standart kartını incele."
                            : $"İpucu: {procurement.State.Improvements.Count} çalışma tamamlandı · F3 ile Empati modunu, F2 ile görevleri aç."
                };
            }
        }

        // Visual sound captions (always active in DeafVisual mode OR when VisualCaptions setting is enabled)
        if (captionHudRoot != null)
        {
            bool captionsOn = (empathyMode == EmpathyExperienceMode.DeafVisual || visualCaptionsEnabled) && !mapView;
            if (!captionsOn)
            {
                captionHudRoot.gameObject.SetActive(false);
                return;
            }
            if (Time.unscaledTime - lastVisualCaptionCheck >= 0.25f)
            {
                lastVisualCaptionCheck = Time.unscaledTime;
                string cue = BuildVisualSoundCaption();
                captionHudRoot.gameObject.SetActive(!string.IsNullOrEmpty(cue));
                if (!string.IsNullOrEmpty(cue))
                    captionHudText.text = cue;
            }
        }
    }

    private string BuildVisualSoundCaption()
    {
        if (weather != null && weather.RainIntensity >= 0.45f)
            return "[Görsel Ses] Şiddetli yağmur ve rüzgâr sesi";
        if (procurement.State.Contracts.Count > 0)
            return "[Görsel Ses] Mahallede aktif şantiye çalışması sürüyor";
        if (player != null)
        {
            Vector3 pos = player.transform.position;
            if (procurement.State.Improvements.Contains("signal"))
            {
                Vector3 sig = NeighborhoodWorld.GetProjectPoint("signal");
                if (Vector3.Distance(pos, sig) < 11f)
                    return "[Görsel Ses] Sesli yaya sinyali: Geçiş sinyali etkin";
            }
            if (NeighborhoodWorld.IsOnTransit(player))
                return "[Görsel Ses] D4 belediye otobüsü motor ve kapı sinyali";
            foreach (var stop in NeighborhoodWorld.TransitStopsForMap)
            {
                if (Vector3.Distance(pos, stop.Position) < 8.5f)
                    return $"[Görsel Ses] {stop.Name} · D4 sefer duyurusu ve yaklaşan trafik";
            }
        }
        return empathyMode == EmpathyExperienceMode.DeafVisual
            ? "[Görsel Ses] Ortam sakin · Yakın çevrede acil sesli uyarı yok"
            : null;
    }

    private void OpenAccessibilityOptions()
    {
        accessOptionsBack = screen;
        SetScreen(ScreenPage.AccessibilityOptions);
    }

    private void DrawAccessibilityOptions()
    {
        titleText.text = "Erişilebilirlik & Empati Modu";
        AddPanelLabel("1. Empati Deneyimi (Oyun içinde F3 ile de değiştirilebilir)", 36, 100, 738, 28, 16, ActiveAccent);

        string[] modeNames = { "Standart", "Tekerlekli Sandalye", "Az Görme", "İşitme Engelli" };
        for (int i = 0; i < 4; i++)
        {
            var targetMode = (EmpathyExperienceMode)i;
            bool selected = empathyMode == targetMode;
            var btn = MakeButton(paper, modeNames[i], 36 + i * 188, 134, 178, 44, () =>
            {
                ApplyEmpathyMode(targetMode, silent: true);
                RefreshPanel();
            }, selected);
            panelElements.Add((RectTransform)btn.transform);
        }

        string modeDesc = empathyMode switch
        {
            EmpathyExperienceMode.Wheelchair => "Göz hizası 1,15 m’ye iner; yüksek bordürlere tırmanma kapanır. Rampaların sürekliliğini bizzat deneyimlersin.",
            EmpathyExperienceMode.LowVision => "Çevresel görüş daralır ve bulanıklaşır; sarı hissedilebilir yüzeylerin ve yüksek kontrastın önemi görünür olur.",
            EmpathyExperienceMode.DeafVisual => "Oyun sesi kapatılır ve alt şeritte canlı görsel ses uyarıları (sinyal, durak, şantiye, yağmur) açılır.",
            _ => "Standart belediye görevlisi görünümü. Empati modlarından birini seçerek mahalleyi farklı gözlerden deneyimle."
        };
        AddPanelLabel(modeDesc, 36, 184, 738, 52, largeTextEnabled ? 16 : 14, ActiveSecondary);

        AddPanelLabel("2. Oyuncu Erişilebilirlik Seçenekleri (Bu cihazda saklanır)", 36, 246, 738, 28, 16, ActiveAccent);

        AddToggleRow("Büyük yazı modu (daha okunaklı metin)", largeTextEnabled, 280, () =>
        {
            largeTextEnabled = !largeTextEnabled;
            SaveAccessibilityOptions();
            ApplyAccessibilityVisualTheme();
            RefreshPanel();
        });
        AddToggleRow("Yüksek kontrast arayüz (WCAG AAA sarı-siyah)", highContrastEnabled, 330, () =>
        {
            highContrastEnabled = !highContrastEnabled;
            SaveAccessibilityOptions();
            ApplyAccessibilityVisualTheme();
            RefreshPanel();
        });
        AddToggleRow("Sade rehber ipucu şeridi (çocuk dostu yönlendirme)", simpleHintsEnabled, 380, () =>
        {
            simpleHintsEnabled = !simpleHintsEnabled;
            SaveAccessibilityOptions();
            ApplyAccessibilityVisualTheme();
            RefreshPanel();
        });
        AddToggleRow("Canlı görsel ses altyazısı & performans ölçer (F4)", visualCaptionsEnabled || perfHudEnabled, 430, () =>
        {
            bool next = !(visualCaptionsEnabled && perfHudEnabled);
            visualCaptionsEnabled = next;
            perfHudEnabled = next;
            SaveAccessibilityOptions();
            ApplyAccessibilityVisualTheme();
            RefreshPanel();
        });

        footerText.text = "Kısayollar: F3 Empati Modu · F4 FPS/Bellek Ölçer · F2 Erişim Görevleri";
        PanelButton("Geri", 36, 160, () => SetScreen(accessOptionsBack));
        PanelButton("Mahalleye dön", 544, 230, ClosePanel, true);

        void AddToggleRow(string label, bool value, float y, Action onToggle)
        {
            AddPanelLabel(label, 38, y, 540, 40, largeTextEnabled ? 17 : 15, ActiveInk);
            var toggle = MakeButton(paper, value ? "Açık" : "Kapalı", 594, y, 180, 40, onToggle, value);
            panelElements.Add((RectTransform)toggle.transform);
        }
    }

    private string FormatStandardSummary(string projectId)
    {
        var std = AccessibilityStandards.ForProject(projectId);
        return $"<b>{std.Code}</b>\n{std.Rule}";
    }
}
