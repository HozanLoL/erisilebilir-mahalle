using UnityEngine;
using UnityEngine.UI;

public sealed partial class MahalleGame
{
    private const int CertificatesPerPage = 4;
    private ScreenPage careerBack;
    private int certificatePage;
    private MunicipalCertificate selectedCertificate;

    private void OpenCareer()
    {
        careerBack = screen;
        certificatePage = 0;
        SetScreen(ScreenPage.Career);
    }

    private void DrawCareer()
    {
        var state = procurement.State;
        titleText.text = "Belediyecilik";
        bodyText.text = $"<b>{state.CityName}</b>   ·   {procurement.CompletedCityJobs} / {procurement.RequiredCityJobs} tamamlanan saha işi\n" +
            (state.Visit.Approved ? "Ziyaret değerlendirmesi olumlu." : "Atama için ziyaretçiyi ara ve olumlu değerlendirme al.");
        AddPanelLabel("Başarı belgeleri", 36, 189, 738, 32, 18, Mint);
        int count = state.Certificates.Count;
        if (count == 0)
            AddPanelLabel("Bir şehrin tüm saha işlerini tamamladığında başarı belgesi burada görünür.", 36, 235, 738, 60, 16, Secondary);
        else
        {
            int end = count - certificatePage * CertificatesPerPage;
            for (int row = 0; row < CertificatesPerPage && row < end; row++)
            {
                var certificate = state.Certificates[end - row - 1];
                CertificateButton($"{certificate.Name}    ·    {certificate.Jobs} saha işi", 36, 226 + row * 48, 738, 41, () =>
                {
                    selectedCertificate = certificate;
                    SetScreen(ScreenPage.Certificate);
                });
            }
            if (count > CertificatesPerPage)
            {
                CertificateButton("Daha yeni", 36, 424, 136, 33, () => { certificatePage--; RefreshPanel(); }).interactable = certificatePage > 0;
                CertificateButton("Daha eski", 638, 424, 136, 33, () => { certificatePage++; RefreshPanel(); }).interactable = end > CertificatesPerPage;
            }
        }
        footerText.text = $"{count} başarı belgesi";
        PanelButton("Geri", 36, 160, () => SetScreen(careerBack));
        PanelButton(procurement.CanAcceptAssignment ? "Atama teklifini aç" : "Aramalar", 528, 246,
            procurement.CanAcceptAssignment ? OpenAssignment : () => SetScreen(ScreenPage.Visits), true);
    }

    private Button CertificateButton(string label, float x, float y, float width, float height, System.Action action)
    {
        var button = MakeButton(paper, label, x, y, width, height, action);
        panelElements.Add((RectTransform)button.transform);
        return button;
    }

    private void DrawCertificate()
    {
        var certificate = selectedCertificate;
        titleText.text = "Belediye başarı belgesi";
        var details = Panel("Başarı belgesi", Box("Belge", paper, 36, 108, 738, 300, Vector2.up), PanelShade);
        details.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
        panelElements.Add(details);
        Mark(details, "Belge üst çizgisi", 26, 23, 686, 2, Mint);
        Label(details, "BELEDİYE HİZMETLERİ", 46, 39, 646, 34, 15, Secondary, true, TextAnchor.MiddleCenter);
        Label(details, certificate.Name, 46, 82, 646, 52, 29, Ink, true, TextAnchor.MiddleCenter);
        Label(details, $"{certificate.Jobs} saha işinin tamamlanması dolayısıyla verilmiştir.",
            46, 142, 646, 44, 18, Ink, false, TextAnchor.MiddleCenter);
        Label(details, $"{NeighborhoodCalendar.Date(certificate.FinishedAt, detailed: true)}",
            46, 198, 646, 33, 15, Secondary, false, TextAnchor.MiddleCenter);
        Mark(details, "Belge alt çizgisi", 26, 264, 686, 2, Mint);
        footerText.text = $"Belediye görevi {certificate.Term}";
        PanelButton("Belgelere dön", 36, 204, () => SetScreen(ScreenPage.Career), true);
    }
}
