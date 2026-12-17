using UnityEditor;

public sealed class NeighborhoodWalkModelImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (!assetPath.Contains("/MaleWalkers/") && !assetPath.Contains("/FemaleWalkers/"))
            return;

        var importer = (ModelImporter)assetImporter;
        importer.importAnimation = true;
        importer.animationType = ModelImporterAnimationType.Legacy;
        var clips = importer.defaultClipAnimations;
        for (int i = 0; i < clips.Length; i++)
        {
            clips[i].name = "Walk";
            clips[i].loopTime = true;
        }
        importer.clipAnimations = clips;
    }
}
