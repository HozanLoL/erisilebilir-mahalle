using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class MahalleGame
{
    private const int AccessListPageSize = 5;
    private string accessListQuery = "";
    private int accessListPage;
    private ScreenPage accessListBack;
    private Text weatherHud;
    private Text calendarHud;
    private Text weatherReadout;

    private void OpenAccessibilityList(ScreenPage back)
    {
        if (back != ScreenPage.AccessibilityList)
        {
            accessListBack = back;
            accessListQuery = "";
            accessListPage = 0;
        }
        SetScreen(ScreenPage.AccessibilityList);
    }

    private void DrawAccessibilityList()
    {
        titleText.text = "Oynanabilir görevler";
        var matches = AccessibilityCase.InPlayOrder.Where(item => item.Matches(accessListQuery)).ToArray();
        int pages = Mathf.Max(1, Mathf.CeilToInt(matches.Length / (float)AccessListPageSize));
        accessListPage = Mathf.Clamp(accessListPage, 0, pages - 1);
        var searchBox = Panel("Görev arama", Box("Görev arama", paper, 36, 104, 538, 40, Vector2.up), PanelShade);
        panelElements.Add(searchBox);
        var input = searchBox.gameObject.AddComponent<InputField>();
        var typed = Label(searchBox, "", 12, 0, 512, 40, 17, Ink);
        var placeholder = Label(searchBox, "Görev, çözüm veya numara ara", 12, 0, 512, 40, 17, Secondary);
        typed.supportRichText = false;
        input.textComponent = typed;
        input.placeholder = placeholder;
        input.targetGraphic = searchBox.GetComponent<Image>();
        input.customCaretColor = true;
        input.caretColor = Ink;
        input.selectionColor = new Color(.37f, .66f, .60f, .75f);
        input.characterLimit = 70;
        input.text = accessListQuery;
        var searchButton = MakeButton(paper, "Ara", 586, 104, 188, 40, () =>
        {
            accessListQuery = input.text.Trim();
            accessListPage = 0;
            RefreshPanel();
        }, true);
        panelElements.Add((RectTransform)searchButton.transform);

        AddPanelLabel(matches.Length == 0 ? "Aramana uyan kayıt bulunamadı." :
            $"{matches.Length} kayıt · Sayfa {accessListPage + 1} / {pages}", 36, 151, 738, 24, 15, Secondary);
        for (int index = 0; index < AccessListPageSize; index++)
        {
            int offset = accessListPage * AccessListPageSize + index;
            if (offset >= matches.Length)
                break;
            var mission = matches[offset];
            var row = MakeButton(paper, $"{mission.Number}   {mission.Title}", 36, 183 + index * 49, 738, 43,
                () => OpenAccessibilityCase(ScreenPage.AccessibilityList, mission));
            row.GetComponentInChildren<Text>().supportRichText = false;
            row.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleLeft;
            panelElements.Add((RectTransform)row.transform);
        }
        footerText.text = $"{AccessibilityCase.InPlayOrder.Length} oynanabilir görev · Birini açıp çözümünü dene.";
        PanelButton("Geri", 36, 145, CloseAccessibilityList);
        var previous = PanelButton("Önceki", 440, 159, () => { accessListPage--; RefreshPanel(); });
        var next = PanelButton("Sonraki", 612, 162, () => { accessListPage++; RefreshPanel(); });
        previous.interactable = accessListPage > 0;
        next.interactable = accessListPage + 1 < pages;
    }

    private static string Plain(string value) =>
        (value ?? "").Replace("<", "‹").Replace(">", "›");

    private void CloseAccessibilityList() => SetScreen(accessListBack);

    private void DrawWeather()
    {
        titleText.text = "Takvim ve hava";
        bodyText.text = $"<b>Mahalle takvimi</b>\nBir oyun günü gerçek zamanda {NeighborhoodCalendar.DayRealSeconds / 60} dakika sürer. " +
            $"Her mevsim {NeighborhoodCalendar.DaysPerSeason} oyun günü sürer. " +
            "Yaz daha kurak, sonbahar daha yağışlı, kış karlıdır. Gece sokak lambaları yanar ve sokaklar sakinleşir.\n\n" +
            "<b>Yağmur ve kış bakımı</b>\nDrenaj ile yağmur bahçesi suyu azaltır. Isıtmalı kaldırım ağı kışın kaldırımlardaki karı ve kayganlığı önler.";
        weatherReadout = AddPanelLabel("", 36, 338, 738, 75, 17, Mint);
        UpdateWeatherInterface();
        footerText.text = "Yağmur testinde Dere Caddesi’ndeki suyu ölçebilirsin.";
        PanelButton("Geri", 36, 137, () => SetScreen(ScreenPage.Pause));
        PanelButton("Havayı aç", 305, 185, () => { weather.ClearSkies(); ClosePanel(); });
        PanelButton("Sağanağı başlat", 530, 244, () => { weather.StartStorm(); ClosePanel(); }, true);
    }

    private void UpdateWeatherInterface()
    {
        if (weather == null)
            return;
        int water = Mathf.RoundToInt(weather.WaterDepth * 100);
        if (weatherHud != null)
        {
            string label = weather.RainIntensity > .08f || water > 0
                ? $"{weather.Conditions} · Dere Cd. {water} cm"
                : weather.Conditions == "Açık" ? "Hava açık" : weather.Conditions;
            if (weatherHud.text != label)
                weatherHud.text = label;
        }
        string date = NeighborhoodCalendar.Date(procurement.State.CityMinutes, screen == ScreenPage.Weather);
        if (calendarHud != null && screen == ScreenPage.Playing && calendarHud.text != date)
            calendarHud.text = date;
        if (screen != ScreenPage.Weather || weatherReadout == null)
            return;
        string details = $"{date} · {weather.Conditions}\n" +
            $"Dere Cd. {water} cm · Isıtmalı kaldırım ağı {(NeighborhoodWorld.SidewalkNetworkHeated ? "etkin" : "bekliyor")}";
        if (weatherReadout.text != details)
            weatherReadout.text = details;
    }
}
