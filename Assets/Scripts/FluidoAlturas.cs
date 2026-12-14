using System.Collections.Generic;
using UnityEngine;

// SIMULACION DE FLUIDO por campo de alturas (la tecnica de "aguas someras" que usan los juegos para lagos y lava).
// La superficie es una rejilla; cada celda guarda su altura h y su velocidad vertical v, y en cada paso se resuelve:
//
//     dv/dt = c² · ∇²h   −   k · v   +   ν · ∇²v        dh/dt = v
//             (ondas)      (rozamiento)  (viscosidad)
//
//   c  = velocidad de las ondas (m/s)        -> lava lenta (2.4), agua rapida (6+)
//   ν  = viscosidad: reparte la velocidad entre celdas vecinas -> la lava no hace olas picudas, se mueve en bloque
//   densidad (kg/m³): la usan los cuerpos que flotan (Flotador) para calcular el empuje de Arquimedes.
//
// Sobre el fluido actuan: burbujas de gas que revientan, el chorro de la nave cuando pasa cerca y los cuerpos que flotan.
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class FluidoAlturas : MonoBehaviour
{
    public int nx = 340, nz = 60;
    public float celda = 1f;
    public float velocidadOnda = 2.4f, amortiguacion = 0.55f, viscosidad = 0.4f, densidad = 3100f;
    public float burbujasPorSegundo = 6f, fuerzaBurbuja = 3.2f, oleaje = 0.14f;
    public Vector2 mosaico = new Vector2(760f, 520f);

    public static readonly List<FluidoAlturas> Todos = new List<FluidoAlturas>();

    float[] h, v, lapV;
    Vector3[] vert, nor;
    Mesh malla;
    Transform nave;
    float acumulado;
    int W, H;
    const float Paso = 1f / 60f;

    void OnEnable() => Todos.Add(this);
    void OnDisable() => Todos.Remove(this);

    void Awake()
    {
        W = nx + 1; H = nz + 1;
        h = new float[W * H]; v = new float[W * H]; lapV = new float[W * H];
        vert = new Vector3[W * H]; nor = new Vector3[W * H];
        var uv = new Vector2[W * H]; var tri = new int[nx * nz * 6];
        var p0 = transform.position;
        for (int z = 0; z < H; z++)
            for (int x = 0; x < W; x++)
            {
                int i = z * W + x;
                vert[i] = new Vector3((x - nx * 0.5f) * celda, 0f, (z - nz * 0.5f) * celda);
                nor[i] = Vector3.up;
                uv[i] = new Vector2((vert[i].x + p0.x) / mosaico.x, (vert[i].z + p0.z) / mosaico.y);
            }
        int t = 0;
        for (int z = 0; z < nz; z++)
            for (int x = 0; x < nx; x++)
            {
                int i = z * W + x;
                tri[t++] = i; tri[t++] = i + W; tri[t++] = i + 1;
                tri[t++] = i + 1; tri[t++] = i + W; tri[t++] = i + W + 1;
            }
        malla = new Mesh { name = "Fluido simulado" };
        malla.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        malla.MarkDynamic();
        malla.vertices = vert; malla.normals = nor; malla.uv = uv; malla.triangles = tri;
        malla.RecalculateTangents();
        malla.bounds = new Bounds(Vector3.zero, new Vector3(nx * celda, 12f, nz * celda));
        GetComponent<MeshFilter>().sharedMesh = malla;
        var n = FindAnyObjectByType<NaveControl>();
        if (n) nave = n.transform;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        // Burbujas de gas que revientan en puntos al azar.
        if (Random.value < burbujasPorSegundo * dt)
        {
            var p = transform.TransformPoint(new Vector3(Random.Range(-0.46f, 0.46f) * nx * celda, 0, Random.Range(-0.42f, 0.42f) * nz * celda));
            Impulso(p, fuerzaBurbuja * Random.Range(0.5f, 1.6f), Random.Range(1.2f, 2.8f));
        }
        // El chorro de la nave empuja el fluido hacia abajo cuando vuela cerca.
        if (nave)
        {
            float alto = nave.position.y - transform.position.y;
            if (alto > 0f && alto < 14f && Contiene(nave.position))
                Impulso(nave.position, -5f * dt / (1f + alto * alto * 0.06f), 2.6f);
        }

        acumulado += dt;
        int pasos = 0;
        while (acumulado >= Paso && pasos < 3) { Simular(Paso); acumulado -= Paso; pasos++; }
        if (acumulado > Paso) acumulado = 0f;
        Dibujar();
    }

    void Simular(float dt)
    {
        float c2 = velocidadOnda * velocidadOnda / (celda * celda);
        float nu = viscosidad / (celda * celda);
        for (int z = 1; z < H - 1; z++)
            for (int x = 1; x < W - 1; x++)
            {
                int i = z * W + x;
                lapV[i] = v[i - 1] + v[i + 1] + v[i - W] + v[i + W] - 4f * v[i];
            }
        float roce = Mathf.Clamp01(1f - amortiguacion * dt);
        for (int z = 1; z < H - 1; z++)
            for (int x = 1; x < W - 1; x++)
            {
                int i = z * W + x;
                float lapH = h[i - 1] + h[i + 1] + h[i - W] + h[i + W] - 4f * h[i];
                v[i] = (v[i] + (c2 * lapH + nu * lapV[i]) * dt) * roce;
            }
        for (int z = 1; z < H - 1; z++)
        {
            // Los bordes absorben las ondas (asi no rebotan en el limite de la rejilla).
            float bz = Mathf.Clamp01(Mathf.Min(z, H - 1 - z) / 5f);
            for (int x = 1; x < W - 1; x++)
            {
                int i = z * W + x;
                float b = bz * Mathf.Clamp01(Mathf.Min(x, W - 1 - x) / 5f);
                h[i] = Mathf.Clamp((h[i] + v[i] * dt) * (0.9f + 0.1f * b), -0.4f, 2.5f);
                if (b < 1f) { h[i] *= b; v[i] *= b; }
            }
        }
    }

    void Dibujar()
    {
        float t = Time.time, inv = 1f / (2f * celda);
        for (int z = 0; z < H; z++)
        {
            float bz = Mathf.Clamp01(Mathf.Min(z, H - 1 - z) / 5f);
            for (int x = 0; x < W; x++)
            {
                int i = z * W + x;
                float b = bz * Mathf.Clamp01(Mathf.Min(x, W - 1 - x) / 5f);
                // Mar de fondo muy lento sumado a la simulacion (el fluido nunca esta del todo quieto).
                float mar = oleaje * b * (Mathf.Sin(vert[i].x * 0.13f + t * 0.5f) * Mathf.Cos(vert[i].z * 0.1f + t * 0.33f) + 0.5f * Mathf.Sin(vert[i].x * 0.31f - t * 0.7f + vert[i].z * 0.2f));
                vert[i].y = h[i] + mar;
            }
        }
        for (int z = 1; z < H - 1; z++)
            for (int x = 1; x < W - 1; x++)
            {
                int i = z * W + x;
                float dx = (vert[i + 1].y - vert[i - 1].y) * inv, dz = (vert[i + W].y - vert[i - W].y) * inv;
                nor[i] = new Vector3(-dx, 1f, -dz).normalized;
            }
        malla.vertices = vert; malla.normals = nor;
    }

    public bool Contiene(Vector3 mundo)
    {
        var l = transform.InverseTransformPoint(mundo);
        return Mathf.Abs(l.x) < nx * celda * 0.5f - celda && Mathf.Abs(l.z) < nz * celda * 0.5f - celda;
    }

    // Da un empujon vertical al fluido (dv en m/s) repartido en un radio.
    public void Impulso(Vector3 mundo, float dv, float radio)
    {
        var l = transform.InverseTransformPoint(mundo);
        float fx = l.x / celda + nx * 0.5f, fz = l.z / celda + nz * 0.5f;
        int r = Mathf.CeilToInt(radio / celda);
        int x0 = Mathf.Max(1, Mathf.FloorToInt(fx) - r), x1 = Mathf.Min(W - 2, Mathf.CeilToInt(fx) + r);
        int z0 = Mathf.Max(1, Mathf.FloorToInt(fz) - r), z1 = Mathf.Min(H - 2, Mathf.CeilToInt(fz) + r);
        float s2 = radio * radio * 0.4f / (celda * celda);
        for (int z = z0; z <= z1; z++)
            for (int x = x0; x <= x1; x++)
            {
                float d2 = (x - fx) * (x - fx) + (z - fz) * (z - fz);
                v[z * W + x] += dv * Mathf.Exp(-d2 / s2);
            }
    }

    // Altura de la superficie (en coordenadas del mundo) sobre un punto.
    public float Altura(Vector3 mundo)
    {
        var l = transform.InverseTransformPoint(mundo);
        int x = Mathf.Clamp(Mathf.RoundToInt(l.x / celda + nx * 0.5f), 0, W - 1), z = Mathf.Clamp(Mathf.RoundToInt(l.z / celda + nz * 0.5f), 0, H - 1);
        return transform.position.y + vert[z * W + x].y;
    }

    public static FluidoAlturas En(Vector3 mundo)
    {
        foreach (var f in Todos) if (f.Contiene(mundo)) return f;
        return null;
    }
}
