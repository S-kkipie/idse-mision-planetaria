using UnityEngine;

// Piezas del sistema de combate para generar las escenas: materiales HDRP y colocacion de enemigos.
// Aqui solo se dejan los objetos con sus datos; su aspecto lo construye FabricaCombate al empezar el nivel.
public static class KitCombate
{
    public static CombateRecursos Recursos(GameObject go)
    {
        var r = go.AddComponent<CombateRecursos>();
        r.casco = Kit.Mat("Combate_Casco", "Standard", new Color(0.16f, 0.17f, 0.2f), 0.6f, 0.9f);
        r.cascoClaro = Kit.Mat("Combate_Placa", "Standard", new Color(0.62f, 0.6f, 0.55f), 0.45f, 0.7f);
        r.emisivo = Kit.Emisivo("Combate_Emisivo", new Color(1f, 0.25f, 0.12f), 1.2f);
        r.proyectil = Kit.Unlit("Combate_Proyectil", Color.white, 14f);
        r.escudo = Kit.Translucido("Combate_Escudo", new Color(0.4f, 0.85f, 1f, 0.22f));
        r.particula = Kit.MatParticula(true);
        r.humo = Kit.MatParticula(false);
        return r;
    }

    // Datos de cada tipo. En 2.5D todo es mas lento y de menor alcance (el carril es estrecho).
    static void Ajustar(Enemigo e, TipoEnemigo tipo, bool plano, int nivel)
    {
        e.tipo = tipo; e.plano = plano; e.nivel = nivel;
        switch (tipo)
        {
            case TipoEnemigo.Torreta:
                e.vidaMax = 24f; e.radio = plano ? 1.7f : 2.2f; e.escala = plano ? 0.9f : 1.3f;
                e.alcance = plano ? 26f : 75f; e.cadencia = plano ? 3.8f : 3.2f; e.velProyectil = plano ? 10f : 36f;
                break;
            case TipoEnemigo.Dron:
                e.vidaMax = 16f; e.radio = 2f; e.escala = 1.15f;
                e.alcance = 85f; e.cadencia = 5.5f; e.velProyectil = 34f;
                break;
            case TipoEnemigo.Kamikaze:
                e.vidaMax = 10f; e.radio = 2f; e.escala = 1.1f;
                e.alcance = 60f; e.rapidez = 13f;
                break;
            case TipoEnemigo.Escudado:
                e.vidaMax = 40f; e.radio = 2.6f; e.escala = 1.2f;
                e.alcance = 80f; e.cadencia = 4.6f; e.velProyectil = 34f;
                break;
        }
    }

    public static Enemigo Poner(Transform padre, string nombre, TipoEnemigo tipo, Vector3 pos, bool plano, int nivel)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.position = pos;
        var e = go.AddComponent<Enemigo>();
        Ajustar(e, tipo, plano, nivel);
        return e;
    }

    // Formacion de drones (columnas x filas) centrada en "centro": marcha a lo largo de "eje" y da pasos hacia "avance".
    public static Formacion PonerFormacion(Transform padre, string nombre, Vector3 centro, Vector3 eje, Vector3 avance, int columnas, int filas, int nivel)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.position = centro;
        var f = go.AddComponent<Formacion>();
        f.eje = eje.normalized; f.avance = avance.normalized;
        f.amplitud = 12f + nivel; f.velocidad = 3f + nivel * 0.35f; f.paso = 3f; f.pasosMaximos = 4;
        int k = 0;
        for (int fila = 0; fila < filas; fila++)
            for (int col = 0; col < columnas; col++)
            {
                var local = f.eje * ((col - (columnas - 1) / 2f) * 6.5f) + Vector3.up * ((fila - (filas - 1) / 2f) * 5f);
                var e = Poner(go.transform, $"{nombre} · dron {++k}", TipoEnemigo.Dron, centro + local, false, nivel);
                e.cadencia += k * 0.4f;   // no disparan todos a la vez
            }
        return f;
    }

    public static Jefe PonerJefe(Transform padre, string nombre, string pista, Vector3 pos, bool plano, int nivel, bool movil)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.position = pos;
        var j = go.AddComponent<Jefe>();
        j.tipo = TipoEnemigo.Jefe; j.plano = plano; j.nivel = nivel;
        j.nombreJefe = nombre; j.pista = pista; j.movil = movil;
        j.escala = plano ? 1.1f : 2.2f;
        j.radio = 3.2f * j.escala;
        j.radioNucleo = 0.75f * j.escala + 0.5f;
        float[] vidas = { 160f, 200f, 300f, 340f, 380f, 420f, 460f, 520f };
        j.vidaMax = vidas[Mathf.Clamp(nivel - 1, 0, vidas.Length - 1)];
        j.alcance = plano ? 60f : 120f;
        j.cadencia = plano ? 3.4f : 3f;
        j.velProyectil = plano ? 10f : 32f;
        j.radioOrbita = 14f;
        return j;
    }
}
