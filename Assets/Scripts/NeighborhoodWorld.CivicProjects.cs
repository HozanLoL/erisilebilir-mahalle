using UnityEngine;

public static partial class NeighborhoodWorld
{
    private static GameObject BuildCivicProject(string id, Transform site, Transform improvement)
    {
        if (id is not ("street_lighting" or "water_fountain" or "cycle_parking" or "lookout_rail" or
            "recycling" or "picnic_area" or "school_pavement" or "greenway_access"))
            return null;

        var problem = Group("Mevcut durum", site, Vector3.zero);
        var steel = Surface("Donatı · boyalı çelik", new Color32(52, 73, 74, 255));
        var stone = Surface("Donatı · açık beton", new Color32(173, 169, 152, 255));
        var wood = Surface("Donatı · kestane", new Color32(135, 94, 63, 255));
        var broken = Surface("Donatı · yıpranmış yüzey", new Color32(102, 91, 76, 255));
        switch (id)
        {
            case "street_lighting":
                var stump = Box("Kırık aydınlatma direği", problem, new Vector3(0f, .51f, 0f),
                    new Vector3(.115f, 1.05f, .115f), steel, true);
                stump.transform.localRotation = Quaternion.Euler(-17f, 0f, 15f);
                Box("Sökülmüş armatür", problem, new Vector3(.26f, .10f, .34f), new Vector3(.35f, .15f, .51f), broken);
                AddStreetLamp(improvement, Vector3.zero, steel,
                    Surface("Sokak lambası camı", new Color32(222, 208, 170, 255)));
                break;
            case "water_fountain":
                Box("Eski çeşme ayağı", problem, new Vector3(0f, .39f, 0f), new Vector3(.53f, .78f, .48f), broken, true);
                var bowl = Box("Çatlak tekne", problem, new Vector3(.08f, .81f, -.02f),
                    new Vector3(.64f, .105f, .47f), stone, true);
                bowl.transform.localRotation = Quaternion.Euler(0f, 0f, 11f);
                AddFountainBowl(improvement, -.36f, .77f, stone, steel);
                AddFountainBowl(improvement, .36f, 1.04f, stone, steel);
                break;
            case "cycle_parking":
                AddCycleRack(problem, -.42f, steel);
                AddParkedBike(problem, .20f, 31f, steel, wood);
                if (RuntimeCustomMeshLoader.HasEmh("BisikletParki"))
                {
                    foreach (float rx in new[] { -1.10f, 1.10f })
                    {
                        var r = AddEmhModel("BisikletParki", "Bisiklet park demirleri", improvement,
                            new Vector3(rx, 0f, 0f), new Vector3(1.85f, .73f, 1.28f), 0f);
                        AddModelCollider(r, "Bisiklet demiri çarpışması", .70f);
                    }
                }
                else
                {
                    for (int index = -2; index <= 2; index++)
                        AddCycleRack(improvement, index * .64f, steel);
                }
                AddParkedBike(improvement, -.98f, 0f, steel, wood);
                AddParkedBike(improvement, .92f, 5f, steel, wood);
                break;
            case "lookout_rail":
                foreach (float edge in new[] { -.95f, .95f })
                    Box("Kesik korkuluk ayağı", problem, new Vector3(edge, .125f, .62f), new Vector3(.09f, .25f, .09f), broken, true);
                AddCivicRail(improvement, .62f, 3.16f, .92f, steel);
                break;
            case "recycling":
                AddWasteBin(problem, 0f, "ATIK", broken, steel);
                for (int index = 0; index < 5; index++)
                    Sphere("Toplanmamış çöp torbası", problem, new Vector3((index - 2) * .28f, .12f, -.46f),
                        new Vector3(.28f, .27f + .035f * index, .31f), index % 2 == 0 ? steel : broken);
                AddWasteBin(improvement, -.68f, "KÂĞIT", Surface("Kâğıt kutusu", new Color32(59, 120, 166, 255)), steel);
                AddWasteBin(improvement, 0f, "CAM", Surface("Cam kutusu", new Color32(71, 132, 98, 255)), steel);
                AddWasteBin(improvement, .68f, "AMBALAJ", Surface("Ambalaj kutusu", new Color32(167, 127, 50, 255)), steel);
                break;
            case "picnic_area":
                AddPicnicTable(problem, broken, steel, false);
                AddPicnicTable(improvement, wood, steel, true);
                break;
            case "school_pavement":
                for (int row = -2; row <= 2; row++)
                for (int column = -1; column <= 1; column++)
                {
                    if ((row + column + 6) % 4 != 0)
                    {
                        var slab = Box("Kırık kaldırım taşı", problem,
                            new Vector3(column * .54f, .045f, row * .37f), new Vector3(.50f, .055f, .33f), broken, true);
                        slab.transform.localRotation = Quaternion.Euler(0f, row * 3f, column * 8f);
                    }
                    Box("Hizalı kaldırım taşı", improvement, new Vector3(column * .54f, .034f, row * .37f),
                        new Vector3(.533f, .064f, .364f), stone, true);
                }
                break;
            case "greenway_access":
                GroundPanel("Patika drenaj şeridi", site, 0f, 0f, 2.42f, .76f, .028f, broken, .6f);
                for (int index = -2; index <= 2; index++)
                {
                    var loose = Box("Kırık geçiş tahtası", problem, new Vector3(index * .19f, .044f, -.20f),
                        new Vector3(.17f, .05f, .51f), broken);
                    loose.transform.localRotation = Quaternion.Euler(-6f, index * 7f, 0f);
                }
                for (int index = -4; index <= 4; index++)
                    Box("Düz geçişin tahtası", improvement, new Vector3(0f, .067f, index * .154f),
                        new Vector3(1.54f, .067f, .150f), wood, true);
                foreach (float side in new[] { -.82f, .82f })
                {
                    var rail = Group("Patika kenar tutamağı", improvement, new Vector3(side, 0f, 0f));
                    rail.localRotation = Quaternion.Euler(0f, 90f, 0f);
                    AddCivicRail(rail, 0f, 1.39f, .86f, steel);
                }
                break;
        }
        return problem.gameObject;
    }

    private static void AddFountainBowl(Transform parent, float x, float height, Material stone, Material metal)
    {
        Box("Çeşme kaidesi", parent, new Vector3(x, height * .5f, .15f), new Vector3(.38f, height, .34f), stone, true);
        Box("Paslanmaz tekne", parent, new Vector3(x, height, -.08f), new Vector3(.54f, .09f, .5f), metal, true);
        Box("Musluk kolu", parent, new Vector3(x, height + .18f, -.04f), new Vector3(.06f, .052f, .22f), metal);
        Box("Musluk dikmesi", parent, new Vector3(x, height + .10f, .05f), new Vector3(.06f, .20f, .058f), metal);
    }

    private static void AddCycleRack(Transform parent, float x, Material steel)
    {
        foreach (float z in new[] { -.37f, .37f })
            Box("Bisiklet demiri ayağı", parent, new Vector3(x, .32f, z), new Vector3(.055f, .64f, .058f), steel, true);
        Box("Bisiklet demiri üstü", parent, new Vector3(x, .64f, 0f), new Vector3(.055f, .059f, .78f), steel, true);
    }

    private static void AddParkedBike(Transform parent, float x, float yaw, Material tire, Material frame)
    {
        if (RuntimeCustomMeshLoader.HasEmh("Bisiklet"))
        {
            var b = AddEmhModel("Bisiklet", "Park edilmiş bisiklet", parent, new Vector3(x, 0f, 0f),
                new Vector3(.60f, 1.05f, 1.80f), yaw);
            AddModelCollider(b, "Bisiklet çarpışması", .90f);
            return;
        }
        var bike = Group("Park edilmiş bisiklet", parent, new Vector3(x, 0f, 0f));
        bike.localRotation = Quaternion.Euler(0f, yaw, 0f);
        foreach (float z in new[] { -.46f, .46f })
        {
            var wheel = Primitive(PrimitiveType.Cylinder, "Bisiklet lastiği", bike, new Vector3(0f, .27f, z),
                new Vector3(.53f, .026f, .53f), tire, false);
            wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            Sphere("Bisiklet jantı", bike, new Vector3(.029f, .27f, z), new Vector3(.018f, .43f, .43f), frame);
        }
        foreach (float angle in new[] { -49f, 51f, 75f })
        {
            var tube = Box("Bisiklet kadrosu", bike, new Vector3(0f, .52f, angle < 0f ? -.10f : .18f),
                new Vector3(.051f, .64f, .054f), frame);
            tube.transform.localRotation = Quaternion.Euler(angle, 0f, 0f);
        }
        Box("Gidon", bike, new Vector3(0f, .84f, .37f), new Vector3(.36f, .065f, .070f), tire);
        Box("Sele", bike, new Vector3(0f, .74f, -.19f), new Vector3(.12f, .052f, .20f), tire);
    }

    private static void AddCivicRail(Transform parent, float z, float length, float height, Material steel)
    {
        foreach (float x in new[] { length * -.47f, 0f, length * .47f })
            Box("Korkuluk dikmesi", parent, new Vector3(x, height * .50f, z),
                new Vector3(.064f, height, .064f), steel, true);
        foreach (float y in new[] { height * .53f, height })
            Box("Korkuluk kuşağı", parent, new Vector3(0f, y, z), new Vector3(length, .052f, .059f), steel, true);
    }

    private static void AddWasteBin(Transform parent, float x, string name, Material body, Material steel)
    {
        var bin = Group(name, parent, new Vector3(x, 0f, 0f));
        if (RuntimeCustomMeshLoader.HasEmh("CopKutusu"))
        {
            var model = AddEmhModel("CopKutusu", "Çöp kutusu · " + name, bin, Vector3.zero,
                new Vector3(.48f, .90f, .48f), 0f);
            AddModelCollider(model, "Çöp kutusu çarpışması", .88f);
            Box("Atık türü şeridi", bin, new Vector3(0f, .78f, -.238f), new Vector3(.38f, .12f, .016f), body);
            AddSignText(bin, name, new Vector3(0f, .78f, -.252f), .020f, .35f, .095f);
            return;
        }
        Box("Kutu gövdesi", bin, new Vector3(0f, .42f, 0f), new Vector3(.56f, .84f, .54f), body, true);
        Box("Kutu kapağı", bin, new Vector3(0f, .86f, 0f), new Vector3(.59f, .077f, .585f), steel);
        AddSignText(bin, name, new Vector3(0f, .68f, -.277f), .023f, .51f, .12f);
    }

    private static void AddPicnicTable(Transform parent, Material wood, Material metal, bool improved)
    {
        if (improved && RuntimeCustomMeshLoader.HasEmh("PiknikMasasi"))
        {
            var table = AddEmhModel("PiknikMasasi", "Erişilebilir piknik masası", parent, Vector3.zero,
                new Vector3(2.12f, .78f, 1.56f), 0f);
            AddModelCollider(table, "Piknik masası çarpışması", .75f);
            foreach (float x in new[] { -.56f, .56f })
                Box("Gölgelik dikmesi", parent, new Vector3(x * 2.26f, 1.10f, .81f), new Vector3(.08f, 2.2f, .08f), metal, true);
            var canopy = Surface("Piknik alanı gölgelik kumaşı", new Color32(151, 160, 126, 255));
            Box("Gölgelik", parent, new Vector3(0f, 2.24f, .11f), new Vector3(2.8f, .065f, 1.80f), canopy)
                .transform.localRotation = Quaternion.Euler(5f, 0f, 0f);
            return;
        }
        foreach (float x in new[] { -.56f, .56f })
        {
            Box("Masa ayağı", parent, new Vector3(x, .37f, 0f), new Vector3(.08f, .74f, .56f), metal, true);
            if (improved)
                Box("Gölgelik dikmesi", parent, new Vector3(x * 2.26f, 1.10f, .81f), new Vector3(.08f, 2.2f, .08f), metal, true);
        }
        Box("Piknik masası", parent, new Vector3(0f, .74f, 0f), new Vector3(1.8f, .08f, .75f), wood, true);
        Box("Masa bankı", parent, new Vector3(0f, .46f, .65f), new Vector3(improved ? 1.63f : .58f, .1f, .28f), wood, true);
        if (improved)
        {
            var canopy = Surface("Piknik alanı gölgelik kumaşı", new Color32(151, 160, 126, 255));
            Box("Gölgelik", parent, new Vector3(0f, 2.24f, .11f), new Vector3(2.8f, .065f, 1.80f), canopy)
                .transform.localRotation = Quaternion.Euler(5f, 0f, 0f);
        }
    }
}
