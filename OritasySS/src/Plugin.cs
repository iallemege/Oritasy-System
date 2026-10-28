using BepInEx;
using BepInEx.Configuration;

[assembly: AssemblyFileVersion(OritasySS.Pack.FileVersion)]
[assembly: AssemblyInformationalVersion(OritasySS.Pack.Version)]
[assembly: AssemblyProduct(OritasySS.Pack.Product)]

namespace OritasySS;

[BepInPlugin(Pack.Guid, Pack.Name, Pack.Version)]
[BepInDependency(Bia.Guid, Bia.MinVersion)]
[BepInDependency(LegacyCore.Guid, BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency(LegacyCore.OldGuid, BepInDependency.DependencyFlags.SoftDependency)]
[DefaultExecutionOrder(40000)]
public sealed class Plugin : BaseUnityPlugin
{
    Harmony _harmony;
    ServiceHub _hub;
    Watch _watch;
    int _frame;
    string _legacyFile;

    void Awake()
    {
        // Old Oritasy_*.dll patches the same game methods and owns the same F-keys.
        _legacyFile = LegacyCore.Find();
        if (_legacyFile != null)
        {
            Logger.LogError($"{Pack.Name} {Pack.Version} dormant: old Oritasy core is loaded ({_legacyFile}). "
                + "Remove it (or rename to .off) from BepInEx\\plugins and restart.");
            return;
        }
        Bag.Open();
        Cfg.Bind(Config);
        Net.Init();
        Lang.Load();
        Profile.Load();
        if (Cfg.BootOn) Tips.Arm(Cfg.SplashSec);
        _watch = new Watch();
        _hub = new ServiceHub(new IService[] { _watch });
        _harmony = new Harmony(Pack.Guid);
        Talk.Harmony = _harmony;
        PatchSafe(_harmony);
        string bad = SelfCheck();
        if (bad == null) Logger.LogInfo($"{Pack.Name} {Pack.Version} bag={Bag.Count} hub={_hub.Count}");
        else Logger.LogWarning("OritasySS self-check failed: " + bad);
    }

    void Update()
    {
        if (_legacyFile != null) return;
        _frame++;
        if (Scene.Menu)
        {
            Host.Tick();
            return;
        }
        _hub.Tick(new Frame(_frame, Time.unscaledDeltaTime), 4);
        Host.Tick();
    }

    void FixedUpdate()
    {
        if (_legacyFile != null || Scene.Menu) return;
        Host.Fixed();
    }
    void LateUpdate()
    {
        if (_legacyFile != null) return;
        if (Tips.Blocks || Host.AircraftSelect || (!Theater.MapKeys && !Wing.RingOpen && !Reply.RingOpen))
        {
            Sheet.Hide();
            return;
        }
        Sheet.Begin();
        Theater.DrawMap();
        Wing.DrawRing();
        Reply.DrawRing();
        Sheet.End();
    }

    void OnGUI()
    {
        if (_legacyFile == null)
        {
            Host.Draw();
            return;
        }
        if (!Scene.Menu) return;
        GUI.Box(new Rect(20f, 20f, 620f, 58f),
            $"{Pack.Product} {Pack.Version} is OFF: old Oritasy core is also installed.\n"
            + $"Remove BepInEx\\plugins\\{_legacyFile} (or rename it to .off), then restart.");
    }

    void OnApplicationQuit()
    {
        if (_legacyFile != null) return;
        try { Campaign.Quit(); } catch (Exception e) { Logger.LogWarning("campaign quit save: " + e.Message); }
    }

    void OnDestroy()
    {
        if (_legacyFile != null) return;
        Profile.Flush();
        Vox.Flush();
        _harmony?.UnpatchSelf();
    }

    void PatchSafe(Harmony h)
    {
        Type[] types = typeof(Plugin).Assembly.GetTypes();
        for (int i = 0; i < types.Length; i++)
        {
            Type t = types[i];
            try
            {
                if (t.GetCustomAttributes(typeof(HarmonyPatch), true).Length == 0)
                    continue;
                h.CreateClassProcessor(t).Patch();
            }
            catch (Exception ex)
            {
                Logger.LogWarning("skip patch " + t.Name + ": " + ex.Message);
            }
        }
    }

    /// <returns>Null when every formula answers as expected, otherwise the first that did not.</returns>
    static string SelfCheck()
    {
        if (HighAlt.ThrustWant(10000f, 1f, false, true) < 9000f) return "HighAlt";
        if (NukeResist.Factor(UnitTier.Ship, 1f, 1f, true) > 0.4f) return "NukeResist";
        if (!Ils.Evaluate(new Vector3(0f, 200f, -2000f), 180f, Vector3.zero, Vector3.forward).GsValid) return "Ils";
        if (CareerXp.LevelFromXp(0) != 1) return "CareerXp";
        if (Guide.Resolve(false, false, false) != GuidePath.FullAim) return "Guide";
        if (Radar.RangeM(Vector3.zero, new Vector3(3f, 100f, 4f)) < 4f) return "Radar";
        if (Hunt.Score(Vector3.zero, new Vector3(0f, 0f, 100f), Vector3.forward, 0.5f, 2000f, 0f) > 200f) return "Hunt";
        if (OverpenMath.Decide(false, false, false, false, true, 1f, 0.3f, 200f, 0, 3, true, false, false, false, false) != Overpen.Kinetic)
            return "Overpen";
        FleetTune coin = Envelope.Tune("CI-22", 4f, 0.5f, 2f, 9f, 200f, 100f, 80f, 70f, 80f, 800f);
        if (coin.Thrust < 7.9f || coin.G > 7.1f || Identity.Kind("FS-12 Revoker") != XeKind.Fs12)
            return "Envelope";
        var hit = Ccip.Simulate(new Ballistics
        {
            Pos = new Vector3(0f, 1000f, 0f), Vel = new Vector3(0f, 0f, 200f),
            DragK = 0.0001f, GravMult = 1f, Mass = 20f,
        });
        if (!hit.Hit) return "Ccip";
        if (Armor.Resolve(10, 10, Wep.Cannon) != Hit.Pen) return "Armor";
        if (Armor.PierceMul(Hit.Bounce) != 0f) return "PierceMul";
        if (AgmT.FollowLock(120f, 6) != 6 || Wear.Mul("e0.ab") < 1.5f) return "AgmT/Wear";
        int gate = 0;
        if (MathF.Abs(RevGate.Apply(0.2f, -0.02f, -1f, ref gate)) > 0.001f || gate != 1) return "RevGate";
        Fatigue.Note(7, Hit.Pen, 10, 10);
        if (Fatigue.Eff(10, 7) >= 10) return "Fatigue";
        return Budget.PersistCap(PerfTier.Low) == 80 ? null : "Budget";
    }
}

/// <summary>The pre-remake combined Oritasy_0.0.9.*.dll (CI22XE + WeXon).</summary>
static class LegacyCore
{
    public const string Guid = "com.iallemege.oritasy";
    public const string OldGuid = "com.qiaochen.oritasy";

    /// <returns>DLL file name of the loaded old core, or null.</returns>
    public static string Find()
    {
        try
        {
            if (Chainloader.PluginInfos == null) return null;
            foreach (string g in new[] { Guid, OldGuid })
            {
                if (!Chainloader.PluginInfos.TryGetValue(g, out PluginInfo info) || info == null) continue;
                string loc = info.Location;
                return string.IsNullOrEmpty(loc) ? g : Path.GetFileName(loc);
            }
        }
        catch { }
        return null;
    }
}

/// <summary>
/// BIA 1.0.25(SS), the hard prerequisite: a sub framework on BIA 1.0.25 (bia.runtime) that runs the
/// pre-launch checks in BIA's load panel. OritasySS depends on it, it depends on the runtime.
/// </summary>
static class Bia
{
    public const string Guid = "bia.runtime.ss";
    public const string RuntimeGuid = "bia.runtime";
    public const string MinVersion = "1.0.25";
    const float PanelCap = 9f;
    static PropertyInfo _visible;
    static bool _looked;

    /// <summary>"BIA 1.0.25(SS)", the sub framework as loaded.</summary>
    public static string Loaded => Named(Guid);

    /// <summary>"BIA Runtime 1.0.25", the runtime under it.</summary>
    public static string Runtime => Named(RuntimeGuid);

    /// <summary>A plugin's name, with its version when the name does not already carry it.</summary>
    static string Named(string guid)
    {
        try
        {
            if (Chainloader.PluginInfos != null && Chainloader.PluginInfos.TryGetValue(guid, out PluginInfo info) && info?.Metadata != null)
            {
                string n = info.Metadata.Name ?? "", v = info.Metadata.Version?.ToString() ?? "";
                return n.IndexOf(v, StringComparison.Ordinal) >= 0 ? n : n + " " + v;
            }
        }
        catch { }
        return "";
    }

    /// <summary>The BIA pre-launch panel is still up (capped so a stuck panel never holds the boot).</summary>
    public static bool Holding
    {
        get
        {
            if (Time.realtimeSinceStartup > PanelCap) return false;
            if (!_looked)
            {
                _looked = true;
                try { _visible = Type.GetType("BIA.BIALoadScreen, BIA.Runtime")?.GetProperty("Visible", BindingFlags.Public | BindingFlags.Static); }
                catch { _visible = null; }
            }
            try { return _visible != null && (bool)_visible.GetValue(null); }
            catch { return false; }
        }
    }
}

public static class Pack
{
    public const string Guid = "com.iallemege.oritassyss";
    public const string Name = "OritasySS";
    public const string Version = "0.1";
    public const string FileVersion = "0.1.0.0";
    public const string Product = "Oritasy System Sanctuary";
}
