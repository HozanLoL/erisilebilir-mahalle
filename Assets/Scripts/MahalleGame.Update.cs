using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public sealed partial class MahalleGame
{
    [Serializable]
    private sealed class AndroidUpdateManifest
    {
        public string version;
        public string downloadUrl;
        public string releaseNotes;
        public bool required;
    }

    [SerializeField] private string androidUpdateManifestUrl = "";
    private AndroidUpdateManifest pendingAndroidUpdate;

    private IEnumerator Start()
    {
        if (Application.platform != RuntimePlatform.Android || string.IsNullOrWhiteSpace(androidUpdateManifestUrl) ||
            !androidUpdateManifestUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            yield break;

        using var request = UnityWebRequest.Get(androidUpdateManifestUrl);
        request.timeout = 12;
        request.SetRequestHeader("Cache-Control", "no-cache");
        yield return request.SendWebRequest();
        if (request.result != UnityWebRequest.Result.Success)
            yield break;

        AndroidUpdateManifest manifest = null;
        try
        {
            manifest = JsonUtility.FromJson<AndroidUpdateManifest>(request.downloadHandler.text);
        }
        catch (ArgumentException)
        {
            // Ignore a malformed manifest and keep the installed game available.
        }

        if (manifest == null || string.IsNullOrWhiteSpace(manifest.downloadUrl) ||
            !manifest.downloadUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
            !Version.TryParse(Application.version, out Version installed) ||
            !Version.TryParse(manifest.version, out Version latest) || latest <= installed)
            yield break;

        pendingAndroidUpdate = manifest;
        SetScreen(manifest.required ? ScreenPage.UpdateRequired : ScreenPage.UpdateAvailable);
    }

    private void DrawAndroidUpdate()
    {
        titleText.text = "Yeni sürüm hazır";
        string notes = string.IsNullOrWhiteSpace(pendingAndroidUpdate.releaseNotes)
            ? "Bu sürümde mahalle oyunu için yenilikler ve düzeltmeler var."
            : pendingAndroidUpdate.releaseNotes;
        notes = notes.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
        bodyText.text = $"<b>Sürüm {pendingAndroidUpdate.version}</b>\n\n{notes}\n\n" +
            "Güncelle düğmesi APK indirme sayfasını açar. İndirme tamamlanınca Android’in kurulum ekranında Güncelle’ye dokun.";
        footerText.text = "İlerlemen aynı uygulama imzası ve paket kimliğiyle güncellerken korunur.";
        PanelButton("Güncelle", 544, 230, OpenAndroidUpdate, true);
        if (!pendingAndroidUpdate.required)
            PanelButton("Şimdi değil", 36, 230, ClosePanel);
    }

    private void OpenAndroidUpdate()
    {
        if (pendingAndroidUpdate != null)
            Application.OpenURL(pendingAndroidUpdate.downloadUrl);
    }
}
