using System.Collections.Generic;
using UnityEngine;

public static partial class NeighborhoodWorld
{
    private sealed class HeatedPaving
    {
        internal Rect Area;
        internal Renderer Renderer;
    }

    private static readonly List<HeatedPaving> heatedPaving = new();
    private static readonly List<Renderer> sidewalkSnowRenderers = new();
    private static GameObject heatingIndicators;
    private static Material sidewalkFrost;
    private static bool sidewalkNetworkHeated;
    private static bool showingSnow;
    private static readonly int FrostCoverage = Shader.PropertyToID("_Coverage");

    internal static int HeatedSidewalkCount => heatedPaving.Count + streetFootways.Length;
    internal static bool SidewalkNetworkHeated => sidewalkNetworkHeated;

    private static void ResetSidewalkHeating()
    {
        heatedPaving.Clear();
        sidewalkSnowRenderers.Clear();
        heatingIndicators = null;
        sidewalkFrost = null;
        sidewalkNetworkHeated = false;
        showingSnow = false;
    }

    private static void RegisterHeatedSidewalk(Transform panel, float width, float depth, Renderer renderer)
    {
        var p = panel.position;
        RegisterHeatedSidewalk(new Rect(p.x - width * .5f, p.z - depth * .5f, width, depth), renderer);
    }

    private static void RegisterHeatedSidewalk(Rect area, Renderer renderer) =>
        heatedPaving.Add(new HeatedPaving { Area = area, Renderer = renderer });

    private static void BuildHeatIndicators(Transform world)
    {
        var indicators = Group("Isıtmalı kaldırım ağı zemin işaretleri", world, Vector3.zero);
        heatingIndicators = indicators.gameObject;
        var brass = Surface("Zemin ısıtma işareti", new Color32(203, 132, 62, 255));
        var frostShader = Resources.Load<Shader>("SidewalkFrost");
        if (frostShader != null)
        {
            sidewalkFrost = new Material(frostShader) { name = "Kaldırımda biriken kar" };
            var frost = Group("Mahalle kaldırımı karı", walkingMesh.transform, Vector3.up * .004f);
            walkingFrostMesh = frost.gameObject.AddComponent<MeshFilter>();
            walkingFrostMesh.sharedMesh = walkingMesh.sharedMesh;
            var renderer = frost.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = sidewalkFrost;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.enabled = false;
            sidewalkSnowRenderers.Add(renderer);
        }
        foreach (var section in heatedPaving)
        {
            if (sidewalkFrost != null)
            {
                var snow = Group("Kaldırım karı", section.Renderer.transform, Vector3.zero);
                snow.position += Vector3.up * .004f;
                snow.gameObject.AddComponent<MeshFilter>().sharedMesh = section.Renderer.GetComponent<MeshFilter>().sharedMesh;
                var renderer = snow.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = sidewalkFrost;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.enabled = false;
                sidewalkSnowRenderers.Add(renderer);
            }
            Rect area = section.Area;
            bool alongX = area.width >= area.height;
            float length = alongX ? area.width : area.height;
            float width = alongX ? area.height : area.width;
            if (length < 5f || width < .8f)
                continue;
            int marks = Mathf.Max(1, Mathf.FloorToInt(length / 13f));
            for (int i = 0; i < marks; i++)
            {
                float offset = length * ((i + .5f) / marks - .5f);
                Vector3 point = section.Renderer.transform.position + Vector3.up * .005f;
                point += alongX ? new Vector3(offset, 0f, width * .33f) : new Vector3(width * .33f, 0f, offset);
                var marker = Group("Isıtmalı güzergâh işareti", indicators, point);
                if (!alongX)
                    marker.localRotation = Quaternion.Euler(0f, 90f, 0f);
                for (int stripe = -1; stripe <= 1; stripe++)
                    Box("Isı çizgisi", marker, new Vector3(stripe * .066f, 0f, 0f), new Vector3(.022f, .006f, .16f), brass)
                        .transform.localRotation = Quaternion.Euler(0f, -22f, 0f);
            }
        }
        heatingIndicators.SetActive(false);
    }

    internal static void SetSidewalkHeating(bool enabled)
    {
        sidewalkNetworkHeated = enabled;
        if (heatingIndicators != null)
            heatingIndicators.SetActive(enabled);
    }

    internal static bool IsPublicSidewalk(Vector3 point)
    {
        var location = new Vector2(point.x, point.z);
        foreach (Rect area in streetFootways)
            if (area.Contains(location))
                return true;
        foreach (var section in heatedPaving)
            if (section.Renderer.gameObject.activeInHierarchy && section.Area.Contains(location))
                return true;
        return false;
    }

    internal static void UpdateSidewalkSnow(float snow)
    {
        if (sidewalkFrost == null)
            return;
        bool visible = !sidewalkNetworkHeated && snow > .025f;
        if (visible != showingSnow)
        {
            showingSnow = visible;
            foreach (var renderer in sidewalkSnowRenderers)
                renderer.enabled = visible;
        }
        if (visible)
            sidewalkFrost.SetFloat(FrostCoverage, snow);
    }
}
