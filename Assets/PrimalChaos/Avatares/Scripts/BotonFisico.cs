using System.Collections.Generic;
using UnityEngine;

// Tecla o botón que se pulsa acercando la yema de un dedo. Avisa a la computadora con su "id".
public class BotonFisico : MonoBehaviour
{
    public string id;
    public ComputadoraLobby destino;
    public Transform mover;                 // parte que se hunde al pulsar
    public float alcance = 0.03f;
    public float recorrido = 0.012f;

    Collider col;
    readonly HashSet<PuntaDedo> dentro = new HashSet<PuntaDedo>();
    Vector3 reposo;
    float hasta, hundido;

    void Awake()
    {
        col = GetComponent<Collider>();
        if (!mover) mover = transform;
        reposo = mover.localPosition;
    }

    void Update()
    {
        foreach (var p in PuntaDedo.Todas)
        {
            bool cerca = Vector3.Distance(col.ClosestPoint(p.Posicion), p.Posicion) < alcance;
            if (cerca)
            {
                if (dentro.Add(p) && Time.time >= hasta)
                {
                    hasta = Time.time + 0.25f;
                    hundido = 0.12f;
                    p.Vibrar(0.4f, 0.06f);
                    if (destino) destino.AlPulsar(id);
                }
            }
            else dentro.Remove(p);
        }
        hundido -= Time.deltaTime;
        Vector3 meta = reposo - Vector3.up * (hundido > 0 ? recorrido : 0f);
        mover.localPosition = Vector3.Lerp(mover.localPosition, meta, 20f * Time.deltaTime);
    }
}
