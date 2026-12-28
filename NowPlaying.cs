using System;
using System.Collections;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.SceneManagement;

// A small "now playing" bar in the style of the race display. The bottom middle of the screen is free in races and on foot; it stays away from menus, pauses and conversations.
public partial class XFPerfFix
{
    static ConfigEntry<int> BarShow, BarPlace, BarSize; static Song barSong; static float barSince = -99, barIn, talkNext, barPeak = 0.01f; static bool barTail, talking; static readonly float[] spectrum = new float[256], barBand = new float[9]; static Texture2D slantL, slantR;
    static readonly string[] barShows = { "OFF", "WHEN A SONG STARTS", "ALWAYS" }, barPlaces = { "BOTTOM", "TOP" }; const float BarStay = 7f;
    static void SetupNowPlaying(ConfigFile cfg)
    {
        BarShow = cfg.Bind("Now playing", "Show", 1, new ConfigDescription("0 off, 1 for a moment when a song starts, 2 always.", new AcceptableValueRange<int>(0, 2))); BarPlace = cfg.Bind("Now playing", "Place", 0, new ConfigDescription("0 bottom, 1 top.", new AcceptableValueRange<int>(0, 1))); BarSize = cfg.Bind("Now playing", "Size", 100, new ConfigDescription("Size in percent.", new AcceptableValueRange<int>(70, 150)));
        int at = rows.FindIndex(q => q.label == "Now playing") + 1;
        rows.Insert(at, new Row { page = MusicPage, section = "MUSIC PLAYER", label = "Next song", help = "Skips to the next song. Also turns the player on.", value = () => "", press = () => { if (jukeOn) JukeSkip(true); else JukeSwitch(true); } });
        rows.Insert(at + 1, new Row { page = MusicPage, section = "MUSIC PLAYER", label = "Previous song", help = "Goes back to the previous song.", value = () => "", press = () => { if (jukeOn) JukeSkip(false); } });
        at = rows.FindIndex(q => q.label == "Play pairs together"); Func<ConfigEntry<int>, int, Action<int>> turn = (e, n) => d => { e.Value = (e.Value + d + n) % n; barSince = Time.unscaledTime; };
        rows.Insert(at, new Row { page = MusicPage, section = "NOW PLAYING BAR", label = "Show the bar", help = "A small bar with the current song. It hides in menus, when paused and during conversations.", value = () => barShows[BarShow.Value], change = turn(BarShow, 3), reset = () => BarShow.Value = 1, list = () => barShows, now = () => BarShow.Value, pick = k => { BarShow.Value = k; barSince = Time.unscaledTime; } });
        rows.Insert(at + 1, new Row { page = MusicPage, section = "NOW PLAYING BAR", label = "Bar position", help = "Shows the bar at the top or bottom of the screen.", value = () => barPlaces[BarPlace.Value], change = turn(BarPlace, 2), reset = () => BarPlace.Value = 0, hide = () => BarShow.Value == 0 });
        rows.Insert(at + 2, new Row { page = MusicPage, section = "NOW PLAYING BAR", label = "Bar size", help = "How big the bar is.", value = () => BarSize.Value + "%", change = d => BarSize.Value = Mathf.Clamp(BarSize.Value + d * 5, 70, 150), reset = () => BarSize.Value = 100, type = v => BarSize.Value = v, min = 70, max = 150, hide = () => BarShow.Value == 0 });
    }
    static bool Talking { get { if (InRace) return false; if (Time.unscaledTime > talkNext) { talkNext = Time.unscaledTime + 0.25f; talking = FindObjectsByType<Conversation>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Any(q => q.Active); } return talking; } }
    static bool BarWanted
    {
        get
        {
            if (BarShow.Value == 0 || !JukeLive || nowSong == null || songBusy) return false; if (menuOpen) return page == MusicPage && !AnyOverlay; if (BarShow.Value == 1 && Time.unscaledTime - barSince > BarStay) return false;
            return Time.timeScale > 0.01f && !SceneManager.GetActiveScene().name.StartsWith("MENU") && !Talking;
        }
    }
    static void UpdateBar()
    {
        if (jukeOn && nowSong != null && inTail && !barTail && nowSong == barSong) swapAt = Time.unscaledTime + (barIn > 0.9f ? 0f : 0.55f);   // when the bar has to come in first, the cards change places once it is there
        if (jukeOn && nowSong != null && (nowSong != barSong || inTail != barTail)) { barSong = nowSong; barTail = inTail; barSince = Time.unscaledTime; } if (!jukeOn) barSong = null;
        barIn = Mathf.MoveTowards(barIn, BarWanted ? 1 : 0, Time.unscaledDeltaTime / 0.35f); if (barIn <= 0 || jukeB == null) return;
        // The moving bars follow the song itself.
        int deck = inTail ? 2 : 0; var src = juke[deck + 1].isPlaying && juke[deck + 1].time > 0 ? juke[deck + 1] : juke[deck].isPlaying ? juke[deck] : juke[deck + 1]; src.GetSpectrumData(spectrum, 0, FFTWindow.BlackmanHarris); float top = 0.0001f;
        for (int b = 0; b < barBand.Length; b++) { int lo = Mathf.RoundToInt(Mathf.Pow(2, b * 0.8f)), hi = Mathf.Max(lo + 1, Mathf.RoundToInt(Mathf.Pow(2, (b + 1) * 0.8f))); float v = 0; for (int i = lo; i < hi && i < spectrum.Length; i++) v = Mathf.Max(v, spectrum[i]); v *= 1 + b * 0.9f; top = Mathf.Max(top, v); float to = Mathf.Clamp01(Mathf.Sqrt(v / barPeak)); barBand[b] = to > barBand[b] ? Mathf.Lerp(barBand[b], to, Mathf.Min(1, Time.unscaledDeltaTime * 30f)) : Mathf.MoveTowards(barBand[b], to, Time.unscaledDeltaTime * 2.2f); }
        barPeak = Mathf.Max(top, Mathf.Lerp(barPeak, top, Mathf.Min(1, Time.unscaledDeltaTime * 0.5f)));
    }
    static Texture2D Slant(bool right)
    {
        const int n = 64; var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp }; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float edge = right ? n - y - 1 - x + 0.5f : x - y + 0.5f; t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(edge + 0.5f))); } t.Apply(); return t;   // corners cut off at the top, like the game's own panels
    }
    static string Clock(double s) { int t = Mathf.Max(0, (int)s); return t / 60 + ":" + (t % 60).ToString("00"); }
    // ------------------------------------------------------------ the cards
    static Texture2D endlessPic; static float swapAt = -99; const float SwapTime = 0.75f;
    // A lying eight, drawn from its formula, in the same plain style as the rest.
    static Texture2D EndlessPic()
    {
        if (endlessPic != null) return endlessPic; const int w = 160, h = 80; var pts = new Vector2[160]; for (int i = 0; i < pts.Length; i++) { float t = i * Mathf.PI * 2 / pts.Length, d = 1 + Mathf.Sin(t) * Mathf.Sin(t); pts[i] = new Vector2(w * 0.5f + 66f * Mathf.Cos(t) / d, h * 0.5f + 84f * Mathf.Sin(t) * Mathf.Cos(t) / d); }
        endlessPic = new Texture2D(w, h, TextureFormat.RGBA32, true) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear }; var px = new Color[w * h]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float best = 1e9f; var at = new Vector2(x + 0.5f, y + 0.5f); foreach (var q in pts) best = Mathf.Min(best, (q - at).sqrMagnitude); px[y * w + x] = new Color(1, 1, 1, Mathf.Clamp01(8.5f - Mathf.Sqrt(best))); } endlessPic.SetPixels(px); endlessPic.Apply(); return endlessPic;
    }
    void Panel(float x, float y, float w, float h, Color back, bool atTop)
    {
        if (fitOn) { FitFill(new Rect(x, y, w, h), back.a); fitOn = false; Panel(x, y, w, h, back, atTop); fitOn = true; return; }
        x = Mathf.Round(x); y = Mathf.Round(y); w = Mathf.Round(w); h = Mathf.Round(h); Flat(new Rect(x + h, y, w - 2 * h, h), back); var old = GUI.color; GUI.color = back; if (atTop) { GUI.DrawTextureWithTexCoords(new Rect(x, y, h, h), slantL, new Rect(0, 1, 1, -1)); GUI.DrawTextureWithTexCoords(new Rect(x + w - h, y, h, h), slantR, new Rect(0, 1, 1, -1)); } else { GUI.DrawTexture(new Rect(x, y, h, h), slantL); GUI.DrawTexture(new Rect(x + w - h, y, h, h), slantR); } GUI.color = old;
    }
    // One card: the bars, the title and where the song is. behind (0 to 1): how far it is tucked away behind the other card, where only its edge with the title shows.
    void Card(Song s, bool second, float mid, float y, float w, float h, float u, float alpha, float behind, bool atTop, bool live)
    {
        float k = Mathf.Lerp(1f, 0.88f, behind); w *= k; float x = mid - w / 2; Color accent = Accent, back = Color.Lerp(new Color(0.05f, 0.06f, 0.08f, 0.72f), new Color(0.12f, 0.13f, 0.17f, 0.62f), behind); back.a *= alpha; float show = alpha * Mathf.Clamp01(1.2f - behind * 2f), peek = alpha * Mathf.Clamp01(behind * 2.5f - 1.4f); Panel(x, y, w, h, back, atTop);
        var font = rowStyle.font; bool own = LookFont.Value == "Default"; if (own) { var teko = FontOf(gameFonts[0, 0]); if (teko != null) rowStyle.font = teko; else own = false; } bool wrap = rowStyle.wordWrap; rowStyle.wordWrap = false; var clip = rowStyle.clipping; rowStyle.clipping = TextClipping.Clip; float big = own ? 27 : 19, small = own ? 16 : 12;
        if (peek > 0) { string t = nowSong != null && s.title == nowSong.title ? "FINAL LAP VERSION" : s.title.ToUpper(); accent.a = peek; Draw(new Rect(x + h * 0.6f, atTop ? y + h - 21 * u : y + 2 * u, w - h * 1.2f, 19 * u), (following ? "FINAL LAP:  " : "THEN:  ") + t, new Color(0.84f, 0.86f, 0.9f, peek), TextAnchor.MiddleCenter, small * 0.95f * u, true); }
        if (show > 0)
        {
            accent.a = show; double now = AudioSettings.dspTime, loop = LoopOf(s), first = second ? tailAt + IntroOf(s) : songStart, from = first - IntroOf(s), to = !second && tail != null && !following ? tailAt : songEnd; bool endless = songEnd > 1e300 && !(second && !following); float part = !live ? 1f : endless ? (float)(now < first ? 0 : (now - first) % loop / loop) : Mathf.Clamp01((float)((now - from) / Math.Max(1, to - from)));
            float bx = x + h * 0.95f, bw = 4 * u; for (int b = 0; b < barBand.Length; b++) { float bh = Mathf.Max(3 * u, (live ? barBand[b] : 0) * 34 * u); Flat(new Rect(bx + b * (bw + 2 * u), y + h - 14 * u - bh, bw, bh), accent); } float tx = bx + barBand.Length * (bw + 2 * u) + 12 * u, right = x + w - h * 0.95f;
            string head = endless ? second ? "FINAL LAP" : "NOW PLAYING" : second ? "NOW PLAYING  -  PART 2" : tail != null ? "NOW PLAYING  -  PART 1" : "NOW PLAYING"; Draw(new Rect(tx, y + 5 * u, right - tx, 18 * u), head, accent, TextAnchor.MiddleLeft, small * u, true);
            if (endless) { var old = GUI.color; GUI.color = accent; GUI.DrawTexture(new Rect(right - 30 * u, y + 6.5f * u, 30 * u, 15 * u), EndlessPic()); GUI.color = old; } else if (live) Draw(new Rect(tx, y + 5 * u, right - tx, 18 * u), Clock(now - from) + " / " + Clock(to - from), new Color(0.75f, 0.78f, 0.83f, show), TextAnchor.MiddleRight, small * u);
            string title = s.title.ToUpper(); rowStyle.fontSize = FontPx(big * u); rowStyle.fontStyle = FontStyle.Bold; float need = rowStyle.CalcSize(new GUIContent(title)).x; if (need > right - tx) big *= (right - tx) / need; Draw(new Rect(tx, y + 20 * u, right - tx, 30 * u), title, new Color(1, 1, 1, show), TextAnchor.MiddleLeft, big * u, true);
            Fill(new Rect(x, y + (atTop ? 0 : h - 3 * u), w, 3 * u), new Color(1, 1, 1, 0.18f * show)); Fill(new Rect(x, y + (atTop ? 0 : h - 3 * u), w * part, 3 * u), accent);
        }
        rowStyle.font = font; rowStyle.wordWrap = wrap; rowStyle.clipping = clip;
    }
    void DrawNow()
    {
        if (barIn <= 0 || barSong == null || nowSong == null || nowSong.b == null) return; if (slantL == null) { slantL = Slant(false); slantR = Slant(true); }
        float ease = 1 - Mathf.Pow(1 - barIn, 3), u = Screen.height / 1080f * BarSize.Value / 100f, h = 58 * u, w = Mathf.Min(470 * u, Screen.width * 0.44f), mid = Screen.width / 2f, m = 24 * Screen.height / 1080f, up = 21 * u; bool atTop = BarPlace.Value == 1; if (menuOpen && LookSide.Value != 1) mid += (LookSide.Value == 0 ? 1 : -1) * 338 * MenuUnit;   // in the free part beside the menu
        float home = atTop ? Mathf.Lerp(-h - up, m, ease) : Mathf.Lerp(Screen.height + up, Screen.height - h - m, ease), away = atTop ? 1 : -1, t = Mathf.Clamp01((Time.unscaledTime - swapAt) / SwapTime); t = t * t * (3 - 2 * t); bool pair = tail != null && tail.b != null;
        if (!pair || inTail && t >= 1f) { Card(inTail && pair ? tail : nowSong, inTail && pair, mid, home, w, h, u, ease, 0, atTop, true); return; }
        if (!inTail) t = 0; float out_ = atTop ? -1 : 1;   // the front card slides off the screen while the one behind comes forward into its place
        float behind = 1 - t; if (t < 0.5f) { Card(tail, true, mid, home + away * up * behind, w, h, u, ease, behind, atTop, inTail); Card(nowSong, false, mid, home + out_ * t * (h + m) * 1.1f, w, h, u, ease * (1 - t), 0, atTop, !inTail); } else { Card(nowSong, false, mid, home + out_ * t * (h + m) * 1.1f, w, h, u, ease * (1 - t), 0, atTop, false); Card(tail, true, mid, home + away * up * behind, w, h, u, ease, behind, atTop, true); }
    }

    // Looks at both kinds of change: the full song, and following a race.
    IEnumerator CardTest()
    {
        int show = BarShow.Value, place = BarPlace.Value, racers = PracticeRacers.Value; bool f0 = JukeFollow.Value, j0 = JukeJoin.Value, was = jukeOn; string pairs0 = PairStore.Value; PairStore.Value = ""; LoadPairs(); BarShow.Value = 2; BarPlace.Value = 0; PracticeRacers.Value = 0; JukeJoin.Value = true; JukeFollow.Value = false; Action<string> shot = n => ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "card_" + n + ".png")); JukeSwitch(false);
        yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); yield return new WaitForSecondsRealtime(3f); var a = songs[3]; var b = songs.First(q => q.title == "Kasei" && q.group == "RACES"); jukeOn = true; yield return PlayChange(a, b); yield return new WaitForSecondsRealtime(2f); shot("1peek"); while (!inTail) yield return null; yield return new WaitForSecondsRealtime(0.22f); shot("2slide"); yield return new WaitForSecondsRealtime(0.2f); shot("3slide"); yield return new WaitForSecondsRealtime(1f); shot("4after"); yield return new WaitForSecondsRealtime(0.3f); W("  CARD change seen: now " + SongName(tail) + ", bar shown=" + (barIn > 0.99f));
        JukeFollow.Value = true; practiceSolo = false; yield return null; yield return null; while (songBusy) yield return null; yield return new WaitForSecondsRealtime(1.5f); shot("5endless"); yield return new WaitForSecondsRealtime(0.3f); W("  CARD following: " + SongName(nowSong) + " endless=" + (songEnd > 1e300)); BarPlace.Value = 1; yield return new WaitForSecondsRealtime(0.4f); shot("6top"); yield return new WaitForSecondsRealtime(0.3f); BarPlace.Value = 0; BarShow.Value = 1; barSince = -99; yield return new WaitForSecondsRealtime(0.8f); bool hidden = barIn <= 0; RaceManager.CurrentRaceManager.MusicLastlap.SetActive(true); yield return new WaitForSecondsRealtime(0.45f); shot("7lastlap"); yield return new WaitForSecondsRealtime(1.6f); shot("8lastlap"); yield return new WaitForSecondsRealtime(0.4f); W("  CARD hidden before the last lap=" + hidden + ", back for the change=" + (barIn > 0.99f));
        practiceSolo = true; JukeSwitch(was); BarShow.Value = show; BarPlace.Value = place; PracticeRacers.Value = racers; JukeFollow.Value = f0; JukeJoin.Value = j0; PairStore.Value = pairs0; LoadPairs(); yield return TravelNow("MENU - MAIN MENU", null);
    }

    IEnumerator NowTest()
    {
        int show = BarShow.Value, place = BarPlace.Value, size = BarSize.Value, racers = PracticeRacers.Value; bool was = jukeOn; string car0 = PracticeCar.Value; PracticeRacers.Value = 0; PracticeCar.Value = "0,0"; BarShow.Value = 1; BarPlace.Value = 0; BarSize.Value = 100; Action<string> shot = n => ScreenCapture.CaptureScreenshot(Path.Combine(BepInEx.Paths.BepInExRootPath, "now_" + n + ".png")); Func<string, WaitForSecondsRealtime> wait = q => new WaitForSecondsRealtime(float.Parse(q, System.Globalization.CultureInfo.InvariantCulture));
        yield return TravelNow(tracks.First(q => q.EndsWith("Beach")), null); float t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 10f && !CanSwap) yield return null; JukeSwitch(false); yield return wait("0.5"); PlaySong(songs[1]); while (songBusy) yield return null; yield return wait("2.5"); string bands = string.Join(" ", barBand.Select(q => q.ToString("F1"))); shot("race"); yield return wait("0.4"); bool seen = barIn > 0.99f; yield return wait("6"); W("  NOW in a race: shown=" + seen + ", gone after a moment=" + (barIn <= 0) + ", moving bars=" + bands);
        BarShow.Value = 2; BarPlace.Value = 1; yield return wait("1"); shot("top"); yield return wait("0.4"); BarPlace.Value = 0; page = MusicPage; selected = rows.FindIndex(q => q.label == "Next song"); OpenMenu(true); yield return wait("0.8"); shot("menu"); yield return wait("0.4"); string a = SongName(nowSong); rows[selected].press(); yield return null; while (songBusy) yield return null; yield return null; string b = SongName(nowSong); rows[selected + 1].press(); yield return null; while (songBusy) yield return null; yield return null; W("  NOW next and previous: " + a + " > " + b + " > " + SongName(nowSong)); OpenMenu(false);
        yield return TravelNow("NOMAD - ProvingGrounds Outside", null); t0 = Time.unscaledTime; while (Time.unscaledTime - t0 < 12f && FootMe == null) yield return null; yield return wait("1.5"); shot("foot"); yield return wait("0.4"); W("  NOW on foot: shown=" + (barIn > 0.99f) + ", talking=" + Talking); yield return TravelNow("MENU - MAIN MENU", null); yield return wait("2"); W("  NOW in the game's menu: shown=" + (barIn > 0)); JukeSwitch(was); BarShow.Value = show; BarPlace.Value = place; BarSize.Value = size; PracticeRacers.Value = racers; PracticeCar.Value = car0;
    }
}
