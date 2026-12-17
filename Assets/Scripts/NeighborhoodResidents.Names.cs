using static NeighborhoodWorld;

internal sealed partial class NeighborhoodResidents
{
    private static readonly string[] Women =
    {
        "Ece", "Gül", "Zeynep", "Fatma", "Mina", "Özlem", "İrem", "Şirin",
        "Yasemin", "Sema", "Büşra", "Havin", "Nehir", "Fidan", "Aysel", "Melek",
        "Aslı", "Nisa", "Gizem", "Esra", "Ceren", "Ceyda", "Didem", "İpek",
        "Bahar", "Eylül", "Nesrin", "Ayşe", "Ebru", "Dilan", "Tuğçe", "Defne",
        "Pelin", "Sibel", "Berfin", "Feyza", "Selma", "Ekin", "Aylin", "Nalan",
        "Hilal", "Meryem", "Öykü", "Duru", "Sevgi", "Gonca", "Seda", "Nur"
    };
    private static readonly string[] Men =
    {
        "Deniz", "Halil", "Ömer", "Rüzgâr", "İsmail", "Mehmet", "Fırat", "Yasin",
        "Serkan", "Berk", "Musa", "Baran", "Sinan", "Doruk", "Cem", "Faruk",
        "Taylan", "Kerem", "Ali", "Aras", "Osman", "Hasan", "Enes", "Hamza",
        "Yusuf", "Umut", "Celal", "Rıza", "Ahmet", "Kadir", "Mustafa", "Sarp",
        "Tarık", "Efe", "Murat", "Bora", "Burak", "Onur", "Orhan", "Cihan",
        "İbrahim", "Hakan", "Selçuk", "Azad", "Erdem", "Gökhan", "Anıl", "Yunus"
    };
    private static readonly string[] Surnames =
    {
        "Kaya", "Yılmaz", "Demir", "Çelik", "Şahin", "Kurt", "Yıldız", "Aydın", "Aksoy", "Koç",
        "Aslan", "Yalçın", "Özdemir", "Eren", "Arslan", "Tekin", "Çetin", "Bulut", "Taş", "Güneş",
        "Sönmez", "Güler", "Yıldırım", "Kılıç", "Ergin", "Keskin", "Acar", "Öztürk", "Alkan", "Çınar"
    };

    private int nextWoman, nextMan;

    private string ResidentName(string model, ResidentRole role, string label)
    {
        // A city always gets the same names, including after loading a save.
        int seed = CitySeed & int.MaxValue;
        string first;
        if (IsAccessibilityRole(role) && GeneratedLayout == null)
            first = label;
        else if (model.StartsWith("Woman", System.StringComparison.Ordinal))
            first = Women[(seed % Women.Length + nextWoman++) % Women.Length];
        else
            first = Men[(seed % Men.Length + nextMan++) % Men.Length];
        return first + " " + Surnames[(seed / 7 + people.Count * 7) % Surnames.Length];
    }

    internal void SetSpeaker(string name)
    {
        speaking = name == null ? null : people.Find(p => p.DisplayName == name);
    }

    internal string SpeakerCommunicationNote() => speaking?.Role switch
    {
        ResidentRole.WhiteCaneUser => "Beyaz baston kullanarak yürüyor.",
        ResidentRole.GuideDogUser => "Rehber köpeğiyle birlikte yürüyor.",
        ResidentRole.DeafCitizen => "İşitme cihazı kullanıyor; işaret dili ve yazılı notla iletişim kuruyor.",
        ResidentRole.SensorySensitive => "Gürültü önleyici kulaklık kullanıyor.",
        ResidentRole.ForearmCrutchUser => "Önkol koltuk değnekleriyle yürüyor.",
        _ => null
    };

    internal string TellConcern(string project)
    {
        var perspective = speaking?.Role switch
        {
            ResidentRole.MobilityAidUser => speaking.Mobility?.Mode == Drive.Walker
                ? CitizenPerspective.Walker
                : CitizenPerspective.Wheelchair,
            ResidentRole.WhiteCaneUser => CitizenPerspective.WhiteCane,
            ResidentRole.GuideDogUser => CitizenPerspective.GuideDog,
            ResidentRole.DeafCitizen => CitizenPerspective.Deaf,
            ResidentRole.SensorySensitive => CitizenPerspective.SensorySensitive,
            ResidentRole.ForearmCrutchUser => CitizenPerspective.Crutches,
            _ => CitizenPerspective.General
        };
        return CitizenStories.Describe(project, speaking?.DisplayName ?? "", perspective);
    }
}
