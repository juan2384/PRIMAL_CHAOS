using System.Linq;
using UnityEditor;
using UnityEngine;

public static class CrearPrefabAvatar
{
    [MenuItem("Primal Chaos/Crear prefab del avatar")]
    public static void Crear()
    {
        const string ruta = "Assets/PrimalChaos/Avatares/";
        const string modeloPath = ruta + "Modelos/PrimalChaos_Gorila_v4.glb";
        AssetDatabase.ImportAsset(modeloPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(modeloPath);
        if (!modelo)
            throw new System.Exception("No se pudo importar el GLB original como GameObject. Comprueba glTFast y el log de importación: " + modeloPath);

        var raiz = new GameObject("AvatarGorila");
        try
        {
        var visual = (GameObject)PrefabUtility.InstantiatePrefab(modelo, raiz.transform);
        if (!visual)
            throw new System.Exception("Unity no pudo instanciar el modelo GLB original.");
        foreach (var anim in raiz.GetComponentsInChildren<Animation>()) anim.playAutomatically = false;
        foreach (var anim in raiz.GetComponentsInChildren<Animator>()) anim.enabled = false;

        var malla = raiz.GetComponentInChildren<SkinnedMeshRenderer>();
        if (!malla || !malla.sharedMesh || malla.bones == null || malla.bones.Length == 0)
            throw new System.Exception("El GLB se importó, pero no contiene una SkinnedMeshRenderer con malla y huesos.");
        var todos = raiz.GetComponentsInChildren<Transform>();
        Transform H(string n)
        {
            var t = todos.FirstOrDefault(x => x.name == n);
            if (!t) throw new System.Exception("El modelo original no contiene el hueso requerido: " + n);
            return t;
        }
        AvatarCuerpo.Brazo B(string l) => new AvatarCuerpo.Brazo
        {
            brazo = H("UpperArm." + l), antebrazo = H("LowerArm." + l), mano = H("Hand." + l),
            indice = H("Index1." + l), medio = H("Middle1." + l), pulgar = H("Thumb1." + l)
        };

        var cuerpo = raiz.AddComponent<AvatarCuerpo>();
        cuerpo.pecho = H("Chest"); cuerpo.huesoCabeza = H("Head");
        cuerpo.izquierdo = B("L"); cuerpo.derecho = B("R");
        var apariencia = raiz.AddComponent<AvatarApariencia>();
        apariencia.malla = malla;
        var voz = malla.gameObject.AddComponent<VozGorila>();
        voz.malla = malla;
        var red = raiz.AddComponent<AvatarRed>();
        red.cuerpo = cuerpo; red.voz = voz;

        // Nombre sobre la cabeza
        var etiqueta = new GameObject("Nombre");
        etiqueta.transform.SetParent(raiz.transform, false);
        var fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var tm = etiqueta.AddComponent<TextMesh>();
        tm.font = fuente; tm.text = "GORILA"; tm.fontSize = 64; tm.characterSize = 0.1f / 6.4f;
        tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = Color.white;
        etiqueta.GetComponent<MeshRenderer>().sharedMaterial = fuente.material;
        var nombre = raiz.AddComponent<AvatarNombre>();
        nombre.texto = tm; nombre.cabeza = cuerpo.huesoCabeza;
        malla.updateWhenOffscreen = true;

        var guardado = PrefabUtility.SaveAsPrefabAsset(raiz, ruta + "AvatarGorila.prefab");
        if (!guardado)
            throw new System.Exception("Unity no pudo guardar AvatarGorila.prefab.");
        Debug.Log("Prefab creado y validado: " + ruta + "AvatarGorila.prefab");
        }
        finally
        {
            if (raiz) Object.DestroyImmediate(raiz);
        }
    }
}
