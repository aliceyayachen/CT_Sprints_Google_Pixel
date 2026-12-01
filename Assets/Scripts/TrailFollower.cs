using UnityEngine;
using UnityEngine.InputSystem;

// Moves the trail along the floor.
// If Target is empty: follows the mouse (laptop testing).
// If Target is set: follows that object (later: a tracked person).
// The trail always stays at Floor Height.
public class TrailFollower : MonoBehaviour
{
    [Header("Floor")]
    public float floorHeight = 0f;
    public float heightAboveFloor = 0.02f;

    [Header("What to follow")]
    public Transform target;      // leave empty = follow the mouse
    public Camera mouseCamera;    // leave empty = use Main Camera

    [Header("Movement")]
    public float smoothSpeed = 6f;

    void Update()
    {
        Vector3 goal;
        if (!TryGetGoal(out goal)) return;

        goal.y = floorHeight + heightAboveFloor;

        transform.position = Vector3.Lerp(
            transform.position,
            goal,
            Time.deltaTime * smoothSpeed
        );
    }

    bool TryGetGoal(out Vector3 goal)
    {
        goal = transform.position;

        // Follow a target object if one is set
        if (target != null)
        {
            goal = target.position;
            return true;
        }

        // Otherwise follow the mouse on the floor plane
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
}