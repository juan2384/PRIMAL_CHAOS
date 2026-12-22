using UnityEngine;

// Para la zona de personalización de etapas posteriores. Conecta estos métodos a tus botones.
public class VistaPrevia : MonoBehaviour
{
    public AvatarApariencia maniqui;      // copia del avatar para el espejo
    public AvatarApariencia jugador;      // avatar local
    public float giro = 25f;

    void Start()
    {
        var voz = maniqui.GetComponentInChildren<VozGorila>();
        if (voz) voz.usarMicrofono = false;
        maniqui.Cargar();
        jugador.Cargar();
    }

    void Update() => maniqui.transform.Rotate(0, giro * Time.deltaTime, 0);

    public void Tubo(Color32 c) => maniqui.TocarTubo(c);
    public void Suave() => maniqui.PonerIntensidad(AvatarApariencia.Intensidad.Suave);
    public void Medio() => maniqui.PonerIntensidad(AvatarApariencia.Intensidad.Medio);
    public void Intenso() => maniqui.PonerIntensidad(AvatarApariencia.Intensidad.Intenso);
    public void AlternarCosmetico(string id) => maniqui.AlternarCosmetico(id);

    public void Confirmar()
    {
        maniqui.Guardar();
        jugador.DesdeJson(maniqui.AJson());
        // Aquí avisa a tu red de que la apariencia cambió.
    }
}
