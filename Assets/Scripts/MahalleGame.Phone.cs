using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed partial class MahalleGame
{
    private RectTransform phonePanel;
    private Text phoneBalance;
    private Text phoneSchedule;
    private Text phoneDebt;
    private Button nextInstallment;
    private Button repayBalance;

    private static bool IsPhonePage(ScreenPage page) => page is ScreenPage.Phone or ScreenPage.Bank or ScreenPage.Visits or
        ScreenPage.CitizenRequests or ScreenPage.CitizenRequestDetails;

    private void OpenPhone()
    {
        if (!sessionActive || procurement.State.Finance.Failed)
            return;
        mapView = false;
        SetScreen(ScreenPage.Phone);
    }

    private void ClearPhonePanel()
    {
        if (phonePanel != null)
        {
            phonePanel.gameObject.SetActive(false);
            Destroy(phonePanel.gameObject);
        }
        phonePanel = null;
        phoneBalance = phoneSchedule = phoneDebt = null;
        nextInstallment = repayBalance = null;
        ClearCitizenRequestViews();
    }

    private void DrawPhone()
    {
        bool bank = screen == ScreenPage.Bank;
        phonePanel = Panel("Telefon kasası", Box("Telefon", modal, 0, 0, 452, 646,
            new Vector2(.5f, .5f), new Vector2(.5f, .5f)), new Color32(12, 20, 24, 255));
        var display = Panel("Telefon ekranı", Box("Ekran", phonePanel, 9, 9, 434, 628, Vector2.up), Paper);
        Mark(display, "Ahize", 184, 12, 66, 5, PanelShade);
        if (screen == ScreenPage.Visits)
        {
            DrawVisits(display);
            return;
        }
        if (screen == ScreenPage.CitizenRequests)
        {
            DrawCitizenRequests(display);
            return;
        }
        if (screen == ScreenPage.CitizenRequestDetails)
        {
            DrawCitizenRequestDetails(display);
            return;
        }
        Label(display, bank ? "Belediye Bankası" : "Belediye telefonu", 22, 29, 385, 54, 27, Ink, true);
        var summary = Panel("Belediye hesabı", Box("Belediye hesabı", display, 22, 92, 390, 130, Vector2.up), PanelShade);
        Label(summary, "Kullanılabilir bütçe", 15, 10, 358, 25, 14, Secondary);
        phoneBalance = Label(summary, "", 15, 35, 358, 41, 29, Mint, true);
        phoneSchedule = Label(summary, "", 15, 84, 358, 28, 14, Ink);

        if (!bank)
        {
            MakeButton(display, "Belediye Talepleri", 22, 252, 190, 62, OpenCitizenRequests, true);
            requestAppReadout = Label(display, "", 22, 320, 190, 36, 13, Secondary);
            MakeButton(display, "Bankacılık", 222, 252, 190, 62, () => SetScreen(ScreenPage.Bank));
            Label(display, "Kredi, taksit ve vergi", 222, 320, 190, 36, 13, Secondary);
            var visit = procurement.State.Visit;
            MakeButton(display, "Aramalar", 22, 382, 190, 62, () => SetScreen(ScreenPage.Visits));
            string active = visit.InProgress ? "Aktif ziyaret var" : procurement.CanAcceptAssignment
                ? "Atama teklifi hazır" : "Ziyaretçi ve şehir turu";
            Label(display, active, 22, 450, 190, 36, 13, visit.InProgress || procurement.CanAcceptAssignment ? Mint : Secondary);
            MakeButton(display, "Belediyecilik ve belgeler", 222, 382, 190, 62, OpenCareer);
            Label(display, $"{procurement.State.Certificates.Count} başarı belgesi", 222, 450, 190, 36, 13, Secondary);
            UpdateCitizenRequestViews();
        }
        else if (procurement.State.Finance.Debt > 0)
        {
            phoneDebt = Label(display, "", 22, 243, 390, 115, 17, Ink, false, TextAnchor.UpperLeft);
            nextInstallment = MakeButton(display, "Bir taksit öde", 22, 377, 390, 48, () => RepayFromPhone(false), true);
            repayBalance = MakeButton(display, "Borcun tamamını öde", 22, 436, 390, 48, () => RepayFromPhone(true));
        }
        else
        {
            Label(display, "Kredi seçenekleri", 22, 238, 390, 28, 15, Secondary, true);
            AddLoanOffer(display, Procurement.SmallLoan, false, 275);
            AddLoanOffer(display, Procurement.LargeLoan, true, 378);
        }

        if (bank)
            MakeButton(display, "Uygulamalara dön", 22, 552, 185, 48, () => SetScreen(ScreenPage.Phone));
        MakeButton(display, "Telefonu kapat", bank ? 220 : 22, 552, bank ? 192 : 390, 48, ClosePanel);
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(display.GetComponentInChildren<Button>().gameObject);
        UpdatePhone();
    }

    private void AddLoanOffer(RectTransform display, Procurement.LoanOffer loan, bool larger, int y)
    {
        var card = Panel("Kredi seçeneği", Box("Kredi", display, 22, y, 390, 92, Vector2.up), PanelShade);
        Label(card, $"{loan.Principal} birim kredi", 13, 10, 234, 26, 17, Ink, true);
        Label(card, $"{loan.InstallmentCount} × {loan.Installment} · toplam {loan.Total}", 13, 41, 240, 25, 14, Secondary);
        MakeButton(card, "Krediyi al", 265, 22, 110, 46, () =>
        {
            if (procurement.TakeLoan(larger))
                RecordBankAction();
        }, true);
    }

    private void RepayFromPhone(bool full)
    {
        if (procurement.RepayLoan(full))
            RecordBankAction();
    }

    private void RecordBankAction()
    {
        SaveProgress();
        UpdateHud();
        RefreshPanel();
    }

    private void UpdatePhone()
    {
        if (phoneBalance == null)
            return;
        var state = procurement.State;
        var finance = state.Finance;
        phoneBalance.text = $"{state.Budget} birim";
        phoneSchedule.text = procurement.HasDeliveredService
            ? $"Vergi +{Procurement.TaxRevenue} birim · {Mathf.CeilToInt(finance.TaxSeconds)} sn sonra"
            : "Vergi geliri ilk uygulama bitince başlar.";
        if (phoneDebt != null)
        {
            string deadline = finance.Overdue ? "Gecikme süresi" : "Sonraki otomatik ödeme";
            phoneDebt.text = $"<b>Kalan borç {finance.Debt} birim</b>\n" +
                $"Taksit {finance.Installment} birim\n{deadline} · {Mathf.CeilToInt(finance.PaymentSeconds)} sn";
            phoneDebt.color = finance.Overdue ? new Color32(255, 176, 136, 255) : Ink;
            nextInstallment.interactable = state.Budget >= finance.Installment;
            repayBalance.interactable = state.Budget >= finance.Debt;
        }
    }

    private bool AdvanceFinance(float delta)
    {
        FinanceEvent events = procurement.AdvanceFinances(delta);
        if ((events & FinanceEvent.Failed) != 0)
        {
            EndInBankruptcy();
            return false;
        }

        if (events != FinanceEvent.None)
        {
            SaveProgress();
            UpdateHud();
            if ((events & FinanceEvent.PaidOff) != 0)
            {
                ShowNotice("Belediye kredi borcunu kapattı.");
                if (screen == ScreenPage.Bank)
                    RefreshPanel();
            }
            else if ((events & FinanceEvent.Overdue) != 0)
                ShowNotice($"Taksit gecikti. Ödeme için {Procurement.GracePeriod:0} saniye kaldı.");
            else if ((events & FinanceEvent.Payment) != 0)
                ShowNotice("Kredi taksiti belediye hesabından ödendi.");
            else
                ShowNotice($"Mahalle vergisi bütçeye eklendi · +{Procurement.TaxRevenue} birim");
            if (screen == ScreenPage.Offers || screen == ScreenPage.Report)
                RefreshPanel();
        }
        UpdatePhone();
        return true;
    }

    private void EndInBankruptcy()
    {
        StandFromBench();
        SaveProgress();
        ResetVisitRuntime();
        NeighborhoodWorld.ExitTransit(player);
        sessionActive = false;
        mapView = false;
        SetScreen(ScreenPage.Bankruptcy);
        RefreshCursorCapture();
        PositionCamera(true);
    }

    private bool TryTransit()
    {
        bool aboard = NeighborhoodWorld.IsOnTransit(player);
        if (!NeighborhoodWorld.TryTransitInteraction(player))
            return aboard;

        if (!aboard)
        {
            lookYaw = NeighborhoodWorld.TransitFacingYaw;
            lookPitch = 0f;
            ApplyLookDelta(Vector2.zero);
        }
        planarVelocity = Vector3.zero;
        verticalSpeed = 0f;
        walkBlend = 0f;
        PositionCamera(true);
        UpdatePlayInterface();
        return true;
    }

    private void DrawBankruptcy()
    {
        var state = procurement.State;
        titleText.text = "Oyun sona erdi";
        bodyText.text = $"<b>Belediye kredi taksidini ödeyemedi.</b>\n\n" +
            $"Kalan borç {state.Finance.Debt} birim · Bütçe {state.Budget} birim\n" +
            $"Tamamlanan proje {state.Improvements.Count} / {procurement.AvailableProjectCount}";
        PanelButton("Ana menü", 36, 171, ReturnToStart);
        PanelButton("Yeni oyun", 552, 222, () => SetScreen(ScreenPage.ConfirmNew), true);
    }
}
