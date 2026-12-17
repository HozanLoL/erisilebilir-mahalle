using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Rendering;

internal static class RuntimeCustomMeshLoader
{
    private const string Magic = "EMBM";
    private const string EmhMagic = "EMHM";
    private const string SubFolder = "CustomModels";
    private const string EmhFolder = "Mahalle019";

    internal sealed class LoadedModel
    {
        public Mesh Mesh;
        public Material[] Materials;
    }

    internal sealed class EmhNodeData
    {
        public string Name;
        public int Parent;
        public Vector3 Pos;
        public Quaternion Rot;
        public Vector3 Scale;
        public Mesh Mesh;
    }

    private static readonly Dictionary<string, LoadedModel> Cache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, EmhNodeData[]> EmhCache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, Texture2D> TextureCache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly object ApkZipLock = new();
    private static string cachedApkPath;
    private static ZipArchive cachedApkZip;
    private static HashSet<string> cachedApkEntries;
    private static bool cachedApkHasCustomModels;
    private static Shader cachedShader;
    private static Material sharedEmMaterial;

    public static bool ParseEmbSummary(byte[] data, out int vertexCount, out int submeshCount, out int totalIndices)
    {
        vertexCount = 0;
        submeshCount = 0;
        totalIndices = 0;
        if (data == null || data.Length < 16)
            return false;
        if (Encoding.ASCII.GetString(data, 0, 4) != Magic)
            return false;

        using var ms = new MemoryStream(data, writable: false);
        using var br = new BinaryReader(ms, Encoding.UTF8);
        br.ReadBytes(4);
        int version = br.ReadInt32();
        if (version != 1)
            return false;
        vertexCount = br.ReadInt32();
        submeshCount = br.ReadInt32();
        if (vertexCount <= 0 || submeshCount <= 0)
            return false;

        long skipVertBytes = (long)vertexCount * (12 + 12 + 8);
        if (ms.Position + skipVertBytes > ms.Length)
            return false;
        ms.Position += skipVertBytes;

        for (int s = 0; s < submeshCount; s++)
        {
            if (ms.Position + 2 > ms.Length)
                return false;
            ushort nameLen = br.ReadUInt16();
            if (ms.Position + nameLen + 28 > ms.Length)
                return false;
            ms.Position += nameLen + 24;
            uint idxCount = br.ReadUInt32();
            long idxBytes = (long)idxCount * 4;
            if (ms.Position + idxBytes > ms.Length)
                return false;
            ms.Position += idxBytes;
            totalIndices += (int)idxCount;
        }
        return ms.Position == ms.Length;
    }

    public static bool ParseEmhSummary(byte[] data, out int nodeCount, out int totalVertices, out int totalIndices,
        out string[] nodeNames)
    {
        nodeCount = 0;
        totalVertices = 0;
        totalIndices = 0;
        nodeNames = Array.Empty<string>();
        if (data == null || data.Length < 12)
            return false;
        if (Encoding.ASCII.GetString(data, 0, 4) != EmhMagic)
            return false;

        using var ms = new MemoryStream(data, writable: false);
        using var br = new BinaryReader(ms, Encoding.UTF8);
        br.ReadBytes(4);
        int version = br.ReadInt32();
        if (version != 2)
            return false;
        nodeCount = br.ReadInt32();
        if (nodeCount <= 0)
            return false;

        var names = new string[nodeCount];
        for (int i = 0; i < nodeCount; i++)
        {
            if (ms.Position + 2 > ms.Length)
                return false;
            ushort nameLen = br.ReadUInt16();
            if (ms.Position + nameLen + 4 + 40 + 1 > ms.Length)
                return false;
            names[i] = Encoding.UTF8.GetString(br.ReadBytes(nameLen));
            int parent = br.ReadInt32();
            if (parent < -1 || parent >= i)
                return false;
            ms.Position += 40; // pos(12) + rot(16) + scale(12)
            byte hasMesh = br.ReadByte();
            if (hasMesh == 1)
            {
                if (ms.Position + 8 > ms.Length)
                    return false;
                int vCount = br.ReadInt32();
                int iCount = br.ReadInt32();
                if (vCount <= 0 || iCount <= 0 || iCount % 3 != 0)
                    return false;
                long meshBytes = (long)vCount * (12 + 12 + 8) + (long)iCount * 4;
                if (ms.Position + meshBytes > ms.Length)
                    return false;
                ms.Position += meshBytes;
                totalVertices += vCount;
                totalIndices += iCount;
            }
            else if (hasMesh != 0)
            {
                return false;
            }
        }

        if (ms.Position != ms.Length)
            return false;
        nodeNames = names;
        return true;
    }

    internal static bool HasEmh(string modelName)
    {
        if (string.IsNullOrEmpty(modelName))
            return false;
        return StreamingAssetExists(EmhFolder + "/" + modelName + ".emh");
    }

    internal static GameObject InstantiateEmh(string modelName, string objectName, Transform parent, bool castShadows = true)
    {
        var nodes = LoadEmh(modelName);
        if (nodes == null || nodes.Length == 0)
            return null;

        var root = new GameObject(string.IsNullOrEmpty(objectName) ? modelName : objectName);
        root.transform.SetParent(parent, false);
        var sharedMat = GetSharedEmMaterial();
        var transforms = new Transform[nodes.Length];

        for (int i = 0; i < nodes.Length; i++)
        {
            var node = nodes[i];
            var go = new GameObject(node.Name);
            Transform targetParent = node.Parent >= 0 && node.Parent < i && transforms[node.Parent] != null
                ? transforms[node.Parent]
                : root.transform;
            go.transform.SetParent(targetParent, false);
            go.transform.localPosition = node.Pos;
            go.transform.localRotation = node.Rot;
            go.transform.localScale = node.Scale;
            transforms[i] = go.transform;

            if (node.Mesh != null)
            {
                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = node.Mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = sharedMat;
                mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                mr.receiveShadows = true;
            }
        }

        return root;
    }

    internal static EmhNodeData[] LoadEmh(string modelName)
    {
        if (string.IsNullOrEmpty(modelName))
            return null;
        if (EmhCache.TryGetValue(modelName, out var cached) && cached != null)
            return cached;

        byte[] data = ReadStreamingAssetBytes(EmhFolder + "/" + modelName + ".emh");
        if (data == null || data.Length < 12 || Encoding.ASCII.GetString(data, 0, 4) != EmhMagic)
            return null;

        using var ms = new MemoryStream(data, writable: false);
        using var br = new BinaryReader(ms, Encoding.UTF8);
        br.ReadBytes(4);
        int version = br.ReadInt32();
        if (version != 2)
            return null;

        int nodeCount = br.ReadInt32();
        if (nodeCount <= 0)
            return null;

        var nodes = new EmhNodeData[nodeCount];
        for (int i = 0; i < nodeCount; i++)
        {
            ushort nameLen = br.ReadUInt16();
            string nodeName = Encoding.UTF8.GetString(br.ReadBytes(nameLen));
            int parent = br.ReadInt32();
            var pos = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
            var rot = new Quaternion(br.ReadSingle(), br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
            var scale = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
            byte hasMesh = br.ReadByte();

            Mesh mesh = null;
            if (hasMesh == 1)
            {
                int vCount = br.ReadInt32();
                int iCount = br.ReadInt32();
                var verts = new Vector3[vCount];
                var norms = new Vector3[vCount];
                var uvs = new Vector2[vCount];
                for (int v = 0; v < vCount; v++)
                    verts[v] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                for (int v = 0; v < vCount; v++)
                    norms[v] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                for (int v = 0; v < vCount; v++)
                    uvs[v] = new Vector2(br.ReadSingle(), br.ReadSingle());
                var indices = new int[iCount];
                for (int k = 0; k < iCount; k++)
                    indices[k] = (int)br.ReadUInt32();

                mesh = new Mesh
                {
                    name = nodeName,
                    indexFormat = vCount > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16
                };
                mesh.vertices = verts;
                mesh.normals = norms;
                mesh.uv = uvs;
                mesh.subMeshCount = 1;
                mesh.SetTriangles(indices, 0);
                mesh.RecalculateBounds();
                mesh.RecalculateTangents();
            }

            nodes[i] = new EmhNodeData
            {
                Name = nodeName,
                Parent = parent,
                Pos = pos,
                Rot = rot,
                Scale = scale,
                Mesh = mesh
            };
        }

        EmhCache[modelName] = nodes;
        return nodes;
    }

    internal static Material GetSharedEmMaterial()
    {
        if (sharedEmMaterial != null)
            return sharedEmMaterial;

        var template = Resources.Load<Material>("EmhSurface");
        var mat = template != null ? new Material(template) : new Material(GetLitShader());
        mat.name = "M_EM";
        mat.enableInstancing = true;
        var albedo = LoadTexture(EmhFolder + "/T_EM.png", linear: false);
        var metalSmooth = LoadTexture(EmhFolder + "/T_EM_MetalSmooth.png", linear: true);

        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", Color.white);
        if (albedo != null)
        {
            if (mat.HasProperty("_BaseMap"))
                mat.SetTexture("_BaseMap", albedo);
            if (mat.HasProperty("_MainTex"))
                mat.SetTexture("_MainTex", albedo);
        }
        if (metalSmooth != null)
        {
            if (mat.HasProperty("_MetallicGlossMap"))
                mat.SetTexture("_MetallicGlossMap", metalSmooth);
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
        }
        if (mat.HasProperty("_Metallic"))
            mat.SetFloat("_Metallic", 1f);
        if (mat.HasProperty("_Smoothness"))
            mat.SetFloat("_Smoothness", 1f);

        sharedEmMaterial = mat;
        return sharedEmMaterial;
    }

    internal static GameObject InstantiateEmb(string embFileName, string objectName, Transform parent,
        string overrideTextureFile = null, bool castShadows = true)
    {
        var loaded = LoadEmb(embFileName, overrideTextureFile);
        if (loaded == null)
            return null;

        var go = new GameObject(objectName);
        go.transform.SetParent(parent, false);
        var mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = loaded.Mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterials = loaded.Materials;
        mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        mr.receiveShadows = true;
        return go;
    }

    internal static LoadedModel LoadEmb(string embFileName, string overrideTextureFile = null)
    {
        string key = string.IsNullOrEmpty(overrideTextureFile) ? embFileName : $"{embFileName}|{overrideTextureFile}";
        if (Cache.TryGetValue(key, out var existing))
            return existing;

        byte[] data = ReadStreamingAssetBytes(embFileName);
        if (data == null || data.Length < 16 || Encoding.ASCII.GetString(data, 0, 4) != Magic)
            return null;

        Texture2D overrideTex = string.IsNullOrEmpty(overrideTextureFile) ? null : LoadTexture(overrideTextureFile);
        Shader shader = GetLitShader();

        using var ms = new MemoryStream(data, writable: false);
        using var br = new BinaryReader(ms, Encoding.UTF8);
        br.ReadBytes(4); // EMBM
        int version = br.ReadInt32();
        if (version != 1)
            return null;

        int vCount = br.ReadInt32();
        int sCount = br.ReadInt32();

        var verts = new Vector3[vCount];
        var norms = new Vector3[vCount];
        var uvs = new Vector2[vCount];
        for (int i = 0; i < vCount; i++)
            verts[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
        for (int i = 0; i < vCount; i++)
            norms[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
        for (int i = 0; i < vCount; i++)
            uvs[i] = new Vector2(br.ReadSingle(), br.ReadSingle());

        var mesh = new Mesh
        {
            name = Path.GetFileNameWithoutExtension(embFileName),
            indexFormat = vCount > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16
        };
        mesh.vertices = verts;
        mesh.normals = norms;
        mesh.uv = uvs;
        mesh.subMeshCount = sCount;

        var mats = new Material[sCount];
        for (int s = 0; s < sCount; s++)
        {
            ushort nameLen = br.ReadUInt16();
            string matName = Encoding.UTF8.GetString(br.ReadBytes(nameLen));
            float r = br.ReadSingle();
            float g = br.ReadSingle();
            float b = br.ReadSingle();
            float a = br.ReadSingle();
            float metallic = br.ReadSingle();
            float smoothness = br.ReadSingle();
            uint idxCount = br.ReadUInt32();
            var indices = new int[idxCount];
            for (int k = 0; k < idxCount; k++)
                indices[k] = (int)br.ReadUInt32();
            mesh.SetTriangles(indices, s);

            var mat = CreateMaterial(shader, matName, new Color(r, g, b, a), metallic, smoothness, overrideTex);
            mats[s] = mat;
        }

        mesh.RecalculateBounds();
        var model = new LoadedModel { Mesh = mesh, Materials = mats };
        Cache[key] = model;
        return model;
    }

    internal static Texture2D LoadTexture(string fileName) => LoadTexture(fileName, linear: false);

    internal static Texture2D LoadTexture(string fileName, bool linear)
    {
        string key = linear ? fileName + "|L" : fileName;
        if (TextureCache.TryGetValue(key, out var cached) && cached != null)
            return cached;

        byte[] bytes = ReadStreamingAssetBytes(fileName);
        if (bytes == null || bytes.Length == 0)
            return null;
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: true, linear: linear)
        {
            name = Path.GetFileNameWithoutExtension(fileName),
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Trilinear,
            anisoLevel = 8
        };
        if (!tex.LoadImage(bytes, markNonReadable: true))
        {
            UnityEngine.Object.Destroy(tex);
            return null;
        }
        TextureCache[key] = tex;
        return tex;
    }

    private static string NormalizeRelativePath(string fileName) =>
        string.IsNullOrEmpty(fileName) ? string.Empty : fileName.Replace('\\', '/').TrimStart('/');

    private static bool IsAndroidStreamingPath() =>
        Application.platform == RuntimePlatform.Android ||
        (!string.IsNullOrEmpty(Application.streamingAssetsPath) &&
         Application.streamingAssetsPath.Contains("://", StringComparison.Ordinal));

    internal static bool TryParseJarStreamingPath(string streamingPath, out string apkPath, out string entryPrefix)
    {
        apkPath = null;
        entryPrefix = "assets";
        if (string.IsNullOrEmpty(streamingPath))
            return false;

        const string JarPrefix = "jar:file://";
        if (!streamingPath.StartsWith(JarPrefix, StringComparison.OrdinalIgnoreCase))
            return false;

        string remainder = streamingPath.Substring(JarPrefix.Length);
        int bang = remainder.IndexOf("!/", StringComparison.Ordinal);
        string rawPath = bang >= 0 ? remainder.Substring(0, bang) : remainder;
        if (bang >= 0)
        {
            string rawEntry = remainder.Substring(bang + 2).Trim('/');
            if (!string.IsNullOrEmpty(rawEntry))
                entryPrefix = rawEntry;
        }

        if (string.IsNullOrEmpty(rawPath))
            return false;
        if (File.Exists(rawPath))
        {
            apkPath = rawPath;
            return true;
        }

        string unescaped = Uri.UnescapeDataString(rawPath);
        if (File.Exists(unescaped))
        {
            apkPath = unescaped;
            return true;
        }

        return false;
    }

    private static bool TryGetApkZipLocation(out string apkPath, out string entryPrefix)
    {
        if (TryParseJarStreamingPath(Application.streamingAssetsPath, out apkPath, out entryPrefix))
            return true;

        if (Application.platform == RuntimePlatform.Android &&
            !string.IsNullOrEmpty(Application.dataPath) &&
            File.Exists(Application.dataPath))
        {
            apkPath = Application.dataPath;
            entryPrefix = "assets";
            return true;
        }

        apkPath = null;
        entryPrefix = "assets";
        return false;
    }

    private static void ReleaseApkZipCacheUnlocked()
    {
        if (cachedApkZip != null)
        {
            cachedApkZip.Dispose();
            cachedApkZip = null;
        }
        cachedApkPath = null;
        cachedApkEntries = null;
        cachedApkHasCustomModels = false;
    }

    private static bool EnsureApkZipOpen(string apkPath)
    {
        if (cachedApkZip != null && string.Equals(cachedApkPath, apkPath, StringComparison.Ordinal))
            return true;

        ReleaseApkZipCacheUnlocked();
        FileStream fs = null;
        ZipArchive zip = null;
        try
        {
            fs = new FileStream(apkPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            zip = new ZipArchive(fs, ZipArchiveMode.Read, leaveOpen: false);
            fs = null;
            var entries = new HashSet<string>(StringComparer.Ordinal);
            bool hasCustomModels = false;
            foreach (var entry in zip.Entries)
            {
                string name = entry.FullName;
                entries.Add(name);
                if (!hasCustomModels &&
                    (name.IndexOf("/CustomModels/", StringComparison.Ordinal) >= 0 ||
                     name.StartsWith("assets/CustomModels/", StringComparison.Ordinal)))
                    hasCustomModels = true;
            }
            cachedApkPath = apkPath;
            cachedApkZip = zip;
            cachedApkEntries = entries;
            cachedApkHasCustomModels = hasCustomModels;
            zip = null;
            return true;
        }
        catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException)
        {
            zip?.Dispose();
            fs?.Dispose();
            ReleaseApkZipCacheUnlocked();
            return false;
        }
    }

    internal static bool ApkZipContainsEntry(string apkPath, string entryPath)
    {
        if (string.IsNullOrEmpty(apkPath) || string.IsNullOrEmpty(entryPath))
            return false;
        lock (ApkZipLock)
        {
            if (!EnsureApkZipOpen(apkPath))
                return false;
            return cachedApkEntries.Contains(entryPath);
        }
    }

    internal static byte[] TryReadFromApkZip(string apkPath, string entryPath)
    {
        if (string.IsNullOrEmpty(apkPath) || string.IsNullOrEmpty(entryPath))
            return null;
        lock (ApkZipLock)
        {
            if (!EnsureApkZipOpen(apkPath) || !cachedApkEntries.Contains(entryPath))
                return null;
            var entry = cachedApkZip.GetEntry(entryPath);
            if (entry == null)
                return null;
            using var stream = entry.Open();
            using var ms = new MemoryStream();
            stream.CopyTo(ms);
            return ms.ToArray();
        }
    }

    internal static void ReleaseApkZipCache()
    {
        lock (ApkZipLock)
            ReleaseApkZipCacheUnlocked();
    }

    private static byte[] TryReadViaUnityWebRequest(string normalizedRel)
    {
        if (string.IsNullOrEmpty(normalizedRel) || string.IsNullOrEmpty(Application.streamingAssetsPath))
            return null;

        string url = Application.streamingAssetsPath.TrimEnd('/') + "/" + SubFolder + "/" + normalizedRel;
        using var req = UnityWebRequest.Get(url);
        var op = req.SendWebRequest();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (!op.isDone && sw.ElapsedMilliseconds < 5000)
            System.Threading.Thread.Sleep(1);

        if (op.isDone && req.result == UnityWebRequest.Result.Success)
            return req.downloadHandler != null ? req.downloadHandler.data : null;

        return null;
    }

    private static bool StreamingAssetExists(string relativeFileName)
    {
        string rel = NormalizeRelativePath(relativeFileName);
        if (string.IsNullOrEmpty(rel))
            return false;

        if (!IsAndroidStreamingPath())
        {
            if (string.IsNullOrEmpty(Application.streamingAssetsPath))
                return false;
            string p = Path.Combine(Application.streamingAssetsPath, SubFolder, rel.Replace('/', Path.DirectorySeparatorChar));
            return File.Exists(p);
        }

        if (TryGetApkZipLocation(out string apkPath, out string entryPrefix))
        {
            bool hasCustomModels;
            lock (ApkZipLock)
                hasCustomModels = EnsureApkZipOpen(apkPath) && cachedApkHasCustomModels;
            if (hasCustomModels)
                return ApkZipContainsEntry(apkPath, entryPrefix + "/" + SubFolder + "/" + rel);
        }

        return TryReadViaUnityWebRequest(rel) != null;
    }

    private static byte[] ReadStreamingAssetBytes(string relativeFileName)
    {
        string rel = NormalizeRelativePath(relativeFileName);
        if (string.IsNullOrEmpty(rel))
            return null;

        if (!IsAndroidStreamingPath())
        {
            if (string.IsNullOrEmpty(Application.streamingAssetsPath))
                return null;
            string p = Path.Combine(Application.streamingAssetsPath, SubFolder, rel.Replace('/', Path.DirectorySeparatorChar));
            return File.Exists(p) ? File.ReadAllBytes(p) : null;
        }

        if (TryGetApkZipLocation(out string apkPath, out string entryPrefix))
        {
            byte[] zipBytes = TryReadFromApkZip(apkPath, entryPrefix + "/" + SubFolder + "/" + rel);
            if (zipBytes != null)
                return zipBytes;
        }

        return TryReadViaUnityWebRequest(rel);
    }

    private static Shader GetLitShader()
    {
        if (cachedShader != null)
            return cachedShader;
        var worldMaterial = Resources.Load<Material>("NeighborhoodSurface");
        cachedShader = worldMaterial != null ? worldMaterial.shader : Shader.Find("Universal Render Pipeline/Lit");
        return cachedShader;
    }

    private static Material CreateMaterial(Shader shader, string name, Color baseColor, float metallic, float smoothness,
        Texture2D overrideTex)
    {
        var mat = new Material(shader) { name = name };
        // Convert linear glTF PBR color to sRGB-friendly URP BaseColor so champagne/red/blue tones read vibrantly.
        Color displayColor = overrideTex != null
            ? Color.white
            : new Color(Mathf.LinearToGammaSpace(baseColor.r), Mathf.LinearToGammaSpace(baseColor.g),
                Mathf.LinearToGammaSpace(baseColor.b), baseColor.a);
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", displayColor);
        if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", displayColor);
        if (overrideTex != null)
        {
            if (mat.HasProperty("_BaseMap"))
                mat.SetTexture("_BaseMap", overrideTex);
            if (mat.HasProperty("_MainTex"))
                mat.SetTexture("_MainTex", overrideTex);
        }
        if (mat.HasProperty("_Metallic"))
            mat.SetFloat("_Metallic", metallic);
        if (mat.HasProperty("_Smoothness"))
            mat.SetFloat("_Smoothness", smoothness);
        return mat;
    }
}
