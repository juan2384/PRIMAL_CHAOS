using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

// Ponlo en el objeto con el SkinnedMeshRenderer del gorila LOCAL.
public class VozGorila : MonoBehaviour
{
    public SkinnedMeshRenderer malla;
    public float silencio = 0.01f;   // por debajo no abre la boca
    public float grito = 0.15f;      // boca totalmente abierta
    [Range(0, 1)] public float nivel; // envíalo por red a los demás jugadores
    public bool usarMicrofono = true; // false en los gorilas remotos

    AudioClip clip;
    readonly float[] datos = new float[512];
    int boca, ojos;

    void Start()
    {
        if (!malla) malla = GetComponent<SkinnedMeshRenderer>();
        if (!malla || !malla.sharedMesh)
        {
            Debug.LogError("VozGorila: no se encontró la malla o su sharedMesh.", this);
            enabled = false;
            return;
        }
        boca = malla.sharedMesh.GetBlendShapeIndex("BocaAbierta");
        ojos = malla.sharedMesh.GetBlendShapeIndex("OjosSaltones");
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!Permission.HasUserAuthorizedPermission(Permission.Microphone))
            Permission.RequestUserPermission(Permission.Microphone);
#endif
    }

    void Update()
    {
        if (usarMicrofono) nivel = Mathf.Lerp(nivel, Volumen(), 18f * Time.deltaTime);
        // glTFast y FBX usan escalas distintas (1 o 100); se lee del propio modelo.
        Peso(boca, nivel);
        Peso(ojos, Mathf.InverseLerp(0.45f, 1f, nivel)); // solo al hablar fuerte
    }

    void Peso(int i, float v)
    {
        if (i >= 0) malla.SetBlendShapeWeight(i, v * malla.sharedMesh.GetBlendShapeFrameWeight(i, 0));
    }

    float Volumen()
    {
        if (clip == null)
        {
            if (Microphone.devices.Length == 0) return 0;
            clip = Microphone.Start(null, true, 1, 16000);
        }
        int inicio = Microphone.GetPosition(null) - datos.Length;
        if (inicio < 0) return nivel;
        clip.GetData(datos, inicio);
        float suma = 0;
        foreach (float s in datos) suma += s * s;
        return Mathf.InverseLerp(silencio, grito, Mathf.Sqrt(suma / datos.Length));
    }

    void OnDisable()
    {
        if (clip != null) { Microphone.End(null); clip = null; }
    }
}
