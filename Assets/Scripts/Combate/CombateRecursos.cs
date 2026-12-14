using UnityEngine;

// Materiales del sistema de combate. Los crea el editor (KitCombate.Recursos) con shaders de HDRP
// y quedan guardados en la escena; en el juego se clonan para pintarlos con la paleta de accesibilidad.
public class CombateRecursos : MonoBehaviour
{
    public Material casco;        // metal oscuro
    public Material cascoClaro;   // placas de blindaje
    public Material emisivo;      // HDRP/Lit con emision (ojos, emisores, nucleo)
    public Material proyectil;    // HDRP/Unlit con emision HDR (disparos, destellos, rayo)
    public Material escudo;       // HDRP/Lit transparente (escudos y pulso de hackeo)
    public Material particula;    // particulas aditivas (chispas, estelas)
    public Material humo;         // particulas con mezcla alfa
}
