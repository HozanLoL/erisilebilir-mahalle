using UnityEngine;
using UnityEngine.UI;

internal sealed class NeighborhoodMapGraphic : RawImage
{
    internal static readonly Color32 StopColor = new(141, 220, 247, 255);
    internal static readonly Color32 RequestColor = new(255, 153, 173, 255);
    private static readonly Color32 TerrainLow = new(33, 57, 53, 255);
    private static readonly Color32 TerrainHigh = new(64, 91, 67, 255);
    private static readonly Color32 Contour = new(94, 113, 83, 255);
    private static readonly Color32 Woodland = new(40, 73, 55, 255);
    private static readonly Color32 Parkland = new(52, 85, 65, 255);
    private static readonly Color32 RoadEdge = new(115, 133, 129, 255);
    private static readonly Color32 Road = new(66, 90, 98, 255);
    private static readonly Color32 BuildingEdge = new(150, 164, 146, 255);
    private static readonly Color32 BuildingFill = new(97, 119, 105, 255);
    private static readonly Color32 IconBorder = new(16, 30, 34, 255);
    private static readonly Color32 PlayerColor = new(243, 255, 252, 255);
    private static readonly Color32 DestinationColor = new(255, 195, 104, 255);
    private const int MapWidth = 384;
    private const int MapHeight = 276;
    private const int ArrowSize = 32;

    private RectTransform playerArrow;
    private RectTransform destination;
    private RectTransform requestMarker;
    private RectTransform[] stops;
    private RectTransform[] stopLabels;
    private Font stopLabelFont;
    private float arrowInset;
    public Vector3 PlayerPosition { get; private set; }
    public float PlayerHeading { get; private set; }

    public void Initialize(Texture2D mapTexture, Sprite heading, Font mapLabelFont)
    {
        texture = mapTexture;
        raycastTarget = false;
        stopLabelFont = mapLabelFont;
        bool overview = stopLabelFont != null;
        RepositionStops();
        float markerSize = overview ? 11f : 8f;
        destination = AddIcon("Ziyaret hedefi", rectTransform, Vector2.one * .5f, markerSize + 3f, IconBorder).rectTransform;
        AddIcon("Ziyaret noktası", destination, Vector2.one * .5f, markerSize, DestinationColor);
        destination.localRotation = Quaternion.Euler(0f, 0f, 45f);
        destination.gameObject.SetActive(false);

        float arrowSize = overview ? 26f : 21f;
        arrowInset = arrowSize * .5f;
        var arrow = AddIcon("Oyuncu ve bakış yönü", rectTransform, new Vector2(.5f, .5f), arrowSize, Color.white);
        arrow.sprite = heading;
        playerArrow = arrow.rectTransform;
        SetPlayer(Vector3.zero, 0f);

        float requestSize = overview ? 17f : 12f;
        requestMarker = AddIcon("Talep konumu", rectTransform, Vector2.one * .5f, requestSize, IconBorder).rectTransform;
        requestMarker.localRotation = Quaternion.Euler(0f, 0f, 45f);
        requestMarker.anchoredPosition = Vector2.up * (requestSize * .7071f);
        AddIcon("Talep işareti", requestMarker, Vector2.one * .5f, requestSize - 4f, RequestColor);
        AddIcon("Talep işareti merkezi", requestMarker, Vector2.one * .5f, requestSize * .30f, IconBorder);
        requestMarker.gameObject.SetActive(false);
    }

    internal void RepositionStops()
    {
        var transit = NeighborhoodWorld.TransitStopsForMap;
        if (stops == null || stops.Length != transit.Count)
        {
            RemoveStopMarkers(stops);
            RemoveStopMarkers(stopLabels);
            bool overview = stopLabelFont != null;
            stops = new RectTransform[transit.Count];
            stopLabels = overview ? new RectTransform[transit.Count] : null;
            for (int index = 0; index < transit.Count; index++)
            {
                float size = overview ? 10f : 6f;
                var rim = AddIcon("D4 Durağı", rectTransform, Vector2.zero, size + 3f, IconBorder);
                AddIcon("D4 otobüs durağı", rim.rectTransform, new Vector2(.5f, .5f), size, StopColor);
                stops[index] = rim.rectTransform;
                rim.transform.SetAsFirstSibling();
                if (overview)
                {
                    stopLabels[index] = AddName("", Vector2.zero, stopLabelFont).rectTransform;
                    stopLabels[index].SetAsFirstSibling();
                }
            }
        }

        for (int i = 0; i < stops.Length; i++)
        {
            var stop = transit[i];
            Vector2 anchor = MapAnchor(stop.Position);
            stops[i].anchorMin = stops[i].anchorMax = anchor;
            stops[i].name = stop.Name;
            if (stopLabels != null)
            {
                var label = stopLabels[i];
                bool north = stop.Position.z < 0f;
                label.anchorMin = label.anchorMax = anchor;
                label.pivot = new Vector2(.5f, north ? 0f : 1f);
                label.anchoredPosition = new Vector2(0f, north ? 8f : -8f);
                label.GetComponent<Text>().text = stop.Name.Replace(" Durağı", "");
            }
        }
    }

    private static void RemoveStopMarkers(RectTransform[] markers)
    {
        if (markers == null)
            return;
        foreach (var marker in markers)
        {
            marker.gameObject.SetActive(false);
            Destroy(marker.gameObject);
        }
    }

    internal void SetDestination(Vector3? target)
    {
        destination.gameObject.SetActive(target.HasValue);
        if (target.HasValue)
            destination.anchorMin = destination.anchorMax = MapAnchor(target.Value);
    }

    internal void SetRequestMarker(Vector3? point)
    {
        if (point.HasValue)
            requestMarker.anchorMin = requestMarker.anchorMax = MapAnchor(point.Value);
        requestMarker.gameObject.SetActive(point.HasValue);
    }

    public void SetPlayer(Vector3 position, float yaw)
    {
        PlayerPosition = position;
        PlayerHeading = yaw;
        if (playerArrow == null)
            return;

        Vector2 mapped = MapAnchor(position);
        Rect bounds = rectTransform.rect;
        float marginX = arrowInset / Mathf.Max(bounds.width, arrowInset * 2f);
        float marginY = arrowInset / Mathf.Max(bounds.height, arrowInset * 2f);
        mapped.x = Mathf.Clamp(mapped.x, marginX, 1f - marginX);
        mapped.y = Mathf.Clamp(mapped.y, marginY, 1f - marginY);
        if (playerArrow.anchorMin != mapped)
        {
            playerArrow.anchorMin = mapped;
            playerArrow.anchorMax = mapped;
        }
        playerArrow.localRotation = Quaternion.Euler(0f, 0f, 180f + yaw);
    }

    public Vector2 WorldToMap(Vector3 position)
    {
        Vector2 anchor = MapAnchor(position);
        Rect bounds = GetPixelAdjustedRect();
        return new Vector2(Mathf.Lerp(bounds.xMin, bounds.xMax, anchor.x), Mathf.Lerp(bounds.yMin, bounds.yMax, anchor.y));
    }

    internal static Texture2D CreateMapTexture()
    {
        var pixels = new Color32[MapWidth * MapHeight];
        Rect bounds = NeighborhoodWorld.MapBounds;
        for (int y = 0; y < MapHeight; y++)
        for (int x = 0; x < MapWidth; x++)
        {
            float worldX = Mathf.Lerp(bounds.xMin, bounds.xMax, (x + .5f) / MapWidth);
            float worldZ = Mathf.Lerp(bounds.yMax, bounds.yMin, (y + .5f) / MapHeight);
            float height = NeighborhoodWorld.SampleTerrainHeight(worldX, worldZ);
            Color32 shade = Color32.Lerp(TerrainLow, TerrainHigh, Mathf.Clamp01(height / 7f));
            foreach (Rect wood in NeighborhoodWorld.WoodlandFootprints)
            {
                if (!wood.Contains(new Vector2(worldX, worldZ)))
                    continue;
                float distance = Vector2.Distance(new Vector2((worldX - wood.center.x) / wood.width,
                    (worldZ - wood.center.y) / wood.height), Vector2.zero);
                float coverage = 1f - Mathf.SmoothStep(.2f, .5f, distance);
                shade = Color32.Lerp(shade, Woodland, coverage * .6f);
            }
            if (height > 1f)
            {
                int band = Mathf.FloorToInt(height / 1.5f);
                float nextX = NeighborhoodWorld.SampleTerrainHeight(worldX + bounds.width / MapWidth, worldZ);
                float nextZ = NeighborhoodWorld.SampleTerrainHeight(worldX, worldZ - bounds.height / MapHeight);
                if (band != Mathf.FloorToInt(nextX / 1.5f) || band != Mathf.FloorToInt(nextZ / 1.5f))
                    shade = Color32.Lerp(shade, Contour, .72f);
            }
            pixels[y * MapWidth + x] = shade;
        }

        if (NeighborhoodWorld.GeneratedLayout != null)
            Paint(pixels, NeighborhoodWorld.GeneratedLayout.Park, Parkland);
        else
        {
            Paint(pixels, Rect.MinMaxRect(-48f, 11.3f, -8.5f, 41.4f), Parkland);
            Paint(pixels, Rect.MinMaxRect(6.8f, 31.2f, 22.2f, 40.1f), Parkland);
        }
        if (NeighborhoodWorld.City == Municipality.Ihlamur)
            Paint(pixels, NeighborhoodWorld.IhlamurParkBounds, Parkland);
        foreach (var parcel in NeighborhoodWorld.ZoningParcels)
            if (parcel.CurrentUse == RenewalUse.Park)
                Paint(pixels, parcel.Lot, Parkland);

        var carriageway = new bool[pixels.Length];
        foreach (Rect road in NeighborhoodWorld.RoadFootprints)
        {
            var boundsInPixels = PixelBounds(road);
            for (int y = boundsInPixels.yMin; y < boundsInPixels.yMax; y++)
            for (int x = boundsInPixels.xMin; x < boundsInPixels.xMax; x++)
                carriageway[y * MapWidth + x] = true;
        }
        for (int y = 0; y < MapHeight; y++)
        for (int x = 0; x < MapWidth; x++)
        {
            int pixel = y * MapWidth + x;
            if (!carriageway[pixel])
                continue;
            bool boundary = (x > 0 && !carriageway[pixel - 1]) || (x < MapWidth - 1 && !carriageway[pixel + 1]) ||
                (y > 0 && !carriageway[pixel - MapWidth]) || (y < MapHeight - 1 && !carriageway[pixel + MapWidth]);
            pixels[pixel] = boundary ? RoadEdge : Road;
        }
        foreach (Rect building in NeighborhoodWorld.BuildingFootprints)
        {
            Paint(pixels, building, BuildingEdge);
            Paint(pixels, Inset(building, .40f), BuildingFill);
        }

        var image = new Texture2D(MapWidth, MapHeight, TextureFormat.RGBA32, false)
        {
            name = NeighborhoodWorld.CityName + " planı", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
        };
        image.SetPixels32(pixels);
        image.Apply(false, true);
        return image;
    }

    internal static Sprite CreateHeadingSprite()
    {
        var image = new Texture2D(ArrowSize, ArrowSize, TextureFormat.RGBA32, false)
        {
            name = "Bakış yönü oku", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
        };
        var pixels = new Color32[ArrowSize * ArrowSize];
        for (int y = 0; y < ArrowSize; y++)
        for (int x = 0; x < ArrowSize; x++)
        {
            var p = new Vector2(x + .5f, y + .5f);
            if (InArrow(p))
                pixels[y * ArrowSize + x] = InArrow(new Vector2(16f, 16f) + (p - new Vector2(16f, 16f)) / .76f)
                    ? PlayerColor : IconBorder;
        }
        image.SetPixels32(pixels);
        image.Apply(false, true);
        return Sprite.Create(image, new Rect(0, 0, ArrowSize, ArrowSize), new Vector2(.5f, .5f));
    }

    private static Vector2 MapAnchor(Vector3 point)
    {
        Rect world = NeighborhoodWorld.MapBounds;
        return new Vector2(Mathf.InverseLerp(world.xMin, world.xMax, point.x),
            1f - Mathf.InverseLerp(world.yMin, world.yMax, point.z));
    }

    private static Image AddIcon(string label, RectTransform parent, Vector2 anchor, float size, Color color)
    {
        var rect = (RectTransform)new GameObject(label, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(.5f, .5f);
        rect.sizeDelta = Vector2.one * size;
        rect.anchoredPosition = Vector2.zero;
        var graphic = rect.gameObject.AddComponent<Image>();
        graphic.color = color;
        graphic.raycastTarget = false;
        return graphic;
    }

    private Text AddName(string name, Vector2 anchor, Font font)
    {
        var rect = (RectTransform)new GameObject(name + " etiketi", typeof(RectTransform)).transform;
        rect.SetParent(rectTransform, false);
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(.5f, 1f);
        rect.sizeDelta = new Vector2(108f, 18f);
        rect.anchoredPosition = new Vector2(0f, -9f);
        var text = rect.gameObject.AddComponent<Text>();
        text.text = name;
        text.font = font;
        text.fontSize = 11;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 9;
        text.resizeTextMaxSize = 11;
        text.fontStyle = FontStyle.Bold;
        text.color = PlayerColor;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        var shadow = rect.gameObject.AddComponent<Shadow>();
        shadow.effectColor = IconBorder;
        shadow.effectDistance = new Vector2(.75f, -.9f);
        return text;
    }

    private static Rect Inset(Rect value, float amount) =>
        Rect.MinMaxRect(value.xMin + amount, value.yMin + amount, value.xMax - amount, value.yMax - amount);

    private static void Paint(Color32[] pixels, Rect feature, Color32 shade)
    {
        var bounds = PixelBounds(feature);
        for (int y = bounds.yMin; y < bounds.yMax; y++)
        for (int x = bounds.xMin; x < bounds.xMax; x++)
            pixels[y * MapWidth + x] = shade;
    }

    private static RectInt PixelBounds(Rect feature)
    {
        Vector2 low = MapAnchor(new Vector3(feature.xMin, 0f, feature.yMax));
        Vector2 high = MapAnchor(new Vector3(feature.xMax, 0f, feature.yMin));
        int startX = Mathf.FloorToInt(low.x * MapWidth);
        int startY = Mathf.FloorToInt(low.y * MapHeight);
        int endX = Mathf.CeilToInt(high.x * MapWidth);
        int endY = Mathf.CeilToInt(high.y * MapHeight);
        return new RectInt(startX, startY, endX - startX, endY - startY);
    }

    private static bool InArrow(Vector2 point)
    {
        var tip = new Vector2(16f, 30f);
        var notch = new Vector2(16f, 11f);
        return InTriangle(point, tip, new Vector2(4f, 5f), notch) ||
               InTriangle(point, tip, notch, new Vector2(28f, 5f));
    }

    private static bool InTriangle(Vector2 point, Vector2 a, Vector2 b, Vector2 c)
    {
        float ab = Cross(b - a, point - a);
        float bc = Cross(c - b, point - b);
        float ca = Cross(a - c, point - c);
        return (ab >= 0f && bc >= 0f && ca >= 0f) || (ab <= 0f && bc <= 0f && ca <= 0f);
    }

    private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
}
