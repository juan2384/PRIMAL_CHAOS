using UnityEngine;

// Segundo gorila que se comporta como un espejo: copia tu pose y tu color. Solo para la sala de prueba.
public class EspejoPrueba : MonoBehaviour
{
    public AvatarRed local, copia;
    public float planoZ = -1.5f;     // plano del espejo
    string ultimoJson;
    AvatarApariencia apLocal, apCopia;
    AvatarNombre nombreCopia;

    void Awake()
    {
        copia.HacerRemoto();
        apLocal = local.GetComponent<AvatarApariencia>();
        apCopia = copia.GetComponent<AvatarApariencia>();
        nombreCopia = copia.GetComponent<AvatarNombre>();
    }

    Vector3 Reflejar(Vector3 p) => new Vector3(p.x, p.y, 2f * planoZ - p.z);
    Quaternion Reflejar(Quaternion q) =>
        Quaternion.LookRotation(Reflejar2(q * Vector3.forward), Reflejar2(q * Vector3.up));
    Vector3 Reflejar2(Vector3 d) => new Vector3(d.x, d.y, -d.z);

    void LateUpdate()
    {
        var p = local.Capturar();
        var q = new PoseAvatar
        {
            cabezaPos = Reflejar(p.cabezaPos), cabezaRot = Reflejar(p.cabezaRot),
            izqPos = Reflejar(p.derPos), izqRot = Reflejar(p.derRot),   // el espejo invierte izquierda y derecha
            derPos = Reflejar(p.izqPos), derRot = Reflejar(p.izqRot),
            voz = p.voz
        };
        copia.Recibir(q);
        if (nombreCopia) nombreCopia.PonerNombre(PerfilLocal.Nombre);
        string json = apLocal.AJson();
        if (json != ultimoJson) { apCopia.DesdeJson(json); ultimoJson = json; }
    }
}
