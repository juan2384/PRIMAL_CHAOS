using UnityEngine;

// Mueve el avatar con la cabeza y las manos. Solo rota huesos: no estira la malla.
public class AvatarCuerpo : MonoBehaviour
{
    [Header("Objetivos (visor y mandos, o datos de red)")]
    public Transform cabeza, manoIzquierda, manoDerecha;
    public bool esLocal = true;
    [Header("Ajustes")]
    public Vector3 ojos = new Vector3(0, 0.11f, 0.2f);   // del hueso Head a los ojos
    public Vector3 giroManoIzq, giroManoDer;             // ajuste fino de las muñecas
    [Header("Huesos (los rellena el menú Primal Chaos)")]
    public Transform pecho, huesoCabeza;
    public Brazo izquierdo, derecho;

    [System.Serializable]
    public class Brazo
    {
        public Transform brazo, antebrazo, mano, indice, medio, pulgar;
        [HideInInspector] public Quaternion r0, r1, r2, marco;
    }

    Quaternion giroCabeza, giroPecho;
    Vector3 posCabeza;

    void Awake()
    {
        giroCabeza = Quaternion.Inverse(transform.rotation) * huesoCabeza.rotation;
        giroPecho = pecho.localRotation;
        posCabeza = transform.InverseTransformPoint(huesoCabeza.position);
        Preparar(izquierdo);
        Preparar(derecho);
    }

    void Start()
    {
        // En primera persona se oculta la propia cabeza para que no tape la cámara.
        if (esLocal && cabeza) huesoCabeza.localScale = Vector3.one * 0.001f;
    }

    void Preparar(Brazo b)
    {
        b.r0 = b.brazo.localRotation; b.r1 = b.antebrazo.localRotation; b.r2 = b.mano.localRotation;
        Vector3 dedos = ((b.indice.position + b.medio.position) * 0.5f - b.mano.position).normalized;
        Vector3 dorso = Vector3.Cross(dedos, b.pulgar.position - b.mano.position).normalized;
        if (Vector3.Dot(dorso, transform.up) < 0) dorso = -dorso;
        b.marco = Quaternion.Inverse(Quaternion.LookRotation(dedos, dorso)) * b.mano.rotation;
    }

    void LateUpdate()
    {
        if (!cabeza || !manoIzquierda || !manoDerecha) return;
        Vector3 frente = Vector3.ProjectOnPlane(cabeza.forward, Vector3.up);
        if (frente.sqrMagnitude > 0.05f)
            transform.rotation = Quaternion.Slerp(transform.rotation,
                Quaternion.LookRotation(frente), 10f * Time.deltaTime);
        Vector3 local = Vector3.Scale(posCabeza, transform.lossyScale);
        transform.position = cabeza.position - cabeza.rotation * ojos - transform.rotation * local;

        pecho.localRotation = giroPecho * Quaternion.Euler(Mathf.Sin(Time.time * 2.6f) * 1.2f, 0, 0);
        huesoCabeza.rotation = cabeza.rotation * giroCabeza;
        Resolver(izquierdo, manoIzquierda, -1, giroManoIzq);
        Resolver(derecho, manoDerecha, 1, giroManoDer);
    }

    // IK de dos huesos
    void Resolver(Brazo b, Transform objetivo, float lado, Vector3 ajuste)
    {
        b.brazo.localRotation = b.r0; b.antebrazo.localRotation = b.r1; b.mano.localRotation = b.r2;
        Vector3 a = b.brazo.position;
        float l1 = Vector3.Distance(a, b.antebrazo.position);
        float l2 = Vector3.Distance(b.antebrazo.position, b.mano.position);
        Vector3 hacia = objetivo.position - a;
        float d = Mathf.Clamp(hacia.magnitude, 0.1f, (l1 + l2) * 0.999f);
        Vector3 dir = hacia.normalized;
        Vector3 codo = transform.TransformDirection(new Vector3(lado, -0.3f, -0.7f));
        codo = Vector3.ProjectOnPlane(codo, dir).normalized;
        float x = (l1 * l1 - l2 * l2 + d * d) / (2f * d);
        float h = Mathf.Sqrt(Mathf.Max(l1 * l1 - x * x, 0));
        Vector3 puntoCodo = a + dir * x + codo * h;
        b.brazo.rotation = Quaternion.FromToRotation(b.antebrazo.position - a, puntoCodo - a) * b.brazo.rotation;
        b.antebrazo.rotation = Quaternion.FromToRotation(b.mano.position - b.antebrazo.position,
            a + dir * d - b.antebrazo.position) * b.antebrazo.rotation;
        b.mano.rotation = objetivo.rotation * Quaternion.Euler(ajuste) * b.marco;
    }
}
