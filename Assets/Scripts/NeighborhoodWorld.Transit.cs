using System;
using System.Collections.Generic;
using UnityEngine;

public static partial class NeighborhoodWorld
{
    private static readonly List<NeighborhoodTransit> buses = new(NeighborhoodTransit.FleetSize);
    private static NeighborhoodTransit passengerBus;
    private const string BusResourceFolder = "NeighborhoodModels/BelediyeOtobusu/";
    internal static IReadOnlyList<(string Name, Vector3 Position)> TransitStopsForMap =>
        Array.ConvertAll(NeighborhoodTransit.Stops, stop => (stop.Name, stop.Platform));
    internal static IReadOnlyList<NeighborhoodTransit> ActiveBuses => buses;

    public static bool TryGetTransitPrompt(CharacterController player, out string label, out string action)
    {
        if (IsOnTransit(player))
            return passengerBus.Prompt(player, out label, out action);
        foreach (var bus in buses)
            if (bus.Prompt(player, out label, out action))
                return true;
        return NeighborhoodTransit.WaitingPrompt(player, out label, out action);
    }

    public static bool TryTransitInteraction(CharacterController player)
    {
        if (IsOnTransit(player))
        {
            if (!passengerBus.Interact(player))
                return false;
            passengerBus = null;
            return true;
        }
        foreach (var bus in buses)
            if (bus.Interact(player))
            {
                passengerBus = bus;
                return true;
            }
        return false;
    }

    public static bool IsOnTransit(CharacterController player) => passengerBus != null && passengerBus.IsPassenger(player);
    public static Vector3 TransitCheckpoint(CharacterController player) =>
        IsOnTransit(player) ? passengerBus.Checkpoint(player) : player.transform.position;

    public static void ExitTransit(CharacterController player)
    {
        if (!IsOnTransit(player))
            return;
        passengerBus.Exit(player);
        passengerBus = null;
    }
    public static float TransitFacingYaw => passengerBus != null ? passengerBus.FacingYaw : 0f;

    private static void BuildTransitStops(Transform world)
    {
        var stops = Group("D4 hattı durakları", world, Vector3.zero);
        var post = Surface("Durak direği", new Color32(53, 77, 80, 255));
        var board = Surface("D4 hattı levhası", new Color32(29, 81, 93, 255));
        var edge = Surface("Biniş kenarı", new Color32(234, 181, 72, 255));
        var turkish = System.Globalization.CultureInfo.GetCultureInfo("tr-TR");
        foreach (var stop in NeighborhoodTransit.Stops)
        {
            var platform = Group(stop.Name, stops, Vector3.zero);
            Vector3 boarding = stop.Platform;
            float yaw = stop.Side > 0f ? 180f : 0f;
            GroundPanel("İşaretli biniş çizgisi", platform, boarding.x, stop.Side * (stop.Curb + .09f), 1.58f, .15f,
                SidewalkHeight + .012f, edge, 1f);
            Vector3 rampPad = stop.RampPlatform;
            GroundPanel("Rampa biniş işareti", platform, rampPad.x, stop.Side * (stop.Curb + .09f), 1.38f, .15f,
                SidewalkHeight + .012f, edge, 1f);
            Vector3 shelterPos = stop.Shelter;
            float shelterDepth = 2.12f;
            if (!stop.HasBay && stop.Side < 0f &&
                shelterPos.x + 2.7f > WestServiceSpurBounds.xMin - 7f &&
                shelterPos.x - 2.7f < WestServiceSpurBounds.xMax &&
                shelterPos.z - shelterDepth * .5f < WestServiceSpurBounds.yMax)
            {
                shelterDepth = 1.82f;
                shelterPos.z = Mathf.Max(shelterPos.z, WestServiceSpurBounds.yMax + shelterDepth * .5f + .12f);
            }
            AddShelter(platform, shelterPos,
                new Vector3(5.35f, 2.74f, shelterDepth), yaw);
            AddStreetSign(platform, new Vector3(boarding.x - stop.Direction * .95f, SidewalkHeight,
                stop.Side * (stop.HasBay ? 7.75f : 5.54f)), $"D4 · {stop.Name.ToUpper(turkish)}", yaw, post, board);
        }
    }

    private static void BuildTransit(Transform world)
    {
        buses.Clear();
        passengerBus = null;
        var fleet = Group("D4 belediye otobüsleri", world, Vector3.zero);
        var glassShader = Resources.Load<Shader>("TransitGlass");
        var windows = new Material(glassShader)
        {
            name = "Otobüs saydam pencere camı",
            color = new Color32(92, 133, 143, 57)
        };
        var routeBoard = Surface("Otobüs filo numarası levhası", new Color32(24, 46, 52, 255));
        for (int index = 0; index < NeighborhoodTransit.FleetSize; index++)
            BuildBus(fleet, index, windows, routeBoard);
    }

    private static void BuildBus(Transform fleet, int index, Material windows, Material routeBoard)
    {
        int number = 401 + index;
        var root = Group($"D4 · Otobüs {number}", fleet, Vector3.zero);
        var model = AddModel(BusResourceFolder + "belediye_otobusu_unity_fixed", root, Vector3.zero,
            new Vector3(NeighborhoodTransit.BusLength, NeighborhoodTransit.BusHeight, NeighborhoodTransit.BusWidth),
            -90f, uniform: false);
        ApplyBusMaterials(model, windows);

        var body = root.gameObject.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        var hull = root.gameObject.AddComponent<BoxCollider>();
        hull.size = new Vector3(NeighborhoodTransit.BusLength, NeighborhoodTransit.BusHeight, NeighborhoodTransit.BusWidth);
        hull.center = Vector3.up * NeighborhoodTransit.BusHeight * .5f;

        var hubs = new List<Transform>(4);
        var leaves = new List<Transform>(4);
        Transform frontWheel = null;
        Transform rearWheel = null;
        Transform door2a = null;
        foreach (var part in model.GetComponentsInChildren<Transform>())
        {
            if (part.name.StartsWith("Door_", StringComparison.Ordinal))
            {
                leaves.Add(part);
                if (part.name == "Door_2a")
                    door2a = part;
            }
            else if (part.name.StartsWith("Wheel_", StringComparison.Ordinal))
            {
                hubs.Add(part);
                if (part.name == "Wheel_Front_L")
                    frontWheel = part;
                else if (part.name == "Wheel_Rear_L")
                    rearWheel = part;
            }
        }

        // The route's forward direction is the vehicle root's negative X.
        if (frontWheel != null && rearWheel != null &&
            Vector3.Dot(frontWheel.position - rearWheel.position, root.right) > 0f)
            model.localRotation *= Quaternion.Euler(0f, 180f, 0f);

        AttachBusRamp(door2a, out Transform rampEsik, out Transform rampPanel, out BoxCollider rampCollider, out float rampSideSign);

        for (int side = -1; side <= 1; side += 2)
        {
            float outer = NeighborhoodTransit.BusWidth * .5f + .009f;
            var routeSign = Group("Hat ve araç numarası", root, new Vector3(-2.4f, 2.63f, side * outer));
            routeSign.localRotation = Quaternion.Euler(0f, side > 0 ? 180f : 0f, 0f);
            Box("Hat ekranı", routeSign, Vector3.zero, new Vector3(1.05f, .23f, .025f), routeBoard);
            AddSignText(routeSign, $"D4  {number}", new Vector3(0f, 0f, -.019f), .030f, .96f, .17f);
        }

        leaves.Sort((left, right) => string.CompareOrdinal(left.name, right.name));
        var bus = root.gameObject.AddComponent<NeighborhoodTransit>();
        bus.Initialize(traffic, body, hubs, leaves, index, rampEsik, rampPanel, rampCollider, rampSideSign);
        buses.Add(bus);
        traffic.BindTransit(bus);
    }

    private static void AttachBusRamp(Transform door2a, out Transform rampEsik, out Transform rampPanel,
        out BoxCollider rampCollider, out float sideSign)
    {
        rampEsik = null;
        rampPanel = null;
        rampCollider = null;
        sideSign = 1f;
        if (door2a == null || door2a.parent == null)
            return;

        Transform chassis = door2a.parent;
        sideSign = door2a.localPosition.x < 0f ? -1f : 1f;
        const string rampTex = "Rampa_BaseColor.png";
        Quaternion rampYaw = Quaternion.Euler(0f, 0f, sideSign * 90f);

        var kasa = RuntimeCustomMeshLoader.InstantiateEmb("Bus_RampaKasasi.emb", "GEO-RampaKasasi", chassis, rampTex);
        if (kasa != null)
        {
            kasa.transform.localPosition = new Vector3(sideSign * 0.530f, 0.40f, 0.209f);
            kasa.transform.localRotation = rampYaw;
        }

        var esik = RuntimeCustomMeshLoader.InstantiateEmb("Bus_Esik.emb", "GEO-Esik", chassis, rampTex);
        if (esik == null)
            return;
        esik.transform.localPosition = new Vector3(-sideSign * 0.066f, 0.40f, 0.209f);
        esik.transform.localRotation = rampYaw;
        rampEsik = esik.transform;

        RuntimeCustomMeshLoader.InstantiateEmb("Bus_Kizak.emb", "GEO-Kizak", rampEsik, rampTex);

        var rampa = RuntimeCustomMeshLoader.InstantiateEmb("Bus_Rampa.emb", "GEO-Rampa", rampEsik, rampTex);
        if (rampa != null)
        {
            rampPanel = rampa.transform;
            rampCollider = rampa.AddComponent<BoxCollider>();
            rampCollider.center = new Vector3(0f, -0.65f, 0.012f);
            rampCollider.size = new Vector3(1.00f, 1.32f, 0.042f);
            rampCollider.enabled = false;
        }
    }

    private static void ApplyBusMaterials(Transform model, Material windows)
    {
        foreach (var renderer in model.GetComponentsInChildren<Renderer>())
        {
            var materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                var material = materials[i];
                if (material.name is "Glass" or "Glass_Tint" or "Glass_Clear")
                {
                    materials[i] = windows;
                    continue;
                }

                string texture = material.name switch
                {
                    "Plastic" => "plastic",
                    "Plate" => "plates",
                    "Trim" => "trim",
                    "Screens" => "screens",
                    "Livery_City" => "livCity",
                    "Floor" => "floor",
                    "Seat" => "seat",
                    "Seat_Driver" => "leather",
                    "Signs" => "signs",
                    "Labels" => "labels",
                    "Tyre" => "rubber",
                    "Tread_Steer" => "treadSteer",
                    "Sidewall" => "side",
                    "Tread_Drive" => "treadDrive",
                    _ => null
                };
                if (texture == null)
                    continue;

                string path = BusResourceFolder + "textures/" + texture;
                material.SetTexture("_BaseMap", Resources.Load<Texture2D>(path));
                if (texture is "plastic" or "trim" or "leather" or "rubber" or "treadSteer" or "side" or "treadDrive")
                {
                    material.SetTexture("_BumpMap", Resources.Load<Texture2D>(path + "_normal"));
                    material.EnableKeyword("_NORMALMAP");
                }
            }
            renderer.sharedMaterials = materials;
        }
    }
}
