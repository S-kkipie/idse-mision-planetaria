using UnityEngine;

// Hace "fluir" un material: desplaza sus texturas poco a poco y hace latir su emision (lava).
public class FlujoMaterial : MonoBehaviour
{
    public Vector2 velocidad = new Vector2(0.01f, 0.004f);
    public float latido = 0.18f;

    static readonly string[] mapas = { "_BaseColorMap", "_NormalMap", "_EmissiveColorMap" };
    Material m;
    Color emision;
    Vector2 d;

    void Start()
    {
        var r = GetComponent<Renderer>();
        if (!r) { enabled = false; return; }
        m = r.material;
        if (m.HasProperty("_EmissiveColor")) emision = m.GetColor("_EmissiveColor");
    }

    void Update()
    {
        d += velocidad * Time.deltaTime;
        d.x = Mathf.Repeat(d.x, 1f); d.y = Mathf.Repeat(d.y, 1f);
        foreach (var p in mapas) if (m.HasProperty(p)) m.SetTextureOffset(p, d);
        if (latido > 0f && m.HasProperty("_EmissiveColor"))
            m.SetColor("_EmissiveColor", emision * (1f + latido * Mathf.Sin(Time.time * 0.9f) + latido * 0.5f * Mathf.Sin(Time.time * 2.3f + 1f)));
    }
}
