using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// Racing together, first stage: what is sent, and how another player's car is shown from it. How it travels (Steam) is separate, so all of this can be tested on one PC with a pretend connection that is slow, uneven and loses things.
public partial class XFPerfFix
{
    interface ILink { void Send(byte[] b); bool Take(out byte[] b); }
    // A connection that behaves like the internet on a bad day.
    class PretendLink : ILink
    {
        public float delay = 0.06f, uneven = 0.02f, loss = 0.03f; public int sent, lost, bytes; readonly System.Random luck = new System.Random(7); readonly List<KeyValuePair<float, byte[]>> way = new List<KeyValuePair<float, byte[]>>();
        public void Send(byte[] b) { sent++; bytes += b.Length; if (luck.NextDouble() < loss) { lost++; return; } way.Add(new KeyValuePair<float, byte[]>(Time.unscaledTime + delay + (float)luck.NextDouble() * uneven, b)); }
        public bool Take(out byte[] b) { for (int i = 0; i < way.Count; i++) if (way[i].Key <= Time.unscaledTime) { b = way[i].Value; way.RemoveAt(i); return true; } b = null; return false; }
    }
    // One message: who it is about, a running number, and the last three moments, so a single lost message does no harm.
    static byte[] Pack(byte who, ushort number, List<Trace> last) { using (var m = new MemoryStream()) using (var w = new BinaryWriter(m)) { w.Write((byte)0xF1); w.Write((byte)1); w.Write(who); w.Write(number); int n = Mathf.Min(3, last.Count); w.Write((byte)n); for (int i = last.Count - n; i < last.Count; i++) last[i].Write(w); w.Flush(); return m.ToArray(); } }
    static bool Unpack(byte[] b, out byte who, out ushort number, List<Trace> to)
    {
        who = 0; number = 0; to.Clear(); if (b == null || b.Length < 6 || b.Length > 1200 || b[0] != 0xF1 || b[1] != 1) return false; try { using (var r = new BinaryReader(new MemoryStream(b))) { r.ReadInt16(); who = r.ReadByte(); number = r.ReadUInt16(); int n = r.ReadByte(); if (n < 1 || n > 3 || b.Length != 6 + n * Trace.Size) return false; for (int i = 0; i < n; i++) { var s = Trace.Read(r); if (float.IsNaN(s.t + s.pos.x + s.pos.y + s.pos.z + s.speed.x + s.speed.y + s.speed.z) || !(s.pos.sqrMagnitude < 1e12f) || !(s.speed.sqrMagnitude < 4e6f) || !(Mathf.Abs(s.t) < 1e5f)) return false; to.Add(s); } return true; } } catch { return false; }   // whatever arrives from outside is checked before it is used
    }
    // Another player's car. It is shown a moment late, so there is nearly always a next moment to steer towards; if not, it is carried on along its speed for a short while.
    class FarCar
    {
        readonly List<Trace> had = new List<Trace>(); readonly List<Trace> fresh = new List<Trace>(); float shift; bool any; public float behind = 0.12f; public int guessed, shown, late; public float LastTime { get { return had.Count == 0 ? 0 : had[had.Count - 1].t; } } public float LastSpeed { get { return had.Count == 0 ? 0 : had[had.Count - 1].speed.magnitude; } } const float GuessMost = 0.35f, GuessLine = 4f;   /* along the track's line one can guess for much longer than through the air */
        public int came, missed; ushort lastNo; bool counts;   // from the running numbers: how many there were, and how many never came
        public bool Got(byte[] b, float now) { byte who; ushort number; if (!Unpack(b, out who, out number, fresh)) return false; int step = (short)(ushort)(number - lastNo); if (counts && step > 0 && step < 400) missed += step - 1; else if (counts && step < 0 && step > -400 && missed > 0) missed--; if (!counts || step > 0) lastNo = number; counts = true; came++; Sort(now); return true; }
        public void Got(Trace one, float now) { fresh.Clear(); fresh.Add(one); Sort(now); }
        void Sort(float now) { foreach (var s in fresh) { int i = had.FindLastIndex(q => q.t <= s.t + 0.0005f); if (i >= 0 && Mathf.Abs(had[i].t - s.t) < 0.001f) continue; if (i < had.Count - 1) late++; had.Insert(i + 1, s); } if (had.Count == 0) return; float gap = now - had[had.Count - 1].t; if (!any || gap < shift) shift = gap; else shift = Mathf.Lerp(shift, gap, 0.002f); any = true; while (had.Count > 60) had.RemoveAt(0); }   // shift: the difference between both clocks plus the fastest trip seen
        public bool Now(float now, out Trace s)
        {
            s = default(Trace); if (!any || had.Count < 2) return false; float t = now - shift - behind; shown++; int i = had.FindLastIndex(q => q.t <= t); if (i < 0) { s = had[0]; return true; } if (i < had.Count - 1) { s = Trace.Between(had[i], had[i + 1], t); return true; } guessed++; var a = had[had.Count - 1]; float d = Mathf.Min(t - a.t, GuessMost); s = a; s.t = t; s.pos = a.pos + a.speed * d; return true;
        }
        public float ShownTime(float now) { return now - shift - behind; }
        // Where the car is at this very moment, not where it was: carried on from the last word along its bend. Needed for contact, because at full speed a tenth of a second is 30 m.
        // The road under the car. Carried on through the air alone, a car sinks into the ground and cuts through bends and loops: at full speed there are 30 m between two words. So the height it really had over the road is measured where it really was, and kept where it is shown.
        public bool noRoad; public float high = -1, grip; float raise; public int stuck; float highNow; const float NearRoad = 1.6f;
        static readonly float[] roadFrom = { 2.5f, 8f }; static bool Road(Vector3 pos, Vector3 up, int mask, out RaycastHit hit, out float height) { foreach (float from in roadFrom) if (Physics.Raycast(pos + up * from, -up, out hit, from + 9f, mask, QueryTriggerInteraction.Ignore)) { height = hit.distance - from; return true; } hit = default(RaycastHit); height = -1; return false; }
        void Measure(Trace a, int mask) { RaycastHit hit; float h; var up = a.rot * Vector3.up; if (Physics.Raycast(a.pos + up * 1.2f, -up, out hit, 12f, mask, QueryTriggerInteraction.Ignore)) { h = hit.distance - 1.2f; high = h; } else high = 99f; }
        void Stick(ref Trace s, int mask, float dt)
        {
            if (noRoad || mask == 0) return; bool near = high >= -1f && high < NearRoad; grip = Mathf.MoveTowards(grip, near ? 1f : 0f, dt * 6f); if (near) highNow = highNow == 0 ? high : Mathf.Lerp(highNow, high, 1f - Mathf.Exp(-14f * dt)); var up = s.rot * Vector3.up; RaycastHit hit; float h, need = 0;
            if (high >= -1f && Road(s.pos, up, mask, out hit, out h) && Vector3.Dot(hit.normal, up) > 0.5f) { float want = grip > 0 ? Mathf.Lerp(h, highNow, grip) : h; if (want < 0.25f) want = Mathf.Max(want, Mathf.Min(0.25f, near ? high : 0.25f)); if (Mathf.Abs(want - h) < 5f) { need = want - h; stuck++; if (grip > 0) s.rot = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(up, hit.normal), 0.7f * grip) * s.rot; } }
            raise = Mathf.Abs(need - raise) < 0.6f ? need : Mathf.MoveTowards(raise, need, dt * 45f); s.pos += up * raise;   // in the air it flies on, but never into the ground; another road under it is reached quickly, not in one jump
        }
        // The track's own middle line shows how the road goes on: bends, dips and loops are driven along instead of guessed from the last turn of the wheel.
        struct Guide { public bool ok; public float d; public Vector3 at, way; } public bool noLine; Guide guide, lastGuide; public int led;
        static Guide Find(Trace a) { var g = new Guide(); var m = RaceManager.CurrentRaceManager; var line = m == null ? null : m.CenterSpline; if (line == null || line.Length < 50f || a.speed.sqrMagnitude < 400f) return g; float tf = line.GetNearestPointTF(a.pos); g.at = line.Interpolate(tf); g.way = line.GetTangent(tf).normalized; g.d = line.TFToDistance(tf); g.ok = (a.pos - g.at).sqrMagnitude < 60f * 60f && Vector3.Dot(g.way, a.speed.normalized) > 0.75f; return g; }
        Trace Lead(Trace a, Guide g, Trace guess, float now)
        {
            var m = RaceManager.CurrentRaceManager; var line = m == null ? null : m.CenterSpline; if (noLine || roamOn || !g.ok || line == null) return guess; float t = Mathf.Clamp(now - a.t, 0f, GuessLine), fast = Vector3.Dot(a.speed, g.way), go = fast * t; if (go < 0.5f) return guess; var side = a.speed - g.way * fast; var beside = a.pos - g.at; Quaternion bend = Quaternion.identity; Vector3 pos = a.pos; float near = fast * Mathf.Min(t, GuessMost), rest = go - near, ds = near;
            for (int i = 0; i < 2; i++) { float tf = line.DistanceToTF(Mathf.Repeat(g.d + ds, line.Length)); var way = line.GetTangent(tf).normalized; bend = Quaternion.FromToRotation(g.way, way); pos = line.Interpolate(tf) + bend * beside; float came = (pos - a.pos).magnitude; if (i == 0) { if (came > 0.5f) ds *= Mathf.Clamp(near / came, 0.6f, 1.6f); ds += rest; } }   // on the inside of a bend the same speed gets further along the line
            if (t <= GuessMost && (pos - guess.pos).sqrMagnitude > 625f) return guess; led++; guess.pos = pos + bend * side * Mathf.Min(t, 0.5f); guess.rot = bend * a.rot; guess.speed = bend * a.speed; return guess;
        }
        Vector3 off; Quaternion turn = Quaternion.identity; Trace last; float lastShown; bool ahead;
        public bool Ahead(float now, int mask, out Trace s)
        {
            s = default(Trace); if (!any || had.Count < 2) return false; var a = had[had.Count - 1]; var b = had[had.Count - 2]; shown++; if (a.t != last.t || !ahead) { lastGuide = guide; guide = Find(a); Measure(a, mask); } var to = Lead(a, guide, Carry(b, a, now), now);
             if (ahead && a.t != last.t) { off += Lead(last, lastGuide, Carry(had.Count > 2 && b.t == last.t ? had[had.Count - 3] : b, last, now), now).pos - to.pos; if (off.sqrMagnitude > 60f * 60f) off = Vector3.zero; } last = a; ahead = true;   // a new word never makes the car jump: the difference fades out
            float dt = Mathf.Clamp(now - lastShown, 0f, 0.1f); lastShown = now; off *= Mathf.Exp(-9f * dt); s = to; s.pos += off; Stick(ref s, mask, dt); turn = turn == Quaternion.identity ? s.rot : Quaternion.Slerp(turn, s.rot, 1f - Mathf.Exp(-22f * dt)); s.rot = turn; if (now - a.t > GuessMost) guessed++; return true;
        }
        static Trace Carry(Trace b, Trace a, float now)
        {
            float d = a.t - b.t, t = Mathf.Clamp(now - a.t, 0f, GuessMost); var s = a; s.t = now; if (d < 0.004f || d > 0.5f || a.speed.sqrMagnitude < 25f || b.speed.sqrMagnitude < 25f) { s.pos = a.pos + a.speed * t; return s; }
            float angle; Vector3 axis; Quaternion.FromToRotation(b.speed, a.speed).ToAngleAxis(out angle, out axis); if (angle > 180f) angle -= 360f; angle = Mathf.Clamp(angle / d, -140f, 140f) * t; var half = Quaternion.AngleAxis(angle * 0.5f, axis); s.pos = a.pos + half * a.speed * t; s.speed = Quaternion.AngleAxis(angle, axis) * a.speed; s.rot = Quaternion.AngleAxis(angle, axis) * a.rot; return s;
        }
    }
    // How the game's own menus blink: plays each of their animations in small steps and writes down whatever goes on and off several times.
    static bool Shows(Transform t, Transform top) { for (; t != null && t != top; t = t.parent) if (!t.gameObject.activeSelf) return false; return true; }
    IEnumerator Card(float best, float last, float speed, bool isNew, bool counts) { cardTime = 29.241f; cardBest = best; cardLast = last; cardSpeed = speed; cardNew = isNew; cardCounts = counts; cardOwn = false; cardFly = true; cardAt = Time.unscaledTime; yield return new WaitForSecondsRealtime(1.25f); }
}
