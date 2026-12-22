using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

public class SeguirDispositivo : MonoBehaviour
{
    public XRNode nodo;

    void Start()
    {
        var lista = new List<XRInputSubsystem>();
        SubsystemManager.GetSubsystems(lista);
        foreach (var s in lista) s.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor);
    }

    void OnEnable() => Application.onBeforeRender += Mover;
    void OnDisable() => Application.onBeforeRender -= Mover;
    void Update() => Mover();

    void Mover()
    {
        var d = InputDevices.GetDeviceAtXRNode(nodo);
        if (d.TryGetFeatureValue(CommonUsages.devicePosition, out var p)) transform.localPosition = p;
        if (d.TryGetFeatureValue(CommonUsages.deviceRotation, out var r)) transform.localRotation = r;
    }
}
