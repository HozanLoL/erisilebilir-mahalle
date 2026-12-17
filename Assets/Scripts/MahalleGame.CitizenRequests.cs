using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed partial class MahalleGame
{
    private const int RequestsPerPage = 4;
    private static readonly Color RequestAmber = new Color32(239, 199, 132, 255);
    private readonly RequestRow[] requestRows = new RequestRow[RequestsPerPage];
    private Text requestAppReadout, requestListNote, requestPageReadout, requestDetailStatus, requestDetailNote;
    private Button openRequestsTab, resolvedRequestsTab, previousRequests, nextRequests;
    private CitizenRequest selectedCitizenRequest;
    private bool showResolvedRequests;
    private int requestPage;

    private sealed class RequestRow
    {
        internal Button Button;
        internal Text Subject, Place, Status;
        internal Image Unread;
        internal CitizenRequest Request;
    }

    private void OpenCitizenRequests()
    {
        showResolvedRequests = false;
        requestPage = 0;
        SetScreen(ScreenPage.CitizenRequests);
    }

    private void ClearCitizenRequestViews()
    {
        requestAppReadout = requestListNote = requestPageReadout = requestDetailStatus = requestDetailNote = null;
        openRequestsTab = resolvedRequestsTab = previousRequests = nextRequests = null;
        System.Array.Clear(requestRows, 0, requestRows.Length);
    }

    private void DrawCitizenRequests(RectTransform display)
    {
        Label(display, "Belediye Talepleri", 22, 27, 390, 53, 27, Ink, true);
        Label(display, $"Erişilebilirlik öncelikli · {procurement.State.CityName}", 22, 80, 390, 28, 14, Mint);
        openRequestsTab = MakeButton(display, "Açık", 22, 118, 190, 36, () => SwitchRequestTab(false));
        resolvedRequestsTab = MakeButton(display, "Çözülen", 222, 118, 190, 36, () => SwitchRequestTab(true));
        requestListNote = Label(display, "", 26, 189, 374, 90, 17, Secondary, false, TextAnchor.UpperLeft);

        for (int index = 0; index < requestRows.Length; index++)
        {
            var row = new RequestRow();
            row.Button = MakeButton(display, "", 22, 169 + index * 77, 390, 68, () => ReadCitizenRequest(row.Request));
            var card = (RectTransform)row.Button.transform;
            row.Unread = Mark(card, "Okunmamış talep", 12, 16, 6, 6, Mint);
            row.Subject = Label(card, "", 26, 5, 230, 28, 15, Ink, true);
            row.Subject.resizeTextForBestFit = true;
            row.Subject.resizeTextMinSize = 12;
            row.Subject.resizeTextMaxSize = 15;
            row.Place = Label(card, "", 26, 34, 350, 25, 13, Secondary);
            row.Place.resizeTextForBestFit = true;
            row.Place.resizeTextMinSize = 11;
            row.Place.resizeTextMaxSize = 13;
            row.Status = Label(card, "", 256, 6, 120, 26, 12, RequestAmber, true, TextAnchor.MiddleRight);
            requestRows[index] = row;
        }

        previousRequests = MakeButton(display, "Önceki", 22, 486, 100, 35, () => ChangeRequestPage(-1));
        requestPageReadout = Label(display, "", 128, 486, 178, 35, 13, Secondary, false, TextAnchor.MiddleCenter);
        nextRequests = MakeButton(display, "Sonraki", 312, 486, 100, 35, () => ChangeRequestPage(1));
        var back = MakeButton(display, "Uygulamalara dön", 22, 552, 185, 48, () => SetScreen(ScreenPage.Phone));
        MakeButton(display, "Telefonu kapat", 220, 552, 192, 48, ClosePanel);
        UpdateCitizenRequestViews();
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(requestRows[0].Request == null ? back.gameObject : requestRows[0].Button.gameObject);
    }

    private void SwitchRequestTab(bool resolved)
    {
        showResolvedRequests = resolved;
        requestPage = 0;
        UpdateCitizenRequestViews();
    }

    private void ChangeRequestPage(int direction)
    {
        requestPage += direction;
        UpdateCitizenRequestViews();
    }

    private void ReadCitizenRequest(CitizenRequest request)
    {
        if (request == null)
            return;
        selectedCitizenRequest = request;
        accessMapProject = null;
        var inbox = procurement.State.CitizenRequests;
        if (!request.Read || inbox.TrackedProjectId != request.ProjectId)
        {
            request.Read = true;
            inbox.TrackedProjectId = request.ProjectId;
            SaveProgress();
        }
        SetScreen(ScreenPage.CitizenRequestDetails);
    }

    private void ClearTrackedCitizenRequest()
    {
        if (accessMapProject != null)
        {
            accessMapProject = null;
            RefreshCitizenRequestMarker();
            return;
        }
        procurement.State.CitizenRequests.TrackedProjectId = null;
        RefreshCitizenRequestMarker();
        SaveProgress();
    }

    private void DrawCitizenRequestDetails(RectTransform display)
    {
        var request = selectedCitizenRequest;
        var message = CitizenMessage.For(request.ProjectId);
        bool accessibility = Procurement.IsAccessibilityRequest(request.ProjectId);
        Label(display, accessibility ? "Erişilebilirlik talebi" : "Belediye talebi",
            22, 31, 390, 30, 17, accessibility ? Mint : Secondary, true);
        Label(display, message.Subject, 22, 66, 390, 69, 24, Ink, true, TextAnchor.UpperLeft);
        Label(display, message.Author, 22, 138, 202, 26, 15, Ink, true);
        Label(display, NeighborhoodCalendar.Date(request.ReceivedAt), 224, 138, 188, 26, 13, Secondary, false, TextAnchor.MiddleRight);

        var location = Panel("Bildirilen yer", Box("Bildirilen yer", display, 22, 179, 390, 64, Vector2.up), PanelShade);
        Vector3 point = NeighborhoodWorld.GetProjectPoint(request.ProjectId);
        string district = GeneratedMunicipality.DistrictNames[GeneratedMunicipality.District(new Vector2(point.x, point.z))];
        Label(location, procurement.PlaceName(request.ProjectId), 13, 7, 363, 26, 16, Ink, true);
        Label(location, $"{procurement.State.CityName} · {district}", 13, 33, 363, 23, 13, Secondary);

        Label(display, message.Body, 22, 261, 390, 124, 18, Ink, false, TextAnchor.UpperLeft);
        Mark(display, "Talep durumu ayıracı", 22, 393, 390, 1, PanelShade);
        requestDetailStatus = Label(display, "", 22, 410, 390, 28, 17, Mint, true);
        requestDetailNote = Label(display, "", 22, 441, 390, 58, 15, Secondary, false, TextAnchor.UpperLeft);

        var map = MakeButton(display, "Haritada göster", 22, 503, 390, 41, ShowCityMap, true);
        MakeButton(display, "Taleplere dön", 22, 552, 185, 48, () => SetScreen(ScreenPage.CitizenRequests));
        MakeButton(display, "Telefonu kapat", 220, 552, 192, 48, ClosePanel);
        UpdateCitizenRequestViews();
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(map.gameObject);
    }

    private void UpdateCitizenRequestViews()
    {
        if (requestAppReadout == null && requestDetailStatus == null && openRequestsTab == null)
            return;

        var inbox = procurement.State.CitizenRequests;
        if (requestAppReadout != null)
        {
            int unreadAccess = inbox.Entries.Count(entry => !entry.Read && Procurement.IsAccessibilityRequest(entry.ProjectId));
            int unread = inbox.Unread;
            requestAppReadout.text = unreadAccess > 0 ? $"{unreadAccess} yeni erişilebilirlik talebi" :
                unread > 0 ? $"{unread} okunmamış talep" : "Erişilebilirlik öncelikli";
            requestAppReadout.color = unreadAccess > 0 ? Mint : Secondary;
        }

        if (requestDetailStatus != null)
        {
            var status = procurement.RequestStatus(selectedCitizenRequest.ProjectId);
            requestDetailStatus.text = RequestStatusLabel(status);
            requestDetailStatus.color = RequestStatusColor(status);
            requestDetailNote.text = status switch
            {
                CitizenRequestStatus.Inspected => "Saha incelemesi kaydedildi. Sıradaki adım işi ihaleye çıkarmak.",
                CitizenRequestStatus.Tender => "İhale ilanı açık. Teklifler hazırlanıyor.",
                CitizenRequestStatus.OffersReady => "Yüklenici teklifleri hazır. Sahadaki proje ekranından değerlendirebilirsin.",
                CitizenRequestStatus.Construction => "Ekip sahada çalışıyor. İş teslim edilince talep Çözülen bölümüne geçer.",
                CitizenRequestStatus.Resolved => Procurement.Projects[selectedCitizenRequest.ProjectId].Effect,
                _ => "Bildirilen yere git. Yaklaştığında incelemek için etkileşim tuşunu kullan."
            };
        }

        if (openRequestsTab == null)
            return;
        var entries = inbox.Entries;
        var resolved = procurement.State.Improvements;
        int resolvedCount = entries.Count(entry => resolved.Contains(entry.ProjectId));
        SetRequestTab(openRequestsTab, $"Açık · {entries.Count - resolvedCount}", !showResolvedRequests);
        SetRequestTab(resolvedRequestsTab, $"Çözülen · {resolvedCount}", showResolvedRequests);

        var visible = entries.Where(entry => resolved.Contains(entry.ProjectId) == showResolvedRequests)
            .OrderByDescending(entry => Procurement.IsAccessibilityRequest(entry.ProjectId)).ToArray();
        int pages = Mathf.Max(1, (visible.Length + RequestsPerPage - 1) / RequestsPerPage);
        requestPage = Mathf.Clamp(requestPage, 0, pages - 1);
        for (int index = 0; index < requestRows.Length; index++)
        {
            int entryIndex = requestPage * RequestsPerPage + index;
            var row = requestRows[index];
            row.Request = entryIndex < visible.Length ? visible[entryIndex] : null;
            row.Button.gameObject.SetActive(row.Request != null);
            if (row.Request == null)
                continue;

            string project = row.Request.ProjectId;
            var message = CitizenMessage.For(project);
            var status = procurement.RequestStatus(project);
            row.Button.name = message.Subject;
            row.Subject.text = message.Subject;
            bool accessibility = Procurement.IsAccessibilityRequest(project);
            row.Place.text = $"{(accessibility ? "Erişilebilirlik" : message.Author)} · {procurement.PlaceName(project)}";
            row.Place.color = accessibility ? Mint : Secondary;
            row.Status.text = RequestStatusLabel(status);
            row.Status.color = RequestStatusColor(status);
            row.Unread.gameObject.SetActive(!row.Request.Read);
        }

        requestListNote.text = visible.Length > 0 ? "" : showResolvedRequests ? "Henüz çözülen talep yok." : "Şu anda açık talep yok.";
        previousRequests.gameObject.SetActive(pages > 1);
        nextRequests.gameObject.SetActive(pages > 1);
        requestPageReadout.text = pages > 1 ? $"{requestPage + 1} / {pages}" : "";
        previousRequests.interactable = requestPage > 0;
        nextRequests.interactable = requestPage + 1 < pages;
    }

    private static void SetRequestTab(Button button, string caption, bool selected)
    {
        button.GetComponent<Image>().color = selected ? Mint : PanelShade;
        var label = button.GetComponentInChildren<Text>();
        label.text = caption;
        label.color = selected ? ContrastInk : Ink;
    }

    private static string RequestStatusLabel(CitizenRequestStatus status) => status switch
    {
        CitizenRequestStatus.Inspected => "İncelendi",
        CitizenRequestStatus.Tender => "İhalede",
        CitizenRequestStatus.OffersReady => "Teklifler hazır",
        CitizenRequestStatus.Construction => "Ekip çalışıyor",
        CitizenRequestStatus.Resolved => "Çözüldü",
        _ => "İnceleme bekliyor"
    };

    private static Color RequestStatusColor(CitizenRequestStatus status) => status switch
    {
        CitizenRequestStatus.Resolved => Mint,
        CitizenRequestStatus.Received or CitizenRequestStatus.Construction => RequestAmber,
        _ => Secondary
    };
}
