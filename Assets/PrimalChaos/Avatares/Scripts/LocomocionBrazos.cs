using UnityEngine;
using UnityEngine.XR;

// Locomoción con los brazos. Va en el objeto "Jugador" (Rigidbody + CapsuleCollider).
// Mano tocando suelo o pared: te impulsa. Botón lateral (grip) con la mano sobre cualquier superficie
// (pared, suelo o techo): te agarras hasta 15 segundos y avanzas despacio.
[RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
public class LocomocionBrazos : MonoBehaviour
{
    [Header("Referencias")]
    public Transform cabeza, manoIzquierda, manoDerecha;
    public GameObject velo;                              // cuadro negro delante de la cámara
    public ParticleSystem efectoIzquierda, efectoDerecha;
    public Transform puntoRespawn;

    [Header("Superficies")]
    public LayerMask superficies = 1;                    // capa Default. El jugador usa otra capa.
    public float radioMano = 0.09f;

    [Header("Movimiento")]
    public float impulso = 1.15f;
    public float velocidadMaxima = 7f;

    [Header("Agarre")]
    public float tiempoMaximoAgarre = 15f;
    public float tiempoRecuperacion = 1.5f;              // sin agarrar este tiempo, el contador vuelve a 0
    public float velocidadAgarrado = 0.9f;               // velocidad máxima del cuerpo mientras agarras
    public float deslizamiento = 0.25f;                  // velocidad con la que la mano se desplaza sujeta
    public float aviso = 3f;                             // avisa estos segundos antes de soltar

    [Header("Límites del mapa")]
    public Bounds limites = new Bounds(new Vector3(0, 3, 0), new Vector3(16, 12, 16));

    public float TiempoAgarrado { get; private set; }

    Rigidbody cuerpo;
    CapsuleCollider capsula;
    readonly InputDevice[] mandos = new InputDevice[2];
    readonly bool[] toca = new bool[2], agarra = new bool[2], bloqueada = new bool[2];
    readonly Vector3[] ancla = new Vector3[2];
    float sinAgarre, dentro;
    bool avisado;
    Vector3 ultimoSeguro;

    void Awake()
    {
        cuerpo = GetComponent<Rigidbody>();
        capsula = GetComponent<CapsuleCollider>();
        cuerpo.freezeRotation = true;
        cuerpo.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        cuerpo.interpolation = RigidbodyInterpolation.Interpolate;
        cuerpo.maxDepenetrationVelocity = 2f;
        cuerpo.linearDamping = 0.05f;
        ultimoSeguro = cabeza ? cabeza.position : transform.position;
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        AjustarCapsula();
        Proteger(dt);

        mandos[0] = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
        mandos[1] = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);

        Vector3 suma = Vector3.zero;
        int n = 0;
        for (int i = 0; i < 2; i++)
        {
            Transform mano = i == 0 ? manoIzquierda : manoDerecha;
            mandos[i].TryGetFeatureValue(CommonUsages.gripButton, out bool grip);
            if (!grip) bloqueada[i] = false;

            bool toque = Physics.CheckSphere(mano.position, radioMano, superficies, QueryTriggerInteraction.Ignore);
            bool cerca = Physics.CheckSphere(mano.position, radioMano * 2.5f, superficies, QueryTriggerInteraction.Ignore);
            bool quiere = grip && !bloqueada[i] && (agarra[i] ? cerca : toque);

            if (quiere && !agarra[i]) Agarrar(i, mano);
            else if (!quiere && agarra[i]) Soltar(i, mano, false);

            if (toque && !toca[i] && !agarra[i]) ancla[i] = mano.position;
            toca[i] = toque;

            if (agarra[i] || toca[i])
            {
                if (agarra[i]) ancla[i] = Vector3.MoveTowards(ancla[i], mano.position, deslizamiento * dt);
                suma += ancla[i] - mano.position;
                n++;
            }
        }

        bool agarrado = agarra[0] || agarra[1];
        cuerpo.useGravity = n == 0;
        if (n > 0)
            cuerpo.linearVelocity = Vector3.ClampMagnitude(suma / n * impulso / dt,
                agarrado ? velocidadAgarrado : velocidadMaxima);

        Temporizador(agarrado, dt);
    }

    void Temporizador(bool agarrado, float dt)
    {
        if (agarrado)
        {
            TiempoAgarrado += dt;
            sinAgarre = 0;
            if (!avisado && TiempoAgarrado >= tiempoMaximoAgarre - aviso)
            {
                avisado = true;
                Sonidos.Reproducir(Sonidos.Aviso, cabeza.position);
                Pulso(0, 0.4f, 0.2f); Pulso(1, 0.4f, 0.2f);
            }
            if (TiempoAgarrado >= tiempoMaximoAgarre)
                for (int i = 0; i < 2; i++)
                    if (agarra[i]) { Soltar(i, i == 0 ? manoIzquierda : manoDerecha, true); bloqueada[i] = true; }
        }
        else
        {
            sinAgarre += dt;
            if (sinAgarre >= tiempoRecuperacion) { TiempoAgarrado = 0; avisado = false; }
        }
    }

    void Agarrar(int i, Transform mano)
    {
        agarra[i] = true;
        ancla[i] = mano.position;
        Sonidos.Reproducir(Sonidos.Agarre, mano.position);
        Chispas(i, mano.position);
        Pulso(i, 0.6f, 0.08f);
    }

    void Soltar(int i, Transform mano, bool forzado)
    {
        agarra[i] = false;
        Sonidos.Reproducir(Sonidos.Soltar, mano.position, forzado ? 1f : 0.6f);
        if (forzado) { Chispas(i, mano.position); Pulso(i, 1f, 0.25f); }
    }

    void Chispas(int i, Vector3 pos)
    {
        var ps = i == 0 ? efectoIzquierda : efectoDerecha;
        if (!ps) return;
        ps.transform.position = pos;
        ps.Emit(18);
    }

    void Pulso(int i, float fuerza, float duracion) => mandos[i].SendHapticImpulse(0, fuerza, duracion);

    // La cápsula sigue a la cabeza para que las paredes bloqueen el cuerpo.
    void AjustarCapsula()
    {
        if (!cabeza) return;
        Vector3 l = transform.InverseTransformPoint(cabeza.position);
        float h = Mathf.Clamp(l.y + 0.1f, 0.5f, 2.2f);
        capsula.radius = 0.2f;
        capsula.height = h;
        capsula.center = new Vector3(l.x, h / 2f, l.z);
    }

    // Si metes la cabeza en una pared real: pantalla negra y te devuelve al último punto seguro.
    // Si sales de los límites del mapa: reaparece.
    void Proteger(float dt)
    {
        if (cabeza)
        {
            bool enSolido = Physics.CheckSphere(cabeza.position, 0.12f, superficies, QueryTriggerInteraction.Ignore);
            if (!enSolido) { ultimoSeguro = cabeza.position; dentro = 0; if (velo) velo.SetActive(false); }
            else
            {
                dentro += dt;
                if (velo) velo.SetActive(true);
                if (dentro > 0.2f)
                {
                    cuerpo.position += ultimoSeguro - cabeza.position;
                    cuerpo.linearVelocity = Vector3.zero;
                    dentro = 0;
                }
            }
        }
        if (!limites.Contains(cuerpo.position)) Reaparecer();
    }

    public void Reaparecer()
    {
        cuerpo.position = puntoRespawn ? puntoRespawn.position : Vector3.up * 0.1f;
        cuerpo.linearVelocity = Vector3.zero;
        for (int i = 0; i < 2; i++) { agarra[i] = false; toca[i] = false; }
        TiempoAgarrado = 0;
    }
}
