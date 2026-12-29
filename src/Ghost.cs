using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.SceneManagement;

// A see-through car that follows a recorded drive. The recording is the player's own best or last lap.
public partial class XFPerfFix
{
    // One moment of a drive. Small enough to send twenty times a second.
    struct Trace
    {
        public float t; public Vector3 pos, speed; public Quaternion rot; public byte flags;   // flags: 1 boosting
        public const int Size = 4 + 12 + 6 + 8 + 1;
        public void Write(BinaryWriter w) { w.Write(t); w.Write(pos.x); w.Write(pos.y); w.Write(pos.z); w.Write(Mathf.FloatToHalf(speed.x)); w.Write(Mathf.FloatToHalf(speed.y)); w.Write(Mathf.FloatToHalf(speed.z)); w.Write((short)(rot.x * 32767)); w.Write((short)(rot.y * 32767)); w.Write((short)(rot.z * 32767)); w.Write((short)(rot.w * 32767)); w.Write(flags); }
        public static Trace Read(BinaryReader r) { var s = new Trace { t = r.ReadSingle(), pos = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()), speed = new Vector3(Mathf.HalfToFloat(r.ReadUInt16()), Mathf.HalfToFloat(r.ReadUInt16()), Mathf.HalfToFloat(r.ReadUInt16())) }; var q = new Quaternion(r.ReadInt16() / 32767f, r.ReadInt16() / 32767f, r.ReadInt16() / 32767f, r.ReadInt16() / 32767f); s.rot = q.x == 0 && q.y == 0 && q.z == 0 && q.w == 0 ? Quaternion.identity : Quaternion.Normalize(q); s.flags = r.ReadByte(); return s; }
        public static Trace Of(CarPhysics c, float t) { return new Trace { t = t, pos = c.rigid.position, rot = c.rigid.rotation, speed = c.rigid.linearVelocity, flags = (byte)(c.Boosting ? 1 : 0) }; }
        // Between two moments along a curve that fits both speeds, so twenty moments a second look smooth at full speed.
        public static Trace Between(Trace a, Trace b, float t)
        {
            float d = b.t - a.t; if (d <= 0.0001f) return b; float k = Mathf.Clamp01((t - a.t) / d), k2 = k * k, k3 = k2 * k; var pos = (2 * k3 - 3 * k2 + 1) * a.pos + (k3 - 2 * k2 + k) * d * a.speed + (-2 * k3 + 3 * k2) * b.pos + (k3 - k2) * d * b.speed; return new Trace { t = t, pos = pos, speed = Vector3.Lerp(a.speed, b.speed, k), rot = Quaternion.Slerp(a.rot, b.rot, k), flags = k < 0.5f ? a.flags : b.flags };
        }
    }
    class Drive
    {
        public string track = "", car = "", driver = ""; public float lap, o2 = -1; public float[] state; public List<Trace> way = new List<Trace>(); int at;
        public bool At(float t, out Trace s)
        {
            s = default(Trace); if (way.Count < 2 || t < way[0].t - 0.001f || t > way[way.Count - 1].t) return false; if (at >= way.Count - 1 || way[at].t > t) at = 0; while (at < way.Count - 2 && way[at + 1].t < t) at++; s = Trace.Between(way[at], way[at + 1], t); return true;
        }
        public byte[] ToBytes() { using (var m = new MemoryStream()) using (var w = new BinaryWriter(m)) { w.Write(0x31474658); w.Write(track); w.Write(car); w.Write(driver); w.Write(lap); w.Write(way.Count); foreach (var s in way) s.Write(w); w.Write(o2); if (state != null) { w.Write(state.Length); foreach (float q in state) w.Write(q); } w.Flush(); return m.ToArray(); } }
        public static Drive From(byte[] b)
        {
            try { using (var m = new MemoryStream(b)) using (var r = new BinaryReader(m)) { if (r.ReadInt32() != 0x31474658) return null; var d = new Drive { track = r.ReadString(), car = r.ReadString(), driver = r.ReadString(), lap = r.ReadSingle() }; int n = r.ReadInt32(); if (n < 0 || n > 100000 || (m.Length - m.Position) < (long)n * Trace.Size) return null; for (int i = 0; i < n; i++) { var s = Trace.Read(r); if (!(s.pos.sqrMagnitude < 1e12f) || !(s.speed.sqrMagnitude < 4e6f) || !(Mathf.Abs(s.t) < 1e5f) || i > 0 && s.t < d.way[i - 1].t || float.IsNaN(s.rot.x + s.rot.y + s.rot.z + s.rot.w)) return null; d.way.Add(s); } if (!(d.lap > 0 && d.lap < 36000)) return null; if (m.Length - m.Position >= 4) d.o2 = r.ReadSingle(); if (m.Length - m.Position >= 4) { int k = r.ReadInt32(); if (k > 0 && k <= 64 && m.Length - m.Position >= k * 4) { d.state = new float[k]; for (int i = 0; i < k; i++) d.state[i] = r.ReadSingle(); if (d.state.Any(q => float.IsNaN(q) || float.IsInfinity(q))) d.state = null; } } if (float.IsNaN(d.o2) || float.IsInfinity(d.o2)) d.o2 = -1; return d; } } catch { return null; }   // damaged or from somewhere else: no ghost, no harm
        }
    }

    static ConfigEntry<int> GhostShow; static readonly string[] ghostNames = { "OFF", "MY BEST LAP", "MY LAST LAP" }; static string GhostFolder { get { return Path.Combine(BepInEx.Paths.BepInExRootPath, "Ghosts"); } }
    static Drive ghostLast, recording;
    // Two best laps for every track: one from standing still, one that crosses the line at full speed. Against the wrong one there is no race: it would be passed at once, or never seen again.
    static readonly BestLaps bests = new BestLaps(); static bool flyNow, ghostJoined; static Drive ghostOf; static float ghostShift, nextJoin; static bool Flying(Drive d) { return d != null && d.way.Count > 0 && d.way[0].speed.magnitude > 25f; }
    // The one to race: this car's lap of the same kind, then its other kind, then the fastest in any car.
    static Drive ghostBest { get { if (GhostAnyCar.Value) return bests.Fastest(flyNow) ?? bests.Fastest(!flyNow); return bests.Of(flyNow, carNow) ?? bests.Of(!flyNow, carNow) ?? bests.Fastest(flyNow) ?? bests.Fastest(!flyNow); } set { if (value == null) bests.all.Clear(); else bests.Take(value); } }
    static string ghostTrack; static GhostCar ghost; static float lapClock, nextTrace; static int lapSeen = -1; static bool lapClean, testLaps, wentBack; const float TraceEvery = 0.05f;
    static string GhostName(string track) { return string.Concat(track.Split(Path.GetInvalidFileNameChars())); }
    static string GhostFile(string track, bool fly, string car) { return Path.Combine(GhostFolder, GhostName(track) + " [" + GhostName(car.Replace(',', '.')) + "]" + (fly ? " (flying)" : "") + ".xfg"); }

    // ------------------------------------------------------------ a best lap for every car
    static ConfigEntry<bool> GhostAnyCar; static string carNow = "0,0"; static CarObjectInteraction carNowOf;
    class BestLaps
    {
        public readonly Dictionary<string, Drive> all = new Dictionary<string, Drive>(); static string Key(bool fly, string car) { return (fly ? "F" : "S") + car; }
        public Drive Of(bool fly, string car) { Drive d; return all.TryGetValue(Key(fly, car), out d) ? d : null; }
        public Drive Fastest(bool fly) { Drive best = null; foreach (var q in all) if (q.Key[0] == (fly ? 'F' : 'S') && (best == null || q.Value.lap < best.lap)) best = q.Value; return best; }
        public void Take(Drive d) { var had = Of(Flying(d), d.car); if (had == null || d.lap < had.lap) all[Key(Flying(d), d.car)] = d; }
        public void Drop(string car) { all.Remove(Key(false, car)); all.Remove(Key(true, car)); }
        // What the times are compared with: this car's own best lap, or the fastest of all, as chosen.
        public Drive this[int fly] { get { return GhostAnyCar.Value ? Fastest(fly == 1) : Of(fly == 1, carNow); } }
    }
    static void LoadLaps(string track)
    {
        ghostTrack = track; ghostLast = recording = null; lapSeen = -1; ghostOf = null; ReadLaps(track); LoadBoard(track);
    }
    static void ReadLaps(string track)
    {
        bests.all.Clear(); try { if (Directory.Exists(GhostFolder)) foreach (var f in Directory.GetFiles(GhostFolder, "*.xfg").Where(q => Path.GetFileName(q).StartsWith(GhostName(track)))) { var d = Drive.From(File.ReadAllBytes(f)); if (d != null && d.track == track && d.way.Count >= 20 && d.lap > 0) bests.Take(d); } } catch (Exception e) { I.Logger.LogError("Ghost: " + e.Message); }
    }
    // The car being driven, as its place in the game's car list. In the game's own time trial only its names are known.
    static string CarKey(CarObjectInteraction me)
    {
        if (practice) return carPrefabKey ?? PickedKey;   /* the car on the track, not one picked for later */ string car = (me.CarName ?? "").Trim(), who = (me.PilotName ?? "").Trim(); for (int x = 0; x < carNames.Length; x++) for (int y = 0; y < carNames[x].Length; y++) if (!(x == 0 && y == 5) && CarPart(x, y, 0) == car && CarPart(x, y, 1) == who) return x + "," + y; return car + " " + who;
    }
    static readonly Dictionary<string, string> carWords = new Dictionary<string, string>(); static string CarWords(string key) { string w; if (key == null) return CarWords0(key); if (!carWords.TryGetValue(key, out w)) { w = CarWords0(key); carWords[key] = w; } return w; }
    static string CarWords0(string key) { var v = (key ?? "").Split(','); int x, y; return v.Length == 2 && int.TryParse(v[0], out x) && int.TryParse(v[1], out y) && x >= 0 && x < carNames.Length && y >= 0 && y < carNames[x].Length ? x == 0 && y == 5 ? "story car" : CarLabel(x, y) : key; }
    // The ghost looks like the car it was driven in. Its shape is read from the game's car menu once, before the start if possible.
    static readonly Dictionary<string, GameObject> ghostLooks = new Dictionary<string, GameObject>(); static string lookAsked; static GameObject ghostLook;
    static GameObject LookOf(string key, CarObjectInteraction me) { if (key == null || key == carNow) return me.gameObject; GameObject o; if (ghostLooks.TryGetValue(key, out o)) return o != null ? o : me.gameObject; if (lookAsked == null && !sceneBusy && !travelling && !swapping) { lookAsked = key; I.StartCoroutine(I.FetchLook(key)); } return me.gameObject; }
    IEnumerator FetchLook(string key)
    {
        GameObject look = null; var v = key.Split(','); int x, y; if (v.Length == 2 && int.TryParse(v[0], out x) && int.TryParse(v[1], out y) && x >= 0 && y >= 0) yield return ReadScene(SceneUtility.GetBuildIndexByScenePath("MENU - CAR SELECT") >= 0 ? SceneUtility.GetBuildIndexByScenePath("MENU - CAR SELECT") : 2, scene => { var m = scene.GetRootGameObjects().SelectMany(q => q.GetComponentsInChildren<CarSelectMenu>(true)).FirstOrDefault(); if (m != null && x < m.CarsList.Count && y < m.CarsList[x].Cars.Count) look = m.CarsList[x].Cars[y].BasePrefabs; }); ghostLooks[key] = look; lookAsked = null;
    }
    // With only the other kind of lap to race against, the ghost waits until both are at the same place with about the same speed, and drives on beside you from there.
    static void JoinGhost(Drive d, CarPhysics c)
    {
        if (Time.unscaledTime < nextJoin || rewinding || lapClock < 0.5f) return; nextJoin = Time.unscaledTime + 0.1f; var at = c.rigid.position; float v = c.rigid.linearVelocity.magnitude; if (v < 30f) return; int near = -1; float least = 45f * 45f; for (int i = 0; i < d.way.Count; i++) { float q = (d.way[i].pos - at).sqrMagnitude; if (q < least) { least = q; near = i; } } if (near < 0) return;
        var s = d.way[near]; float g = s.speed.magnitude; if (g < 30f || v / g < 0.8f || v / g > 1.25f || Vector3.Dot(s.speed, c.rigid.linearVelocity) < 0) return; ghostShift = lapClock - (s.t + Vector3.Dot(at - s.pos, s.speed / g) / g); ghostJoined = true; I.W("ghost joins after " + lapClock.ToString("F1") + " s, at its " + s.t.ToString("F1") + " s");
    }

    // The look of a car without any of its workings: only its shapes, in see-through paint. It cannot be touched and makes no sound.
    class GhostCar
    {
        public GameObject root; public string about = ""; bool real, solid; static bool Lit(Transform t, Transform top) { for (; t != null && t != top; t = t.parent) if (!t.gameObject.activeSelf) return false; return true; } readonly List<Material> paint = new List<Material>(); public readonly List<GameObject> extra = new List<GameObject>(); readonly List<Material> own = new List<Material>(); readonly List<Mesh> baked = new List<Mesh>(); static Shader see; float shown = -1;
        public static GhostCar Of(GameObject car, Color tint, bool solid = false)
        {
            if (see == null) see = Shader.Find("Sprites/Default"); if (car == null || see == null) return null; var g = new GhostCar { root = new GameObject("XF ghost") { hideFlags = HideFlags.DontSave } }; var home = car.transform.worldToLocalMatrix; int n = 0; var body = car.GetComponentsInChildren<Renderer>(true).Where(q => (q is MeshRenderer || q is SkinnedMeshRenderer) && q.sharedMaterials.Length > 0 && q.sharedMaterials.All(z => z != null && z.HasProperty("_UseCheckerboard"))).ToList(); g.solid = solid; g.real = body.Any(q => q.enabled && Lit(q.transform, car.transform));   // the game's car paint can be made see-through by itself
            foreach (var r in car.GetComponentsInChildren<Renderer>(true))
            {
                if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer) || !r.enabled || g.real && !body.Contains(r)) continue; bool on = true; for (var t = r.transform; t != null && t != car.transform; t = t.parent) on &= t.gameObject.activeSelf; if (!on) continue; Mesh mesh; bool own = false; var skin = r as SkinnedMeshRenderer;
                if (skin != null) { if (skin.sharedMesh == null) continue; if (car.scene.IsValid()) { mesh = new Mesh(); skin.BakeMesh(mesh, true); own = true; } else mesh = skin.sharedMesh; } else { var f = r.GetComponent<MeshFilter>(); mesh = f == null ? null : f.sharedMesh; } if (mesh == null || mesh.vertexCount == 0) continue;
                var part = new GameObject("part"); part.transform.SetParent(g.root.transform, false); var to = home * r.transform.localToWorldMatrix; part.transform.localPosition = to.GetColumn(3); part.transform.localRotation = to.rotation; part.transform.localScale = to.lossyScale; part.AddComponent<MeshFilter>().sharedMesh = mesh; if (own) { mesh.hideFlags = HideFlags.DontSave; g.baked.Add(mesh); } var mr = part.AddComponent<MeshRenderer>(); if (!solid) { mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false; mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; }
                var mats = r.sharedMaterials; if (solid && g.real) { mr.sharedMaterials = mats; n++; continue; } var mine = new Material[mats.Length]; for (int i = 0; i < mats.Length; i++) { Material m; if (g.real) { m = new Material(mats[i]) { hideFlags = HideFlags.DontSave }; m.SetFloat("_UseCheckerboard", 1f); if (m.HasProperty("_FinalTint")) { var c = m.GetColor("_FinalTint"); if (n == 0 && i == 0) g.about = m.shader.name + ", tint was " + c; m.SetColor("_FinalTint", new Color(tint.r * 1.15f, tint.g * 1.15f, tint.b * 1.15f, c.a)); } } else { m = new Material(see) { hideFlags = HideFlags.DontSave, color = tint }; if (mats[i] != null && mats[i].HasProperty("_MainTex")) m.mainTexture = mats[i].GetTexture("_MainTex"); } mine[i] = m; if (!g.real) g.paint.Add(m); else g.own.Add(m); } mr.sharedMaterials = mine; n++;
                if (g.real) { var glow = new GameObject("glow"); glow.transform.SetParent(part.transform, false); glow.AddComponent<MeshFilter>().sharedMesh = mesh; var gr = glow.AddComponent<MeshRenderer>(); gr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; gr.receiveShadows = false; var gm = new Material(see) { hideFlags = HideFlags.DontSave, color = tint }; g.paint.Add(gm); gr.sharedMaterials = Enumerable.Repeat(gm, mats.Length).ToArray(); }   // so it can be spotted from far away
            }
            if (n == 0) { g.Free(); return null; } g.tint = g.real ? new Color(tint.r * 0.35f, tint.g * 0.6f, tint.b, tint.a * 0.75f) : tint; return g;
        }
        static Color Glow(Color c) { return new Color(c.r * c.r, c.g * c.g * 0.9f, c.b * c.b, 0.32f); }   // darker than the name, because it lies over a bright world
        public void Tint(Color c) { tint = real ? Glow(c) : new Color(c.r, c.g, c.b, 0.42f); shown = -1; foreach (var m in own) if (m.HasProperty("_FinalTint")) { var o = m.GetColor("_FinalTint"); m.SetColor("_FinalTint", new Color(c.r * 1.15f, c.g * 1.15f, c.b * 1.15f, o.a)); } }
        Color tint; public void Place(Trace s, Vector3 eye) { if (root == null) return; bool stay = GhostStays.Value; bool near = real && (s.pos - eye).sqrMagnitude < (solid ? 6f : stay ? 1.5f : 36f); if (root.activeSelf == near) root.SetActive(!near); if (near) return; root.transform.SetPositionAndRotation(s.pos, s.rot); float far = (s.pos - eye).magnitude, a = tint.a * (stay ? Mathf.Lerp(0.6f, 1f, (far - 4f) / 14f) : Mathf.Clamp01((far - 4f) / 14f)); if (Mathf.Abs(a - shown) > 0.01f) { shown = a; foreach (var m in paint) { var c = tint; c.a = a; m.color = c; } } }   // fades when it would block the view
        public void Hide() { if (root != null && root.activeSelf) root.SetActive(false); } public void Free() { foreach (var m in paint) UnityEngine.Object.Destroy(m); paint.Clear(); foreach (var o in extra) if (o != null) UnityEngine.Object.Destroy(o); extra.Clear(); foreach (var m in own) UnityEngine.Object.Destroy(m); own.Clear(); foreach (var m in baked) UnityEngine.Object.Destroy(m); baked.Clear(); if (root != null) UnityEngine.Object.Destroy(root); root = null; }
    }

    // Ghosts belong to the mod's practice and to the game's own time trial alike, and both share the same laps.
    static bool TrialRun { get { return roamOn ? false : practice ? practiceSolo : SingleRaceMenu.MenuType == SingleRaceMenu.Type.TimeTrial && tracks.Contains(SceneManager.GetActiveScene().name); } }
    static int Rivals { get { if (practice) return othersNow; var m = RaceManager.CurrentRaceManager; return m == null || m.CurrentCars == null ? 0 : m.CurrentCars.Count - 1; } }
    static ConfigEntry<bool> GhostStays; static ConfigEntry<int> GhostColour; static ConfigEntry<string> GhostOwn; static Color GhostTint { get { return GhostColour == null ? colours[5] : GhostColour.Value >= colours.Length ? ColourOf(GhostOwn.Value, colours[5]) : colours[GhostColour.Value]; } } static Color GhostWords { get { return Color.Lerp(GhostTint, Color.white, 0.62f); } }
    static void SetupGhost(ConfigFile cfg)
    {
        GhostAnyCar = cfg.Bind("Practice", "GhostFromAnyCar", false, "Races your fastest lap in any car, instead of your best one in the car you are driving."); GhostStays = cfg.Bind("Practice", "GhostStaysVisible", true, "The ghost stays visible when it is right beside you. Off: it fades away there."); GhostColour = cfg.Bind("Practice", "GhostColour", 5, new ConfigDescription("The ghost's color.", new AcceptableValueRange<int>(0, colours.Length))); GhostOwn = cfg.Bind("Practice", "GhostOwnColour", "6BADFF", "Your own color for the ghost, as a web color code.");
        GhostShow = cfg.Bind("Practice", "Ghost", 1, new ConfigDescription("0 off, 1 your best lap, 2 your last lap.", new AcceptableValueRange<int>(0, 2))); int at = rows.FindIndex(q => q.section == "MAP");
        rows.Insert(at < 0 ? rows.Count : at, new Row { section = "GHOST", label = "Ghost car", help = "A transparent car that repeats your best or last lap. Laps with other racers, cheats or rewinding aren't recorded.", value = () => ghostNames[GhostShow.Value] + (GhostShow.Value == 1 && ghostTrack != null ? ghostBest != null ? " (" + Clock(ghostBest.lap) + ")" : " (NONE YET)" : ""), change = d => { GhostShow.Value = (GhostShow.Value + d + 3) % 3; DropGhost(); }, list = () => ghostNames, now = () => GhostShow.Value, pick = k => { GhostShow.Value = k; DropGhost(); }, reset = () => { GhostShow.Value = 1; DropGhost(); } });
        rows.Insert(rows.FindIndex(q => q.label == "Ghost car") + 1, new Row { section = "GHOST", label = "Best lap with", help = "THIS CAR: your best lap with the car you are driving. ANY CAR: your fastest lap on this track.", value = () => GhostAnyCar.Value ? "ANY CAR" : "THIS CAR", change = d => { GhostAnyCar.Value = !GhostAnyCar.Value; ghostOf = null; }, press = () => { GhostAnyCar.Value = !GhostAnyCar.Value; ghostOf = null; }, reset = () => { GhostAnyCar.Value = false; ghostOf = null; } });
        rows.Insert(rows.FindIndex(q => q.label == "Best lap with") + 1, new Row { section = "GHOST", label = "Ghost color", help = "The color of the ghost. YOUR OWN opens a color wheel.", value = () => colourNames[GhostColour.Value], change = d => GhostColour.Value = (GhostColour.Value + d + colourNames.Length) % colourNames.Length, list = () => colourNames, now = () => GhostColour.Value, pick = k => GhostColour.Value = k, reset = () => GhostColour.Value = 5 });
        rows.Insert(rows.FindIndex(q => q.label == "Ghost color") + 1, new Row { section = "GHOST", label = "Nearby ghost", help = "STAYS: always visible. FADES: disappears near you, so it never blocks your view.", value = () => GhostStays.Value ? "STAYS" : "FADES", change = d => GhostStays.Value = !GhostStays.Value, press = () => GhostStays.Value = !GhostStays.Value, reset = () => GhostStays.Value = true });
        GhostMark = cfg.Bind("Practice", "GhostMarker", 2, new ConfigDescription("Over the ghost car: 0 nothing, 1 a small arrow, 2 the arrow and how far away it is.", new AcceptableValueRange<int>(0, 2)));
        rows.Insert(rows.FindIndex(q => q.label == "Nearby ghost") + 1, new Row { section = "GHOST", label = "Ghost marker", help = "A small arrow above the ghost, with or without the distance to it.", value = () => markNames[GhostMark.Value], change = d => GhostMark.Value = (GhostMark.Value + d + 3) % 3, list = () => markNames, now = () => GhostMark.Value, pick = k => GhostMark.Value = k, reset = () => GhostMark.Value = 2 });
    }
    // Far away the ghost is only a few pixels: a small name with the distance shows where to look.
    static ConfigEntry<int> GhostMark; static readonly string[] markNames = { "OFF", "ARROW", "ARROW AND DISTANCE" }; static Texture2D arrowPic;
    static Texture2D ArrowPic()
    {
        const int n = 64; var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear }; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float half = (y - 5) * 0.5f, side = Mathf.Abs(x - 31.5f); t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(half - side + 0.5f) * Mathf.Clamp01(60.5f - y))); } t.Apply(); return t;   // points down at the ghost
    }
    static bool ghostTag; static Vector3 ghostAt; static Color ghostPaint;
    void DrawGhostTag()
    {
        // Only a small arrow and the distance: the ghost is often right where you are looking, so nothing may cover the track there.
        var cam = CarCamera.MainCamera; if (GhostMark.Value == 0 || !ghostTag || menuOpen || Time.timeScale <= 0 && !testLaps || cam == null || cam.Cam == null) return; var v = cam.Cam.WorldToViewportPoint(ghostAt + Vector3.up * 2.2f); if (v.z < 12f || v.z > 900f || v.x < 0 || v.x > 1 || v.y < 0 || v.y > 1) return;
        float u = Mathf.Min(Screen.height / 1080f, Screen.width / 1920f), size = 13 * u, x = v.x * Screen.width, y = (1 - v.y) * Screen.height - 8 * u, see = Mathf.Clamp01((v.z - 12f) / 10f) * 0.85f; if (arrowPic == null) arrowPic = ArrowPic(); var c = GhostWords; var old = GUI.color; GUI.color = new Color(0, 0, 0, see * 0.55f); GUI.DrawTexture(new Rect(x - size / 2 - 1.5f * u, y - size - 1.5f * u, size + 3 * u, size + 3 * u), arrowPic); GUI.color = new Color(c.r, c.g, c.b, see); GUI.DrawTexture(new Rect(x - size / 2, y - size, size, size), arrowPic); GUI.color = old; if (GhostMark.Value < 2) return;
        var me = MyCar; float far = me == null || me.Car == null ? v.z : (ghostAt - me.Car.rigid.position).magnitude; string text = far.ToString("F0") + " m"; bool wrap = rowStyle.wordWrap; rowStyle.wordWrap = false; var r = new Rect(x + size / 2 + 5 * u, y - size - 4 * u, 90 * u, size + 6 * u); Draw(new Rect(r.x + 1.2f * u, r.y + 1.2f * u, r.width, r.height), text, new Color(0, 0, 0, see * 0.8f), TextAnchor.MiddleLeft, 13 * u, true); Draw(r, text, new Color(c.r, c.g, c.b, see), TextAnchor.MiddleLeft, 13 * u, true); rowStyle.wordWrap = wrap;
    }
    static void DropGhost() { if (ghost != null) { ghost.Free(); ghost = null; } }
    static void WatchGhost()
    {
        var m = RaceManager.CurrentRaceManager; string track = SceneManager.GetActiveScene().name; bool can = TrialRun && !RealRace && !SplitScreenManager.SplitScreenOn && m != null && m.Started && m.PlayerCar1 != null && m.PlayerCar1.Car != null && m.PlayerCar1.Car.rigid != null; if (!can) { if (ghostTrack != null && ghostTrack != track) DropGhost();   // the laps stay in memory: a restart comes back to the same track
            if (TrialRun && !RealRace && m != null && !m.Started && m.PlayerCar1 != null && m.PlayerCar1.Car != null) { if (carNowOf != m.PlayerCar1) { carNowOf = m.PlayerCar1; carNow = CarKey(carNowOf); } if (ghostTrack != track) LoadLaps(track); flyNow = false; if (GhostShow.Value == 1 && ghostBest != null) LookOf(ghostBest.car, m.PlayerCar1); }   // everything is ready before the start
            lapSeen = -1; recording = null; ghostTag = liveOn = ghostDone = false; GhostRace(null, null, 0); if (ghost != null) ghost.Hide(); return; }
        if (ghostTrack != track) LoadLaps(track);
        var me = m.PlayerCar1; if (carNowOf != me) { carNowOf = me; carNow = CarKey(me); ghostOf = null; } if (Time.timeScale > 0 && !rewinding) { lapClock += Time.deltaTime; if (wentBack || (carCheated || me.Inp != null && me.Inp.IsAi) && !testLaps || Rivals > 0) lapClean = false; }
        if (me.Race_Lap != lapSeen) { bool forward = lapSeen >= 0 && me.Race_Lap == lapSeen + 1; if (forward && recording != null) { LapCard(me); LapDone(me, track); } if (!forward && !keepPrev) prevLap = 0; keepPrev = false; liveAt = -1; if (forward) wentBack = false; lapSeen = me.Race_Lap; flyNow = me.Car.rigid.linearVelocity.magnitude > 25f; ghostOf = null; recording = new Drive { track = track, car = carNow, o2 = me.Car.CurrentO2, state = TakeBoost(me) }; lapSynced = false; lapClock = forward && m.RaceTime > 0.25f ? 0 : m.RaceTime;   // the race clock knows how long ago the line was, more exactly than a whole picture
            nextTrace = lapClock; lapClean = !wentBack && (!carCheated || testLaps) && lapClock < 0.5f; }
        if (recording != null && lapClean && lapClock >= nextTrace && recording.way.Count < 12000) { recording.way.Add(Trace.Of(me.Car, lapClock)); nextTrace = lapClock + TraceEvery; }
        LiveDiff(me.Car); ghostTag = false; var show = GhostShow.Value == 1 ? ghostBest : GhostShow.Value == 2 ? ghostLast : null; Trace s; if (show != ghostOf) { ghostOf = show; ghostShift = 0; ghostJoined = show == null || Flying(show) == flyNow; } if (show != null && !ghostJoined) JoinGhost(show, me.Car); if (show != null && ghostJoined && show.way.Count > 1 && lapClock - ghostShift > show.way[show.way.Count - 1].t)
        {   // the ghost has crossed the line and you have not: it stays first, and that is said clearly
            if (!ghostDone) { ghostDone = true; ghostDoneAt = Time.unscaledTime; ghostEnd = show.way[show.way.Count - 1].t; } GhostRace(show, me.Car, lapClock - ghostShift); if (ghost != null) ghost.Hide(); return;
        }
        ghostDone = false; if (show == null || !ghostJoined || !show.At(lapClock - ghostShift, out s)) { GhostRace(null, null, 0); if (ghost != null) ghost.Hide(); return; } GhostRace(show, me.Car, lapClock - ghostShift);
        var look = LookOf(show.car, me); if (ghostLook != look) DropGhost(); if (ghost == null || ghost.root == null) { ghostLook = look; ghost = GhostCar.Of(look, new Color(0.55f, 0.85f, 1f, 0.42f)); if (ghost == null) return; ghostPaint = Color.clear; } if (ghostPaint != GhostTint) { ghostPaint = GhostTint; ghost.Tint(ghostPaint); } ghostAt = s.pos; ghostTag = true; ghost.Place(s, CarCamera.MainCamera != null ? CarCamera.MainCamera.transform.position : s.pos + Vector3.up * 99);
    }
    static void LapDone(CarObjectInteraction me, string track)
    {
        if (!lapClean || wentBack || recording.way.Count < 20 || recording.way.Count >= 12000 /* only its beginning is there */ || lapClock < 5f && !testLaps) return; recording.way.Add(Trace.Of(me.Car, lapClock)); recording.lap = me.NewLapTimeForUI > 0 && Mathf.Abs(me.NewLapTimeForUI - lapClock) < 0.2f ? me.NewLapTimeForUI : lapClock; recording.driver = me.PilotName ?? ""; ghostLast = recording; BoardAdd(track, recording); bool fly = Flying(recording); var old = bests.Of(fly, recording.car); if (old != null && old.lap <= recording.lap) return; ghostBest = recording; I.W("ghost: new best lap " + (fly ? "at full speed " : "from standing still ") + Secs(recording.lap) + " car " + recording.car + ", moments=" + recording.way.Count);
        try { Directory.CreateDirectory(GhostFolder); string f = GhostFile(track, fly, recording.car); var was = File.Exists(f) ? ReadShelf(f) : null; if (was != null && was.track == track && was.fly == fly && was.lap <= recording.lap) return; File.WriteAllBytes(f + ".new", recording.ToBytes()); ToDisk(f + ".new"); SwapIn(f + ".new", f); } catch (Exception e) { I.Logger.LogError("Ghost not saved: " + e.Message); Toast("CAREFUL", "Your best lap could not be saved. Is the disk full?"); }
    }
}
