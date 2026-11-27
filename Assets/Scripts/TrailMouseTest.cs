using UnityEngine;
using UnityEngine.InputSystem;

public class TrailMouseTest : MonoBehaviour
{
    public float smoothSpeed = 6f;

    void Update()
    {
        if (Mouse.current == null) return;

        Ray ray = Camera.main.ScreenPointToRay(
            Mouse.current.position.ReadValue()
        );

        Plane ground = new Plane(Vector3.up, Vector3.zero);

        if (ground.Raycast(ray, out float distance))
        {
            Vector3 target = ray.GetPoint(distance);

            transform.position = Vector3.Lerp(
                transform.position,
                target,
                Time.deltaTime * smoothSpeed
            );
        }
    }
}