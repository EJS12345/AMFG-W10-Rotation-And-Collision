using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteInEditMode]
public class CylinderLineRenderers : MonoBehaviour
{
    [Header("Cylinder Geometry")]
    public Vector3 center = Vector3.zero;
    public float radius = 0.5f;
    public float height = 1.0f;

    [Range(3, 256)]
    public int segments = 24;

    [Tooltip("If true, center is treated as local to this transform (TransformPoint).")]
    public bool useLocalSpace = false;

    [Header("Rotation")]
    [Tooltip("Rotation applied to the cylinder in degrees.")]
    public Vector3 rotationEuler = Vector3.zero;

    [Header("LineRenderer Settings")]
    public Material lineMaterial;
    public Color circleColor = Color.white;
    public Color ribColor = Color.gray;
    public float lineWidth = 0.02f;

    [Tooltip("Top/bottom ring smoothing; 1 = polygon.")]
    public int ringSegmentsPerArc = 1;

    const string TOP_RING_NAME = "Cylinder_TopRing";
    const string BOTTOM_RING_NAME = "Cylinder_BottomRing";
    const string RIB_NAME_PREFIX = "Cylinder_Rib_";

    private Vector3[] ringTop;
    private Vector3[] ringBottom;

    void OnEnable()
    {
        UpdateGeometry();
    }

    void OnValidate()
    {
        radius = Mathf.Max(0.001f, radius);
        height = Mathf.Max(0f, height);
        segments = Mathf.Clamp(segments, 3, 1024);
        ringSegmentsPerArc = Mathf.Clamp(ringSegmentsPerArc, 1, 16);

        UpdateGeometry();
    }

    public void UpdateGeometry()
    {
        ComputeRings();
        BuildOrUpdateTopRing();
        BuildOrUpdateBottomRing();
        BuildOrUpdateRibs();
    }

    private void ComputeRings()
    {
        ringTop = new Vector3[segments];
        ringBottom = new Vector3[segments];

        Quaternion rotation = Quaternion.Euler(rotationEuler);

        for (int i = 0; i < segments; i++)
        {
            float angle = ((float)i / segments) * Mathf.PI * 2f;
            float x = Mathf.Cos(angle) * radius;
            float z = Mathf.Sin(angle) * radius;

            Vector3 localTop = new Vector3(x, height * 0.5f, z);
            Vector3 localBottom = new Vector3(x, -height * 0.5f, z);

            // Apply rotation to each generated point
            localTop = rotation * localTop;
            localBottom = rotation * localBottom;

            localTop += center;
            localBottom += center;

            if (useLocalSpace)
            {
                ringTop[i] = transform.TransformPoint(localTop);
                ringBottom[i] = transform.TransformPoint(localBottom);
            }
            else
            {
                ringTop[i] = localTop;
                ringBottom[i] = localBottom;
            }
        }
    }

    private LineRenderer GetOrCreateLine(string childName)
    {
        Transform child = transform.Find(childName);
        GameObject childGO;

        if (child == null)
        {
            childGO = new GameObject(childName);
#if UNITY_EDITOR
            childGO.hideFlags = HideFlags.None;
#endif
            childGO.transform.parent = transform;
        }
        else childGO = child.gameObject;

        LineRenderer lr = childGO.GetComponent<LineRenderer>();
        if (!lr) lr = childGO.AddComponent<LineRenderer>();

        lr.material = lineMaterial;
        lr.useWorldSpace = true;
        lr.startWidth = lineWidth;
        lr.endWidth = lineWidth;
        lr.loop = false;

        lr.alignment = LineAlignment.View;
        lr.numCornerVertices = 0;
        lr.numCapVertices = 0;

        lr.receiveShadows = false;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        return lr;
    }
    private void BuildOrUpdateTopRing()
    {
        LineRenderer lr = GetOrCreateLine(TOP_RING_NAME);
        lr.startColor = circleColor;
        lr.endColor = circleColor;

        int verts = segments * ringSegmentsPerArc;
        lr.loop = true;

        if (ringSegmentsPerArc == 1)
        {
            lr.positionCount = segments;
            for (int i = 0; i < segments; i++)
                lr.SetPosition(i, ringTop[i]);
        }
        else
        {
            lr.positionCount = verts;
            int idx = 0;

            for (int i = 0; i < segments; i++)
            {
                Vector3 a = ringTop[i];
                Vector3 b = ringTop[(i + 1) % segments];

                for (int s = 0; s < ringSegmentsPerArc; s++)
                {
                    float t = (float)s / ringSegmentsPerArc;
                    lr.SetPosition(idx++, Vector3.Lerp(a, b, t));
                }
            }
        }
    }

    private void BuildOrUpdateBottomRing()
    {
        LineRenderer lr = GetOrCreateLine(BOTTOM_RING_NAME);
        lr.startColor = circleColor;
        lr.endColor = circleColor;

        int verts = segments * ringSegmentsPerArc;
        lr.loop = true;

        if (ringSegmentsPerArc == 1)
        {
            lr.positionCount = segments;
            for (int i = 0; i < segments; i++)
                lr.SetPosition(i, ringBottom[i]);
        }
        else
        {
            lr.positionCount = verts;
            int idx = 0;
            for (int i = 0; i < segments; i++)
            {
                Vector3 a = ringBottom[i];
                Vector3 b = ringBottom[(i + 1) % segments];

                for (int s = 0; s < ringSegmentsPerArc; s++)
                {
                    float t = (float)s / ringSegmentsPerArc;
                    lr.SetPosition(idx++, Vector3.Lerp(a, b, t));
                }
            }
        }
    }

    private void BuildOrUpdateRibs()
    {
        for (int i = 0; i < segments; i++)
        {
            LineRenderer lr = GetOrCreateLine(RIB_NAME_PREFIX + i);
            lr.startColor = ribColor;
            lr.endColor = ribColor;
            lr.positionCount = 2;

            lr.SetPosition(0, ringBottom[i]);
            lr.SetPosition(1, ringTop[i]);
        }

        // Delete unused ribs
        int idx = segments;
        while (true)
        {
            Transform extra = transform.Find(RIB_NAME_PREFIX + idx);
            if (!extra) break;

#if UNITY_EDITOR
            DestroyImmediate(extra.gameObject);
#else
            Destroy(extra.gameObject);
#endif
            idx++;
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (ringTop == null) return;

        Gizmos.color = Color.yellow;
        foreach (var p in ringTop) Gizmos.DrawSphere(p, radius * 0.02f);
        foreach (var p in ringBottom) Gizmos.DrawSphere(p, radius * 0.02f);
    }
}