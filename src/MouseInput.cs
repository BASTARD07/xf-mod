using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using GS = GraphicsEditor.GraphicsSettings;

// Mouse in the mod's menu, and typing numbers instead of stepping to them.
public partial class XFPerfFix
{
    struct Spot { public Rect r; public Action over, click; }
    static readonly List<Spot> spots = new List<Spot>(); static Vector3 mouseWas; static float mouseSeen = -10; static bool cursorTaken, cursorShown; static CursorLockMode cursorLock;
    static Row typing; static string typed = ""; static Vector2? testMouse; static bool testClick;
    static bool followRow = true, dragBar, dragging, pressed, lookAgain; static float scrollAt, scrollMax, scrollLine, dragFrom, dragScroll; static Rect listArea, scrollBar;
    static bool ListOpen { get { return menuOpen && !cupGrid && !kesGrid && !netGrid && !campGrid && !upGrid && popRow == null && !dayGrid && !gridOpen && !songGrid && !pairGrid; } }
    static void ScrollBy(float lines) { followRow = false; scrollAt = Mathf.Clamp(scrollAt + lines * scrollLine, 0, scrollMax); lookAgain = true; }
    // A click counts when the button is let go, so pressing and pulling can move the list instead.
    static bool MousePress()
    {
        var at = MouseAt; if (Input.GetMouseButtonDown(0)) { pressed = true; dragging = false; dragFrom = at.y; dragScroll = scrollAt; var grip = scrollBar; grip.xMin -= scrollBar.width; grip.xMax += scrollBar.width; dragBar = ListOpen && scrollMax > 0 && grip.Contains(at); if (!dragBar && !(ListOpen && listArea.Contains(at))) dragScroll = -1; }
        if (!pressed) return false; if (Input.GetMouseButton(0)) DragTo(at.y); if (!Input.GetMouseButtonUp(0)) return false; bool click = !dragging && !dragBar; pressed = dragging = dragBar = false; return click;
    }
    static void DragTo(float y)
    {
        if (!ListOpen || dragScroll < 0 || scrollMax <= 0) return; if (dragBar) { followRow = false; scrollAt = Mathf.Clamp01((y - scrollBar.y) / scrollBar.height) * scrollMax; return; }
        if (!dragging && Mathf.Abs(y - dragFrom) < scrollLine * 0.3f) return; dragging = true; followRow = false; scrollAt = Mathf.Clamp(dragScroll + dragFrom - y, 0, scrollMax);
    }
    static void Hot(Rect r, Action over, Action click) { spots.Add(new Spot { r = r, over = over, click = click }); }
    static Vector2 MouseAt { get { if (testMouse.HasValue) return testMouse.Value; var m = Input.mousePosition; return new Vector2(m.x, Screen.height - m.y); } }

    static void MenuCursor(bool open)
    {
        typing = null; pressed = dragging = dragBar = false; mouseWas = Input.mousePosition; mouseSeen = -10; if (open && !cursorTaken) { cursorTaken = true; cursorShown = Cursor.visible; cursorLock = Cursor.lockState; } else if (!open && cursorTaken) { cursorTaken = false; Cursor.visible = cursorShown; Cursor.lockState = cursorLock; }
    }
    static void KeepCursor() { Cursor.lockState = CursorLockMode.None; Cursor.visible = Time.unscaledTime - mouseSeen < 3f; }   // the game hides it again on every frame while on foot

    // True when the mouse or the typing used this frame, so the other keys must not.
    bool UpdateMouse()
    {
        if (naming && !campGrid) return false;   // the window for a name is above everything
        bool click = MousePress() || testClick; testClick = false; bool moved = (Input.mousePosition - mouseWas).sqrMagnitude > 4f || testMouse.HasValue; if (dragging || dragBar) { mouseWas = Input.mousePosition; mouseSeen = Time.unscaledTime; return true; } if (lookAgain && Time.unscaledTime - mouseSeen < 3f) moved = true; lookAgain = false; mouseWas = Input.mousePosition; if (moved || click) mouseSeen = Time.unscaledTime;
        if (typing != null)
        {
            foreach (char c in Input.inputString) if (c == '\b') typed = typed.Length > 0 ? typed.Substring(0, typed.Length - 1) : ""; else if (typing.name != null ? !char.IsControl(c) && typed.Length < 24 : char.IsDigit(c) && typed.Length < 5) typed += c;
            if (Input.GetKeyDown(KeyCode.Escape)) { typing = null; return true; }
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Tab)) { FinishTyping(); return true; }
            if (!click) return true; FinishTyping();
        }
        if (moved || click)
        {
            var at = MouseAt; int i = spots.FindLastIndex(q => q.r.Contains(at));
            if (i >= 0) { var s = spots[i]; if (s.over != null) s.over(); if (click) { if (s.click != null) s.click(); return true; } } else if (click) return true;
        }
        if (Input.GetKeyDown(KeyCode.Return) && !naming && !cupGrid && !kesGrid && !netGrid && !campGrid && !dayGrid && !gridOpen && !songGrid && !pairGrid && !upGrid && popRow == null && (rows[selected].type != null || rows[selected].name != null)) { StartTyping(rows[selected]); return true; }
        return false;
    }
    static void StartTyping(Row r) { EndCompare(); typing = r; typed = ""; }
    static void FinishTyping() { var r = typing; typing = null; if (r != null && r.name != null) { if (typed.Trim() != "") r.name(typed); return; } int v; if (r != null && int.TryParse(typed, out v)) r.type(Mathf.Clamp(v, r.min, r.max)); }
    const float ArrowWidth = 30, ValueWidth = 292;
    static void ClickRow(Row r, Rect value)
    {
        float x = MouseAt.x, edge = value.width * ArrowWidth / ValueWidth; bool onValue = x >= value.xMin - edge * 0.3f;
        if (onValue && r.change != null && x < value.xMin + edge) { EndCompare(); Step(r, -1, true); return; }
        if (onValue && r.change != null && x > value.xMax - edge && x < value.xMax + edge * 0.3f) { EndCompare(); Step(r, 1, true); return; }
        if (onValue && r.type != null) { StartTyping(r); return; }
        if (r.press != null) { EndCompare(); r.press(); return; } if (onValue && r.change != null) { EndCompare(); Step(r, 1, true); }
    }

    static void SetupTyping()
    {
        Action<string, string, int, int, Action<int>> num = (section, label, min, max, set) => { var r = rows.FirstOrDefault(q => q.label == label && (section == null || q.section == section)); if (r == null) { I.Logger.LogError("Typing: no option " + label); return; } r.type = set; r.min = min; r.max = max; };
        for (int i = 0; i < tune.Length; i++) { int k = i; num("ON FOOT", tuneNames[k], 10, 500, v => { tune[k] = v; tuneVersion++; }); }
        num("IN THE CAR", "Top speed", 10, 500, v => topSpeed = v); num("IN THE CAR", "Acceleration", 10, 500, v => carAccel = v); num("IN THE CAR", "Fixed speed", 0, 6000, v => fixedKph = v);
        num(null, "FPS limit", 30, 1000, v => Change((ref GS s) => s.FPS_Target = v));
        num(null, "Render scale", 34, 200, v => { if (UpscalerOn) { FineTune(v); return; } v = Mathf.Max(50, v); StartCost(); RenderScale.Value = v; if (GraphicsEditor.CurrentSettings.ResolutionScale != 1f) Change((ref GS s) => s.ResolutionScale = 1f); UpdateRenderScale(); });
        num(null, "Custom size", 34, 100, v => { StartCost(); CustomScale.Value = v; UpscalerMode.Value = 5; UpdateRenderScale(); }); num(null, "Sharpness", 0, 100, v => UpscaleSharpness.Value = v);
        num(null, "Bounced light strength", 0, 200, v => { StartCost(); LightStrength.Value = v; I.Reapply(); }); num(null, "Corner shading strength", 0, 200, v => { StartCost(); CornerStrength.Value = v; I.Reapply(); }); num(null, "Bloom strength", 0, 200, v => { StartCost(); BloomStrength.Value = v; I.Reapply(); });
        num(null, "Music in races", 50, 400, v => { RaceMusic.Value = v; MusicApply(); });
        num("MENU", "Size", 70, 140, v => LookSize.Value = v); num("MENU", "Background", 20, 140, v => LookOpacity.Value = v); num("PERFORMANCE DISPLAY", "Display size", 70, 160, v => PerfSize.Value = v); num("PERFORMANCE DISPLAY", "Display background", 0, 100, v => PerfOpacity.Value = v);
    }
}
