namespace OritasySS;

/// <summary>
/// Public face for series mods. Companions talk through SsLink reflection, not a hard reference.
/// </summary>
public static class Ss
{
    public const string Guid = Pack.Guid;
    public static bool Present => true;
    public static SsBag Bag => OritasySS.Bag.Core;

    public static Aircraft Ac() => World.Ac();
    public static Camera Cam() => World.Cam();
    public static bool GearDown(Aircraft ac) => World.GearDown(ac);

    public static bool Airbase(Aircraft ac, out Vector3 center, out float radius, out Vector3 touch, out Vector3 dir) =>
        World.Airbase(ac, out center, out radius, out touch, out dir);

    public static bool Ccip(Aircraft ac, out Vector3 point)
    {
        point = default;
        if (ac == null) return false;
        Vector3 vel = ac.rb != null ? ac.rb.velocity : ac.transform.forward * 200f;
        Impact hit = OritasySS.Ccip.Simulate(new Ballistics
        {
            Pos = ac.transform.position,
            Vel = vel,
            DragK = 0.00008f,
            GravMult = 1f,
            Mass = 20f,
        });
        if (!hit.Hit) return false;
        point = hit.Point;
        return true;
    }

    public static bool Ils(Aircraft ac, out float loc, out float gs, out bool gsOk)
    {
        loc = gs = 0f;
        gsOk = false;
        if (ac == null || !World.Airbase(ac, out _, out _, out Vector3 touch, out Vector3 dir))
            return false;
        IlsResult r = OritasySS.Ils.Evaluate(ac.transform.position, ac.radarAlt, touch, dir);
        loc = r.LocDots;
        gs = r.GsDots;
        gsOk = r.GsValid;
        return true;
    }

    public static float Bearing(Vector3 o, Quaternion q, Vector3 p) => Radar.BearingDeg(o, q, p);
    public static float Range(Vector3 a, Vector3 b) => Radar.RangeM(a, b);
    public static float Strength(bool radar, float rng, float max) => Radar.Strength(radar, rng, max);
    public static Vector2 Polar(Vector2 c, float r, float brg, float t) => RadarMfd.Polar(c, r, brg, t);

    public static void ChasePose(Vector3 origin, Vector3 fwd, Vector3 up, Vector3 vel, out Vector3 pos, out Quaternion rot) =>
        Chase.ChasePose(origin, fwd, up, vel, out pos, out rot);

    public static int Heading(float eulerY) => Chase.HeadingInt(eulerY);
    public static float StatusWidth(float w) => Chase.StatusWidth(w);

    public static int Xp => Career.Xp;
    public static int Kills => Career.Kills;
    public static int Hits => Career.Hits;
    public static int Level => CareerXp.LevelFromXp(Career.Xp);
    public static float WearHealth => WearSim.Pilot;
    public static float HuntR => Cfg.HuntR;
    public static float HuntAng => Cfg.HuntAng;
    public static bool Hud3 => Cfg.Hud3;
    public static bool CamOn => Cfg.CamOn;
    public static bool ChaseOn => Cfg.ChaseOn;
    public static bool RwrOn => Cfg.RwrOn;
    public static bool WearOn => Cfg.WearOn;
    public static bool EmpOn => Cfg.EmpOn;
    public static bool AgmOn => Cfg.AgmOn;
    public static bool EmpLocal => Emp.Local;
    public static bool ArmorOn => Cfg.ArmorOn;
    public static bool WsoOn => Cfg.WsoOn;
    public static bool AiOn => Cfg.AiOn;
    public static bool FlashOn => Visor.On;
    public static bool RadioOn => Cfg.RadioOn;
    public static bool ApOn => Cfg.ApOn;
    public static bool GuardOn => Cfg.GuardOn;
    public static bool F9On => Cfg.F9On;
    public static bool Iff => Cfg.Iff;
    public static bool Mm => Cfg.Mm;
    public static KeyCode Mitl => Cfg.Mitl;
    public static KeyCode CamKey => Cfg.Cam;
    public static KeyCode F2 => Cfg.F2;
    public static KeyCode Hop => Cfg.Hop;
    public static KeyCode F9 => Cfg.F9;

    public static void NoteHit(Component c) => Career.NoteHit(c);
    public static void NoteKill(bool air, bool missile, bool ground, bool navy) => Career.NoteKill(air, missile, ground, navy);
    public static void Say(string s) => Radio.Say(s);
    public static void Flash() => Ops.Flash();
    public static string CraftName(Aircraft ac) => Xe.Label(ac);
    public static float ThrustMul(string n) => Identity.ThrustMul(n, Cfg.PowerMul);
    public static bool Taken(string guid) => Host.Taken(guid);
    public static bool Veyrn => Host.Taken(SsIds.Veyrn);
    public static bool Ash => Host.Taken(SsIds.Ash);
}
