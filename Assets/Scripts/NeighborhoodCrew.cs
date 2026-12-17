using UnityEngine;
using static NeighborhoodWorld;

public sealed partial class NeighborhoodCrew : MonoBehaviour
{
    private enum Work { Survey, Inspection, Installation, Excavation }

    private Worker first;
    private Worker second;
    private float elapsed;
    private static Material orange, rubber, metal, wood, clipboard;

    internal static void BuildSurvey(Transform parent)
    {
        PrepareMaterials();
        var crew = parent.gameObject.AddComponent<NeighborhoodCrew>();
        var tripod = Group("Ölçüm tripodu", parent, new Vector3(.81f, 0f, -.27f));

        var nivo = RuntimeCustomMeshLoader.InstantiateEmh("Nivo", "Ölçüm tripodu modeli", tripod);
        if (nivo == null)
        {
            for (int i = 0; i < 3; i++)
            {
                Vector3 foot = Quaternion.Euler(0f, i * 120f, 0f) * Vector3.forward * .27f;
                Rod(tripod, "Tripod ayağı", foot + Vector3.up * .025f, Vector3.up * 1.04f, .033f, orange);
            }
            Box("Ölçüm cihazı", tripod, new Vector3(0f, 1.09f, 0f), new Vector3(.19f, .13f, .15f), orange);
            Rod(tripod, "Nivo merceği", new Vector3(0f, 1.1f, -.09f), new Vector3(0f, 1.1f, -.145f), .071f, rubber);
        }
        crew.first = MakeWorker(parent, new Vector3(.32f, 0f, .08f), 126f, Work.Survey);
        crew.first.Subject = tripod;
        crew.Animate();
    }

    internal static void BuildConstruction(Transform parent, string project, Vector2 size)
    {
        PrepareMaterials();
        bool excavation = project == "drainage" || project == "rain_garden";
        bool loadingTruck = excavation && size.x >= 6.5f && size.y >= 6f;
        bool narrow = size.y <= 2.2f && size.x < 3.4f;
        var crew = parent.gameObject.AddComponent<NeighborhoodCrew>();
        NeighborhoodWorkMaterials.Build(parent, project, size);

        Vector3 lead = new(-size.x * .22f, 0f, size.y * .12f);
        crew.first = MakeWorker(parent, lead, excavation ? 157f : 150f,
            excavation ? Work.Excavation : Work.Installation);
        crew.first.Tool = excavation ? MakeSpade(crew.first.Root) : MakeDrill(crew.first.Root);

        if (!narrow)
        {
            var checkPoint = new Vector3(size.x * (loadingTruck ? -.29f : .26f), 0f, size.y * (loadingTruck ? .36f : .20f));
            crew.second = MakeWorker(parent, checkPoint, -147f, Work.Inspection);
            crew.second.Tool = MakeClipboard(crew.second.Root);
        }

        if (excavation)
            AddConstructionExcavator(parent, size);
        crew.Animate();
    }

    private void OnEnable()
    {
        elapsed = 0f;
        Animate();
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        Animate();
    }

    private void Animate()
    {
        if (first == null)
            return;
        Pose(first, elapsed);
        if (second != null)
            Pose(second, elapsed + .83f);
    }

    private static Transform MakeSpade(Transform parent)
    {
        var tool = Group("İki elle kullanılan kürek", parent, Vector3.zero);
        var model = RuntimeCustomMeshLoader.InstantiateEmh("Kurek", "Kürek modeli", tool);
        if (model != null)
        {
            model.transform.localPosition = new Vector3(0f, -.92f, 0f);
            return tool;
        }
        Rod(tool, "Kürek sapı", new Vector3(0f, -.73f, 0f), new Vector3(0f, .23f, 0f), .029f, wood);
        Rod(tool, "Üst tutamak", new Vector3(0f, .09f, 0f), new Vector3(0f, .21f, 0f), .035f, rubber);
        Box("Kürek ağzı", tool, new Vector3(0f, -.80f, .015f), new Vector3(.19f, .22f, .034f), metal)
            .transform.localRotation = Quaternion.Euler(11f, 0f, 0f);
        return tool;
    }

    private static Transform MakeDrill(Transform parent)
    {
        var drill = Group("Akülü matkap", parent, Vector3.zero);
        var model = RuntimeCustomMeshLoader.InstantiateEmh("Matkap", "Matkap modeli", drill);
        if (model != null)
        {
            model.transform.localPosition = new Vector3(0f, -.16f, 0f);
            return drill;
        }
        Box("Matkap gövdesi", drill, new Vector3(0f, .03f, 0f), new Vector3(.10f, .092f, .19f), orange);
        Box("Matkap tutamağı", drill, new Vector3(0f, -.037f, -.043f), new Vector3(.047f, .11f, .047f), rubber)
            .transform.localRotation = Quaternion.Euler(10f, 0f, 0f);
        Box("Matkap aküsü", drill, new Vector3(0f, -.095f, -.047f), new Vector3(.095f, .032f, .09f), rubber);
        Rod(drill, "Matkap mandreni", new Vector3(0f, .03f, .084f), new Vector3(0f, .03f, .14f), .056f, rubber);
        Rod(drill, "Matkap ucu", new Vector3(0f, .03f, .14f), new Vector3(0f, .03f, .248f), .013f, metal);
        return drill;
    }

    private static Transform MakeClipboard(Transform parent)
    {
        var board = Group("Saha kontrol panosu", parent, Vector3.zero);
        var model = RuntimeCustomMeshLoader.InstantiateEmh("KontrolPanosu", "Saha kontrol panosu", board);
        if (model != null)
        {
            model.transform.localPosition = new Vector3(0f, -.15f, 0f);
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            return board;
        }
        Box("Pano", board, Vector3.zero, new Vector3(.215f, .29f, .018f), clipboard);
        Box("Kâğıt mandalı", board, new Vector3(0f, .12f, -.013f), new Vector3(.105f, .022f, .014f), metal);
        return board;
    }

    private static void Rod(Transform parent, string name, Vector3 from, Vector3 to, float diameter, Material material)
    {
        Vector3 axis = to - from;
        var rod = Primitive(PrimitiveType.Cylinder, name, parent, (from + to) * .5f,
            new Vector3(diameter, axis.magnitude * .5f, diameter), material, false);
        rod.transform.localRotation = Quaternion.FromToRotation(Vector3.up, axis);
    }

    private static void PrepareMaterials()
    {
        if (orange != null)
            return;
        orange = Surface("Saha ekipmanı turuncusu", new Color32(222, 120, 55, 255));
        rubber = Surface("Alet kauçuğu", new Color32(41, 48, 48, 255));
        metal = Surface("Alet çeliği", new Color32(143, 156, 153, 255));
        wood = Surface("Kürek sapı ahşabı", new Color32(177, 134, 87, 255));
        clipboard = Surface("Kontrol panosu", new Color32(208, 202, 179, 255));
    }
}
