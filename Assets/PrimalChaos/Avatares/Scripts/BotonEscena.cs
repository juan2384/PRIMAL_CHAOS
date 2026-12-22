using UnityEngine;
using UnityEngine.SceneManagement;

// Botón físico provisional para cambiar de escena (por ejemplo, del lobby a la sala de pruebas).
public class BotonEscena : MonoBehaviour
{
    public string escena;
    public Transform[] manos;
    public float alcance = 0.1f;

    Collider col;
    bool[] antes;
    bool cargando;

    void Awake() { col = GetComponent<Collider>(); antes = new bool[manos.Length]; }

    void Update()
    {
        for (int i = 0; i < manos.Length; i++)
        {
            if (!manos[i]) continue;
            Vector3 p = manos[i].position;
            bool cerca = Vector3.Distance(col.ClosestPoint(p), p) < alcance;
            if (cerca && !antes[i] && !cargando) { cargando = true; SceneManager.LoadScene(escena); }
            antes[i] = cerca;
        }
    }
}
