namespace OritasySS;

static class Bag
{
    public static SsBag Core { get; private set; }

    public static void Open()
    {
        Core = SsBag.OpenBeside(Assembly.GetExecutingAssembly().Location, "OritasySS.ssbag");
    }

    public static string FilePath => Core != null ? Core.FilePath : null;
    public static int Count => Core != null ? Core.Count : 0;
    public static bool Has(string name) => Core != null && Core.Has(name);
    public static int Size(string name) => Core != null ? Core.Size(name) : -1;
    public static byte[] Bytes(string name) => Core != null ? Core.Bytes(name) : null;
    public static string Text(string name) => Core != null ? Core.Text(name) : null;
    public static Texture2D Tex(string name) => Core != null ? Core.Tex(name) : null;
    public static Mesh Obj(string name) => Core != null ? Core.Obj(name) : null;
    public static AssetBundle Bundle(string name) => Core != null ? Core.Bundle(name) : null;
    public static T Asset<T>(string bundle, string asset) where T : UnityEngine.Object =>
        Core != null ? Core.Asset<T>(bundle, asset) : null;
}
