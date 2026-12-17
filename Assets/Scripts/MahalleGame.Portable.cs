using System;
using System.IO;
using System.Linq;
using UnityEngine;

public sealed partial class MahalleGame
{
    private const string ControlsFile = "controls.json";
    private string portableSaveDirectory;
    private string controlsSaveError;

    [Serializable]
    private sealed class PortableControls
    {
        public int[] bindings;
        public bool touch;
    }

    private ProgressStore CreateProgressStore()
    {
        var formerPath = Path.Combine(Application.persistentDataPath, "progress.json");
        if (Application.platform != RuntimePlatform.WindowsPlayer)
            return new ProgressStore(formerPath);

        portableSaveDirectory = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Kayıtlar");
        string path = Path.Combine(portableSaveDirectory, "progress.json");
        return new ProgressStore(path, formerUnityPath: formerPath);
    }

    private bool TryLoadPortableControls()
    {
        if (portableSaveDirectory == null)
            return false;

        string path = Path.Combine(portableSaveDirectory, ControlsFile);
        if (!File.Exists(path))
            return false;

        try
        {
            var saved = JsonUtility.FromJson<PortableControls>(File.ReadAllText(path));
            if (saved?.bindings == null || (saved.bindings.Length != keys.Length && saved.bindings.Length != AccessBindingIndex) ||
                saved.bindings.Distinct().Count() != saved.bindings.Length ||
                !saved.bindings.All(key => Array.IndexOf(BindableKeys, (KeyCode)key) >= 0))
                return false;

            for (int i = 0; i < saved.bindings.Length; i++)
                keys[i] = (KeyCode)saved.bindings[i];
            if (saved.bindings.Length == AccessBindingIndex)
                keys[AccessBindingIndex] = AvailableAccessKey(keys);
            touchEnabled = saved.touch;
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return false;
        }
    }

    private void SavePortableControls()
    {
        try
        {
            Directory.CreateDirectory(portableSaveDirectory);
            string path = Path.Combine(portableSaveDirectory, ControlsFile);
            string staged = path + ".tmp";
            File.WriteAllText(staged, JsonUtility.ToJson(new PortableControls
            {
                bindings = keys.Select(key => (int)key).ToArray(), touch = touchEnabled
            }));
            if (File.Exists(path))
                File.Replace(staged, path, null);
            else
                File.Move(staged, path);
            controlsSaveError = null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            controlsSaveError = "Kontroller kaydedilemedi. Oyun klasörüne yazma iznini kontrol et.";
        }
    }
}
