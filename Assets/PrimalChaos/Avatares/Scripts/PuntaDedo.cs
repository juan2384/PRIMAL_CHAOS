using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

// Punto de la yema de los dedos (unos 15 cm delante del mando). Lo usan los botones físicos.
public class PuntaDedo : MonoBehaviour
{
    public static readonly List<PuntaDedo> Todas = new List<PuntaDedo>();
    public XRNode nodo;

    void OnEnable() => Todas.Add(this);
    void OnDisable() => Todas.Remove(this);

    public Vector3 Posicion => transform.position;

    public void Vibrar(float fuerza = 0.3f, float duracion = 0.05f) =>
        InputDevices.GetDeviceAtXRNode(nodo).SendHapticImpulse(0, fuerza, duracion);
}
