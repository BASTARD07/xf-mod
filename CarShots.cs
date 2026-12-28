using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Pictures of the cars for the car picker. The mod brings none along: the first time they are needed they are photographed on the player's own PC, from the game they have, and kept there.
public partial class XFPerfFix
{
    static readonly Dictionary<string, Texture2D> carShots = new Dictionary<string, Texture2D>(); static string ShotFolder { get { return Path.Combine(BepInEx.Paths.BepInExRootPath, "cache", "cars"); } } static string StoryShot { get { return Path.Combine(BepInEx.Paths.BepInExRootPath, "cache", "xf_story_car.png"); } }
    static Texture2D CarShot(int x, int y)
    {
        string key = x + "_" + y; Texture2D t; if (carShots.TryGetValue(key, out t)) { if (t == null) AskShots(); return t; } string file = x == 0 && y == 5 && File.Exists(StoryShot) ? StoryShot : Path.Combine(ShotFolder, key + ".png"); t = null;
        try { if (File.Exists(file)) { t = new Texture2D(2, 2, TextureFormat.RGBA32, true) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear }; if (!t.LoadImage(File.ReadAllBytes(file), true)) { Destroy(t); t = null; File.Delete(file); } } } catch (Exception e) { I.Logger.LogError("Car picture " + key + ": " + e.Message); t = null; }
        carShots[key] = t; if (t == null) AskShots(); return t;
    }
    static bool shotsAsked, shooting; static int shotsDone, shotsAll; static float shotsAgain;
    static void AskShots() { if (shooting || shotsAsked && Time.unscaledTime < shotsAgain || netRace && netState != NetState.Done || travelling || sceneBusy || testRun && !testShots) return; shotsAsked = true; shotsAgain = Time.unscaledTime + 60f; shooting = true; I.StartCoroutine(I.TakeShots()); }
    static bool testShots;
    // One car after the other, far below the world. Interrupted by a race or a change of the scene it simply goes on another time: what is done is kept.
    IEnumerator TakeShots()
    {
        GameObject o = null; var mine = new List<string>(); try
        {
            Directory.CreateDirectory(ShotFolder); var todo = new List<string>(); for (int x = 0; x < carNames.Length; x++) for (int y = 0; y < carNames[x].Length; y++) if (!File.Exists(Path.Combine(ShotFolder, x + "_" + y + ".png"))) todo.Add(x + "," + y); shotsAll = todo.Count; shotsDone = 0; if (todo.Count == 0) yield break; mine = todo.Where(q => !netPrefabs.ContainsKey(q)).ToList(); yield return FetchPrefabs(todo);
            foreach (var k in todo)
            {
                if (travelling || sceneBusy || netRace && netState != NetState.Done) yield break; GameObject pre; if (!netPrefabs.TryGetValue(k, out pre) || pre == null) continue;
                o = Instantiate(pre, new Vector3(0, -4200, 0), Quaternion.identity); o.name = "XF photo car"; foreach (var b in o.GetComponentsInChildren<Behaviour>(true)) if (b is MonoBehaviour || b is AudioSource || b is Animator || b is Light) b.enabled = false; foreach (var r in o.GetComponentsInChildren<Rigidbody>(true)) r.isKinematic = true; foreach (var c in o.GetComponentsInChildren<Collider>(true)) c.enabled = false; yield return null; yield return null; if (o == null) yield break;
                byte[] png = null; try { png = Photograph(o, 640, 320, 0); } catch (Exception e) { W("car picture " + k + ": " + e.Message); } Destroy(o); o = null; string key = k.Replace(',', '_'); if (png != null) { try { string to = Path.Combine(ShotFolder, key + ".png"); File.WriteAllBytes(to + ".tmp", png); if (File.Exists(to)) File.Delete(to); File.Move(to + ".tmp", to); } catch (Exception e) { W("car picture not kept: " + e.Message); yield break; } carShots.Remove(key); } shotsDone++; yield return null;
            }
        }
        finally { if (o != null) Destroy(o); foreach (var k in mine) if (net == null) netPrefabs.Remove(k); shooting = false; }
    }
    // Draws the picture as large as fits, keeping its shape.
    static void DrawShot(Rect r, int x, int y, float alpha = 1f)
    {
        if (x == 0 && y == 5 && kesOwn && net != null) { var own = KesShot(kesParts, kesPaint, 0); if (own != null) { DrawPicture(r, own, alpha); return; } }
        var t = CarShot(x, y); if (t == null) return; float k = Mathf.Min(r.width / t.width, r.height / t.height), w = t.width * k, h = t.height * k; var old = GUI.color; GUI.color = new Color(1, 1, 1, alpha); GUI.DrawTexture(new Rect(r.center.x - w / 2, r.center.y - h / 2, w, h), t, ScaleMode.StretchToFill, true); GUI.color = old;
    }

    static byte[] Photograph(GameObject car, int w, int h, float yaw = 0)
    {
        var parts = car.GetComponentsInChildren<Renderer>().Where(q => q.enabled && !(q is ParticleSystemRenderer) && !(q is TrailRenderer) && !(q is LineRenderer)).ToList(); if (parts.Count == 0) return null; var b = parts[0].bounds; foreach (var p in parts) b.Encapsulate(p.bounds);
        var old = parts.Select(q => q.gameObject.layer).ToArray(); foreach (var p in parts) p.gameObject.layer = 31; var go = new GameObject("XF photo"); var cam = go.AddComponent<Camera>(); cam.enabled = false; cam.cullingMask = 1 << 31; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0, 0, 0, 0); cam.renderingPath = RenderingPath.Forward; cam.allowHDR = false; cam.fieldOfView = 16; cam.nearClipPlane = 0.01f; cam.farClipPlane = 1000;
        var look = car.transform.rotation * Quaternion.Euler(14, 180 + 38 + yaw, 0) * Vector3.forward; var rot = Quaternion.LookRotation(look, Vector3.up); var side = rot * Vector3.right; var up = rot * Vector3.up; float hw = 0, hh = 0; for (int i = 0; i < 8; i++) { var c = Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, ((i >> 1) & 1) * 2 - 1, ((i >> 2) & 1) * 2 - 1)); hw = Mathf.Max(hw, Mathf.Abs(Vector3.Dot(c, side))); hh = Mathf.Max(hh, Mathf.Abs(Vector3.Dot(c, up))); }
        float dist = Mathf.Max(hh, hw * h / w) * 1.02f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) + b.extents.magnitude * 0.5f; go.transform.SetPositionAndRotation(b.center - look * dist, rot); cam.aspect = w / (float)h;
        var key = new GameObject("key").AddComponent<Light>(); key.type = LightType.Directional; key.intensity = 1.6f; key.cullingMask = 1 << 31; key.transform.rotation = rot * Quaternion.Euler(38, -32, 0); var fill = new GameObject("fill").AddComponent<Light>(); fill.type = LightType.Directional; fill.intensity = 0.9f; fill.color = new Color(0.75f, 0.85f, 1f); fill.cullingMask = 1 << 31; fill.transform.rotation = rot * Quaternion.Euler(8, 50, 0);
        // twice, on black and on white: the difference tells how see-through every pixel is, whatever the game's shaders write there
        var rt = new RenderTexture(w * 2, h * 2, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; Func<Color, Color[]> take = bg => { cam.backgroundColor = bg; cam.Render(); var a = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(w * 2, h * 2, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, w * 2, h * 2), 0, 0); RenderTexture.active = a; var px = t.GetPixels(); Destroy(t); return px; };
        var dark = take(Color.black); var light = take(Color.white);
        // Some cars have parts that take up room but show nothing. Look where the car really is, and take the picture again with only that in it.
        int x0 = w * 2, x1 = 0, y0 = h * 2, y1 = 0; for (int i = 0; i < dark.Length; i++) { if (1 - ((light[i].r - dark[i].r) + (light[i].g - dark[i].g) + (light[i].b - dark[i].b)) / 3f < 0.6f) continue; int px = i % (w * 2), py = i / (w * 2); x0 = Mathf.Min(x0, px); x1 = Mathf.Max(x1, px); y0 = Mathf.Min(y0, py); y1 = Mathf.Max(y1, py); }
        if (x1 > x0 && y1 > y0) { float cx = (x0 + x1 + 1f) / (w * 2) - 1, cy = (y0 + y1 + 1f) / (h * 2) - 1, half = Mathf.Max((x1 - x0 + 1f) / (w * 2), (y1 - y0 + 1f) / (h * 2)) * 1.05f; cam.projectionMatrix = Matrix4x4.Scale(new Vector3(1 / half, 1 / half, 1)) * Matrix4x4.Translate(new Vector3(-cx, -cy, 0)) * cam.projectionMatrix; dark = take(Color.black); light = take(Color.white); }
        var res = new Color[w * h]; for (int yy = 0; yy < h; yy++) for (int xx = 0; xx < w; xx++) { Color c = Color.clear; for (int k = 0; k < 4; k++) { int i = (yy * 2 + (k >> 1)) * w * 2 + xx * 2 + (k & 1); var d = dark[i]; var l = light[i]; float al = Mathf.Clamp01(1 - ((l.r - d.r) + (l.g - d.g) + (l.b - d.b)) / 3f); c += new Color(d.r, d.g, d.b, al); } c /= 4f; if (c.a > 0.003f) { c.r = Mathf.Min(1, c.r / c.a); c.g = Mathf.Min(1, c.g / c.a); c.b = Mathf.Min(1, c.b / c.a); } res[yy * w + xx] = c; }
        var img = new Texture2D(w, h, TextureFormat.RGBA32, false); img.SetPixels(res); img.Apply(); var png = img.EncodeToPNG(); Destroy(img); cam.targetTexture = null; rt.Release(); Destroy(rt); DestroyImmediate(go); DestroyImmediate(key.gameObject); DestroyImmediate(fill.gameObject); for (int i = 0; i < parts.Count; i++) parts[i].gameObject.layer = old[i]; return png;
    }
    IEnumerator CarShotTest()
    {
        testShots = true; string keep = ShotFolder + "_keep"; if (Directory.Exists(keep)) Directory.Delete(keep, true); if (Directory.Exists(ShotFolder)) Directory.Move(ShotFolder, keep); carShots.Clear(); shotsAsked = false; float t0 = Time.unscaledTime, worst = 0; OpenMenu(true); OpenCarAlone(); yield return null; yield return null; while ((shooting || shotsAll == 0 && Time.unscaledTime - t0 < 12f) && Time.unscaledTime - t0 < 80f) { yield return null; worst = Mathf.Max(worst, Time.unscaledDeltaTime); }
        Directory.CreateDirectory(ShotFolder); W("  CARSHOTS " + shotsDone + " of " + shotsAll + " in " + (Time.unscaledTime - t0).ToString("F1") + " s, longest picture " + (worst * 1000).ToString("F0") + " ms, size " + Directory.GetFiles(ShotFolder).Sum(q => new FileInfo(q).Length) / 1024 + " KB"); yield return new WaitForSecondsRealtime(1.5f); yield return StyleShot("carshots"); carGrid = carAlone = gridOpen = false; OpenMenu(false); if (Directory.Exists(keep)) Directory.Delete(keep, true); testShots = false;
    }
    IEnumerator ShootCars()
    {
        practice = true; string to = Path.Combine(BepInEx.Paths.BepInExRootPath, "carshots"); Directory.CreateDirectory(to); SceneManager.LoadScene("MENU - CAR SELECT"); yield return null; yield return null; var m = FindAnyObjectByType<CarSelectMenu>(); int n = 0; long size = 0; m.enabled = false;
        var first = m.CarsList[0].Cars[0]; W("  SHOTS menu model=" + (first.CarSelectObject == null ? "none" : first.CarSelectObject.name + " under " + (first.CarSelectObject.transform.parent == null ? "-" : first.CarSelectObject.transform.parent.name)) + " renderers=" + (first.CarSelectObject == null ? 0 : first.CarSelectObject.GetComponentsInChildren<Renderer>(true).Length));
        foreach (var g in m.CarsList) foreach (var c in g.Cars) if (c.CarSelectObject != null) c.CarSelectObject.SetActive(false);
        for (int x = 0; x < m.CarsList.Count; x++) for (int y = 0; y < m.CarsList[x].Cars.Count; y++)
        {
            var o = m.CarsList[x].Cars[y].CarSelectObject; if (o == null) { W("  SHOTS no model for " + x + "," + y); continue; } o.SetActive(true); yield return null; if (x == 0) { yield return null; yield return null; } for (int turn = 0; turn < 4; turn++) { byte[] png = null; try { png = Photograph(o, 640, 320, turn * 90); } catch (Exception e) { W("  SHOTS " + x + "," + y + ": " + e.Message); } if (png == null) continue; File.WriteAllBytes(Path.Combine(to, x + "_" + y + "_r" + turn + ".png"), png); n++; size += png.Length; } o.SetActive(false);   // the models are stored facing different ways, so all four sides, to pick the same one for every car
        }
        W("  SHOTS taken=" + n + " total=" + size / 1024 + " KB"); yield return TravelNow("MENU - MAIN MENU", null);
    }
}
