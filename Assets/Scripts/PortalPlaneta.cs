using UnityEngine;

// Portal de la Base orbital: cruzarlo con la nave lleva al planeta.
// Se abre cuando se completa el planeta anterior (como los cuadros del castillo en un plataformas 3D clasico).
public class PortalPlaneta : MonoBehaviour
{
    public int numero = 1;
    public string escena, nombre;

    public bool Abierto => numero <= EstadoMision.Progreso;
    public bool Completado => numero < EstadoMision.Progreso;

    void Start()
    {
        if (Abierto) return;
        // Portal cerrado: aro apagado.
        foreach (var r in GetComponentsInChildren<Renderer>())
        {
            // Holograma del portal cerrado: casi apagado y rojizo, sin velo ni arcos giratorios.
            if (r.sharedMaterial && r.sharedMaterial.HasProperty("_UnlitColor"))
            {
                if (r.name != "Segmento") { r.enabled = false; continue; }
                r.material.SetColor("_UnlitColor", new Color(1.1f, 0.22f, 0.16f, 0.55f));
                continue;
            }
            if (r.name != "Segmento" && r.name != "Portal") continue;
            if (r.name == "Portal") { r.enabled = false; continue; }
            r.material.color = new Color(0.16f, 0.16f, 0.18f);
            r.material.SetColor("_EmissiveColor", new Color(0.12f, 0.02f, 0.02f));
        }
    }

    void Update() => transform.Rotate(0f, 0f, (Abierto ? 14f : 0f) * Time.deltaTime, Space.Self);

    void OnTriggerEnter(Collider c)
    {
        if (!c.GetComponent<NaveControl>()) return;
        var b = FindAnyObjectByType<BaseOrbital>();
        if (b) b.Entrar(this);
    }
}
