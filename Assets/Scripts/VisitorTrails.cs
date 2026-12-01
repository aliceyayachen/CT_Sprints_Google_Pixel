using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Gives every visitor their own trail.
/// Put it on an empty object called "VisitorTrails" in Alice_Exhibit (next to CalibratedVisitors).
///
/// Look Mode:
///   Recolor One Prefab    - everyone gets the FIRST prefab in the list. The first person keeps its
///                           original look (if ticked); anyone else gets a recoloured copy (Colors list).
///   Use Each Prefab As Is - person 1 gets prefab 1, person 2 gets prefab 2, and so on. No recolouring.
///
/// When someone leaves, their trail fades out. If the ZED loses someone and finds them again
/// nearby, they keep the same trail.
/// </summary>
public class VisitorTrails : MonoBehaviour
{
    public enum LookMode { RecolorOnePrefab, UseEachPrefabAsIs }

    [Header("Trail look")]
    [Tooltip("Recolor One Prefab: one design, different colours. Use Each Prefab As Is: your different hand-made versions.")]
    [SerializeField] private LookMode lookMode = LookMode.RecolorOnePrefab;
    [Tooltip("Drag trail prefabs here. Recolor One Prefab only uses the first one.")]
    [SerializeField] private List<GameObject> trailPrefabs = new List<GameObject>();

    [Header("Recolor One Prefab only")]
    [Tooltip("ON: the first person keeps the prefab's original colours; only people who join get recoloured.")]
    [SerializeField] private bool firstVisitorKeepsOriginal = true;
    [Tooltip("Colours for the other visitors. Each part keeps its own brightness and transparency, only the colour changes.")]
    [SerializeField]
    private List<Color> colors = new List<Color>
    {
        new Color(0.40f, 0.90f, 1.00f), // cyan
        new Color(1.00f, 0.45f, 0.75f), // pink
        new Color(0.60f, 1.00f, 0.40f), // green
        new Color(1.00f, 0.65f, 0.30f), // orange
        new Color(0.65f, 0.50f, 1.00f), // violet
        new Color(1.00f, 0.95f, 0.50f), // yellow
    };

    [Header("Floor")]
    [SerializeField] private float floorHeight = -0.344f;
    [SerializeField] private float heightAboveFloor = 0.02f;

    [Header("Visitors coming and going")]
    [Tooltip("If a visitor isn't seen for this long (seconds), their trail fades out.")]
    [SerializeField, Min(0f)] private float leaveAfter = 2f;
    [Tooltip("Seconds a trail takes to fade out before it's removed.")]
    [SerializeField, Min(0f)] private float fadeOutTime = 3f;
    [Tooltip("When the ZED loses someone and finds them again, it makes a NEW marker. If it appears within this distance (floor units) of a waiting trail, that trail carries on.")]
    [SerializeField, Min(0f)] private float handOverDistance = 1.0f;

    [Header("Live readout (Play Mode)")]
    [SerializeField] private int visitorsSeenNow;
    [SerializeField] private int trailsNow;

    private class Trail
    {
        public GameObject obj;
        public TrailFollower follower;
        public Transform marker;
        public int slot;          // which look this trail has (colour or prefab number)
        public float unseenTime;
    }

    private readonly List<Trail> trails = new List<Trail>();
    private bool warnedNoPrefab;

    private void Update()
    {
        if (FirstPrefab() == null)
        {
            if (!warnedNoPrefab) Debug.LogError("VisitorTrails: drag a trail prefab into Trail Prefabs.", this);
            warnedNoPrefab = true;
            return;
        }

        // 1. The calibrated markers that are visible right now.
        List<Transform> markers = VisibleMarkers();
        visitorsSeenNow = markers.Count;

        // 2. How long each trail's visitor has been out of sight.
        foreach (Trail t in trails)
        {
            bool seen = t.marker != null && t.marker.gameObject.activeInHierarchy;
            t.unseenTime = seen ? 0f : t.unseenTime + Time.deltaTime;
        }

        // 3. New markers: hand over to a nearby waiting trail, or make a new trail.
        foreach (Transform m in markers)
        {
            if (HasTrail(m)) continue;
            Trail waiting = NearestWaitingTrail(m.position);
            if (waiting != null)
            {
                waiting.marker = m;
                waiting.follower.target = m;
                waiting.unseenTime = 0f;
            }
            else
            {
                trails.Add(MakeTrail(m));
            }
        }

        // 4. Gone too long: fade out and remove.
        for (int i = trails.Count - 1; i >= 0; i--)
        {
            if (trails[i].obj == null) { trails.RemoveAt(i); continue; }
            if (trails[i].unseenTime > leaveAfter)
            {
                FadeOut(trails[i]);
                trails.RemoveAt(i);
            }
        }
        trailsNow = trails.Count;
    }

    private List<Transform> VisibleMarkers()
    {
        var list = new List<Transform>();
        foreach (GameObject p in GameObject.FindGameObjectsWithTag("Player"))
            if (p.GetComponentInParent<CalibratedVisitors>() != null) list.Add(p.transform);
        return list;
    }

    private bool HasTrail(Transform marker)
    {
        foreach (Trail t in trails) if (t.marker == marker) return true;
        return false;
    }

    private Trail NearestWaitingTrail(Vector3 at)
    {
        Trail best = null;
        float bestDistance = handOverDistance;
        foreach (Trail t in trails)
        {
            if (t.unseenTime <= 0f || t.obj == null) continue; // still has a visible visitor
            Vector3 d = t.obj.transform.position - at;
            d.y = 0f;
            float distance = d.magnitude;
            if (distance <= bestDistance) { bestDistance = distance; best = t; }
        }
        return best;
    }

    private Trail MakeTrail(Transform marker)
    {
        int slot = FreeSlot();

        // Which prefab
        GameObject prefab = FirstPrefab();
        if (lookMode == LookMode.UseEachPrefabAsIs)
        {
            GameObject chosen = trailPrefabs[slot % trailPrefabs.Count];
            if (chosen != null) prefab = chosen;
        }

        Vector3 pos = marker.position;
        pos.y = floorHeight + heightAboveFloor;
        GameObject g = Instantiate(prefab, pos, prefab.transform.rotation, transform);
        g.SetActive(true);

        TrailFollower f = g.GetComponent<TrailFollower>();
        if (f == null) f = g.AddComponent<TrailFollower>();
        f.followPlayer = false;
        f.target = marker;
        f.targetIsVisitor = true;
        f.floorHeight = floorHeight;
        f.heightAboveFloor = heightAboveFloor;

        // Which colour (Recolor One Prefab only)
        if (lookMode == LookMode.RecolorOnePrefab)
        {
            int colorNumber = firstVisitorKeepsOriginal ? slot - 1 : slot; // -1 = original look
            if (colorNumber >= 0 && colors.Count > 0)
            {
                Recolor(g, colors[colorNumber % colors.Count]);
                g.name = "Trail (colour " + (colorNumber % colors.Count + 1) + ")";
            }
            else
            {
                g.name = "Trail (original)";
            }
        }
        else
        {
            g.name = "Trail (" + prefab.name + ")";
        }

        return new Trail { obj = g, follower = f, marker = marker, slot = slot };
    }

    // How many different looks there are.
    private int SlotCount()
    {
        if (lookMode == LookMode.UseEachPrefabAsIs) return Mathf.Max(1, trailPrefabs.Count);
        return Mathf.Max(1, colors.Count + (firstVisitorKeepsOriginal ? 1 : 0));
    }

    // The first look nobody is using right now.
    private int FreeSlot()
    {
        int count = SlotCount();
        for (int i = 0; i < count; i++)
        {
            bool used = false;
            foreach (Trail t in trails) if (t.slot == i) { used = true; break; }
            if (!used) return i;
        }
        return trails.Count % count;
    }

    private GameObject FirstPrefab()
    {
        foreach (GameObject p in trailPrefabs) if (p != null) return p;
        return null;
    }

    // Stop making new sparkles/trail, let what's there fade, then remove it.
    private void FadeOut(Trail t)
    {
        if (t.obj == null) return;
        if (t.follower != null) t.follower.enabled = false;
        foreach (ParticleSystem ps in t.obj.GetComponentsInChildren<ParticleSystem>())
            ps.Stop(false, ParticleSystemStopBehavior.StopEmitting);
        foreach (TrailRenderer tr in t.obj.GetComponentsInChildren<TrailRenderer>())
            tr.emitting = false;
        Destroy(t.obj, fadeOutTime);
    }

    // ---------- Recolouring: keep each part's brightness and transparency, change only the colour ----------

    private static readonly string[] ColorProperties = { "_Color", "_TintColor", "_BaseColor", "_EmissionColor" };

    private static void Recolor(GameObject g, Color tint)
    {
        foreach (ParticleSystem ps in g.GetComponentsInChildren<ParticleSystem>(true))
        {
            var main = ps.main;
            main.startColor = RecolorMinMax(main.startColor, tint);

            var overLifetime = ps.colorOverLifetime;
            if (overLifetime.enabled) overLifetime.color = RecolorMinMax(overLifetime.color, tint);

            var trailModule = ps.trails;
            if (trailModule.enabled)
            {
                trailModule.colorOverLifetime = RecolorMinMax(trailModule.colorOverLifetime, tint);
                trailModule.colorOverTrail = RecolorMinMax(trailModule.colorOverTrail, tint);
            }
        }

        foreach (TrailRenderer tr in g.GetComponentsInChildren<TrailRenderer>(true))
            tr.colorGradient = RecolorGradient(tr.colorGradient, tint);

        foreach (LineRenderer lr in g.GetComponentsInChildren<LineRenderer>(true))
            lr.colorGradient = RecolorGradient(lr.colorGradient, tint);

        // Material colours (makes copies just for this trail, so the prefab isn't changed).
        foreach (Renderer r in g.GetComponentsInChildren<Renderer>(true))
        {
            Material[] mats = r.materials;
            foreach (Material m in mats)
            {
                if (m == null) continue;
                foreach (string p in ColorProperties)
                    if (m.HasProperty(p)) m.SetColor(p, RecolorColor(m.GetColor(p), tint));
            }
            r.materials = mats;
        }
    }

    private static ParticleSystem.MinMaxGradient RecolorMinMax(ParticleSystem.MinMaxGradient g, Color tint)
    {
        switch (g.mode)
        {
            case ParticleSystemGradientMode.Color:
                return new ParticleSystem.MinMaxGradient(RecolorColor(g.color, tint));
            case ParticleSystemGradientMode.TwoColors:
                return new ParticleSystem.MinMaxGradient(RecolorColor(g.colorMin, tint), RecolorColor(g.colorMax, tint));
            case ParticleSystemGradientMode.Gradient:
                return new ParticleSystem.MinMaxGradient(RecolorGradient(g.gradient, tint));
            case ParticleSystemGradientMode.TwoGradients:
                return new ParticleSystem.MinMaxGradient(RecolorGradient(g.gradientMin, tint), RecolorGradient(g.gradientMax, tint));
            case ParticleSystemGradientMode.RandomColor:
                var random = new ParticleSystem.MinMaxGradient(RecolorGradient(g.gradient, tint));
                random.mode = ParticleSystemGradientMode.RandomColor;
                return random;
        }
        return g;
    }

    private static Gradient RecolorGradient(Gradient source, Color tint)
    {
        if (source == null) return null;
        GradientColorKey[] keys = source.colorKeys;
        for (int i = 0; i < keys.Length; i++) keys[i].color = RecolorColor(keys[i].color, tint);
        Gradient g = new Gradient();
        g.SetKeys(keys, source.alphaKeys);
        g.mode = source.mode;
        return g;
    }

    // Colour (hue + saturation) from the tint, brightness and transparency from the original.
    private static Color RecolorColor(Color original, Color tint)
    {
        Color.RGBToHSV(original, out _, out _, out float brightness);
        Color.RGBToHSV(tint, out float hue, out float saturation, out _);
        Color result = Color.HSVToRGB(hue, saturation, brightness, true);
        result.a = original.a;
        return result;
    }
}