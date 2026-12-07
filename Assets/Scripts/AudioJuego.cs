using UnityEngine;

// Musica de fondo (persiste entre escenas) y efectos de sonido.
// Los clips estan en Assets/Resources/Audio (generados con tools/generar_audio.py).
public class AudioJuego : MonoBehaviour
{
    static AudioJuego instancia;
    AudioSource musica, efectos;

    static AudioJuego I
    {
        get
        {
            if (instancia) return instancia;
            var go = new GameObject("AudioJuego");
            DontDestroyOnLoad(go);
            instancia = go.AddComponent<AudioJuego>();
            instancia.musica = go.AddComponent<AudioSource>();
            instancia.musica.loop = true;
            instancia.musica.volume = 0.45f;
            instancia.efectos = go.AddComponent<AudioSource>();
            return instancia;
        }
    }

    public static AudioClip Clip(string nombre) => Resources.Load<AudioClip>("Audio/" + nombre);

    // Cambia la pista; si ya esta sonando la misma, no la reinicia.
    // "tono" cambia la velocidad y la altura de la pista: cada planeta suena distinto con la misma base.
    public static void Musica(string nombre, bool loop = true, float tono = 1f)
    {
        var clip = Clip(nombre);
        if (!clip) return;
        I.musica.pitch = tono;
        if (I.musica.clip == clip && I.musica.isPlaying) return;
        I.musica.clip = clip;
        I.musica.loop = loop;
        I.musica.Play();
    }

    public static void Efecto(string nombre, float volumen = 1f)
    {
        var clip = Clip(nombre);
        if (clip) I.efectos.PlayOneShot(clip, volumen);
    }
}
