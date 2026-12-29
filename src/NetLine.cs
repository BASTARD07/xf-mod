using System;
using System.Linq;
using UnityEngine;

// How good the line to each player is, in numbers and as a warning when it matters. Everybody asks everybody once a second and counts what arrives.
public partial class XFPerfFix
{
    static BepInEx.Configuration.ConfigEntry<int> NetLineShow; static readonly string[] lineNames = { "WHEN IT IS BAD", "ALWAYS", "OFF" }; static float nextAsk, nextJudge; static bool allGone;
    enum Line { Good, Weak, Bad, Silent }
    static void RunLine(float t)
    {
        if (t >= nextAsk) { nextAsk = t + 1f; double sent = Time.unscaledTimeAsDouble; foreach (var p in netPlayers) if (p.id != net.Host || NetHost) net.Send(p.id, Note(Msg.Ping, w => w.Write(sent)), false); }   // the host is asked for the clock anyway
        if (t < nextJudge) return; nextJudge = t + 1f; bool driving = netRace && netState >= NetState.Racing; foreach (var p in netPlayers)
        {
            float quiet = t - Mathf.Max(p.seen, p.joined); p.rate = Mathf.Lerp(p.rate, p.places - p.placesWas, 0.4f); p.placesWas = p.places; bool sends = driving && p.Racing && p.placeAt > 0 && (p.finish <= 0 || t - p.placeAt < 3f);   /* whoever has come in may leave the track, and then nothing is missing */ if (sends && p.sendsSince == 0) p.sendsSince = t; if (!sends) p.sendsSince = 0; bool counted = sends && t - p.sendsSince > 5f; int came = p.far.came - p.cameWas, missed = Mathf.Max(0, p.far.missed - p.missedWas); p.cameWas = p.far.came; p.missedWas = p.far.missed; float now1 = !counted ? 0 : came + missed == 0 ? 1f : (float)missed / (came + missed); p.lost = counted ? Mathf.Lerp(p.lost, now1, 0.4f) : 0;   /* a slow computer sends less often, and that is no loss */
            var now = quiet > 3f ? Line.Silent : p.ping > (p.line == Line.Bad ? 210 : 250) || p.lost > 0.35f ? Line.Bad : p.ping > (p.line == Line.Good ? 100 : 85) || p.lost > (p.line == Line.Good ? 0.15f : 0.08f) ? Line.Weak : Line.Good; if (now > p.line && (t - p.joined < 12f || netRace && netState < NetState.Racing) && quiet < 12f) { p.lineFor = 0; continue; }   /* joining and loading make everybody slow to answer */ if (now == p.line) { p.lineFor = 0; continue; } p.lineFor++; if (now != Line.Silent && p.line != Line.Silent && p.lineFor < 3) continue;   // a single bad second is no news
            var was = p.line; p.line = now; p.lineFor = 0; I.W("online: line to player " + (netPlayers.IndexOf(p) + 2) + " is " + now + ", " + p.ping.ToString("F0") + " ms, lost " + (p.lost * 100).ToString("F0") + "%, quiet for " + quiet.ToString("F1") + " s"); if (NetLineShow.Value == 2 || !p.known) continue;
            if (now == Line.Silent) { if (netPlayers.Count > 1 && netPlayers.All(q => t - q.seen > 3f)) { if (!allGone) Toast("CONNECTION", "Nobody can be reached. Your own connection is probably down."); allGone = true; } else Toast("CONNECTION", p.name + " hasn't responded for 3 seconds."); }
            else if (was == Line.Silent) { allGone = false; Toast("CONNECTION", p.name + " is back."); } else if (now == Line.Bad) Toast("CONNECTION", "The connection to " + p.name + " is bad: " + LineText(p) + "."); else if (now == Line.Weak && was == Line.Good && (p.ping > 180 || p.lost > 0.15f)) Toast("CONNECTION", "The connection to " + p.name + " is weak: " + LineText(p) + ".");
        }
    }
    static Line LineNow(NetPlayer p) { return netRace && netState >= NetState.Racing && p.Racing && !p.left && Time.unscaledTime - Mathf.Max(p.seen, p.joined) > 1.2f ? Line.Silent : p.line; }   // said at once in the list, as a message only after three seconds
    static string LineText(NetPlayer p) { return LineNow(p) == Line.Silent ? "no answer" : p.ping <= 0 ? "..." : p.ping.ToString("F0") + " ms" + (p.lost > 0.05f ? ", " + (p.lost * 100).ToString("F0") + "% lost" : ""); }
    static Color LineColour(Line l) { return l == Line.Good ? new Color(0.45f, 0.85f, 0.5f) : l == Line.Weak ? new Color(1f, 0.8f, 0.3f) : new Color(1f, 0.4f, 0.35f); }
    static bool LineShown(NetPlayer p) { if (LineNow(p) != Line.Good) p.lineSeen = Time.unscaledTime; return NetLineShow.Value == 1 || NetLineShow.Value == 0 && p.lineSeen > 0 && Time.unscaledTime - p.lineSeen < 20f; }   // stays for 20 good seconds, instead of coming and going
    // One's own connection: for a guest the line to the host. The host has no such line, so there it is the best one to anybody: when even that is bad, it is one's own.
    static NetPlayer MyLine { get { NetPlayer best = null; if (net != null) foreach (var p in netPlayers) { if (p.left) continue; if (!NetHost) { if (p.id == net.Host) return p; continue; } if (best == null || LineNow(p) < LineNow(best) || LineNow(p) == LineNow(best) && p.ping > 0 && (best.ping <= 0 || p.ping < best.ping)) best = p; } return best; } }
    // Three small bars, as on a telephone.
    static void DrawLine(float x, float y, float s, Line l) { int full = l == Line.Good ? 3 : l == Line.Weak ? 2 : l == Line.Bad ? 1 : 0; for (int i = 0; i < 3; i++) { float h = s * (0.4f + 0.3f * i); Flat(new Rect(x + i * s * 0.38f, y + s - h, s * 0.26f, h), i < full ? LineColour(l) : new Color(1, 1, 1, l == Line.Silent ? 0.35f : 0.2f)); } }
}
