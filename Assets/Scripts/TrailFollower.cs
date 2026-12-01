using UnityEngine;
using UnityEngine.InputSystem;

// Moves the trail along the floor.
// Target Is Visitor ON: follows one visitor (Target). Set automatically by VisitorTrails.
// Follow Player ON:     follows the nearest calibrated visitor marker (single-trail mode).
// Otherwise:            follows Target, or the mouse if Target is empty (laptop testing).
// The trail always stays at Floor Height.
public class TrailFollower : MonoBehaviour
{
    [Header("Floor")]
    public float floorHeight = 0f;
    public float heightAboveFloor = 0.02f;

    [Header("What to follow")]
    [Tooltip("ON: follow the nearest visitor tagged Player. OFF: follow Target, or the mouse if Target is empty.")]
    public bool followPlayer = false;
    [Tooltip("ON: only follow markers made by CalibratedVisitors (ignores raw ZED avatars that are briefly tagged Player).")]
    public bool onlyCalibratedMarkers = true;
    public Transform target;
    [Tooltip("ON: Target is a tracked visitor (glitch filter on; if they're hidden, the trail waits). Set automatically by VisitorTrails.")]
    public bool targetIsVisitor = false;
    public Camera mouseCamera;    // leave empty = use Main Camera

    [Header("Movement")]
    public float smoothSpeed = 6f;

    [Header("Glitch filter (tracking only)")]
    [Tooltip("A sudden jump bigger than this (floor units) is treated as a glitch.")]
    public float maxJump = 1.0f;
    [Tooltip("If the jump lasts longer than this (seconds), it's real: the trail moves there instantly and the old trail is wiped.")]
    public float jumpConfirmTime = 0.4f;
    [Tooltip("If nobody is seen for longer than this (seconds), the next person to appear starts a fresh trail.")]
    public float forgetAfter = 2f;

    [Header("Live readout (Play Mode)")]
    [SerializeField] private string following = "";
    [SerializeField] private int dropouts;
    [SerializeField] private int glitchesIgnored;
    [SerializeField] private int trailWipes;

    private Vector3 lastGoal;
    private bool hasLastGoal;
    private float glitchTimer;
    private float lostTimer;
    private bool wasLost;

    void Update()
    {
        Vector3 goal;
        bool fromTracking;

        if (!TryGetGoal(out goal, out fromTracking))
        {
            // Nobody seen right now: keep the trail where it is.
            if (fromTracking)
            {
                if (!wasLost) { dropouts++; wasLost = true; }
                lostTimer += Time.deltaTime;
                if (lostTimer > forgetAfter) hasLastGoal = false; // gone a while: start fresh next time
            }
            return;
        }
        wasLost = false;
        lostTimer = 0f;

        goal.y = floorHeight + heightAboveFloor;

        if (fromTracking)
        {
            // First sighting after a long gap: start a fresh trail right where they are.
            if (!hasLastGoal)
            {
                Snap(goal);
                return;
            }

            // Big jump: probably a glitch. Wait to see if it lasts.
            if (FlatDistance(goal, lastGoal) > maxJump)
            {
                glitchTimer += Time.deltaTime;
                if (glitchTimer < jumpConfirmTime)
                {
                    if (glitchTimer <= Time.deltaTime) glitchesIgnored++;
                    return; // stay put, ignore it for now
                }
                Snap(goal); // it lasted: the person really is there
                return;
            }

            // Normal movement (also after a short dropout nearby): carry on smoothly.
            glitchTimer = 0f;
            lastGoal = goal;
        }

        transform.position = Vector3.Lerp(
            transform.position,
            goal,
            Time.deltaTime * smoothSpeed
        );
    }

    bool TryGetGoal(out Vector3 goal, out bool fromTracking)
    {
        goal = transform.position;
        fromTracking = false;

        // 1. Follow one specific visitor (one trail per person)
        if (targetIsVisitor)
        {
            fromTracking = true;
            if (target == null || !target.gameObject.activeInHierarchy)
            {
                following = "visitor not seen";
                return false;
            }
            following = target.name;
            goal = target.position;
            return true;
        }

        // 2. Follow the nearest tracked visitor
        if (followPlayer)
        {
            fromTracking = true;
            Transform p = NearestPlayer();
            if (p == null)
            {
                following = "nobody seen";
                return false;
            }
            following = p.name;
            goal = p.position;
            return true;
        }

        // 3. Follow a target object
        if (target != null)
        {
            following = target.name;
            goal = target.position;
            return true;
        }

        // 4. Follow the mouse on the floor plane
        following = "mouse";
        if (Mouse.current == null) return false;

        Camera cam = mouseCamera != null ? mouseCamera : Camera.main;
        if (cam == null) return false;

        Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
        Plane floor = new Plane(Vector3.up, new Vector3(0f, floorHeight, 0f));

        if (floor.Raycast(ray, out float distance))
        {
            goal = ray.GetPoint(distance);
            return true;
        }
        return false;
    }

    // The visitor closest to the trail (so it sticks with the same person).
    Transform NearestPlayer()
    {
        GameObject[] players = GameObject.FindGameObjectsWithTag("Player");
        Transform best = null;
        float bestDistance = float.MaxValue;
        Vector3 here = transform.position;

        foreach (GameObject p in players)
        {
            if (p.transform == transform) continue;
            if (onlyCalibratedMarkers && p.GetComponentInParent<CalibratedVisitors>() == null) continue;

            Vector3 d = p.transform.position - here;
            d.y = 0f;
            float distance = d.sqrMagnitude;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = p.transform;
            }
        }
        return best;
    }

    void Snap(Vector3 goal)
    {
        transform.position = goal;
        ClearTrails();
        trailWipes++;
        lastGoal = goal;
        hasLastGoal = true;
        glitchTimer = 0f;
    }

    static float FlatDistance(Vector3 a, Vector3 b)
    {
        return Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
    }

    // Wipes the old trail so it doesn't streak across the floor when jumping.
    void ClearTrails()
    {
        foreach (TrailRenderer t in GetComponentsInChildren<TrailRenderer>()) t.Clear();
        foreach (ParticleSystem ps in GetComponentsInChildren<ParticleSystem>()) ps.Clear();
    }
}