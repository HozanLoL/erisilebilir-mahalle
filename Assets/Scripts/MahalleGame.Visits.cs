using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed partial class MahalleGame
{
    private const float GuideRange = 8.5f;
    private RectTransform tourHud;
    private Text tourHudTitle;
    private Text tourHudDetail;
    private Text mapTourText;
    private float visitorArrivalAt;
    private string assignmentError;
    private ScreenPage assignmentBack;

    private MunicipalTour CurrentTour => MunicipalTour.For(procurement.State);

    private void CreateTourHud()
    {
        tourHud = Panel("Aktif şehir ziyareti", Box("Aktif şehir ziyareti", playRoot, -24, 145, 292, 60, Vector2.one), HudColor);
        tourHud.GetComponent<Image>().raycastTarget = false;
        Mark(tourHud, "Ziyaret şeridi", 0, 0, 3, 60, new Color32(255, 195, 104, 255));
        tourHudTitle = Label(tourHud, "", 13, 4, 264, 25, 15, Ink, true);
        tourHudDetail = Label(tourHud, "", 13, 28, 264, 25, 13, Secondary);
        tourHud.gameObject.SetActive(false);
    }

    private void DrawVisits(RectTransform display)
    {
        var visit = procurement.State.Visit;
        Label(display, "Aramalar", 22, 29, 385, 54, 27, Ink, true);
        Label(display, procurement.State.CityName, 22, 82, 390, 30, 15, Secondary);
        if (!visit.InProgress && !visit.Approved)
        {
            string intro = visit.Phase == VisitPhase.Review
                ? $"Son turda {visit.ApprovedStops} / {CurrentTour.Stops.Length} yer beğenildi. İyileştirmeleri tamamlayıp yeniden arayabilirsin."
                : "Bir bakanlık temsilcisini davet et. Birlikte üç noktayı gezin ve en az iki noktada bitmiş bir işi göster.";
            Label(display, intro, 22, 120, 390, 75, 15, Ink, false, TextAnchor.UpperLeft);
            for (int i = 0; i < MunicipalTour.Contacts.Length; i++)
            {
                int contact = i;
                var person = MunicipalTour.Contacts[i];
                var route = MunicipalTour.For(procurement.State, contact, MunicipalVisit.CurrentRouteRevision);
                var card = Panel(person.Name, Box(person.Name, display, 22, 206 + 120 * i, 390, 104, Vector2.up), PanelShade);
                card.GetComponent<Image>().raycastTarget = false;
                Label(card, person.Name, 14, 10, 250, 28, 18, Ink, true);
                Label(card, person.Role, 14, 40, 253, 22, 13, Secondary);
                Label(card, route.MeetingName, 14, 68, 257, 24, 13, Ink);
                MakeButton(card, "Ara", 282, 28, 93, 46, () => CallVisitor(contact), true);
            }
        }
        else
        {
            var person = MunicipalTour.Contacts[visit.Contact];
            var card = Panel(person.Name, Box(person.Name, display, 22, 126, 390, 284, Vector2.up), PanelShade);
            card.GetComponent<Image>().raycastTarget = false;
            Label(card, person.Name, 15, 11, 360, 30, 21, Ink, true);
            Label(card, person.Role, 15, 42, 360, 28, 14, Secondary);
            if (visit.InProgress)
            {
                Label(card, visit.Phase == VisitPhase.Meeting ? "Daveti kabul etti" : $"Şehir turu · {visit.Stop + 1} / {CurrentTour.Stops.Length}",
                    15, 82, 360, 28, 17, Mint, true);
                string details = visit.Phase == VisitPhase.Meeting
                    ? $"“Buluşma yerimiz {CurrentTour.MeetingName}.”\n\nHaritadaki sarı işarete git ve ziyaretçiyle buluş."
                    : $"Sıradaki durak {CurrentTour.Stops[visit.Stop].Name}. Birlikte vardığınızda burayı tanıt.";
                if (visit.Phase == VisitPhase.Walking)
                {
                    string jobs = string.Join(" veya ", System.Array.ConvertAll(CurrentTour.Stops[visit.Stop].Projects,
                        id => Procurement.Projects[id].ShortName));
                    details += $"\n\nGösterilebilecek işler · {jobs}";
                }
                Label(card, details, 15, 119, 357, 121, 16, Ink, false, TextAnchor.UpperLeft);
                MakeButton(display, "Ziyareti iptal et", 22, 459, 187, 43, CancelVisit);
                MakeButton(display, "Haritada göster", 222, 459, 190, 43, ShowCityMap, true);
            }
            else
            {
                Label(card, "Olumlu değerlendirme", 15, 82, 360, 29, 17, Mint, true);
                string details = procurement.CanAcceptAssignment
                    ? $"{visit.ApprovedStops} / {CurrentTour.Stops.Length} nokta beğenildi. Tüm saha işleri tamamlandı. Yeni belediyeden atama teklifi geldi."
                    : $"{visit.ApprovedStops} / {CurrentTour.Stops.Length} nokta beğenildi. Atama için şehirde kalan " +
                      $"{procurement.RequiredCityJobs - procurement.CompletedCityJobs} saha işini tamamla.";
                Label(card, details, 15, 119, 357, 115, 16, Ink, false, TextAnchor.UpperLeft);
                if (procurement.CanAcceptAssignment)
                    MakeButton(display, "Atama teklifini aç", 22, 459, 390, 43, OpenAssignment, true);
                else
                    MakeButton(display, "Belediyecilik", 22, 459, 390, 43, OpenCareer, true);
            }
        }
        MakeButton(display, "Uygulamalara dön", 22, 552, 185, 48, () => SetScreen(ScreenPage.Phone));
        MakeButton(display, "Telefonu kapat", 220, 552, 192, 48, ClosePanel);
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(display.GetComponentInChildren<Button>().gameObject);
    }

    private void CallVisitor(int contact)
    {
        if (!sessionActive || procurement.State.Visit.InProgress || procurement.State.Visit.Approved)
            return;

        ResetVisitRuntime();
        procurement.State.Visit = new MunicipalVisit
        {
            Contact = contact, Phase = VisitPhase.Meeting, RouteRevision = MunicipalVisit.CurrentRouteRevision
        };
        visitorArrivalAt = Time.time + 3.5f;
        SaveProgress();
        RefreshPanel();
    }

    private void CancelVisit()
    {
        ResetVisitRuntime();
        procurement.State.Visit = new MunicipalVisit();
        SaveProgress();
        RefreshPanel();
    }

    private void ResetVisitRuntime()
    {
        visitorArrivalAt = 0f;
        var crowd = NeighborhoodWorld.ResidentCrowd;
        if (crowd != null)
            crowd.RemoveVisitor();
    }

    private void AdvanceVisit()
    {
        var visit = procurement.State.Visit;
        var crowd = NeighborhoodWorld.ResidentCrowd;
        if (!visit.InProgress || crowd == null || Time.time < visitorArrivalAt)
            return;

        var tour = CurrentTour;
        var stop = tour.Stops[visit.Phase == VisitPhase.Walking ? visit.Stop : 0];
        var route = visit.Phase == VisitPhase.Walking ? stop.Walk : null;
        if (!crowd.HasVisitor)
        {
            crowd.ReceiveVisitor(visit.Contact, route == null ? tour.Meeting : route[visit.Waypoint]);
            if (visitorArrivalAt > 0f)
            {
                ShowNotice($"{MunicipalTour.Contacts[visit.Contact].Name} buluşma noktasına geldi.");
                visitorArrivalAt = 0f;
            }
        }

        Vector3 feet = player.transform.position;
        Vector2? next = null;
        if (route != null && screen == ScreenPage.Playing && !mapView &&
            GroundDistance(feet, crowd.VisitorPosition) <= GuideRange)
        {
            if (visit.Waypoint + 1 < route.Length && GroundDistance(crowd.VisitorPosition, route[visit.Waypoint + 1]) < .27f)
                visit.Waypoint++;
            if (visit.Waypoint + 1 < route.Length)
                next = route[visit.Waypoint + 1];
        }
        string focus = System.Array.Find(stop.Projects, procurement.State.Improvements.Contains) ?? stop.Projects[0];
        crowd.GuideVisitor(next, feet, NeighborhoodWorld.GetProjectPoint(focus), route != null && next == null &&
            GroundDistance(crowd.VisitorPosition, stop.Point) < 1.12f);
    }

    private bool TryVisitPrompt(out string place, out string action)
    {
        place = action = null;
        var visit = procurement.State.Visit;
        var crowd = NeighborhoodWorld.ResidentCrowd;
        if (!visit.InProgress || crowd == null || !crowd.HasVisitor)
            return false;

        if (visit.Phase == VisitPhase.Meeting)
        {
            if (GroundDistance(player.transform.position, crowd.VisitorPosition) > 2.5f)
                return false;
            place = MunicipalTour.Contacts[visit.Contact].Name;
            action = "Turu başlat";
            return true;
        }

        var stop = CurrentTour.Stops[visit.Stop];
        if (GroundDistance(player.transform.position, stop.Point) > 3.15f ||
            GroundDistance(crowd.VisitorPosition, stop.Point) > 1.12f)
            return false;
        place = stop.Name;
        action = "Burayı tanıt";
        return true;
    }

    private bool InteractVisit()
    {
        if (!TryVisitPrompt(out _, out _))
            return false;
        var state = procurement.State;
        var visit = state.Visit;
        if (visit.Phase == VisitPhase.Meeting)
        {
            visit.Phase = VisitPhase.Walking;
            ShowNotice($"{MunicipalTour.Contacts[visit.Contact].Name} seni takip ediyor. İlk durağa birlikte gidin.", 6f);
        }
        else
        {
            var stop = CurrentTour.Stops[visit.Stop];
            bool liked = System.Array.Exists(stop.Projects, state.Improvements.Contains);
            if (liked)
                visit.ApprovedStops++;
            visit.Stop++;
            visit.Waypoint = 0;
            if (visit.Stop == CurrentTour.Stops.Length)
            {
                visit.Phase = VisitPhase.Review;
                ResetVisitRuntime();
                SetScreen(ScreenPage.Visits);
            }
            else
            {
                ShowNotice(liked ? $"{stop.Name} beğenildi. Sıradaki durağa geç." :
                    $"{stop.Name} için tamamlanmış bir iş görülmedi. Sıradaki durağa geç.", 6f);
            }
        }
        SaveProgress();
        UpdateVisitDisplay();
        return true;
    }

    private void UpdateVisitDisplay()
    {
        var visit = procurement.State.Visit;
        tourHud.gameObject.SetActive(visit.InProgress && screen == ScreenPage.Playing && !mapView);
        if (!visit.InProgress)
        {
            miniMap.SetDestination(null);
            fullMap.SetDestination(null);
            mapTourText.color = Secondary;
            mapTourText.text = "▲  Konum ve bakış yönü";
            return;
        }

        bool meeting = visit.Phase == VisitPhase.Meeting;
        var crowd = NeighborhoodWorld.ResidentCrowd;
        Vector3 feet = player.transform.position;
        Vector2 landmark = meeting ? CurrentTour.Meeting : CurrentTour.Stops[visit.Stop].Point;
        string name = meeting ? CurrentTour.MeetingName : CurrentTour.Stops[visit.Stop].Name;
        Vector2 pin = landmark;
        if (!meeting && crowd.HasVisitor && GroundDistance(feet, crowd.VisitorPosition) > GuideRange)
        {
            pin = new Vector2(crowd.VisitorPosition.x, crowd.VisitorPosition.z);
            name = "Ziyaretçiye dön";
        }
        var target = new Vector3(pin.x, 0f, pin.y);
        miniMap.SetDestination(target);
        fullMap.SetDestination(target);
        mapTourText.color = new Color32(255, 195, 104, 255);
        mapTourText.text = "◆  " + name;
        tourHudTitle.text = name;
        int distance = Mathf.CeilToInt(GroundDistance(feet, pin));
        tourHudDetail.text = meeting ? $"Buluşma · {distance} m · M Harita" :
            $"Durak {visit.Stop + 1} / {CurrentTour.Stops.Length} · {distance} m · M Harita";
    }

    private static float GroundDistance(Vector3 feet, Vector2 point) => Vector2.Distance(new Vector2(feet.x, feet.z), point);
    private static float GroundDistance(Vector3 feet, Vector3 point) => GroundDistance(feet, new Vector2(point.x, point.z));

    private void OpenAssignment()
    {
        if (!procurement.CanAcceptAssignment)
            return;
        assignmentError = null;
        assignmentBack = screen;
        SetScreen(ScreenPage.Assignment);
    }

    private void DrawAssignment()
    {
        var state = procurement.State;
        var bounds = GeneratedMunicipality.BoundsFor(state.NextCitySeed, GeneratedMunicipality.CurrentRevision);
        titleText.text = "Yeni belediye görevi";
        bodyText.text = $"<b>{state.NextCityName}</b>\n" +
            $"{bounds.width:0} × {bounds.height:0} metre · Yeni mahalleler, sokaklar ve saha işleri\n\n" +
            $"{MunicipalTour.Contacts[state.Visit.Contact].Name} turu onayladı. Yeni görevde saha kayıtların sıfırdan başlar. " +
            "Başarı belgelerinle birlikte bütçen ve kredi durumun yeni göreve taşınır.";
        footerText.text = assignmentError ?? "Görevin yeni şehrin Hizmet Meydanı’nda başlar.";
        PanelButton("Daha sonra", 36, 192, () => SetScreen(assignmentBack));
        PanelButton("Atamayı kabul et", 526, 248, AcceptAssignment, true);
    }

    private void AcceptAssignment()
    {
        if (!sessionActive || !procurement.CanAcceptAssignment)
            return;

        var previous = procurement;
        previous.AwardCertificate();
        procurement = previous.NextMunicipality();
        string failure = null;
        try
        {
            BeginPlaying(procurement.State.Generated.Spawn);
            if (!SaveProgress())
                failure = "Atama kaydedilemedi. Tekrar dene.";
        }
        catch (System.InvalidOperationException error)
        {
            Debug.LogException(error);
            failure = "Yeni şehir yüklenemedi. Atama teklifi açık.";
        }
        if (failure == null)
        {
            ShowNotice($"{procurement.State.CityName} · Görevin Hizmet Meydanı’nda başladı.", 7f);
            return;
        }

        procurement = previous;
        float[] position = previous.State.Position;
        BeginPlaying(new Vector3(position[0], position[1], position[2]));
        assignmentError = failure;
        SetScreen(ScreenPage.Assignment);
    }
}
