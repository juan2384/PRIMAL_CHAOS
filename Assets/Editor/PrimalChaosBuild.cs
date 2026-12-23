using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Management;

// En Build Automation: Pre-export method name = PrimalChaosBuild.PreExport
public static class PrimalChaosBuild
{
    public static void PreExport()
    {
        Ajustes();
        ActivarOpenXR();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        string modeloPath = "Assets/PrimalChaos/Avatares/Modelos/PrimalChaos_Gorila_v4.glb";
        if (!File.Exists(modeloPath))
            throw new System.Exception("No se encontró el modelo original: " + modeloPath);
        AssetDatabase.ImportAsset(modeloPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        CrearPrefabAvatar.Crear();
        string prefabPath = "Assets/PrimalChaos/Avatares/AvatarGorila.prefab";
        if (!File.Exists(prefabPath) || !AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath))
            throw new System.Exception("No se pudo generar o cargar el prefab del gorila: " + prefabPath);
        CrearLobby();
        CrearPrueba();
        string lobbyPath = "Assets/Scenes/Lobby.unity";
        string pruebaPath = "Assets/Scenes/Prueba.unity";
        if (!File.Exists(lobbyPath) || !File.Exists(pruebaPath))
            throw new System.Exception("No se generaron las dos escenas requeridas: Lobby y Prueba.");
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(lobbyPath, true),
            new EditorBuildSettingsScene(pruebaPath, true)
        };
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
    }

    static void Ajustes()
    {
        PlayerSettings.productName = "PRIMAL CHAOS";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.primalchaos.vr");
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)32;
        PlayerSettings.colorSpace = ColorSpace.Linear;
        // Queremos un APK instalable directamente, no un Android App Bundle.
        EditorUserBuildSettings.buildAppBundle = false;
    }

    static void ActivarOpenXR()
    {
        const BuildTargetGroup android = BuildTargetGroup.Android;
        if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget ajustes))
        {
            // Reuse the existing asset if it is present but not registered in EditorBuildSettings.
            // Creating another asset at the same path would make PreExport fail.
            const string xrSettingsPath = "Assets/XR/XRGeneralSettings.asset";
            ajustes = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(xrSettingsPath);

            if (!ajustes)
            {
                if (!AssetDatabase.IsValidFolder("Assets/XR"))
                    AssetDatabase.CreateFolder("Assets", "XR");

                ajustes = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(ajustes, xrSettingsPath);
            }
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, ajustes, true);
        }
        if (!ajustes.HasManagerSettingsForBuildTarget(android))
            ajustes.CreateDefaultManagerSettingsForBuildTarget(android);
        ajustes.SettingsForBuildTarget(android).InitManagerOnStart = true;
        if (!XRPackageMetadataStore.AssignLoader(ajustes.ManagerSettingsForBuildTarget(android),
                "UnityEngine.XR.OpenXR.OpenXRLoader", android))
            throw new System.Exception("No se pudo activar OpenXR");

        FeatureHelpers.RefreshFeatures(android);
        foreach (var id in new[] { "com.unity.openxr.feature.metaquest", "com.unity.openxr.feature.input.oculustouch" })
        {
            var f = FeatureHelpers.GetFeatureWithIdForBuildTarget(android, id);
            if (!f) throw new System.Exception("Falta la función OpenXR " + id);
            f.enabled = true;
            EditorUtility.SetDirty(f);
        }
    }

    // =====================================================================
    // Utilidades de escena
    // =====================================================================
    class Rig
    {
        public Transform origen, cam, izq, der;
        public AvatarApariencia apariencia;
        public GameObject avatar;
    }

    static readonly Dictionary<string, Material> materiales = new Dictionary<string, Material>();
    static Font fuente;

    static Material Mat(Color c, bool brillo = false)
    {
        string clave = c.ToString() + brillo;
        if (materiales.TryGetValue(clave, out var m) && m) return m;
        m = new Material(Shader.Find("Standard")) { color = c };
        if (brillo) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * 1.4f); }
        materiales[clave] = m;
        return m;
    }

    static GameObject Bloque(string nombre, Vector3 pos, Vector3 escala, Color color, Transform padre = null,
        bool soloVisual = false, bool brillo = false, PrimitiveType tipo = PrimitiveType.Cube, bool estatico = true)
    {
        var g = GameObject.CreatePrimitive(tipo);
        g.name = nombre;
        if (padre) { g.transform.SetParent(padre, false); g.transform.localPosition = pos; }
        else g.transform.position = pos;
        g.transform.localScale = escala;
        g.GetComponent<Renderer>().sharedMaterial = Mat(color, brillo);
        if (soloVisual) Object.DestroyImmediate(g.GetComponent<Collider>());
        if (estatico) GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic);
        return g;
    }

    // Texto legible mirando hacia el lado -Z del objeto: el espectador mira en la dirección de "rot".
    static TextMesh Texto(string texto, Vector3 pos, Quaternion rot, float altura, Color color, Transform padre = null)
    {
        if (!fuente) fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var g = new GameObject("Texto " + texto);
        if (padre) { g.transform.SetParent(padre, false); g.transform.localPosition = pos; g.transform.localRotation = rot; }
        else g.transform.SetPositionAndRotation(pos, rot);
        var tm = g.AddComponent<TextMesh>();
        tm.text = texto; tm.font = fuente; tm.fontSize = 64; tm.characterSize = altura / 6.4f;
        tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = color;
        g.GetComponent<MeshRenderer>().sharedMaterial = fuente.material;
        return tm;
    }

    static Transform Ancla(string nombre, Vector3 pos, Transform padre)
    {
        var t = new GameObject("ANCLA_" + nombre).transform;
        t.SetParent(padre, false); t.localPosition = pos;
        return t;
    }

    static void Ambiente(Color cielo)
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.68f, 0.68f, 0.72f);
        var luz = new GameObject("Luz").AddComponent<Light>();
        luz.type = LightType.Directional; luz.shadows = LightShadows.None; luz.intensity = 0.8f;
        luz.transform.rotation = Quaternion.Euler(50, 160, 0);
        cieloColor = cielo;
    }
    static Color cieloColor;

    static Transform Mano(Transform padre, string nombre, XRNode nodo, float x)
    {
        var t = new GameObject(nombre).transform;
        t.SetParent(padre, false);
        t.localPosition = new Vector3(x, 0.8f, 0.3f);
        t.gameObject.AddComponent<SeguirDispositivo>().nodo = nodo;
        return t;
    }

    static ParticleSystem Chispas(Material mat)
    {
        var go = new GameObject("EfectoAgarre");
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true; main.playOnAwake = true;
        main.startLifetime = 0.5f; main.startSpeed = 1.5f; main.startSize = 0.05f;
        main.startColor = new Color(1f, 0.9f, 0.4f, 1f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = ps.emission; em.enabled = false;
        var forma = ps.shape; forma.shapeType = ParticleSystemShapeType.Sphere; forma.radius = 0.05f;
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
        return ps;
    }

    // Jugador: cuerpo físico, cámara, manos, locomoción y gorila oficial.
    static Rig CrearJugador(Vector3 pos, float giro, bool conEspejo)
    {
        var r = new Rig();
        var origen = new GameObject("Jugador") { layer = 2 };
        origen.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, giro, 0));
        origen.AddComponent<Rigidbody>().mass = 1f;
        origen.AddComponent<CapsuleCollider>();
        var respawn = new GameObject("PuntoRespawn").transform;
        respawn.position = pos;

        var cam = new GameObject("Camara") { tag = "MainCamera" };
        cam.transform.SetParent(origen.transform, false);
        cam.transform.localPosition = new Vector3(0, 1.2f, 0);
        var c = cam.AddComponent<Camera>();
        c.nearClipPlane = 0.05f; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = cieloColor;
        cam.AddComponent<AudioListener>();
        cam.AddComponent<SeguirDispositivo>().nodo = XRNode.CenterEye;

        var velo = GameObject.CreatePrimitive(PrimitiveType.Quad);
        velo.name = "Velo"; Object.DestroyImmediate(velo.GetComponent<Collider>());
        velo.transform.SetParent(cam.transform, false);
        velo.transform.localPosition = new Vector3(0, 0, 0.12f);
        velo.transform.localRotation = Quaternion.Euler(0, 180, 0);
        velo.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Unlit/Color")) { color = Color.black };
        velo.SetActive(false);

        var izq = Mano(origen.transform, "ManoIzq", XRNode.LeftHand, -0.3f);
        var der = Mano(origen.transform, "ManoDer", XRNode.RightHand, 0.3f);
        foreach (var (mano, nodoMano) in new[] { (izq, XRNode.LeftHand), (der, XRNode.RightHand) })
        {
            var punta = new GameObject("Punta").transform;
            punta.SetParent(mano, false);
            punta.localPosition = new Vector3(0, 0, 0.15f);
            punta.gameObject.AddComponent<PuntaDedo>().nodo = nodoMano;
        }
        var matChispas = new Material(Shader.Find("Legacy Shaders/Particles/Additive"));
        matChispas.mainTexture = AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd");

        var loco = origen.AddComponent<LocomocionBrazos>();
        loco.cabeza = cam.transform; loco.manoIzquierda = izq; loco.manoDerecha = der;
        loco.velo = velo; loco.efectoIzquierda = Chispas(matChispas); loco.efectoDerecha = Chispas(matChispas);
        loco.puntoRespawn = respawn; loco.superficies = 1 << 0;

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PrimalChaos/Avatares/AvatarGorila.prefab");
        var mio = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        var cuerpo = mio.GetComponent<AvatarCuerpo>();
        cuerpo.cabeza = cam.transform; cuerpo.manoIzquierda = izq; cuerpo.manoDerecha = der;
        var ap = mio.GetComponent<AvatarApariencia>();
        ap.esJugadorLocal = true;
        mio.GetComponent<AvatarNombre>().esLocal = true;

        if (conEspejo)
        {
            var copia = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            var espejo = new GameObject("Espejo").AddComponent<EspejoPrueba>();
            espejo.local = mio.GetComponent<AvatarRed>();
            espejo.copia = copia.GetComponent<AvatarRed>();
        }
        r.origen = origen.transform; r.cam = cam.transform; r.izq = izq; r.der = der;
        r.apariencia = ap; r.avatar = mio;
        return r;
    }

    static void BotonDeEscena(string texto, string escena, Vector3 pos, Rig r)
    {
        var g = Bloque("Boton " + texto, pos, new Vector3(0.9f, 0.4f, 0.12f), new Color(0.2f, 0.55f, 0.85f), null, false, true);
        g.layer = 2; g.GetComponent<Collider>().isTrigger = true;
        var b = g.AddComponent<BotonEscena>();
        b.escena = escena; b.manos = new[] { r.izq, r.der };
        Texto(texto, pos + new Vector3(0, 0.45f, 0), Quaternion.identity, 0.16f, new Color(0.15f, 0.15f, 0.2f));
    }

    static void GuardarEscena(Scene escena, string nombre)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
        string ruta = "Assets/Scenes/" + nombre + ".unity";
        if (!EditorSceneManager.SaveScene(escena, ruta))
            throw new System.Exception("No se pudo guardar la escena: " + ruta);
    }

    // =====================================================================
    // Sala de pruebas (Etapa 1)
    // =====================================================================
    static void CrearPrueba()
    {
        materiales.Clear();
        var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Ambiente(new Color(0.55f, 0.75f, 0.95f));

        var gris = new Color(0.55f, 0.58f, 0.62f);
        Bloque("Suelo", new Vector3(0, -1f, 0), new Vector3(16, 2, 16), new Color(0.35f, 0.5f, 0.38f));
        Bloque("Pared Norte", new Vector3(0, 3, 7.5f), new Vector3(16, 6, 1), gris);
        Bloque("Pared Sur", new Vector3(0, 3, -7.5f), new Vector3(16, 6, 1), gris);
        Bloque("Pared Este", new Vector3(7.5f, 3, 0), new Vector3(1, 6, 16), gris);
        Bloque("Pared Oeste", new Vector3(-7.5f, 3, 0), new Vector3(1, 6, 16), gris);
        Bloque("Techo", new Vector3(0, 4.5f, 0), new Vector3(16, 1, 16), new Color(0.75f, 0.75f, 0.8f));
        Bloque("Caja baja", new Vector3(-3, 0.25f, 0), new Vector3(1.2f, 0.5f, 1.2f), new Color(0.9f, 0.6f, 0.2f));
        Bloque("Caja media", new Vector3(-4.2f, 0.6f, 1.5f), new Vector3(1.2f, 1.2f, 1.2f), new Color(0.9f, 0.5f, 0.2f));
        Bloque("Pared para trepar", new Vector3(5, 2, -3), new Vector3(0.4f, 4, 4), new Color(0.3f, 0.5f, 0.9f));

        var r = CrearJugador(new Vector3(0, 0.05f, -4.5f), 0, true);
        r.origen.GetComponent<LocomocionBrazos>().limites = new Bounds(new Vector3(0, 3, 0), new Vector3(18, 12, 18));

        var manos = new[] { r.izq, r.der };
        var tubos = new (string n, Color32 c)[]
        {
            ("Verde", new Color32(30, 200, 60, 255)), ("Rojo", new Color32(230, 40, 40, 255)),
            ("Amarillo", new Color32(250, 215, 40, 255)), ("Azul", new Color32(40, 100, 235, 255)),
            ("Negro", new Color32(25, 25, 30, 255)), ("Morado", new Color32(140, 60, 200, 255)),
            ("Blanco", new Color32(245, 245, 245, 255))
        };
        for (int i = 0; i < tubos.Length; i++)
        {
            var t = Bloque("Tubo " + tubos[i].n, new Vector3(-4.5f + i * 1.5f, 0.8f, 6.5f),
                new Vector3(0.25f, 0.8f, 0.25f), tubos[i].c, null, false, true, PrimitiveType.Cylinder);
            t.layer = 2; t.GetComponent<Collider>().isTrigger = true;
            var b = t.AddComponent<BotonColor>();
            b.accion = AccionColor.Tubo; b.color = tubos[i].c; b.objetivo = r.apariencia; b.manos = manos;
        }
        (string n, AccionColor a, float x)[] botones =
        {
            ("Suave", AccionColor.Suave, -2.2f), ("Medio", AccionColor.Medio, -0.7f),
            ("Intenso", AccionColor.Intenso, 0.8f), ("Reiniciar", AccionColor.Reiniciar, 2.3f)
        };
        foreach (var bt in botones)
        {
            var g = Bloque("Boton " + bt.n, new Vector3(bt.x, 1.2f, 5.2f), new Vector3(0.4f, 0.4f, 0.15f),
                new Color(0.85f, 0.85f, 0.85f), null, false, true);
            g.layer = 2; g.GetComponent<Collider>().isTrigger = true;
            var b = g.AddComponent<BotonColor>();
            b.accion = bt.a; b.objetivo = r.apariencia; b.manos = manos;
        }
        BotonDeEscena("VOLVER AL LOBBY", "Lobby", new Vector3(-5.5f, 1.3f, -6.5f), r);
        GuardarEscena(escena, "Prueba");
    }

    // =====================================================================
    // Computadora principal (mesa, monitor, teclado físico, 3 botones, silla)
    // =====================================================================
    static GameObject Mueble(GameObject g)
    {
        g.layer = 2;      // las manos no lo empujan ni lo agarran (se puede teclear quieto); el cuerpo sí choca
        return g;
    }

    static void Tecla(Transform pc, ComputadoraLobby logica, string id, string rotulo, Vector3 pos, float ancho, Color color)
    {
        var raizTecla = new GameObject("Tecla " + id).transform;
        raizTecla.SetParent(pc, false);
        raizTecla.localPosition = pos;
        var cuerpo = Bloque("Cuerpo", new Vector3(0, 0.0175f, 0), new Vector3(ancho, 0.035f, 0.075f), color,
            raizTecla, false, false, PrimitiveType.Cube, false);
        cuerpo.layer = 2; cuerpo.GetComponent<Collider>().isTrigger = true;
        Texto(rotulo, new Vector3(0, 0.038f, 0), Quaternion.Euler(90, 0, 0), 0.04f, Tinta, raizTecla);
        var b = cuerpo.AddComponent<BotonFisico>();
        b.id = id; b.destino = logica; b.mover = raizTecla;
    }

    static void BotonOpcion(Transform pc, ComputadoraLobby logica, string id, string linea1, string linea2, float x, Color color)
    {
        var raizB = new GameObject("Boton " + id).transform;
        raizB.SetParent(pc, false);
        raizB.localPosition = new Vector3(x, 0.9f, 0.38f);
        var cuerpo = Bloque("Cuerpo", new Vector3(0, 0.02f, 0), new Vector3(0.15f, 0.02f, 0.15f), color, raizB,
            false, true, PrimitiveType.Cylinder, false);
        cuerpo.layer = 2; cuerpo.GetComponent<Collider>().isTrigger = true;
        Texto(linea1 + "\n" + linea2, new Vector3(0, 0.003f, 0.2f), Quaternion.Euler(90, 0, 0), 0.05f, Tinta, raizB);
        var b = cuerpo.AddComponent<BotonFisico>();
        b.id = id; b.destino = logica; b.mover = raizB; b.alcance = 0.04f; b.recorrido = 0.015f;
    }

    static void CrearComputadora(Transform raiz)
    {
        var pc = Ancla("Computadora", new Vector3(0, 0, 3f), raiz);
        var logica = pc.gameObject.AddComponent<ComputadoraLobby>();

        Mueble(Bloque("Mesa", new Vector3(0, 0.45f, 0.6f), new Vector3(3.4f, 0.9f, 1.0f), Madera, pc));
        Mueble(Bloque("Monitor marco", new Vector3(0, 1.5f, 0.95f), new Vector3(2.1f, 1.2f, 0.1f), Tinta, pc));
        Mueble(Bloque("Monitor soporte", new Vector3(0, 1.0f, 0.95f), new Vector3(0.3f, 0.2f, 0.15f), Tinta, pc));
        Bloque("Pantalla", new Vector3(0, 1.5f, 0.88f), new Vector3(1.95f, 1.05f, 0.02f), new Color(0.04f, 0.09f, 0.18f), pc, true, true);
        Bloque("Teclado base", new Vector3(0, 0.91f, 0.42f), new Vector3(1.05f, 0.02f, 0.6f), Tinta, pc, true);

        // Textos de la pantalla
        var t = Texto("PRIMAL CHAOS", new Vector3(0, 1.9f, 0.86f), Quaternion.identity, 0.12f, new Color(0.55f, 0.9f, 1f), pc);
        var c = Texto("", new Vector3(-0.92f, 1.78f, 0.86f), Quaternion.identity, 0.055f, Color.white, pc);
        c.anchor = TextAnchor.UpperLeft; c.alignment = TextAlignment.Left;
        var p = Texto("", new Vector3(-0.92f, 1.06f, 0.86f), Quaternion.identity, 0.045f, new Color(0.7f, 0.82f, 0.95f), pc);
        p.anchor = TextAnchor.LowerLeft; p.alignment = TextAlignment.Left;
        logica.titulo = t; logica.cuerpo = c; logica.pie = p;
        Texto("COMPUTADORA", new Vector3(0, 2.4f, 0.95f), Quaternion.identity, 0.3f, Acento, pc);

        // Teclado físico: números, letras y fila inferior
        var gris = new Color(0.86f, 0.86f, 0.88f);
        string[] filas = { "1234567890", "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM" };
        float[] zs = { 0.60f, 0.505f, 0.41f, 0.315f };
        for (int f = 0; f < filas.Length; f++)
            for (int i = 0; i < filas[f].Length; i++)
                Tecla(pc, logica, filas[f][i].ToString(), filas[f][i].ToString(),
                    new Vector3((i - (filas[f].Length - 1) / 2f) * 0.095f, 0.92f, zs[f]), 0.075f, gris);
        Tecla(pc, logica, "ESC", "ESC", new Vector3(-0.36f, 0.92f, 0.22f), 0.22f, new Color(0.7f, 0.7f, 0.74f));
        Tecla(pc, logica, "BORRAR", "BORRAR", new Vector3(-0.12f, 0.92f, 0.22f), 0.22f, new Color(0.9f, 0.7f, 0.6f));
        Tecla(pc, logica, "CREAR", "CREAR", new Vector3(0.12f, 0.92f, 0.22f), 0.22f, new Color(0.65f, 0.8f, 0.95f));
        Tecla(pc, logica, "ENTRAR", "ENTRAR", new Vector3(0.36f, 0.92f, 0.22f), 0.22f, new Color(0.6f, 0.85f, 0.6f));

        // Tres botones independientes al lado del teclado
        BotonOpcion(pc, logica, "OPT1", "OPTION 1", "CODE", 0.85f, new Color(0.25f, 0.8f, 0.4f));
        BotonOpcion(pc, logica, "OPT2", "OPTION 2", "MODES", 1.15f, new Color(0.25f, 0.5f, 0.9f));
        BotonOpcion(pc, logica, "OPT3", "OPTION 3", "NAME", 1.45f, new Color(0.95f, 0.75f, 0.2f));

        // Silla (a un lado, para no tapar el sitio donde te colocas)
        var silla = new GameObject("Silla").transform;
        silla.SetParent(pc, false);
        silla.localPosition = new Vector3(1.5f, 0, -0.6f);
        Bloque("Asiento", new Vector3(0, 0.45f, 0), new Vector3(0.6f, 0.08f, 0.6f), Acento, silla);
        Bloque("Respaldo", new Vector3(0, 0.82f, -0.28f), new Vector3(0.6f, 0.7f, 0.08f), Acento, silla);
        Bloque("Pie", new Vector3(0, 0.22f, 0), new Vector3(0.1f, 0.44f, 0.1f), Tinta, silla);
        Bloque("Base", new Vector3(0, 0.03f, 0), new Vector3(0.55f, 0.06f, 0.55f), Tinta, silla);
        PuntoLuz("Luz computadora", new Vector3(0, H - 0.03f, 3.5f), raiz);
    }

    // =====================================================================
    // Lobby principal (Etapa 2)
    // Plaza octogonal central + tres alas (norte: tienda, este: información, oeste: zona social).
    // Todo es provisional y de formas simples; cada zona tiene un objeto ANCLA_* para las etapas siguientes.
    // =====================================================================
    const float A = 12f;       // distancia del centro a cada lado de la plaza
    const float H = 6f;        // altura de las paredes de la plaza
    const float G = 0.4f;      // grosor de las paredes

    static readonly Color Suelo = new Color(0.82f, 0.76f, 0.66f);
    static readonly Color Pared = new Color(0.94f, 0.91f, 0.85f);
    static readonly Color Techo = new Color(0.97f, 0.97f, 0.98f);
    static readonly Color Madera = new Color(0.55f, 0.38f, 0.24f);
    static readonly Color Acento = new Color(0.25f, 0.5f, 0.8f);
    static readonly Color Tinta = new Color(0.15f, 0.17f, 0.22f);

    static Vector3 Vertice(float grados)
    {
        float R = A / Mathf.Cos(22.5f * Mathf.Deg2Rad), a = grados * Mathf.Deg2Rad;
        return new Vector3(Mathf.Sin(a) * R, 0, Mathf.Cos(a) * R);
    }

    static GameObject PuntoLuz(string n, Vector3 pos, Transform padre) =>
        Bloque(n, pos, new Vector3(1.6f, 0.06f, 1.6f), new Color(1f, 0.97f, 0.88f), padre, true, true);

    static void LadoCerrado(float centro, Transform raiz)
    {
        Vector3 a = Vertice(centro - 22.5f), b = Vertice(centro + 22.5f);
        Vector3 d = (b - a).normalized;
        a -= d * 0.2f; b += d * 0.2f;
        var g = Bloque("Pared " + centro, (a + b) / 2 + Vector3.up * H / 2, new Vector3(G, H, (b - a).magnitude), Pared, raiz);
        g.transform.rotation = Quaternion.LookRotation(d);
    }

    static Transform Ala(Transform raiz, string nombre, float angulo, float prof, Color piso, string cartel)
    {
        var ala = new GameObject("Ala " + nombre).transform;
        ala.SetParent(raiz, false);
        ala.localRotation = Quaternion.Euler(0, angulo, 0);
        float z0 = A, z1 = A + 8f, z2 = z1 + prof, ancho = 16f;

        // Puerta en la pared de la plaza (4,5 m de ancho, 3,6 m de alto) con cartel
        Bloque("Pared puerta izq", new Vector3(-3.71f, H / 2, z0), new Vector3(2.92f, H, G), Pared, ala);
        Bloque("Pared puerta der", new Vector3(3.71f, H / 2, z0), new Vector3(2.92f, H, G), Pared, ala);
        Bloque("Dintel", new Vector3(0, 4.8f, z0), new Vector3(4.5f, 2.4f, G), Pared, ala);
        Texto(cartel, new Vector3(0, 4.8f, z0 - 0.25f), Quaternion.identity, 0.7f, Tinta, ala);

        // Pasillo
        Bloque("Suelo pasillo", new Vector3(0, -0.5f, (z0 + z1) / 2), new Vector3(6f, 1, 8.4f), piso, ala);
        Bloque("Pared pasillo izq", new Vector3(-2.45f, 2.3f, (z0 + z1) / 2), new Vector3(G, 4.6f, 8f), Pared, ala);
        Bloque("Pared pasillo der", new Vector3(2.45f, 2.3f, (z0 + z1) / 2), new Vector3(G, 4.6f, 8f), Pared, ala);
        Bloque("Techo pasillo", new Vector3(0, 4.8f, (z0 + z1) / 2), new Vector3(5.4f, 0.4f, 8f), Techo, ala);
        PuntoLuz("Luz pasillo 1", new Vector3(0, 4.57f, z0 + 2.7f), ala);
        PuntoLuz("Luz pasillo 2", new Vector3(0, 4.57f, z0 + 5.4f), ala);

        // Sala
        float zc = (z1 + z2) / 2;
        Bloque("Suelo sala", new Vector3(0, -0.5f, zc), new Vector3(ancho + 0.8f, 1, prof + 0.4f), piso, ala);
        Bloque("Techo sala", new Vector3(0, H + 0.2f, zc), new Vector3(ancho + 0.8f, 0.4f, prof + 0.8f), Techo, ala);
        Bloque("Pared sala frente izq", new Vector3(-5.225f, H / 2, z1), new Vector3(5.95f, H, G), Pared, ala);
        Bloque("Pared sala frente der", new Vector3(5.225f, H / 2, z1), new Vector3(5.95f, H, G), Pared, ala);
        Bloque("Dintel sala", new Vector3(0, 5.5f, z1), new Vector3(4.5f, 1f, G), Pared, ala);
        Bloque("Pared sala izq", new Vector3(-ancho / 2 - 0.2f, H / 2, zc), new Vector3(G, H, prof + 0.4f), Pared, ala);
        Bloque("Pared sala der", new Vector3(ancho / 2 + 0.2f, H / 2, zc), new Vector3(G, H, prof + 0.4f), Pared, ala);
        Bloque("Pared sala fondo", new Vector3(0, H / 2, z2 + 0.2f), new Vector3(ancho + 0.8f, H, G), Pared, ala);
        for (int i = 0; i < 2; i++)
            for (int j = 0; j < 2; j++)
                PuntoLuz("Luz sala", new Vector3(-4f + i * 8f, H - 0.03f, z1 + prof * (0.3f + 0.4f * j)), ala);
        return ala;
    }

    static void CrearLobby()
    {
        materiales.Clear();
        var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Ambiente(new Color(0.75f, 0.88f, 1f));
        var raiz = new GameObject("Lobby").transform;

        // --- Plaza central ---
        Bloque("Suelo plaza", new Vector3(0, -0.5f, 0), new Vector3(2 * A + 0.8f, 1, 2 * A + 0.8f), Suelo, raiz);
        Bloque("Techo plaza", new Vector3(0, H + 0.2f, 0), new Vector3(2 * A + 0.8f, 0.4f, 2 * A + 0.8f), Techo, raiz);
        foreach (float c in new[] { 45f, 135f, 180f, 225f, 315f }) LadoCerrado(c, raiz);
        Bloque("Alfombra central", new Vector3(0, 0.012f, 0), new Vector3(15f, 0.006f, 15f), Acento, raiz, true, false, PrimitiveType.Cylinder);
        Bloque("Alfombra interior", new Vector3(0, 0.02f, 0), new Vector3(13f, 0.006f, 13f), new Color(0.92f, 0.9f, 0.82f), raiz, true, false, PrimitiveType.Cylinder);

        // Bancos para reunirse (anillo entre las puertas y las paredes)
        for (int k = 0; k < 8; k++)
        {
            float a = (22.5f + 45f * k) * Mathf.Deg2Rad;
            var banco = Bloque("Banco " + k, new Vector3(Mathf.Sin(a) * 8.5f, 0.225f, Mathf.Cos(a) * 8.5f),
                new Vector3(2.6f, 0.45f, 0.8f), Madera, raiz);
            banco.transform.rotation = Quaternion.LookRotation(new Vector3(Mathf.Cos(a), 0, -Mathf.Sin(a)));
        }
        PuntoLuz("Luz plaza centro", new Vector3(0, H - 0.03f, 0), raiz);
        for (int k = 0; k < 8; k++)
        {
            float a = 45f * k * Mathf.Deg2Rad;
            PuntoLuz("Luz plaza " + k, new Vector3(Mathf.Sin(a) * 7f, H - 0.03f, Mathf.Cos(a) * 7f), raiz);
        }

        // --- Computadora principal (Etapa 3) ---
        CrearComputadora(raiz);

        // --- Tablero PLAYERS (marcador provisional; se construye en la etapa 5) ---
        Vector3 fuera = new Vector3(Mathf.Sin(45f * Mathf.Deg2Rad), 0, Mathf.Cos(45f * Mathf.Deg2Rad));
        var pl = Ancla("TableroPlayers", fuera * (A - 0.25f) + Vector3.up * 2.6f, raiz);
        pl.rotation = Quaternion.LookRotation(fuera);
        Bloque("Tablero PLAYERS", Vector3.zero, new Vector3(5f, 3f, 0.1f), Tinta, pl, true);
        Texto("PLAYERS", new Vector3(0, 0, -0.09f), Quaternion.identity, 0.6f, Color.white, pl);

        // --- Alas ---
        var tienda = Ala(raiz, "Tienda", 0f, 14f, new Color(0.72f, 0.82f, 0.9f), "TIENDA");
        Ancla("Tienda", new Vector3(0, 0, A + 8f + 7f), tienda);
        Texto("TIENDA", new Vector3(0, 3.2f, A + 8f + 14f - 0.15f), Quaternion.identity, 0.9f, Tinta, tienda);

        var info = Ala(raiz, "Informacion", 90f, 12f, new Color(0.86f, 0.84f, 0.74f), "INFORMACIÓN");
        float zi = A + 8f + 6f;
        Ancla("Addons", new Vector3(-7.7f, 1.8f, zi), info);
        Ancla("Reportes", new Vector3(7.7f, 1.8f, zi), info);
        Bloque("Panel ADDONS", new Vector3(-7.75f, 2.6f, zi), new Vector3(0.1f, 3f, 6f), Tinta, info, true);
        Texto("ADDONS", new Vector3(-7.68f, 3.6f, zi), Quaternion.LookRotation(Vector3.left), 0.6f, Color.white, info);
        Bloque("Panel REPORT", new Vector3(7.75f, 2.6f, zi), new Vector3(0.1f, 3f, 6f), Tinta, info, true);
        Texto("REPORT", new Vector3(7.68f, 3.6f, zi), Quaternion.LookRotation(Vector3.right), 0.6f, Color.white, info);

        var social = Ala(raiz, "Zona social", 270f, 14f, new Color(0.84f, 0.78f, 0.7f), "ZONA SOCIAL");
        float zs = A + 8f + 7f;
        for (int i = 0; i < 4; i++)
        {
            float x = -4.5f + i * 3f, z = zs + (i % 2 == 0 ? -2.5f : 2.5f);
            Bloque("Mesa " + i, new Vector3(x, 0.38f, z), new Vector3(1.4f, 0.76f, 1.4f), Madera, social, false, false, PrimitiveType.Cylinder);
            Bloque("Banqueta " + i + "a", new Vector3(x - 1.2f, 0.22f, z), new Vector3(0.6f, 0.44f, 0.6f), Acento, social, false, false, PrimitiveType.Cylinder);
            Bloque("Banqueta " + i + "b", new Vector3(x + 1.2f, 0.22f, z), new Vector3(0.6f, 0.44f, 0.6f), Acento, social, false, false, PrimitiveType.Cylinder);
        }
        Bloque("Sofa fondo", new Vector3(0, 0.3f, A + 8f + 13.2f), new Vector3(8f, 0.6f, 1.2f), Acento, social);
        Bloque("Respaldo sofa", new Vector3(0, 0.9f, A + 8f + 13.7f), new Vector3(8f, 0.9f, 0.3f), Acento, social);

        // --- Jugador, límites y botón de pruebas ---
        var r = CrearJugador(new Vector3(0, 0.05f, -6f), 0, false);
        var limites = new Bounds(Vector3.zero, Vector3.zero);
        bool primero = true;
        foreach (var rend in raiz.GetComponentsInChildren<Renderer>())
        {
            if (primero) { limites = rend.bounds; primero = false; } else limites.Encapsulate(rend.bounds);
        }
        limites.Expand(new Vector3(6, 14, 6));
        r.origen.GetComponent<LocomocionBrazos>().limites = limites;
        BotonDeEscena("SALA DE PRUEBAS", "Prueba", new Vector3(5.5f, 1.3f, -8f), r);
        GuardarEscena(escena, "Lobby");
    }
}
