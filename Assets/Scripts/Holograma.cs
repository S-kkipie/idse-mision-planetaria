using UnityEngine;

// Da vida a un holograma proyectado: las lineas de barrido suben, los arcos exteriores giran
// y de vez en cuando la imagen "falla" un instante (se desplaza y parpadea), como una proyeccion real.
public class Holograma : MonoBehaviour
{
    Renderer[] laminas;
    MaterialPropertyBlock mpb;
    Transform arcos;
    float desfase, falloHasta, proximoFallo, escalaY = 5f;
    static readonly int ST = Shader.PropertyToID("_UnlitColorMap_ST");

    void Start()
    {
        var lista = new System.Collections.Generic.List<Renderer>();
        foreach (var r in GetComponentsInChildren<Renderer>())
            if (r.sharedMaterial && r.sharedMaterial.HasProperty("_UnlitColorMap")) lista.Add(r);
        laminas = lista.ToArray();
        if (laminas.Length > 0) escalaY = laminas[0].sharedMaterial.GetTextureScale("_UnlitColorMap").y;
        mpb = new MaterialPropertyBlock();
        arcos = transform.Find("Arcos");
        proximoFallo = Time.time + Random.Range(1f, 5f);
        desfase = Random.value;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        desfase = Mathf.Repeat(desfase + dt * 0.1f, 1f);
        if (Time.unscaledTime > proximoFallo) { falloHasta = Time.unscaledTime + Random.Range(0.05f, 0.14f); proximoFallo = Time.unscaledTime + Random.Range(2.5f, 8f); }
        bool fallo = Time.unscaledTime < falloHasta;
        foreach (var r in laminas)
        {
            if (!r) continue;
            r.GetPropertyBlock(mpb);
            mpb.SetVector(ST, new Vector4(1f, fallo ? escalaY * 1.7f : escalaY, fallo ? Random.Range(-0.08f, 0.08f) : 0f, desfase));
            r.SetPropertyBlock(mpb);
        }
        if (arcos) arcos.Rotate(0f, 0f, 22f * dt, Space.Self);
    }
}
