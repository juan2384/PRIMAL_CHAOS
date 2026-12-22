using UnityEngine;

public enum AccionColor { Tubo, Suave, Medio, Intenso, Reiniciar }

// Tubo o botón físico: se activa al acercar una mano. Gratuito (no usa CHAOS COINS).
public class BotonColor : MonoBehaviour
{
    public AccionColor accion;
    public Color32 color = new Color32(255, 255, 255, 255);
    public AvatarApariencia objetivo;
    public Transform[] manos;
    public float alcance = 0.1f;

    Collider col;
    bool[] antes;

    void Awake() { col = GetComponent<Collider>(); antes = new bool[manos.Length]; }

    void Update()
    {
        for (int i = 0; i < manos.Length; i++)
        {
            if (!manos[i]) continue;
            Vector3 p = manos[i].position;
            bool cerca = Vector3.Distance(col.ClosestPoint(p), p) < alcance;
            if (cerca && !antes[i]) Pulsar();
            antes[i] = cerca;
        }
    }

    void Pulsar()
    {
        switch (accion)
        {
            case AccionColor.Tubo: objetivo.TocarTubo(color); break;
            case AccionColor.Suave: objetivo.PonerIntensidad(AvatarApariencia.Intensidad.Suave); break;
            case AccionColor.Medio: objetivo.PonerIntensidad(AvatarApariencia.Intensidad.Medio); break;
            case AccionColor.Intenso: objetivo.PonerIntensidad(AvatarApariencia.Intensidad.Intenso); break;
            case AccionColor.Reiniciar: objetivo.ReiniciarMezcla(); break;
        }
    }
}
