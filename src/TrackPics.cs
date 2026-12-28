using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// The author's own small picture of every track, borrowed from the game's single race menu while it is needed. Nothing is copied into the mod.
public partial class XFPerfFix
{
    static readonly Dictionary<string, Texture> trackPics = new Dictionary<string, Texture>(); static readonly Dictionary<string, Rect> trackCut = new Dictionary<string, Rect>(); static bool picsAsked;
    static void AskTrackPics() { if (picsAsked && trackPics.Values.All(q => q != null)) return; picsAsked = true; I.StartCoroutine(I.FetchTrackPics()); }
    IEnumerator FetchTrackPics()
    {
        yield return ReadScene(4, scene =>
        {
            var m = scene.GetRootGameObjects().SelectMany(q => q.GetComponentsInChildren<SingleRaceMenu>(true)).FirstOrDefault(); if (m == null) { W("track pictures: menu not found"); return; } trackPics.Clear(); trackCut.Clear();
            for (int i = 0; i < m.StageMenuList.Count && i < m.TourneysList.Count; i++)
            {
                var t = m.TourneysList[i] == null || m.TourneysList[i].CurrentTournament == null ? null : m.TourneysList[i].CurrentTournament.RaceTracks.FirstOrDefault(); if (t == null || m.StageMenuList[i] == null || trackPics.ContainsKey(t)) continue; var at = (m.StageMenuList[i] as Component).gameObject;
                var s = at.GetComponentsInChildren<Image>(true).Select(q => q.sprite).Where(q => q != null).OrderByDescending(q => q.name.Contains("Thumb") || q.name.StartsWith("RT_") ? 1 : 0).ThenByDescending(q => q.rect.width * q.rect.height).FirstOrDefault(); var raw = at.GetComponentsInChildren<RawImage>(true).Select(q => q.texture).FirstOrDefault(q => q != null);
                if (raw != null && (s == null || !(s.name.Contains("Thumb") || s.name.StartsWith("RT_")))) { trackPics[t] = raw; trackCut[t] = new Rect(0, 0, 1, 1); } else if (s != null && s.rect.width >= 64) { trackPics[t] = s.texture; var r = s.rect; trackCut[t] = new Rect(r.x / s.texture.width, r.y / s.texture.height, r.width / s.texture.width, r.height / s.texture.height); }
            }
        });
        W("track pictures: " + trackPics.Count + " of " + tracks.Count + (tracks.All(trackPics.ContainsKey) ? "" : ", none for " + string.Join(", ", tracks.Where(q => !trackPics.ContainsKey(q)))));
    }
    static bool HasPic(string t) { Texture p; return trackPics.TryGetValue(t, out p) && p != null; }
    static void DrawTrackPic(Rect r, string t, bool left = false)
    {
        if (!HasPic(t)) return; var p = trackPics[t]; var c = trackCut[t]; float shape = p.width * c.width / (p.height * c.height), w = Mathf.Min(r.width, r.height * shape), h = w / shape; var at = new Rect(left ? r.x : r.xMax - w, left ? r.y : r.yMax - h, w, h); Flat(new Rect(at.x - 2, at.y - 2, at.width + 4, at.height + 4), Accent); GUI.DrawTextureWithTexCoords(at, p, c);
    }
}
