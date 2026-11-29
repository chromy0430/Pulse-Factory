using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed class CablePulseSparks : MonoBehaviour
{
    private readonly List<Vector3> vertices = new(180);
    private readonly List<Color> colors = new(180);
    private readonly List<int> triangles = new(500);
    private const float ViewportHeightFraction = .034f;
    private const float FullBoltLength = .92f;
    private readonly Vector3[] points = new Vector3[8];
    private Mesh mesh;
    private Camera view;
    private int seed;
    private float startedAt;
    private Vector3 restScale;

    private void Awake() => restScale = transform.localScale;

    private void OnEnable()
    {
        if (!mesh)
        {
            mesh = new Mesh { name = "Electric pulse ribbons" };
            mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = mesh;
            seed = GetInstanceID() & 8191;
        }
        view = Camera.main;
        startedAt = Time.time;
        Draw();
    }

    private void LateUpdate() => Draw();

    private void OnDestroy()
    {
        if (mesh) Destroy(mesh);
    }

    private void Draw()
    {
        float age = Time.time - startedAt;
        transform.localScale = restScale * ViewScale();
        float phase = Mathf.Floor(age * 28f);
        Vector3 facing = view
            ? transform.InverseTransformDirection(view.orthographic ? -view.transform.forward : (view.transform.position - transform.position).normalized)
            : Vector3.up;

        vertices.Clear();
        colors.Clear();
        triangles.Clear();

        float tail = Mathf.Min(.75f, .30f + age * 5f);
        var gold = new Color(1f, .53f, .055f, .98f);
        var amber = new Color(1f, .27f, .025f, .88f);
        var whiteHot = new Color(1f, .88f, .48f, .98f);
        Bolt(new Vector3(0, 0, -tail), new Vector3(0, 0, .17f), 7, .14f, .043f, gold, facing, phase, 0);
        Bolt(new Vector3(-.25f, .11f, -tail * .92f), new Vector3(.018f, .035f, .08f), 5, .12f, .024f, amber, facing, phase, 19);
        Bolt(new Vector3(.28f, -.04f, -tail * .72f), new Vector3(-.035f, .04f, -.038f), 5, .11f, .023f, amber, facing, phase, 53);
        Bolt(new Vector3(.05f, .15f, -.23f), new Vector3(-.16f, .29f, .12f), 4, .09f, .018f, gold, facing, phase, 91);
        DrawFlash(whiteHot, facing, phase);

        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0);
        mesh.bounds = new Bounds(new Vector3(0, .13f, -.24f), new Vector3(1.7f, 1.7f, 2f));
    }

    private float ViewScale()
    {
        if (!view) return 1f;
        float depth = Vector3.Dot(transform.position - view.transform.position, view.transform.forward);
        float viewportHeight = view.orthographic
            ? 2f * view.orthographicSize
            : 2f * Mathf.Max(0f, depth) * Mathf.Tan(view.fieldOfView * .5f * Mathf.Deg2Rad);
        return Mathf.Max(1f, viewportHeight * ViewportHeightFraction / FullBoltLength);
    }

    private void DrawFlash(Color tint, Vector3 facing, float phase)
    {
        Vector3 right = view ? transform.InverseTransformDirection(view.transform.right) : Vector3.right;
        Vector3 up = view ? transform.InverseTransformDirection(view.transform.up) : Vector3.forward;
        Vector3 diagonal = right * .24f + up * .21f;
        Vector3 cross = right * .22f - up * .23f;
        Bolt(-diagonal, diagonal, 3, .044f, .025f, tint, facing, phase, 112);
        Bolt(-cross, cross, 3, .044f, .020f, tint, facing, phase, 137);
    }

    private void Bolt(Vector3 start, Vector3 end, int steps, float jaggedness, float width,
        Color tint, Vector3 facing, float phase, int strand)
    {
        points[0] = start;
        points[steps] = end;
        for (int i = 1; i < steps; i++)
        {
            float salt = (seed + strand + i * 17) * .039f;
            float x = Mathf.PerlinNoise(salt, phase * .63f) * 2f - 1f;
            float y = Mathf.PerlinNoise(salt + 13.1f, phase * .63f) * 2f - 1f;
            points[i] = Vector3.Lerp(start, end, i / (float)steps) + new Vector3(x, y, 0) * jaggedness;
        }
        int first = vertices.Count;
        for (int i = 0; i <= steps; i++)
        {
            Vector3 tangent = points[Mathf.Min(i + 1, steps)] - points[Mathf.Max(i - 1, 0)];
            Vector3 side = Vector3.Cross(tangent, facing).normalized;
            if (side.sqrMagnitude < .01f) side = Vector3.right;
            float progress = i / (float)steps;
            float fade = Mathf.Sin(progress * Mathf.PI);
            var core = Color.Lerp(tint, new Color(1f, .94f, .67f), progress * .46f);
            core.a = tint.a * (.28f + .72f * fade);
            var glow = core;
            glow.a = 0;
            Vector3 offset = side * width * (.55f + .45f * fade);
            Vector3 center = points[i] + Vector3.up * .11f;
            vertices.Add(center - offset * 3f); colors.Add(glow);
            vertices.Add(center - offset); colors.Add(core);
            vertices.Add(center + offset); colors.Add(core);
            vertices.Add(center + offset * 3f); colors.Add(glow);
            if (i == 0) continue;
            int row = first + (i - 1) * 4;
            for (int j = 0; j < 3; j++)
            {
                int a = row + j;
                triangles.Add(a); triangles.Add(a + 4); triangles.Add(a + 1);
                triangles.Add(a + 1); triangles.Add(a + 4); triangles.Add(a + 5);
            }
        }
    }
}
