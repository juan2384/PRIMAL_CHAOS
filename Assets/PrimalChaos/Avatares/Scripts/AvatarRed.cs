using UnityEngine;

public struct PoseAvatar
{
    public Vector3 cabezaPos, izqPos, derPos;
    public Quaternion cabezaRot, izqRot, derRot;
    public float voz;
}

// Puente con la red. Tu sistema multijugador envía PoseAvatar (15-30 veces por segundo)
// y la apariencia (AvatarApariencia.AJson) al entrar y al cambiarla.
public class AvatarRed : MonoBehaviour
{
    public AvatarCuerpo cuerpo;
    public VozGorila voz;
    PoseAvatar meta;
    bool recibida;

    public PoseAvatar Capturar() => new PoseAvatar
    {
        cabezaPos = cuerpo.cabeza.position, cabezaRot = cuerpo.cabeza.rotation,
        izqPos = cuerpo.manoIzquierda.position, izqRot = cuerpo.manoIzquierda.rotation,
        derPos = cuerpo.manoDerecha.position, derRot = cuerpo.manoDerecha.rotation,
        voz = voz ? voz.nivel : 0
    };

    // Llamar justo al crear un jugador remoto, antes de recibir datos.
    public void HacerRemoto()
    {
        cuerpo.esLocal = false;
        cuerpo.cabeza = Objetivo("RedCabeza");
        cuerpo.manoIzquierda = Objetivo("RedIzq");
        cuerpo.manoDerecha = Objetivo("RedDer");
        if (voz) voz.usarMicrofono = false;
    }

    Transform Objetivo(string nombre)
    {
        var t = new GameObject(nombre).transform;
        t.SetParent(transform.parent, false);
        t.SetPositionAndRotation(transform.position + Vector3.up, transform.rotation);
        return t;
    }

    public void Recibir(PoseAvatar p) { meta = p; recibida = true; }

    void Update()
    {
        if (cuerpo.esLocal || !recibida) return;
        float k = 1f - Mathf.Exp(-18f * Time.deltaTime);
        Mover(cuerpo.cabeza, meta.cabezaPos, meta.cabezaRot, k);
        Mover(cuerpo.manoIzquierda, meta.izqPos, meta.izqRot, k);
        Mover(cuerpo.manoDerecha, meta.derPos, meta.derRot, k);
        if (voz) voz.nivel = Mathf.Lerp(voz.nivel, meta.voz, k);
    }

    static void Mover(Transform t, Vector3 p, Quaternion r, float k) =>
        t.SetPositionAndRotation(Vector3.Lerp(t.position, p, k), Quaternion.Slerp(t.rotation, r, k));
}
