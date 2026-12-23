using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class DatosApariencia
{
    public byte r = 38, g = 105, b = 235;     // color RGB del pelaje (azul por defecto)
    public List<string> cosmeticos = new List<string>();
}

// Color RGB y cosméticos. No modifica el archivo GLB: cada avatar tiñe una copia de la textura.
public class AvatarApariencia : MonoBehaviour
{
    public enum Intensidad { Suave, Medio, Intenso }

    public SkinnedMeshRenderer malla;
    public Cosmetico[] catalogo;
    public DatosApariencia datos = new DatosApariencia();
    public Intensidad intensidad = Intensidad.Intenso;
    public bool esJugadorLocal;          // guarda y recupera el color entre escenas y sesiones

    const string Clave = "PrimalChaos.Apariencia";
    static readonly string[] Propiedades = { "baseColorTexture", "_BaseMap", "_MainTex" };
    static Color32[] pixelesBase;
    static int ancho, alto;

    readonly List<Color32> tubos = new List<Color32>();
    readonly List<GameObject> puestos = new List<GameObject>();
    Material original, propio;
    Texture2D textura;
    Color32[] buffer;
    string propiedad;

    void Awake()
    {
        if (!malla) malla = GetComponentInChildren<SkinnedMeshRenderer>();
        if (!malla)
        {
            Debug.LogError("AvatarApariencia: no se encontró un SkinnedMeshRenderer.", this);
            enabled = false;
            return;
        }
        original = malla.sharedMaterial;
    }

    void Start() { if (esJugadorLocal) Cargar(); }

    void OnDestroy()
    {
        if (textura) Destroy(textura);
        if (propio) Destroy(propio);
    }

    // ---------- red y guardado ----------
    public string AJson() => JsonUtility.ToJson(datos);
    public void DesdeJson(string json)
    {
        if (string.IsNullOrEmpty(json)) return;
        datos = JsonUtility.FromJson<DatosApariencia>(json);
        Aplicar();
    }
    public void Cargar()
    {
        string json = PlayerPrefs.GetString(Clave, "");
        if (string.IsNullOrEmpty(json)) Aplicar(); else DesdeJson(json);
    }
    public void Guardar() { PlayerPrefs.SetString(Clave, AJson()); PlayerPrefs.Save(); }

    // ---------- color RGB ----------
    public void PonerRGB(Color32 c)
    {
        datos.r = c.r; datos.g = c.g; datos.b = c.b;
        Aplicar();
        if (esJugadorLocal) Guardar();
    }

    // Cada tubo tocado se suma a la mezcla (promedio de los últimos 4).
    public void TocarTubo(Color32 c)
    {
        tubos.Add(c);
        if (tubos.Count > 4) tubos.RemoveAt(0);
        Mezclar();
    }
    public void PonerIntensidad(Intensidad i) { intensidad = i; Mezclar(); }
    public void ReiniciarMezcla() { tubos.Clear(); PonerRGB(new Color32(38, 105, 235, 255)); }

    void Mezclar()
    {
        if (tubos.Count == 0) return;
        float r = 0, g = 0, b = 0;
        foreach (var c in tubos) { r += c.r; g += c.g; b += c.b; }
        r /= tubos.Count; g /= tubos.Count; b /= tubos.Count;
        float blanco = intensidad == Intensidad.Suave ? 0.55f : intensidad == Intensidad.Medio ? 0.25f : 0f;
        PonerRGB(new Color32((byte)Mathf.Lerp(r, 255, blanco), (byte)Mathf.Lerp(g, 255, blanco),
            (byte)Mathf.Lerp(b, 255, blanco), 255));
    }

    // ---------- cosméticos ----------
    public void AlternarCosmetico(string id)
    {
        if (!datos.cosmeticos.Remove(id)) datos.cosmeticos.Add(id);
        Aplicar();
    }

    public void Aplicar()
    {
        AplicarColor();
        AplicarCosmeticos();
    }

    void AplicarCosmeticos()
    {
        foreach (var g in puestos) if (g) Destroy(g);
        puestos.Clear();
        if (catalogo == null) return;
        foreach (var c in catalogo)
        {
            if (!c || !c.prefab || !datos.cosmeticos.Contains(c.id)) continue;
            Transform hueso = Array.Find(malla.bones, b => b.name == c.hueso);
            if (!hueso) continue;
            var g = Instantiate(c.prefab);
            g.transform.SetPositionAndRotation(
                hueso.position + transform.rotation * c.posicion,
                transform.rotation * Quaternion.Euler(c.rotacion));
            g.transform.localScale *= c.escala;
            g.transform.SetParent(hueso, true);
            puestos.Add(g);
        }
    }

    // ---------- teñido de la textura ----------
    void AplicarColor()
    {
        if (datos.r == 38 && datos.g == 105 && datos.b == 235) { malla.sharedMaterial = original; return; }
        if (!propio) CrearPropio();
        if (!propio) return;
        Teñir();
        malla.sharedMaterial = propio;
    }

    void CrearPropio()
    {
        foreach (var p in Propiedades)
            if (original.HasProperty(p) && original.GetTexture(p)) { propiedad = p; break; }
        if (propiedad == null) { Debug.LogWarning("AvatarApariencia: el material no tiene textura base."); return; }
        if (pixelesBase == null) LeerBase(original.GetTexture(propiedad));
        textura = new Texture2D(ancho, alto, TextureFormat.RGBA32, true);
        buffer = new Color32[pixelesBase.Length];
        propio = new Material(original);
        propio.SetTexture(propiedad, textura);
    }

    static void LeerBase(Texture origen)
    {
        ancho = origen.width; alto = origen.height;
        var rt = RenderTexture.GetTemporary(ancho, alto, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Graphics.Blit(origen, rt);
        var antes = RenderTexture.active;
        RenderTexture.active = rt;
        var t = new Texture2D(ancho, alto, TextureFormat.RGBA32, false);
        t.ReadPixels(new Rect(0, 0, ancho, alto), 0, 0);
        pixelesBase = t.GetPixels32();
        RenderTexture.active = antes;
        RenderTexture.ReleaseTemporary(rt);
        Destroy(t);
    }

    // Cambia solo el pelaje azul; cara, palmas, ojos y lengua se conservan.
    void Teñir()
    {
        float dr = datos.r - 38, dg = datos.g - 105, db = datos.b - 235;
        for (int i = 0; i < pixelesBase.Length; i++)
        {
            var c = pixelesBase[i];
            float k = Mathf.Clamp01((c.b - c.r) / 197f);
            buffer[i] = new Color32(
                (byte)Mathf.Clamp(c.r + dr * k, 0, 255),
                (byte)Mathf.Clamp(c.g + dg * k, 0, 255),
                (byte)Mathf.Clamp(c.b + db * k, 0, 255), c.a);
        }
        textura.SetPixels32(buffer);
        textura.Apply(true);
    }
}
