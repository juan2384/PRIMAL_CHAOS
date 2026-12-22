using UnityEngine;

// ---------- Nombre sobre el gorila ----------
public class AvatarNombre : MonoBehaviour
{
    public TextMesh texto;
    public Transform cabeza;
    public bool esLocal;
    public float altura = 0.38f;

    void Start()
    {
        if (esLocal)
        {
            texto.gameObject.SetActive(false);      // no ves tu propio nombre
            PerfilLocal.NombreCambiado += PonerNombre;
            PonerNombre(PerfilLocal.Nombre);
        }
    }

    void OnDestroy() => PerfilLocal.NombreCambiado -= PonerNombre;

    public void PonerNombre(string n)
    {
        if (texto && texto.text != n) texto.text = n;
    }

    void LateUpdate()
    {
        if (!texto || !cabeza) return;
        texto.transform.position = cabeza.position + Vector3.up * altura;
        var cam = Camera.main;
        if (cam) texto.transform.rotation = Quaternion.LookRotation(texto.transform.position - cam.transform.position);
    }
}
