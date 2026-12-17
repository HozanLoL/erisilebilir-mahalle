// Bu dosyayi Unity projesinde Assets/Editor/ klasorune koy.
// Otobus texture'larini ve animasyon import ayarlarini otomatik duzeltir.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public class RampaliOtobusImport : AssetPostprocessor
{
    static readonly HashSet<string> Atlas = new HashSet<string> { "plates", "signs", "labels", "screens" };
    static readonly HashSet<string> BusTextures = new HashSet<string>
    {
        "floor","labels","leather","leather_normal","livCity","plastic","plastic_normal","plates",
        "rubber","rubber_normal","screens","seat","side","side_normal","signs",
        "treadDrive","treadDrive_normal","treadSteer","treadSteer_normal","trim","trim_normal"
    };

    void OnPreprocessTexture()
    {
        string p = assetPath.Replace('\\', '/');
        if (!p.Contains("/Otobus/textures/")) return;
        string n = Path.GetFileNameWithoutExtension(p);
        if (!BusTextures.Contains(n)) return;

        var ti = (TextureImporter)assetImporter;
        if (n.EndsWith("_normal"))
            ti.textureType = TextureImporterType.NormalMap;   // normal map olarak isaretle
        else
            ti.sRGBTexture = true;

        ti.wrapMode = Atlas.Contains(n) ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; // UV'ler 0-1 disina tasiyor
        ti.mipmapEnabled = true;
        ti.anisoLevel = 8;
    }

    void OnPreprocessModel()
    {
        if (!assetPath.ToLower().EndsWith("rampali_otobus.fbx")) return;
        var mi = (ModelImporter)assetImporter;
        mi.importAnimation = true;
        // tekerlek donusu 10+ tam tur: keyframe sikistirmasi titreme yapabilir
        mi.animationCompression = ModelImporterAnimationCompression.Off;
    }
}

