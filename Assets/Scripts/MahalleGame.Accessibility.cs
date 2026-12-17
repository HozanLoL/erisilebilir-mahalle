using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class MahalleGame
{
    private static readonly Color BarrierColor = new Color32(255, 201, 121, 255);
    private AccessibilityCase accessCase;
    private ScreenPage accessBack;
    private bool accessWasPaused;
    private string accessMapProject;
    private bool tryAgain;
    private Text accessHudHint;
    private Text accessHudButton;

    private void CreateAccessibilityHud()
    {
        var card = Panel("Erişim görevleri", Box("Erişim görevleri", playRoot, 213, 24, 275, 83, Vector2.up), HudColor);
        card.GetComponent<Image>().raycastTarget = false;
        accessHudButton = MakeButton(card, "Erişim görevleri", 9, 7, 257, 39,
            () => OpenAccessibilityCase(ScreenPage.Playing), true, true).GetComponentInChildren<Text>();
        accessHudHint = Label(card, "Mahalledeki bir engeli kaldır", 12, 46, 251, 29, 13, Ink);
        accessHudHint.resizeTextForBestFit = true;
        accessHudHint.resizeTextMinSize = 11;
        accessHudHint.resizeTextMaxSize = 13;
    }

    private void UpdateAccessibilityHud()
    {
        accessHudButton.text = touchEnabled ? "Erişim görevleri" : $"{keys[AccessBindingIndex]}   Erişim görevleri";
        string guide = accessMapProject;
        accessHudHint.text = guide != null && !procurement.State.Improvements.Contains(guide)
            ? "Haritada işaretli · " + procurement.PlaceName(guide)
            : procurement.State.SolvedWorkbookMissions.Count == 0
                ? "İlk görev · Elif hastaneye giremiyor"
                : $"{procurement.State.SolvedWorkbookMissions.Count} / {AccessibilityCase.InPlayOrder.Length} görev çözüldü";
    }

    private void OpenAccessibilityCase(ScreenPage back, AccessibilityCase mission = null)
    {
        accessBack = back;
        accessCase = mission ?? AccessibilityCase.InPlayOrder.FirstOrDefault(item =>
            !procurement.State.SolvedWorkbookMissions.Contains(item.Id));
        tryAgain = false;
        SetScreen(ScreenPage.AccessibilityCase);
    }

    private static bool IsAccessScreen(ScreenPage page) => page is ScreenPage.AccessibilityCase or ScreenPage.AccessibilityList;

    private void ReturnFromAccessibility() => SetScreen(accessBack);

    private void DrawAccessibilityCase()
    {
        int total = AccessibilityCase.InPlayOrder.Length;
        int solvedCount = procurement.State.SolvedWorkbookMissions.Count;
        if (accessCase == null)
        {
            titleText.text = "Erişim görevleri";
            bodyText.text = $"{total} görevin hepsini çözdün! İstersen görev listesinden birini yeniden açabilirsin.";
            PanelButton("Geri", 36, 142, ReturnFromAccessibility);
            PanelButton("Tüm görevler", 544, 230, () => OpenAccessibilityList(accessBack), true);
            return;
        }

        var story = accessCase;
        bool solved = procurement.State.SolvedWorkbookMissions.Contains(accessCase.Id);
        titleText.text = story.Title;
        var tag = AddPanelLabel("ENGELLİ VATANDAŞLARIN KARŞILAŞTIĞI ENGEL",
            36, 102, 738, 30, 16, BarrierColor);
        tag.fontStyle = FontStyle.Bold;
        var issue = AddPanelLabel(Plain(story.Problem), 36, 140, 738, 80, 24, Ink);
        issue.resizeTextForBestFit = true;
        issue.resizeTextMinSize = 16;
        issue.resizeTextMaxSize = 24;

        string playerName = accessCase.Groups.Contains("Tekerlekli sandalye")
            ? "♿  " + story.Person : story.Person;
        DrawAccessStep(36, 228, 190, "KİM?", playerName, PanelShade, Ink);
        DrawAccessStep(248, 228, 300, solved ? "ENGEL KALDIRILDI" : "NE ENGELLİYOR?",
            solved ? story.Solution : story.Barrier, solved ? Mint : BarrierColor, ContrastInk);
        DrawAccessStep(570, 228, 204, "NEREYE / NEYE?", story.Place, PanelShade, Ink);
        AddPanelLabel("›", 230, 240, 16, 54, 26, Ink);
        AddPanelLabel("›", 551, 240, 16, 54, 26, Ink);

        if (solved)
        {
            var outcome = AddPanelLabel(Plain(story.Outcome), 36, 317, 738, 65, 24, Mint);
            outcome.fontStyle = FontStyle.Bold;
            outcome.resizeTextForBestFit = true;
            outcome.resizeTextMinSize = 16;
            outcome.resizeTextMaxSize = 24;
        }
        else
        {
            string details = Plain(accessCase.Groups);
            var who = AddPanelLabel(details, 36, 306, 738, 44, 15, Secondary);
            who.resizeTextForBestFit = true;
            who.resizeTextMinSize = 12;
            who.resizeTextMaxSize = 15;
            var question = AddPanelLabel(tryAgain ? "Engel hâlâ orada. Kullandığı yolu açacak çözümü seç." : "Engeli kaldırmak için ne yaparsın?",
                36, 355, 738, 38, 22, tryAgain ? BarrierColor : Ink);
            question.fontStyle = FontStyle.Bold;
            bool solutionFirst = accessCase.Number % 2 == 1;
            AccessChoice(solutionFirst ? story.Solution : story.OtherChoice, 398, solutionFirst);
            AccessChoice(solutionFirst ? story.OtherChoice : story.Solution, 454, !solutionFirst);
        }

        footerText.text = $"Görev {accessCase.Number}  ·  {solvedCount} / {total} çözüldü";
        string project = accessCase.FieldProject;
        if (project != null && Procurement.IsProjectAvailable(procurement.State, project))
            PanelButton(accessCase.HasFieldProject ? "Haritada göster" : "İlgili yeri göster", 188, 183, () => GuideToAccessProject(project));
        if (solved)
        {
            if (accessBack != ScreenPage.AccessibilityList)
                PanelButton("Tüm görevler", 386, 146, () => OpenAccessibilityList(accessBack));
            PanelButton("Sonraki görev", 544, 230, () => OpenAccessibilityCase(accessBack), true);
        }
        else if (accessBack != ScreenPage.AccessibilityList)
        {
            PanelButton("Tüm görevler", 544, 230, () => OpenAccessibilityList(accessBack));
        }
        PanelButton("Geri", 36, 142, ReturnFromAccessibility);
    }

    private void DrawAccessStep(float x, float y, float width, string header, string text, Color fill, Color foreground)
    {
        var step = Panel(header, Box(header, paper, x, y, width, 74, Vector2.up), fill);
        step.GetComponent<Image>().raycastTarget = false;
        panelElements.Add(step);
        Label(step, header, 12, 5, width - 24, 21, 13, foreground, true);
        var value = Label(step, Plain(text), 12, 25, width - 24, 45, 19, foreground, true);
        value.resizeTextForBestFit = true;
        value.resizeTextMinSize = 13;
        value.resizeTextMaxSize = 19;
    }

    private void AccessChoice(string label, float y, bool removesBarrier)
    {
        var button = MakeButton(paper, Plain(label), 36, y, 738, 49, () => ChooseAccessibilityAnswer(removesBarrier));
        var caption = button.GetComponentInChildren<Text>();
        caption.supportRichText = false;
        caption.resizeTextMinSize = 13;
        caption.resizeTextMaxSize = 22;
        caption.fontSize = 22;
        panelElements.Add((RectTransform)button.transform);
    }

    private void ChooseAccessibilityAnswer(bool removesBarrier)
    {
        tryAgain = !removesBarrier;
        if (removesBarrier && procurement.State.SolvedWorkbookMissions.Add(accessCase.Id))
            SaveProgress();
        RefreshPanel();
    }

    private void GuideToAccessProject(string id)
    {
        accessMapProject = id;
        RefreshCitizenRequestMarker();
        ShowCityMap();
    }
}
