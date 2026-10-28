using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace OritasySeries;

/// <summary>
/// SSB1 pack next to a DLL. No asset folders in plugins.
/// kind: 1 bin, 2 txt, 3 png, 4 obj, 5 assetbundle.
/// </summary>
public sealed class SsBag
{
    public const uint Magic = 0x31425353;
    string _file;
    readonly Dictionary<string, Ent> Map = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, Texture2D> TexCache = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, Mesh> MeshCache = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, AssetBundle> Bundles = new(StringComparer.OrdinalIgnoreCase);
    readonly HashSet<string> BundleMiss = new(StringComparer.OrdinalIgnoreCase);

    struct Ent
    {
        public byte Kind;
        public int Off, Len;
    }

    public string FilePath => _file;
    public int Count => Map.Count;
    public IEnumerable<string> Names
    {
        get
        {
            foreach (string name in Map.Keys)
                if (name.IndexOf('/') >= 0)
                    yield return name;
        }
    }
    public bool Ok => _file != null && Map.Count > 0;

    public static SsBag OpenBeside(string dllOrDir, string fileName)
    {
        if (string.IsNullOrEmpty(dllOrDir) || string.IsNullOrEmpty(fileName))
            return new SsBag();
        string dir = File.Exists(dllOrDir) ? Path.GetDirectoryName(dllOrDir) : dllOrDir;
        if (string.IsNullOrEmpty(dir)) return new SsBag();
        string a = Path.Combine(dir, fileName);
        string stem = Path.GetFileNameWithoutExtension(fileName);
        string b = Path.Combine(dir, stem, fileName);
        if (File.Exists(a)) return Load(a);
        if (File.Exists(b)) return Load(b);
        return new SsBag();
    }

    public static SsBag Open(string path) => File.Exists(path) ? Load(path) : new SsBag();

    static SsBag Load(string path)
    {
        SsBag bag = new() { _file = path };
        using FileStream fs = File.OpenRead(path);
        using BinaryReader br = new(fs);
        if (br.ReadUInt32() != Magic) return bag;
        int n = br.ReadInt32();
        for (int i = 0; i < n; i++)
        {
            string name = br.ReadString();
            byte kind = br.ReadByte();
            int off = br.ReadInt32();
            int len = br.ReadInt32();
            Ent ent = new() { Kind = kind, Off = off, Len = len };
            bag.Map[name] = ent;
            int slash = name.LastIndexOf('/');
            if (slash < 0) slash = name.LastIndexOf('\\');
            if (slash >= 0)
            {
                string baseName = name.Substring(slash + 1);
                if (baseName.Length > 0 && !bag.Map.ContainsKey(baseName))
                    bag.Map[baseName] = ent;
            }
        }
        return bag;
    }

    public bool Has(string name) => Try(name, out _);

    /// <summary>Byte length of an entry, or -1.</summary>
    public int Size(string name) => Try(name, out Ent e) ? e.Len : -1;

    public byte[] Bytes(string name)
    {
        if (!Try(name, out Ent e) || string.IsNullOrEmpty(_file)) return null;
        using FileStream fs = File.OpenRead(_file);
        fs.Seek(e.Off, SeekOrigin.Begin);
        byte[] buf = new byte[e.Len];
        int n = 0;
        while (n < e.Len)
        {
            int r = fs.Read(buf, n, e.Len - n);
            if (r <= 0) break;
            n += r;
        }
        return buf;
    }

    bool Try(string name, out Ent e)
    {
        e = default;
        if (string.IsNullOrEmpty(name)) return false;
        if (Map.TryGetValue(name, out e)) return true;
        string n = name.Replace('\\', '/');
        if (!ReferenceEquals(n, name) && Map.TryGetValue(n, out e)) return true;
        int slash = n.LastIndexOf('/');
        return slash >= 0 && Map.TryGetValue(n.Substring(slash + 1), out e);
    }

    public string Text(string name)
    {
        byte[] b = Bytes(name);
        return b == null ? null : System.Text.Encoding.UTF8.GetString(b);
    }

    public Texture2D Tex(string name)
    {
        if (TexCache.TryGetValue(name, out Texture2D hit) && hit != null) return hit;
        byte[] b = Bytes(name);
        if (b == null) return null;
        Texture2D t = new(2, 2, TextureFormat.RGBA32, false);
        if (!ImageConversion.LoadImage(t, b, true)) { UnityEngine.Object.Destroy(t); return null; }
        TexCache[name] = t;
        return t;
    }

    public Mesh Obj(string name)
    {
        if (MeshCache.TryGetValue(name, out Mesh hit) && hit != null) return hit;
        string src = Text(name);
        if (string.IsNullOrEmpty(src)) return null;
        Mesh m = ParseObj(src);
        if (m != null) MeshCache[name] = m;
        return m;
    }

    public AssetBundle Bundle(string name)
    {
        if (Bundles.TryGetValue(name, out AssetBundle hit) && hit != null) return hit;
        // A failed LoadFromMemory does not succeed on the next frame. Retrying reads the
        // whole entry off disk again, which is a hitch every frame once another mod already
        // holds the same bundle.
        if (BundleMiss.Contains(name)) return null;
        byte[] b = Bytes(name);
        if (b == null)
        {
            BundleMiss.Add(name);
            return null;
        }
        AssetBundle ab = AssetBundle.LoadFromMemory(b);
        if (ab != null) Bundles[name] = ab;
        else BundleMiss.Add(name);
        return ab;
    }

    public T Asset<T>(string bundle, string asset) where T : UnityEngine.Object
    {
        AssetBundle ab = Bundle(bundle);
        return ab == null ? null : ab.LoadAsset<T>(asset);
    }

    static Mesh ParseObj(string src)
    {
        var v = new List<Vector3>(256);
        var idx = new List<int>(512);
        string[] lines = src.Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            string s = lines[i].Trim();
            if (s.Length < 3) continue;
            if (s[0] == 'v' && s[1] == ' ')
            {
                string[] p = s.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (p.Length >= 4)
                    v.Add(new Vector3(F(p[1]), F(p[2]), F(p[3])));
            }
            else if (s[0] == 'f' && s[1] == ' ')
            {
                string[] p = s.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                int a = Face(p, 1), b = Face(p, 2);
                for (int k = 3; k < p.Length; k++)
                {
                    int c = Face(p, k);
                    if (a > 0 && b > 0 && c > 0)
                    {
                        idx.Add(a - 1); idx.Add(b - 1); idx.Add(c - 1);
                    }
                    b = c;
                }
            }
        }
        if (v.Count == 0 || idx.Count == 0) return null;
        Mesh m = new() { name = "ssbag" };
        m.SetVertices(v);
        m.SetTriangles(idx, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    static int Face(string[] p, int i)
    {
        if (i >= p.Length) return 0;
        string t = p[i];
        int sl = t.IndexOf('/');
        return int.TryParse(sl < 0 ? t : t.Substring(0, sl), out int n) ? n : 0;
    }

    static float F(string s) => float.TryParse(s, System.Globalization.NumberStyles.Float,
        System.Globalization.CultureInfo.InvariantCulture, out float v) ? v : 0f;
}
