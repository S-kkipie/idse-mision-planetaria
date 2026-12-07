using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Estilo comun de la interfaz: paneles de "vidrio" con esquinas redondeadas, anillos, rombos y flechas.
// Los sprites se dibujan por codigo (campo de distancias con suavizado), asi no hacen falta imagenes.
public static class UIKit
{
    public static readonly Color Vidrio = new Color(0.025f, 0.05f, 0.095f, 0.78f);
    public static readonly Color VidrioClaro = new Color(0.55f, 0.75f, 1f, 0.10f);
    public static readonly Color TextoClaro = new Color(0.94f, 0.97f, 1f);
    public static readonly Color TextoSuave = new Color(0.6f, 0.73f, 0.88f);
    public static readonly Color Peligro = new Color(1f, 0.27f, 0.22f);

    static Font fuente, fuenteFina;

    // Letra fina para titulos grandes.
    public static Font FuenteFina
    {
        get
        {
            if (!fuenteFina)
            {
                try { fuenteFina = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI Light", "Bahnschrift Light", "Segoe UI", "Arial" }, 64); } catch { }
                if (!fuenteFina) fuenteFina = Fuente;
            }
            return fuenteFina;
        }
    }
    static readonly Dictionary<string, Sprite> cache = new();

    public static Font Fuente
    {
        get
        {
            if (!fuente)
            {
                try { fuente = Font.CreateDynamicFontFromOSFont(new[] { "Bahnschrift", "Segoe UI Semibold", "Segoe UI", "Arial" }, 32); } catch { }
                if (!fuente) fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            return fuente;
        }
    }

    // ---------- Sprites ----------

    static Sprite Crear(string clave, int w, int h, System.Func<float, float, float> alfa, float borde = 0f)
    {
        if (cache.TryGetValue(clave, out var s) && s) return s;
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alfa(x + 0.5f - w / 2f, y + 0.5f - h / 2f)) * 255f));
        t.SetPixels32(px); t.Apply();
        s = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, Vector4.one * borde);
        s.hideFlags = HideFlags.HideAndDontSave;
        cache[clave] = s;
        return s;
    }

    static float CajaRedonda(float x, float y, float mitad, float r)
    {
        float qx = Mathf.Abs(x) - mitad + r, qy = Mathf.Abs(y) - mitad + r;
        return new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
    }

    // Rectangulo relleno con esquinas redondeadas (9 cortes: se estira sin deformar las esquinas).
    public static Sprite Redondo(int radio)
    {
        int n = radio * 2 + 8;
        return Crear("r" + radio, n, n, (x, y) => 0.5f - CajaRedonda(x, y, n / 2f - 1f, radio), radio + 3);
    }

    // Solo el contorno.
    public static Sprite Marco(int radio, float grosor = 2f)
    {
        int n = radio * 2 + 8;
        return Crear($"m{radio}_{grosor}", n, n, (x, y) =>
        {
            float d = CajaRedonda(x, y, n / 2f - 1f, radio);
            return 0.5f - (Mathf.Abs(d + grosor / 2f) - grosor / 2f);
        }, radio + 3);
    }

    public static Sprite Anillo(int tam, float grosor)
        => Crear($"a{tam}_{grosor}", tam, tam, (x, y) => 0.5f - (Mathf.Abs(Mathf.Sqrt(x * x + y * y) - (tam / 2f - grosor / 2f - 1f)) - grosor / 2f));

    public static Sprite Disco(int tam = 32) => Crear("d" + tam, tam, tam, (x, y) => 0.5f - (Mathf.Sqrt(x * x + y * y) - (tam / 2f - 1f)));

    public static Sprite Rombo(int tam = 48) => Crear("ro" + tam, tam, tam, (x, y) => 0.5f - (Mathf.Abs(x) + Mathf.Abs(y) - (tam / 2f - 1f)) * 0.7071f);

    public static Sprite RomboHueco(int tam = 48, float grosor = 4f)
        => Crear($"rh{tam}_{grosor}", tam, tam, (x, y) =>
        {
            float d = (Mathf.Abs(x) + Mathf.Abs(y) - (tam / 2f - 1f)) * 0.7071f;
            return 0.5f - (Mathf.Abs(d + grosor / 2f) - grosor / 2f);
        });

    // Triangulo que apunta hacia arriba.
    public static Sprite Flecha(int tam = 48)
        => Crear("f" + tam, tam, tam, (x, y) =>
        {
            float h = tam / 2f - 2f;
            float d1 = -(y + h);                                             // base
            float d2 = (Mathf.Abs(x) * 2f + (y - h)) * 0.4472f;                // lados
            return 0.5f - Mathf.Max(d1, d2);
        });

    public static Sprite Resplandor(int tam = 128)
        => Crear("g" + tam, tam, tam, (x, y) => { float k = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y) / (tam / 2f)); return k * k; });

    // Degradado vertical (opaco abajo, transparente arriba).
    public static Sprite Degradado() => Crear("deg", 4, 64, (x, y) => 1f - (y + 32f) / 64f);

    // Resalte de la opcion elegida: marca solida a la izquierda y un brillo que se apaga hacia la derecha.
    public static Sprite ResalteIzq() => Crear("resI", 256, 4, (x, y) => { float k = (x + 128f) / 256f; return x < -124f ? 1f : 0.42f * (1f - k) * (1f - k); });

    // Sombra lateral: opaca a la izquierda, transparente a la derecha.
    public static Sprite DegradadoH() => Crear("degH", 128, 4, (x, y) => { float k = 1f - (x + 64f) / 128f; return k * Mathf.Sqrt(k); });

    // Igual, pero centrado (se apaga hacia los dos lados).
    public static Sprite ResalteCentro() => Crear("resC", 256, 4, (x, y) => { float k = Mathf.Abs(x) / 128f; return 0.4f * (1f - k) * (1f - k); });

    // ---------- Piezas ----------

    public static Image Panel(Transform padre, Vector2 ancla, Vector2 pivote, Vector2 pos, Vector2 tam, Color color, Sprite sprite = null)
    {
        var go = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(padre, false);
        rt.anchorMin = rt.anchorMax = ancla; rt.pivot = pivote;
        rt.anchoredPosition = pos; rt.sizeDelta = tam;
        var img = go.GetComponent<Image>();
        img.color = color; img.raycastTarget = false;
        if (sprite)
        {
            img.sprite = sprite;
            if (sprite.border.sqrMagnitude > 0f) { img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 1f; }
        }
        return img;
    }

    // Panel de vidrio con contorno fino.
    public static Image Vidriera(Transform padre, Vector2 ancla, Vector2 pivote, Vector2 pos, Vector2 tam, int radio = 16, Color? fondo = null)
    {
        var p = Panel(padre, ancla, pivote, pos, tam, fondo ?? Vidrio, Redondo(radio));
        var m = Panel(p.transform, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Color(0.6f, 0.8f, 1f, 0.22f), Marco(radio, 1.5f));
        Estirar(m.rectTransform);
        return p;
    }

    public static void Estirar(RectTransform rt, float margen = 0f)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.one * margen; rt.offsetMax = -Vector2.one * margen;
    }

    public static Text Texto(Transform padre, string s, int tam, Vector2 ancla, Vector2 pivote, Vector2 pos, Vector2 caja, TextAnchor alin, Color color, bool negrita = false)
    {
        var go = new GameObject("Texto", typeof(RectTransform), typeof(Text), typeof(Shadow));
        var rt = (RectTransform)go.transform;
        rt.SetParent(padre, false);
        rt.anchorMin = rt.anchorMax = ancla; rt.pivot = pivote;
        rt.anchoredPosition = pos; rt.sizeDelta = caja;
        var t = go.GetComponent<Text>();
        t.font = Fuente; t.text = s; t.fontSize = tam; t.alignment = alin; t.color = color;
        t.fontStyle = negrita ? FontStyle.Bold : FontStyle.Normal;
        t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
        t.supportRichText = true;
        var sh = go.GetComponent<Shadow>();
        sh.effectColor = new Color(0, 0, 0, 0.7f); sh.effectDistance = new Vector2(1.5f, -1.5f);
        return t;
    }

    // Texto con las letras separadas (rotulos pequenos en mayusculas).
    public static string Espaciar(string s, int n = 1) => string.Join(new string((char)0x200A, n * 2), s.ToCharArray());

    // Opcion de menu sin caja: solo el texto. Al elegirla aparece una marca fina y un brillo tenue.
    public static Button BotonLinea(Transform padre, string nombre, string etiqueta, Vector2 pos, Vector2 tam, UnityEngine.Events.UnityAction accion, int tamTexto = 20, bool izquierda = false)
    {
        var zona = Panel(padre, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, tam, new Color(1, 1, 1, 0f));
        zona.name = nombre; zona.raycastTarget = true;
        var resalte = Panel(zona.transform, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Color.white, izquierda ? ResalteIzq() : ResalteCentro());
        resalte.name = "Resalte";
        Estirar(resalte.rectTransform);
        var b = zona.gameObject.AddComponent<Button>();
        b.targetGraphic = resalte;
        var c = b.colors;
        c.normalColor = new Color(1, 1, 1, 0f); c.highlightedColor = new Color(1, 1, 1, 0.5f);
        c.selectedColor = new Color(1, 1, 1, 0.95f); c.pressedColor = new Color(1, 1, 1, 1f); c.disabledColor = c.normalColor;
        c.fadeDuration = 0.12f;
        b.colors = c;
        b.onClick.AddListener(accion);
        var t = Texto(zona.transform, Espaciar(etiqueta), tamTexto, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(izquierda ? 26f : 0f, 0f), tam,
                      izquierda ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.92f));
        t.name = "Etiqueta";
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        return b;
    }

    public static Button Boton(Transform padre, string nombre, string etiqueta, Vector2 pos, Vector2 tam, Color acento, UnityEngine.Events.UnityAction accion, int tamTexto = 26)
    {
        var img = Panel(padre, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, tam, acento, Redondo(14));
        img.name = nombre; img.raycastTarget = true;
        var marco = Panel(img.transform, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Color(1, 1, 1, 0.55f), Marco(14, 1.5f));
        Estirar(marco.rectTransform);
        var b = img.gameObject.AddComponent<Button>();
        var c = b.colors;
        c.normalColor = new Color(1, 1, 1, 0.22f); c.highlightedColor = new Color(1, 1, 1, 0.8f);
        c.selectedColor = new Color(1, 1, 1, 0.95f); c.pressedColor = Color.white; c.disabledColor = c.normalColor;
        c.fadeDuration = 0.08f;
        b.colors = c;
        b.onClick.AddListener(accion);
        var t = Texto(img.transform, etiqueta, tamTexto, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, tam, TextAnchor.MiddleCenter, Color.white, true);
        t.name = "Etiqueta";
        return b;
    }
}
