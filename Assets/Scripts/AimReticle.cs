using UnityEngine;

// Glowing aim marker on the ground (#28): three spinning arcs + a center ring.
// Its color is the color of the NEXT ball (yellow, fire orange, ice blue, ...),
// and it "kicks" bigger on every shot. Replaces the mouse cursor while playing.
public class AimReticle : MonoBehaviour
{
    public float radius = 0.55f;
    public float spinSpeed = 140f;     // degrees per second
    public float glow = 1.8f;          // > 1 so bloom makes it shine

    LineRenderer[] arcs;
    LineRenderer center;
    Material material;
    float kick;
    Color color = Color.white;

    public static AimReticle Create(Material baseMaterial)
    {
        var go = new GameObject("Aim Reticle");
        var reticle = go.AddComponent<AimReticle>();
        reticle.Build(baseMaterial);
        return reticle;
    }

    void Build(Material baseMaterial)
    {
        material = baseMaterial != null ? new Material(baseMaterial) : null;
        if (material != null && material.HasProperty("_Cull")) material.SetFloat("_Cull", 0f);   // both sides visible
        arcs = new LineRenderer[3];
        for (int i = 0; i < arcs.Length; i++)
            arcs[i] = MakeLine("Arc " + i, ArcPoints(i * 120f + 10f, i * 120f + 95f, radius, 12), 0.07f);
        center = MakeLine("Center", ArcPoints(0f, 360f, radius * 0.28f, 16), 0.05f);
        center.loop = true;
    }

    LineRenderer MakeLine(string name, Vector3[] points, float width)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var line = go.AddComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.positionCount = points.Length;
        line.SetPositions(points);
        line.widthMultiplier = width;
        line.numCapVertices = 3;
        line.alignment = LineAlignment.TransformZ;   // lies flat on the ground
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        if (material != null) line.sharedMaterial = material;
        go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        return line;
    }

    static Vector3[] ArcPoints(float fromDeg, float toDeg, float r, int count)
    {
        var points = new Vector3[count];
        for (int i = 0; i < count; i++)
        {
            float a = Mathf.Lerp(fromDeg, toDeg, i / (float)(count - 1)) * Mathf.Deg2Rad;
            points[i] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);
        }
        return points;
    }

    public void Show(Vector3 groundPoint, Color nextBallColor, bool active)
    {
        gameObject.SetActive(true);
        groundPoint.y = 0.06f;
        transform.position = groundPoint;
        color = active ? nextBallColor : Color.Lerp(nextBallColor, Color.gray, 0.5f);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    // Pop bigger for a moment (called on every shot).
    public void Kick()
    {
        kick = 1f;
    }

    void Update()
    {
        transform.Rotate(0f, spinSpeed * Time.unscaledDeltaTime, 0f, Space.World);
        kick = Mathf.MoveTowards(kick, 0f, Time.unscaledDeltaTime * 5f);
        float pulse = 1f + 0.06f * Mathf.Sin(Time.unscaledTime * 6f);
        transform.localScale = Vector3.one * (pulse + 0.35f * kick);
        if (material != null) material.SetColor("_BaseColor", color * (glow + kick));
    }
}
