using UnityEngine;

// Ambiente propio de cada planeta: skybox, luz del Sol, luz ambiental y gravedad real.
public class PlanetaAmbiente : MonoBehaviour
{
    public Material skyboxPlaneta;
    public Light luzSol;
    public Color colorSol = Color.white;
    public float intensidadSol = 1.6f;
    public Color luzAmbiente = new Color(0.25f, 0.25f, 0.28f);
    [Tooltip("Gravedad del planeta en m/s2 (Mercurio 3.7, Venus 8.87, Marte 3.71, Tierra 9.81...)")]
    public float gravedad = 3.7f;
    [Tooltip("Hacia donde tira la gravedad. Urano tiene el eje inclinado 98 grados: alli tira de lado.")]
    public Vector3 direccionGravedad = Vector3.down;
    public bool niebla;
    public Color colorNiebla = Color.gray;
    public float densidadNiebla = 0.004f;

    void Awake()
    {
        RenderSettings.fog = niebla;
        if (niebla) { RenderSettings.fogMode = FogMode.Exponential; RenderSettings.fogColor = colorNiebla; RenderSettings.fogDensity = densidadNiebla; }
        if (skyboxPlaneta) RenderSettings.skybox = skyboxPlaneta;
        if (luzSol) { luzSol.color = colorSol; luzSol.intensity = intensidadSol; }
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = luzAmbiente;
        Physics.gravity = direccionGravedad.normalized * gravedad;
    }
}
