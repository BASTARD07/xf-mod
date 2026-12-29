using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

// Another player's car: the real one from the game, built like one of its own racers, with its paint, parts, flames and engine. Its driver and its physics are switched off; it goes where the messages say.
// Contact is the game's own as well: bumps are worked out by everybody for the own car only, and a spin attack that hits is told to the one it hit.
public partial class XFPerfFix
{
    struct Dress { public string key; public ulong parts; public int paint; }
    const byte FBoost = 1, FAttack = 2, FAttack2 = 4, FOver = 8, FPad = 16, FSafe = 32;   // what a car is doing; the first one is as old as the ghosts

    // The paint and the parts the own car really wears. The game puts them on after the car is built, so the car's name alone does not say it.
    static Dress MyDress(CarObjectInteraction me)
    {
        var d = new Dress { key = carPrefabKey ?? PickedKey, paint = -1 }; var a = me == null ? null : me.GetComponentInChildren<CarStatsApplier>(true); if (a == null) return d;
        for (int i = 0; i < a.Parts.Count && i < 64; i++) if (a.Parts[i] != null && a.Parts[i].gameObject.activeSelf) d.parts |= 1UL << i;
        if (a.LiveryMesh.Count > 0 && a.LiveryMesh[0] != null && a.LiveryMesh[0].sharedMaterial != null) { string n = a.LiveryMesh[0].sharedMaterial.name.Replace(" (Instance)", ""); d.paint = a.Liveries.FindIndex(q => q != null && q.name == n); } return d;
    }

    class NetCar
    {
        public GameObject root; public CarPhysics car; public PlayerAudio sound; public CarObjectInteraction obj; public CarStatsApplier look; public bool safe; float pitch = 0.3f, groundAt, boostLeft; byte was; bool clear, hidden; Renderer[] seen; bool on;
        public static NetCar Of(GameObject prefab, Trace at, Dress d)
        {
            if (prefab == null) return null; var o = UnityEngine.Object.Instantiate(prefab, at.pos, at.rot); o.name = "XF far car"; var n = new NetCar { root = o, car = o.GetComponent<CarPhysics>() }; if (n.car == null || n.car.rigid == null) { UnityEngine.Object.Destroy(o); return null; }
            // before any of its scripts has started: no driver, no physics, no race of its own
            var inp = o.GetComponent<CarInput>(); if (inp != null) { inp.IsAi = true; inp.Player = -1; inp.enabled = false; } n.car.IsPlayer = false; n.car.enabled = false; n.car.self = o.transform; n.car.EngineHasO2 = true; n.car.FuelAmmount = 1f;
            var obj = n.obj = o.GetComponent<CarObjectInteraction>(); if (obj != null) { obj.enabled = false; obj.RaceComplete = true; obj.MaxLaps = 9999; } var r = n.car.rigid; r.useGravity = false; r.interpolation = RigidbodyInterpolation.None; r.linearDamping = r.angularDamping = 0;
            n.look = o.GetComponentInChildren<CarStatsApplier>(true); if (n.look != null) { n.look.AllowPartLoading = n.look.ApplySavedLivery = false; if (n.look.AllowCostumizationParts) for (int i = 0; i < n.look.Parts.Count && i < 64; i++) if (n.look.Parts[i] != null) n.look.Parts[i].gameObject.SetActive((d.parts >> i & 1) != 0); if (d.paint >= 0 && d.paint < n.look.Liveries.Count) n.look.ApplyPaint(d.paint); }   // the other player's paint and parts, not the ones from this PC's garage
            foreach (var q in o.GetComponentsInChildren<DisableIfNotPlayer>(true)) { q.enabled = false; n.driverOnly.Add(q.gameObject); if (q.ExtraObjectsToDisable != null) n.driverOnly.AddRange(q.ExtraObjectsToDisable.Where(z => z != null)); }
            foreach (var q in o.GetComponentsInChildren<CarAirParticle>(true)) n.driverOnly.Add(q.gameObject); foreach (var q in o.GetComponentsInChildren<AirstreamEffect>(true)) { q.Inp = null; n.driverOnly.Add(q.gameObject); } foreach (var q in o.GetComponentsInChildren<CarAnimationData>(true)) q.DisableIf_AI = false; n.driverOnly.Remove(o); n.driverOnly = n.driverOnly.Distinct().Where(q => q.activeSelf).ToList(); foreach (var q in n.driverOnly) q.SetActive(false);
            n.sound = o.GetComponentInChildren<PlayerAudio>(true); foreach (var s in o.GetComponentsInChildren<AudioSource>(true)) { s.spatialBlend = 1f; s.minDistance = Mathf.Clamp(s.minDistance, 8f, 25f); s.maxDistance = Mathf.Clamp(s.maxDistance, 250f, 600f); }
            n.seen = o.GetComponentsInChildren<Renderer>(true); farCars[n.car] = n; if (n.sound != null) farSounds[n.sound] = n; return n;
        }
        public void Place(Trace s, Vector3 eye, float steer, float strafe, float hull, bool moving)
        {
            if (root == null || gone) return; float dt = Time.unscaledDeltaTime; on = moving && Time.timeScale > 0; root.transform.SetPositionAndRotation(s.pos, s.rot); car.rigid.linearVelocity = on ? s.speed : Vector3.zero; car.rigid.angularVelocity = Vector3.zero; safe = (s.flags & FSafe) != 0;
            if (clear) { car.AttackTrigger = car.WallHitFxEvent = car.GetHitByAnotherCarEvent = false; clear = false; } float v = on ? s.speed.magnitude : 0; var upNow = s.rot * Vector3.up; if (dt > 0.0001f) car.SlopeDifference = Mathf.Clamp01(Vector3.Dot((upNow - upWas) * (Time.fixedDeltaTime / dt), s.rot * Vector3.forward) * -25f - car.SlopeBoostThreshold); upWas = upNow; car.rigid.linearDamping = 0.04f + 3.4f * Mathf.Pow(Mathf.Clamp01(v / Mathf.Max(1f, car.MaxSpeed)), 4f); /* as measured on the own car: the stream of air round the car goes by it */ car.SpeedMagnitude = v; car.NormalizedSpeed = v / Mathf.Max(1f, car.MaxSpeed); car.CurrentAccel = v > 4f ? 1f : 0f; car.CurrentTurning = steer * Time.fixedDeltaTime; car.CurrentStrafeing = strafe * Time.fixedDeltaTime; car.Hull = hull; car.Overdrive = (s.flags & FOver) != 0;
            bool boost = (s.flags & FBoost) != 0; if (obj != null) obj.Boosting = (s.flags & FPad) != 0; if (boost && !car.Boosting) boostLeft = car.O2_BoostDuration; boostLeft -= dt; car.Boosting = boost; car.BoostingCounter = boostLeft; byte rise = (byte)(s.flags & ~was); if ((rise & FBoost) != 0 && obj != null && obj.BoostIHBs != null && (s.pos - eye).sqrMagnitude < 40000f) foreach (var q in obj.BoostIHBs) if (q != null) IHB.StartIHB(q);   /* the flash and the shock wave when a boost begins */ if (obj != null) { float lockNow = padLock(obj); if (lockNow > lockWas + 0.001f) { padAt = Time.unscaledTime; pads++; } if (lockNow > 0) padLock(obj) = lockNow - dt; lockWas = padLock(obj); if ((rise & FPad) != 0 && Time.unscaledTime - padAt > 0.4f && obj.BoostPadIHB != null) { padAt = Time.unscaledTime; pads++; padsTold++; foreach (var q in obj.BoostPadIHB) if (q != null) IHB.StartIHB(q); } }   /* a booster pad: the game shows its glow by itself, but the short lock after it only runs out on cars it drives, so it stayed at one */ was = s.flags; if ((rise & (FAttack | FAttack2)) != 0) { car.AttackTrigger = clear = true; car.AttackType = (rise & FAttack2) != 0 ? 1 : 0; }
            if (Time.unscaledTime > groundAt) { groundAt = Time.unscaledTime + ((s.pos - eye).sqrMagnitude < 40000f ? 0.012f : 0.06f); car.Grounded = false; var from = car.GroundRays != null && car.GroundRays.Length > 0 && car.GroundRays[0] != null ? car.GroundRays[0].position : s.pos + root.transform.up; car.Grounded = Physics.Raycast(from, -root.transform.up, out car.groundHit, car.GroundRayDistance * 1.6f, car.CollisionLayer); if (car.Grounded && car.groundHit.transform != null && car.groundHit.transform.CompareTag("O2pad")) airUntil = Time.unscaledTime + 0.12f; Air(on && Time.unscaledTime < airUntil); }   // for dust, spray and landing
            Band(s, v, (s.pos - eye).magnitude, dt);
            bool near = !netContact && (s.pos - eye).sqrMagnitude < 6f; if (near != hidden) { hidden = near; foreach (var q in seen) if (q != null) q.forceRenderingOff = near; }   // without contact you can drive into it, and then it would fill the picture
        }
        bool silent; public void Silent(bool yes) { if (yes == silent || root == null) return; silent = yes; if (!gone) root.SetActive(!yes); }
        public bool gone; public void Hide() { if (gone || root == null) return; gone = true; root.SetActive(false); }   // out of the race: the wreck does not stay in the way
        static readonly Color Flame = new Color(0.42f, 0.74f, 1f);   // the whitish blue of the afterburners, so the band looks like part of them
        // Marks the car of a real person: one soft band along the way it has just driven. Longer and brighter while the car boosts.
        // The blue bubbles over an oxygen strip: the game looks for the strip under each car it drives itself, so here it is done for the others.
        // Lights of the engine, air and other effects the game only shows on the car one drives. They belong to the car that is being watched as well.
        List<GameObject> driverOnly = new List<GameObject>(); bool driven; public void Driven(bool yes) { if (yes == driven) return; driven = yes; foreach (var q in driverOnly) if (q != null) q.SetActive(yes); } public int DriverParts { get { return driverOnly.Count; } }
        static readonly HarmonyLib.AccessTools.FieldRef<CarObjectInteraction, float> padLock = Soft.Ref<CarObjectInteraction, float>("BoostCoolDownCounter"); float lockWas, padAt = -9; public int pads, padsTold; float airUntil; bool airOn; void Air(bool yes) { if (yes == airOn || obj == null) return; airOn = yes; if (yes) airs++; foreach (var q in new[] { obj.BlueO2_Particle, obj.O2Icon_Particle }) if (q != null) if (yes) q.Play(); else q.Stop(); } public int airs;
        Vector3 upWas = Vector3.up; LineRenderer band; readonly List<Vector3> path = new List<Vector3>(); readonly Vector3[] drawn = new Vector3[BandPoints]; const int BandPoints = 16; float push, pushed = -1, shine; Color tint;
        public void Trails(Color c)
        {
            tint = Flame; var o = new GameObject("XF trail"); o.transform.SetParent(root.transform, false); band = o.AddComponent<LineRenderer>(); band.useWorldSpace = true; band.sharedMaterial = LinePaint; band.positionCount = BandPoints; band.numCornerVertices = 2; band.alignment = LineAlignment.View; band.textureMode = LineTextureMode.Stretch; band.widthCurve = new AnimationCurve(new Keyframe(0, 0.75f), new Keyframe(0.12f, 1f), new Keyframe(1, 0f)); band.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; band.receiveShadows = false; band.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; band.enabled = false;
        }
        void Band(Trace s, float v, float gap, float dt)
        {
            if (band == null) return; var from = s.pos + s.rot * new Vector3(0, 0.15f, -1.1f); if (path.Count > 0 && (path[path.Count - 1] - from).sqrMagnitude > 900f) path.Clear(); if (path.Count == 0 || (path[path.Count - 1] - from).sqrMagnitude > 0.6f) path.Add(from); if (path.Count > 90) path.RemoveAt(0);
            push = Mathf.MoveTowards(push, (s.flags & (FBoost | FPad)) != 0 ? 1f : 0f, dt * 4f); shine = Mathf.MoveTowards(shine, on && NetTrails.Value && v > 25f ? watching ? 0.5f : Mathf.Clamp01((gap - 9f) / 6f) : 0f, dt * 3f); band.enabled = shine > 0.01f && path.Count > 2; if (!band.enabled) return;   // not right beside me, where it would lie under my own car
            float len = Mathf.Min(Mathf.Lerp(8f, 34f, v / 260f) * (1f + 0.35f * push) * (watching ? 0.5f : 1f), gap * 0.82f), step = len / (BandPoints - 1), left = step; int n = 1; var at = from; drawn[0] = from; for (int i = path.Count - 1; i >= 0 && n < BandPoints; i--) { var to = path[i]; float d = (to - at).magnitude; while (d >= left && n < BandPoints) { at = Vector3.MoveTowards(at, to, left); d -= left; left = step; drawn[n++] = at; } left -= d; at = to; } while (n < BandPoints) { drawn[n] = drawn[n - 1]; n++; }
            band.SetPositions(drawn); band.widthMultiplier = 0.5f * (1f + 0.25f * push) * Mathf.Clamp(gap / 30f, 1f, 4f); float look = push + shine * 10f; if (Mathf.Abs(look - pushed) < 0.05f) return; pushed = look;   // never as far as the camera; a little wider far away, so it stays visible
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.Lerp(tint, Color.white, 0.6f + 0.3f * push), 0), new GradientColorKey(Color.Lerp(tint, Color.white, 0.15f + 0.25f * push), 0.35f), new GradientColorKey(new Color(0.22f, 0.5f, 1f), 1) }, new[] { new GradientAlphaKey(0.15f * shine, 0), new GradientAlphaKey((0.62f + 0.3f * push) * shine, 0.1f), new GradientAlphaKey((0.34f + 0.2f * push) * shine, 0.55f), new GradientAlphaKey(0, 1) }); band.colorGradient = g;
        }
        public string TrailAt() { return band == null ? "none" : "on=" + band.enabled + ", length " + Enumerable.Range(1, BandPoints - 1).Sum(i => (drawn[i] - drawn[i - 1]).magnitude).ToString("F1") + ", width " + band.widthMultiplier.ToString("F2") + ", boost " + push.ToString("F1"); }
        static Material linePaint; static Material LinePaint
        {
            get { if (linePaint != null) return linePaint; var p = new Texture2D(1, 32, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp }; for (int y = 0; y < 32; y++) { float d = Mathf.Abs(y - 15.5f) / 15.5f; p.SetPixel(0, y, new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1 - d), 1.4f))); } p.Apply(); linePaint = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.DontSave, mainTexture = p }; linePaint.color = new Color(1.5f, 1.5f, 1.5f, 1f); return linePaint; }
        }
        public void Struck() { car.WallHitFxEvent = car.GetHitByAnotherCarEvent = clear = true; }
        // The game gives other cars one note at every speed. Here the engine follows the speed, as it does for the driver.
        public void Hear() { var a = sound; if (a == null || a.AccellSound == null) return; pitch = Mathf.Lerp(pitch, a.AccellPitchOverSpeed.Evaluate(car.NormalizedSpeed), Time.unscaledDeltaTime * a.PitchSmoothingSpeed); a.AccellSound.pitch = Mathf.Clamp(pitch * a.EnginePitchMultiplier, 0.05f, 3f); a.AccellSound.volume = on ? a.EngineVolumeMax : 0f; }
        public void Free() { if (car != null) farCars.Remove(car); if (sound != null) farSounds.Remove(sound); if (root != null) UnityEngine.Object.Destroy(root); root = null; }
    }
    static readonly Dictionary<CarPhysics, NetCar> farCars = new Dictionary<CarPhysics, NetCar>(); static readonly Dictionary<PlayerAudio, NetCar> farSounds = new Dictionary<PlayerAudio, NetCar>();
    static void FarSound(PlayerAudio __instance) { NetCar n; if (farSounds.Count > 0 && farSounds.TryGetValue(__instance, out n)) n.Hear(); }

    // ------------------------------------------------------------ contact
    static bool netContact; static float safeUntil; static int bumps, hitsSent, hitsGot; static float touchAt = -9;   // one bump is one meeting, however many moments it lasts
    static NetCar FarOf(OtherCarCollisions c) { NetCar n; return c != null && c.Reference != null && c.Reference.Car != null && farCars.TryGetValue(c.Reference.Car, out n) ? n : null; }
    // The game only counts a hit when two cars begin to touch while the attack runs. Whoever was already side by side could press as often as they liked. Online every attack that touches counts, once.
    static bool attackUsed, testOldStrike;
    static OtherCarCollisions touched;   // whose push is being worked out right now
    // Only the own car reacts to a touch: the others work out theirs themselves.
    static bool NetTouch(OtherCarCollisions __instance, Collider __0)
    {
        touched = null; if (farCars.Count == 0 && !netRace) return true; if (FarOf(__instance) != null) return false; OtherCarCollisions o; if (__0 == null || !__0.TryGetComponent(out o)) return true; var n = FarOf(o); if (n == null) return !(netRace && !netContact && MyCar != null && (__instance.Reference != null && __instance.Reference.Car == MyCar.Car || o.Reference != null && o.Reference.Car == MyCar.Car));   /* the host's computer drivers are real cars */ bool driver = NetHost && __instance.Reference != null && (MyCar == null || __instance.Reference.Car != MyCar.Car);   /* the computer drivers live on after the host has come in */ bool yes = netContact && !n.safe && (driver ? netState >= NetState.Racing : netState == NetState.Racing && Time.unscaledTime > safeUntil); if (yes && __instance.Reference != null && MyCar != null && __instance.Reference.Car == MyCar.Car) { if (Time.unscaledTime - touchAt > 0.5f) { bumps++; var to = Quaternion.Inverse(MyCar.Car.self.rotation) * (n.root.transform.position - MyCar.Car.self.position); I.W("online: touch " + bumps + " at " + (NetNow - myStart).ToString("F1") + " s with " + (netPlayers.Any(q => q.body == n) ? "a player" : "a driver") + ", it is right " + to.x.ToString("F1") + " up " + to.y.ToString("F1") + " ahead " + to.z.ToString("F1") + " m"); } touchAt = Time.unscaledTime; if (!__instance.AgressiveMode) attackUsed = false; else if (!attackUsed && !testOldStrike && !o.AgressiveMode && n.car != null) { attackUsed = true; var way = (n.root.transform.position - MyCar.Car.self.position).normalized; n.car.SideCollisionHappened("Big", way, -way, false, 1f); } } if (yes && __instance.Reference != null && __instance.Reference.Car != null) { touched = __instance; TouchBegins(__instance.Reference.Car); } return yes;
    }
    // A spin attack that hits another player's car: nothing happens to the car here, the player is told.
    static bool NetHit(CarPhysics __instance, string __0, Vector3 __1)
    {
        NetCar n; if (farCars.Count == 0 || !farCars.TryGetValue(__instance, out n)) return true; if (__0 != "Big") return false; var p = netPlayers.FirstOrDefault(q => q.body == n); if (p == null && net != null && !NetHost) { int bi = bots.FindIndex(q => q.body == n); if (bi >= 0 && Time.unscaledTime > botHit) { botHit = Time.unscaledTime + 0.3f; n.Struck(); hitsSent++; var bd = __1; net.Send(net.Host, Note(Msg.BotHit, w => { w.Write(raceNo); w.Write((byte)bi); w.Write(bd.x); w.Write(bd.y); w.Write(bd.z); }), true); } return false; } if (p == null || net == null || Time.unscaledTime < p.struckAt) return false; p.struckAt = Time.unscaledTime + 0.3f; n.Struck(); var d = __1; bool driver = NetHost && netBots > 0 && MyCar != null && (MyCar.Car.transform.position - n.root.transform.position).sqrMagnitude > 64f; if (!driver) hitsSent++;   // not from me, so it was a computer driver
        net.Send(p.id, Note(Msg.Hit, w => { w.Write(raceNo); w.Write(d.x); w.Write(d.y); w.Write(d.z); w.Write(driver); }), true); return false;
    }
    static float botHit; static void BotStruck(NetPlayer p, int i, Vector3 d) { if (!netContact || i >= bots.Count || netState < NetState.Racing || raceGo <= 0 || !p.Racing || Time.unscaledTime < p.botHitAt || !(d.sqrMagnitude > 0.5f && d.sqrMagnitude < 2f)) return; var o = bots[i].real; if (o == null || o.Car == null || (o.Car.transform.position - p.now.pos).sqrMagnitude > 90f * 90f) return; p.botHitAt = Time.unscaledTime + 1f; d = Flat(o.Car, d); o.Car.SideCollisionHappened("Big", d.normalized, -d.normalized, false, 0.5f); }
    static void GotHit(NetPlayer p, Vector3 d, bool driver)
    {
        var m = RaceManager.CurrentRaceManager; float t = Time.unscaledTime; if (!netContact || netState != NetState.Racing || m == null || m.PlayerCar1 == null || t < safeUntil || t < p.hitAt || !(d.sqrMagnitude > 0.5f && d.sqrMagnitude < 2f)) return; var c = m.PlayerCar1.Car; if (!driver && (p.now.pos - c.transform.position).sqrMagnitude > 90f * 90f || driver && !bots.Any(q => q.body != null && q.body.root != null && (q.body.root.transform.position - c.transform.position).sqrMagnitude < 90f * 90f)) return; p.hitAt = t + 1.3f; hitsGot++;   // only from somebody who is really beside me, and not in quick succession
        d = Flat(c, d); c.SideCollisionHappened("Big", d.normalized, -d.normalized, false, 0.5f); Toast("ONLINE", (driver ? "A computer driver" : p.name) + " hit you!");
    }
    static void SetupNetCar(Harmony h)
    {
        I.Patch(h, typeof(OtherCarCollisions), "OnTriggerStay", nameof(NetTouch), nameof(NetTouched)); I.Patch(h, typeof(OtherCarCollisions), "OnTriggerEnter", nameof(NetTouch), nameof(NetTouched)); I.Patch(h, typeof(CarPhysics), "SideCollisionHappened", nameof(NetHit), null); I.Patch(h, typeof(PlayerAudio), "Update", null, nameof(FarSound));
        I.Patch(h, typeof(FinishUI), "Update", nameof(NetFinish), null); I.Patch(h, typeof(CarAirParticle), "Start", nameof(FarAir), null);
    }
    static bool FarAir(CarAirParticle __instance) { if (__instance.Car == null || !farCars.ContainsKey(__instance.Car)) return true; __instance.Cam = CarCamera.MainCamera; return false; }   // would switch itself off on any car but the own one
    // After the finish the game looks for the next race of a cup. Online there is none, and it ended on an empty loading screen for good.
    static bool NetFinish(FinishUI __instance) { return !netRace; }

    // The cars of all players at once from the game's car menu, kept for the next race.
    static readonly Dictionary<string, GameObject> netPrefabs = new Dictionary<string, GameObject>(); static bool netFetching;
    IEnumerator FetchNetCars() { return FetchPrefabs(netPlayers.Where(q => q.dressed && !q.left).Select(q => q.dress.key).ToList()); }
    IEnumerator FetchPrefabs(List<string> keys)
    {
        while (netFetching) yield return null; netFetching = true; try
        {
            var want = keys.Where(q => !netPrefabs.ContainsKey(q) || netPrefabs[q] == null).Distinct().ToList(); if (want.Count == 0 && carKeys.Count > 0) yield break; int menu = UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath("MENU - CAR SELECT");
            yield return ReadScene(menu >= 0 ? menu : 2, scene =>
            {
                var m = scene.GetRootGameObjects().SelectMany(q => q.GetComponentsInChildren<CarSelectMenu>(true)).FirstOrDefault(); if (m == null) return; for (int cx = 0; cx < m.CarsList.Count; cx++) for (int cy = 0; cy < m.CarsList[cx].Cars.Count; cy++) { var cp = m.CarsList[cx].Cars[cy].BasePrefabs; if (cp != null && !carKeys.ContainsKey(cp.name)) carKeys[cp.name] = cx + "," + cy; }
                foreach (var k in want) { var v = k.Split(','); int x, y; GameObject g = null; if (v.Length == 2 && int.TryParse(v[0], out x) && int.TryParse(v[1], out y) && x >= 0 && y >= 0 && x < m.CarsList.Count && y < m.CarsList[x].Cars.Count) g = m.CarsList[x].Cars[y].BasePrefabs; netPrefabs[k] = g != null ? g : m.CarsList[0].Cars[0].BasePrefabs; if (g == null) W("online: car " + k + " is not known here, showing the first one"); }
            });
        }
        finally { netFetching = false; }
    }
}
