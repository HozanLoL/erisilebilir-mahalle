using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Callbacks;
using UnityEngine;

public static class MahalleAndroidBuild
{
    private const string PendingBuildTarget = "ErisilebilirMahalle.PendingBuildTarget";
    private static string ProjectRoot => Path.GetDirectoryName(Application.dataPath);

    [MenuItem("Mahalle/Android Test APK'sı Oluştur")]
    public static void BuildApk() => RequestBuild(BuildTarget.Android);

    [MenuItem("Mahalle/Windows PC EXE'si Oluştur")]
    public static void BuildWindowsExe() => RequestBuild(BuildTarget.StandaloneWindows64);

    private static void RequestBuild(BuildTarget target)
    {
        BuildTargetGroup group = target == BuildTarget.Android ? BuildTargetGroup.Android : BuildTargetGroup.Standalone;
        if (!BuildPipeline.IsBuildTargetSupported(group, target))
        {
            string module = target == BuildTarget.Android
                ? "Android Build Support, SDK ve NDK araçları ile OpenJDK"
                : "Windows Build Support (IL2CPP veya Mono)";
            throw new BuildFailedException($"Unity Hub'dan bu Unity sürümüne {module} modülünü ekle.");
        }

        if (target == BuildTarget.Android && ProjectRoot.Any(character => character > 0x7F))
            throw new BuildFailedException(@"Android araçları proje yolunda Türkçe veya başka ASCII dışı karakterleri desteklemiyor. Unity'yi kapat, proje klasörünü C:\UnityProjeleri\ErisilebilirMahalle gibi bir konuma kopyala ve kopyayı Unity Hub'dan aç.");

        if (SessionState.GetInt(PendingBuildTarget, -1) >= 0)
            return;

        if (EditorUserBuildSettings.activeBuildTarget != target)
        {
            if (Application.isBatchMode)
                throw new BuildFailedException($"Toplu derleme için Unity'yi -buildTarget {target} ile başlat.");

            SessionState.SetInt(PendingBuildTarget, (int)target);
            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(group, target))
            {
                SessionState.EraseInt(PendingBuildTarget);
                throw new BuildFailedException($"Unity {target} hedefine geçemedi. Console'daki platform geçiş hatasını kontrol et.");
            }

            return;
        }

        BuildPlayer(target);
    }

    [DidReloadScripts]
    private static void ResumeBuildAfterReload()
    {
        if (SessionState.GetInt(PendingBuildTarget, -1) >= 0)
            EditorApplication.delayCall += RunPendingBuild;
    }

    private static void RunPendingBuild()
    {
        int pendingTarget = SessionState.GetInt(PendingBuildTarget, -1);
        if (pendingTarget < 0)
            return;

        if (EditorApplication.isUpdating || EditorApplication.isCompiling)
        {
            EditorApplication.delayCall += RunPendingBuild;
            return;
        }

        SessionState.EraseInt(PendingBuildTarget);
        BuildTarget target = (BuildTarget)pendingTarget;
        if (EditorUserBuildSettings.activeBuildTarget == target)
            BuildPlayer(target);
    }

    private static void BuildPlayer(BuildTarget target)
    {
        bool android = target == BuildTarget.Android;
        string output = android
            ? Path.Combine(ProjectRoot, "Builds", "Android", "Erisilebilir-Mahalle.apk")
            : Path.Combine(ProjectRoot, "Builds", "Windows", "Erisilebilir-Mahalle.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var options = new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
            target = target,
            locationPathName = output,
            options = BuildOptions.None
        };

        if (!android)
        {
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"Windows EXE derlemesi tamamlanamadı ({report.summary.result}). Ayrıntılar için Console'u aç.");

            Debug.Log($"Windows oyunu hazır: {output}");
            return;
        }

        bool buildBundle = EditorUserBuildSettings.buildAppBundle;
        bool exportProject = EditorUserBuildSettings.exportAsGoogleAndroidProject;
        try
        {
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"APK derlemesi tamamlanamadı ({report.summary.result}). Ayrıntılar için Console'u aç.");

            Debug.Log($"Test APK'sı hazır: {output}");
        }
        finally
        {
            EditorUserBuildSettings.buildAppBundle = buildBundle;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = exportProject;
        }
    }
}
