using UnityEngine;

[CreateAssetMenu(menuName = "Primal Chaos/Cosmético")]
public class Cosmetico : ScriptableObject
{
    public string id;              // único, sin cambiarlo después
    public GameObject prefab;      // sin colliders
    public string hueso = "Head";  // Head, Chest, Hand.L, Hand.R...
    public Vector3 posicion;       // en metros, respecto al avatar
    public Vector3 rotacion;
    public float escala = 1f;
}
