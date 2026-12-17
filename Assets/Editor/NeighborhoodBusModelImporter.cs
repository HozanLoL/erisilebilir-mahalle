using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public sealed class NeighborhoodBusModelImporter : AssetPostprocessor
{
    private const string BusFolder = "Assets/Models/Resources/NeighborhoodModels/BelediyeOtobusu/";

    private void OnPreprocessModel()
    {
        if (assetPath != BusFolder + "belediye_otobusu_unity_fixed.fbx")
            return;

        var importer = (ModelImporter)assetImporter;
        importer.preserveHierarchy = true;
        // In-game movement, wheel rotation and the doors are driven by NeighborhoodTransit.
        importer.importAnimation = false;
    }

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(BusFolder + "textures/", StringComparison.Ordinal))
            return;

        string texture = Path.GetFileNameWithoutExtension(assetPath);
        var importer = (TextureImporter)assetImporter;
        if (texture.EndsWith("_normal", StringComparison.Ordinal))
            importer.textureType = TextureImporterType.NormalMap;

        importer.wrapMode = texture is "plates" or "labels" or "screens" or "signs"
            ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        importer.anisoLevel = 8;
    }
}
