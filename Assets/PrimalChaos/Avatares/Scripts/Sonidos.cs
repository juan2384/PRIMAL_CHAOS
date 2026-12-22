using UnityEngine;

// Sonidos sintéticos provisionales (sin archivos de audio). Se pueden reemplazar más adelante.
public static class Sonidos
{
    static AudioClip agarre, soltar, aviso, click, exito, fallo;
    public static AudioClip Agarre => agarre ? agarre : (agarre = Crear("agarre", 0.14f, 150, 70, 0.5f, 14f));
    public static AudioClip Soltar => soltar ? soltar : (soltar = Crear("soltar", 0.12f, 300, 500, 0.4f, 12f));
    public static AudioClip Aviso => aviso ? aviso : (aviso = Crear("aviso", 0.25f, 880, 880, 0f, 5f));

    public static AudioClip Click => click ? click : (click = Crear("click", 0.05f, 1400, 900, 0.1f, 20f));
    public static AudioClip Exito => exito ? exito : (exito = Crear("exito", 0.18f, 600, 950, 0f, 4f));
    public static AudioClip Fallo => fallo ? fallo : (fallo = Crear("fallo", 0.22f, 320, 200, 0.1f, 4f));

    public static void Reproducir(AudioClip c, Vector3 pos, float volumen = 1f) =>
        AudioSource.PlayClipAtPoint(c, pos, volumen);

    static AudioClip Crear(string nombre, float duracion, float f0, float f1, float ruido, float caida)
    {
        const int frecuencia = 24000;
        int n = (int)(frecuencia * duracion);
        var datos = new float[n];
        float fase = 0;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            fase += 2f * Mathf.PI * Mathf.Lerp(f0, f1, t) / frecuencia;
            float envolvente = Mathf.Exp(-caida * t) * (1f - t);
            datos[i] = (Mathf.Sin(fase) * (1f - ruido) + (Random.value * 2f - 1f) * ruido) * envolvente * 0.9f;
        }
        var clip = AudioClip.Create(nombre, n, 1, frecuencia, false);
        clip.SetData(datos, 0);
        return clip;
    }
}
