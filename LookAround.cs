using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

// Looking around while the mod's menu is open: right stick, or dragging with the mouse beside the menu. Only the picture turns. The game's own camera is put back after every picture, so nothing is left to undo.
public partial class XFPerfFix
{
    static float lookYaw, lookPitch, lookInX, lookInY, lookSeen = -99; static bool lookDrag, lookHeld; static Vector3 lookMouse, lookPos; static Quaternion lookRot; static Transform lookAround; static float lookAroundAt = -9; static Vector2? testLook;
    static bool LookReady { get { return menuOpen && !AnyOverlay && LookPivot() != null; } }
    // The car, or the character on foot. In the game's own menus there is nothing to walk round.
    static Transform LookPivot()
    {
        if (lookAround != null && lookAround.gameObject.activeInHierarchy && Time.unscaledTime - lookAroundAt < 1f) return lookAround; if (lookAround == null && Time.unscaledTime - lookAroundAt < 1f) return null; lookAroundAt = Time.unscaledTime; lookAround = null; if (rewinding || SplitScreenManager.SplitScreenOn) return null;
        var c = CarCamera.MainCamera; if (c != null && c.isActiveAndEnabled && c.Car != null) lookAround = c.Car.transform; else { var me = FootMe; if (me != null) lookAround = me.transform; } return lookAround;
    }
    static void SetupLookAround() { Camera.onPreCull += LookPre; Camera.onPostRender += LookPost; }
    // The game treats a moving mouse like the right stick. In the menu only a real stick counts: with the mouse one looks around by pressing it beside the menu and dragging.
    static float OnStick(Rewired.Player p, string axis) { try { return p.IsCurrentInputSource(axis, Rewired.ControllerType.Joystick) ? p.GetAxis(axis) : 0f; } catch { return 0f; } }
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern void mouse_event(uint what, int dx, int dy, uint data, UIntPtr extra);   // for the test only
    // The mouse: pressed beside the menu, not on it.
    static bool LookMouse(Rect panel, Vector2 at)
    {
        if (lookDrag) { if (!Input.GetMouseButton(0) || !LookReady) { lookDrag = false; return true; } var d = Input.mousePosition - lookMouse; lookMouse = Input.mousePosition; float k = 220f / Screen.height; TurnLook(d.x * k, -d.y * k); return true; }
        if (!Input.GetMouseButtonDown(0) || panel.Contains(at) || searching || searchField.Contains(at) || !LookReady) return false; lookDrag = true; lookMouse = Input.mousePosition; return true;
    }
    static void TurnLook(float yaw, float pitch) { lookYaw = Mathf.Repeat(lookYaw + yaw + 180f, 360f) - 180f; lookPitch = Mathf.Clamp(lookPitch + pitch, -60f, 75f); lookSeen = Time.unscaledTime; }
    static void UpdateLook()
    {
        float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime); if (testLook.HasValue && menuOpen) { lookInX = testLook.Value.x; lookInY = testLook.Value.y; }
        if (!menuOpen) { lookDrag = false; if (lookYaw != 0 || lookPitch != 0) { float k = Mathf.Exp(-16f * dt); lookYaw *= k; lookPitch *= k; if (Mathf.Abs(lookYaw) + Mathf.Abs(lookPitch) < 0.3f) lookYaw = lookPitch = 0; } return; }   // swings back quickly, so driving on is not from the side
        var s = new Vector2(lookInX, lookInY); if (s.magnitude < 0.22f || !LookReady) return; float push = Mathf.Clamp01((s.magnitude - 0.22f) / 0.7f); s = s.normalized * push * push * 150f * dt; var o = OptionsMenu.CurrentSettings; TurnLook(s.x * (o != null && o.InvertX ? -1 : 1), -s.y * 0.7f * (o != null && o.InvertY ? -1 : 1));
    }
    static void LookPre(Camera c)
    {
        lookHeld = false; if (lookYaw == 0 && lookPitch == 0 || lookAround == null || !DrawsWorld(c)) return; var t = c.transform; lookPos = t.position; lookRot = t.rotation; bool car = CarCamera.MainCamera != null && CarCamera.MainCamera.Car != null && lookAround == CarCamera.MainCamera.Car.transform; var up = car ? lookAround.up : Vector3.up; var mid = lookAround.position + up * (car ? 0.7f : 1.1f); var from = lookPos - mid; float far = from.magnitude; if (far < 0.5f || far > 60f) return;
        // how high the camera stands now, so that it never goes over the top or under the ground
        float high = Mathf.Asin(Mathf.Clamp(Vector3.Dot(from / far, up), -1, 1)) * Mathf.Rad2Deg, pitch = Mathf.Clamp(high + lookPitch, 2f, 82f) - high; var turn = Quaternion.AngleAxis(lookYaw, up); var side = Vector3.Cross(up, from).normalized; var all = turn * Quaternion.AngleAxis(-pitch, side); var to = all * from; float free = far;
        foreach (var h in Physics.SphereCastAll(mid, 0.25f, to / far, far, ~0, QueryTriggerInteraction.Ignore)) if (h.distance > 0 && h.distance < free && !h.transform.IsChildOf(lookAround) && !lookAround.IsChildOf(h.transform)) free = h.distance;
        t.SetPositionAndRotation(mid + to / far * Mathf.Max(car ? 2.2f : 1f, free), all * lookRot); lookHeld = true;
    }
    static void LookPost(Camera c) { if (!lookHeld || !DrawsWorld(c)) return; lookHeld = false; c.transform.SetPositionAndRotation(lookPos, lookRot); }

    IEnumerator AroundTest()
    {
        int racers = PracticeRacers.Value; string car0 = PracticeCar.Value; PracticeRacers.Value = 0; PracticeCar.Value = "0,0"; Action<string> shot = n => ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "around_" + n + ".png")); yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); float t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 14f && !CanGoBack) yield return null; autopilot = true; yield return new WaitForSecondsRealtime(4f);
        page = 0; selected = rows.FindIndex(q => q.label == "Shadow sharpness"); OpenMenu(true); yield return new WaitForSecondsRealtime(0.4f); var cam = CarCamera.MainCamera.Cam.transform; Func<float> gap = () => Quaternion.Angle(cam.rotation, Quaternion.LookRotation(MyCar.Car.transform.forward, MyCar.Car.transform.up)); float g0 = gap(); testLook = new Vector2(1, 0); yield return new WaitForSecondsRealtime(0.7f); testLook = Vector2.zero; yield return new WaitForSecondsRealtime(0.2f); W("  AROUND in the car: turned " + lookYaw.ToString("F0") + " degrees, game's own camera off its place by " + (gap() - g0).ToString("F1") + " degrees, still slow=" + (Time.timeScale > 0 && Time.timeScale < 0.2f)); shot("car1"); yield return new WaitForSecondsRealtime(0.3f);
        testLook = new Vector2(0.4f, 1); yield return new WaitForSecondsRealtime(0.9f); testLook = Vector2.zero; yield return new WaitForSecondsRealtime(0.2f); shot("car2"); yield return new WaitForSecondsRealtime(0.3f); testLook = new Vector2(1, -1); yield return new WaitForSecondsRealtime(1f); testLook = Vector2.zero; yield return new WaitForSecondsRealtime(0.2f); shot("car3"); yield return new WaitForSecondsRealtime(0.3f);
        page = 1; PageChanged(); yield return new WaitForSecondsRealtime(0.3f); float y1 = lookYaw; testLook = new Vector2(-1, 0); yield return new WaitForSecondsRealtime(0.4f); testLook = Vector2.zero; lookYaw = lookPitch = 0; for (int i = 0; i < 40; i++) { mouse_event(1, i < 20 ? 12 : -12, 0, 0, UIntPtr.Zero); yield return null; } W("  AROUND moving the mouse alone turns nothing=" + (Mathf.Abs(lookYaw) + Mathf.Abs(lookPitch) < 0.01f)); { var at = new Vector2(menuPanel.xMax + 300, Screen.height * 0.6f); int steps = 0; while ((MouseAt - at).magnitude > 40 && steps++ < 200) { var d = at - MouseAt; mouse_event(1, (int)Mathf.Clamp(d.x, -60, 60), (int)Mathf.Clamp(d.y, -60, 60), 0, UIntPtr.Zero); yield return null; } mouse_event(2, 0, 0, 0, UIntPtr.Zero); yield return null; yield return null; for (int i = 0; i < 20; i++) { mouse_event(1, 10, 0, 0, UIntPtr.Zero); yield return null; } float dragged = lookYaw; mouse_event(4, 0, 0, 0, UIntPtr.Zero); yield return null; yield return null; for (int i = 0; i < 10; i++) { mouse_event(1, -10, 0, 0, UIntPtr.Zero); yield return null; } W("  AROUND dragging beside the menu turns " + dragged.ToString("F0") + " degrees, after letting go it stays=" + (Mathf.Abs(lookYaw - dragged) < 0.01f)); } y1 = lookYaw; W("  AROUND on a page where time stands still: turned " + (lookYaw - y1).ToString("F0") + " degrees"); OpenMenu(false); yield return new WaitForSecondsRealtime(0.45f); W("  AROUND menu closed: left over " + lookYaw.ToString("F1") + " degrees, camera " + (gap() - g0).ToString("F1") + " degrees off, speed " + MyCar.Car.rigid.linearVelocity.magnitude.ToString("F0")); shot("closed"); yield return new WaitForSecondsRealtime(0.3f); autopilot = false;
        yield return TravelNow("NOMAD - ProvingGrounds Outside", null); t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 12f && FootMe == null) yield return null; yield return new WaitForSecondsRealtime(2f); page = 0; OpenMenu(true); yield return new WaitForSecondsRealtime(1.2f); testLook = new Vector2(1, 0.2f); yield return new WaitForSecondsRealtime(1f); testLook = Vector2.zero; yield return new WaitForSecondsRealtime(0.2f); W("  AROUND on foot: ready=" + LookReady + " turned " + lookYaw.ToString("F0") + " degrees"); shot("foot"); yield return new WaitForSecondsRealtime(0.3f); OpenMenu(false); testLook = null; PracticeRacers.Value = racers; PracticeCar.Value = car0; yield return TravelNow("MENU - MAIN MENU", null); yield return new WaitForSecondsRealtime(1f); OpenMenu(true); yield return new WaitForSecondsRealtime(1.2f); W("  AROUND in the main menu: ready=" + LookReady + " (should be False)"); OpenMenu(false);
    }
}
