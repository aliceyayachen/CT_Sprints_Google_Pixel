
using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class AgeBasedTrail : MonoBehaviour
{
    [Header("Trail Settings")]
    [Min(0.01f)]
    public float lifetime = 5f;

    [Min(0.001f)]
    public float minDistance = 0.02f;

    [Min(0f)]
    public float width = 0.3f;

    [Header("Appearance")]
    public Gradient trailColor = new Gradient();

    public AnimationCurve widthCurve =
        AnimationCurve.EaseInOut(0, 1, 1, 0);

    public AnimationCurve fadeCurve =
        AnimationCurve.EaseInOut(0, 1, 1, 0);

    private struct TrailPoint
    {
        public Vector3 position;
        public float birthTime;

        public TrailPoint(Vector3 position, float birthTime)
        {
            this.position = position;
            this.birthTime = birthTime;
        }
    }

    private readonly List<TrailPoint> points = new();
    private Mesh mesh;

    private Vector3 lastPosition;
    private bool hasPosition;

    [Range(0.01f, 0.5f)]
    public float endTaper = 0.1f;

    void Awake()
    {
        mesh = new Mesh();
        mesh.name = "Age Based Trail";
        mesh.MarkDynamic();

        GetComponent<MeshFilter>().mesh = mesh;
    }

    void LateUpdate()
    {
        float now = Time.time;

        // Remove expired points.
        points.RemoveAll(p =>
            now - p.birthTime >= lifetime);

        Vector3 currentPosition = transform.position;

        // Only generate points when moving.
        if (!hasPosition ||
            Vector3.Distance(lastPosition,
            currentPosition) >= minDistance)
        {
            points.Add(
                new TrailPoint(currentPosition, now)
            );

            lastPosition = currentPosition;
            hasPosition = true;
        }

        BuildMesh(now);
    }

    void BuildMesh(float now)
    {
        mesh.Clear();

        int count = points.Count;

        if (count < 2)
            return;

        Vector3[] vertices = new Vector3[count * 2];
        Vector2[] uvs = new Vector2[count * 2];
        Color[] colors = new Color[count * 2];
        int[] triangles = new int[(count - 1) * 6];

        Vector3 previousSide = Vector3.right;

        for (int i = 0; i < count; i++)
        {
            float age = Mathf.Clamp01(
                (now - points[i].birthTime) /
                lifetime
            );

            Vector3 direction;

            if (i == 0)
                direction = points[1].position
                    - points[0].position;

            else if (i == count - 1)
                direction = points[i].position
                    - points[i - 1].position;

            else
                direction = points[i + 1].position
                    - points[i - 1].position;

            direction.y = 0;

            Vector3 side = Vector3.Cross(
                Vector3.up,
                direction.normalized
            );

            if (side.sqrMagnitude < 0.0001f)
                side = previousSide;

            previousSide = side;

            float progress = (float)i / (count - 1);

            float tailTaper = Mathf.SmoothStep(
                0f, 1f, Mathf.Clamp01(progress / endTaper)
            );

            float headTaper = Mathf.SmoothStep(
                0f, 1f, Mathf.Clamp01((1f - progress) / endTaper)
            );

            float taper = tailTaper * headTaper;

            float halfWidth = width *
                Mathf.Max(0, widthCurve.Evaluate(age))
                * taper * 0.5f;

            Vector3 center = points[i].position;

            vertices[i * 2] =
                transform.InverseTransformPoint(
                    center - side * halfWidth
                );

            vertices[i * 2 + 1] =
                transform.InverseTransformPoint(
                    center + side * halfWidth
                );

            // UVs for the existing SilkTrail shader.
            float u = 1f - (float)i / (count - 1);

            uvs[i * 2] = new Vector2(u, 0);
            uvs[i * 2 + 1] = new Vector2(u, 1);

            // Color and transparency based on age.
            Color color = trailColor.Evaluate(age);

            color.a *= Mathf.Clamp01(
                fadeCurve.Evaluate(age)
            );

            colors[i * 2] = color;
            colors[i * 2 + 1] = color;

            if (i < count - 1)
            {
                int v = i * 2;
                int t = i * 6;

                triangles[t] = v;
                triangles[t + 1] = v + 2;
                triangles[t + 2] = v + 1;

                triangles[t + 3] = v + 1;
                triangles[t + 4] = v + 2;
                triangles[t + 5] = v + 3;
            }
        }

        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.colors = colors;
        mesh.triangles = triangles;

        mesh.RecalculateBounds();
    }

    void OnDisable()
    {
        points.Clear();
        hasPosition = false;

        if (mesh != null)
            mesh.Clear();
    }

    void OnDestroy()
    {
        if (mesh != null)
            Destroy(mesh);
    }
}

