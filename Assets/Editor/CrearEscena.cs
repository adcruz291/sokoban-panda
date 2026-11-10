using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.AI.Navigation;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Genera las 3 escenas (Menu, Concepto y Sokoban = clásicos), los recursos compartidos (material toon y panel de
// UI Toolkit) y las pone en Build Settings con el menú primero. Antes valida mapas y NavMesh de todos los niveles.
public static class CrearEscena
{
    const string Validos = "#. PBTDEwschK~%L,^o";
    const string Pack = "Assets/SimpleNaturePack/Prefabs/";
    static readonly string[] Rocas = { "Rock_01", "Rock_02", "Rock_03", "Rock_04", "Rock_05" };
    static readonly string[] Flora = { "Grass_01", "Grass_02", "Flowers_01", "Flowers_02", "Mushroom_01", "Mushroom_02", "Bush_01", "Bush_02", "Stump_01", "Branch_01" };

    [MenuItem("Sokoban/Crear escenas")]
    public static void Crear()
    {
        ValidarMapas();
        Recursos();

        var escena = NuevaEscena(true);
        ValidarRutas();
        var juego = new GameObject("Juego").AddComponent<JuegoSokoban>();
        (juego.rocas, juego.flora) = (Prefabs(Rocas), Prefabs(Flora));
        var clasicos = Guardar(escena, Seleccion.EscenaClasicos);

        escena = NuevaEscena(true);
        ValidarConcepto();
        var concepto = new GameObject("Juego").AddComponent<JuegoConcepto>(); // agrega Hud y UIDocument
        concepto.flora = Prefabs(Flora);
        concepto.GetComponent<UnityEngine.UIElements.UIDocument>().panelSettings = Panel();
        var nivelConcepto = Guardar(escena, Seleccion.EscenaConcepto);

        escena = NuevaEscena(false);
        var menu = new GameObject("Menu").AddComponent<Menu>();
        menu.flora = Prefabs(Flora);
        menu.GetComponent<UnityEngine.UIElements.UIDocument>().panelSettings = Panel();
        var inicio = Guardar(escena, Seleccion.EscenaMenu);

        EditorBuildSettings.scenes = new[] { inicio, nivelConcepto, clasicos }.Select(r => new EditorBuildSettingsScene(r, true)).ToArray();
        EditorSceneManager.OpenScene(inicio); // el editor queda (y reabre) en el menú, no en una escena vacía
        Debug.Log("Escenas creadas: Menu, Concepto y Sokoban");
    }

    static UnityEngine.SceneManagement.Scene NuevaEscena(bool camaraRts)
    {
        var escena = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var cam = Camera.main;
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.farClipPlane = 600f;
        if (camaraRts) cam.gameObject.AddComponent<CamaraRTS>();
        cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        var volumen = new GameObject("Posproceso").AddComponent<Volume>();
        (volumen.isGlobal, volumen.sharedProfile) = (true, Perfil());
        Ambiente();
        return escena;
    }

    static string Guardar(UnityEngine.SceneManagement.Scene escena, string nombre)
    {
        var ruta = $"Assets/Scenes/{nombre}.unity";
        EditorSceneManager.SaveScene(escena, ruta);
        return ruta;
    }

    // Material toon en Resources (lo usa Bioma en runtime) y PanelSettings con el tema por defecto de UI Toolkit.
    // Se recarga cada vez: NewScene (Single) descarga los assets sin usar y deja la referencia anterior inválida.
    static UnityEngine.UIElements.PanelSettings Panel() => AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.PanelSettings>(RutaPanel);
    const string RutaPanel = "Assets/UI/Panel.asset";

    static void Recursos()
    {
        System.IO.Directory.CreateDirectory("Assets/Resources");
        if (!AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Toon.mat"))
            AssetDatabase.CreateAsset(new Material(Shader.Find("Sokoban/ToonSuave")), "Assets/Resources/Toon.mat");
        if (!AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Grietas.mat")) // sprites de daño de Destructible
            AssetDatabase.CreateAsset(new Material(Shader.Find("Sokoban/Sprite")), "Assets/Resources/Grietas.mat");
        if (!Panel())
        {
            var panel = ScriptableObject.CreateInstance<UnityEngine.UIElements.PanelSettings>();
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.ThemeStyleSheet>("Assets/UI/Tema.tss");
            panel.scaleMode = UnityEngine.UIElements.PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1920, 1080);
            AssetDatabase.CreateAsset(panel, RutaPanel);
        }
        AssetDatabase.SaveAssets();
    }

    // Toda celda que es o puede volverse caminable debe tener NavMesh (para los compañeros RTS futuros) y el
    // terreno no debe tener huecos. La conexión entre alturas la verifican las reglas (ConceptoTests).
    static void ValidarConcepto()
    {
        var errores = new List<string>();
        foreach (var nivel in Niveles.DeIslas)
        {
            var t = new Tablero(nivel.Mapa, nivel.Altura);
            var raiz = ConstructorIslas.Terreno(t, null);
            errores.AddRange(t.TodasLasCeldas()
                .Where(c => t.Celda(c) != 'H' && (t.Caminable(c) || "to%LD".Contains(t.Celda(c))))
                .Where(c => !NavMesh.SamplePosition(ConstructorIslas.Mundo(t, c) + Vector3.up * (t.EsRampa(c, out _) ? 0.5f : 0f), out _, 0.3f, NavMesh.AllAreas))
                .Select(c => $"{nivel.Nombre}: celda {c} '{t.Celda(c)}' sin NavMesh"));
            Object.DestroyImmediate(raiz.gameObject);
        }
        if (errores.Count > 0) throw new System.Exception(string.Join("\n", errores));
        Debug.Log("NavMesh OK en los niveles de islas");
    }

    // Posprocesado cozy: bloom suave, color un poco más saturado y luminoso y viñeta ligera (sin tonemapping: apaga el pastel).
    static VolumeProfile Perfil()
    {
        const string ruta = "Assets/Settings/Cozy.asset";
        var perfil = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ruta);
        if (perfil) return perfil;
        perfil = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(perfil, ruta);
        var bloom = perfil.Add<Bloom>(true);
        (bloom.threshold.value, bloom.intensity.value, bloom.scatter.value) = (0.95f, 0.35f, 0.65f);
        var color = perfil.Add<ColorAdjustments>(true);
        (color.saturation.value, color.postExposure.value, color.contrast.value) = (15f, 0.15f, 0f); // sin filtro cálido: grisea el cielo
        var vineta = perfil.Add<Vignette>(true);
        (vineta.intensity.value, vineta.smoothness.value) = (0.18f, 0.5f);
        foreach (var componente in perfil.components) AssetDatabase.AddObjectToAsset(componente, perfil); // se guardan dentro del perfil
        AssetDatabase.SaveAssets();
        return perfil;
    }

    static GameObject[] Prefabs(string[] nombres) =>
        nombres.Select(n => AssetDatabase.LoadAssetAtPath<GameObject>(Pack + n + ".prefab")).Where(p => p).ToArray();

    // Skybox estilizado, niebla azulada para el vacío, luz cálida de tarde y ambiente de tres tonos.
    static void Ambiente()
    {
        var luz = Object.FindAnyObjectByType<Light>();
        luz.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
        luz.color = new Color(1f, 0.94f, 0.82f);
        luz.intensity = 1.25f;
        luz.shadows = LightShadows.Soft;

        const string rutaCielo = "Assets/Materiales/Cielo.mat";
        System.IO.Directory.CreateDirectory("Assets/Materiales");
        var cielo = AssetDatabase.LoadAssetAtPath<Material>(rutaCielo);
        if (!cielo)
        {
            cielo = new Material(Shader.Find("Sokoban/CieloEstilizado"));
            AssetDatabase.CreateAsset(cielo, rutaCielo);
        }
        cielo.SetVector("_DirSol", -luz.transform.forward);
        EditorUtility.SetDirty(cielo);
        AssetDatabase.SaveAssets();

        RenderSettings.skybox = cielo;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = Bioma.Niebla;
        RenderSettings.fogStartDistance = 60f;
        RenderSettings.fogEndDistance = 340f; // el valle y las cordilleras lejanas se aclaran sin desaparecer
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.74f, 0.9f);
        RenderSettings.ambientEquatorColor = new Color(0.55f, 0.62f, 0.55f);
        RenderSettings.ambientGroundColor = new Color(0.3f, 0.32f, 0.28f);
    }

    static void ValidarMapas()
    {
        for (int i = 0; i < Niveles.Mapas.Length; i++)
        {
            var todo = string.Concat(Niveles.Mapas[i]);
            int Contar(char c) => todo.Count(x => x == c);
            if (todo.Any(c => !Validos.Contains(c)) || Contar('P') != 1 || Contar('E') != 1 || Contar('K') != 1 ||
                Contar('L') < 1 || Contar('D') < 1 || Contar('T') < 1 || Contar('B') < Contar('T'))
                throw new System.Exception($"Nivel {i + 1} mal formado (revisa símbolos y que haya al menos tantos bloques como placas)");
        }
    }

    // Con obstáculos apagados (todo abierto), cada celda no-muro debe ser alcanzable desde P por el NavMesh.
    static void ValidarRutas()
    {
        var juego = new GameObject("Validacion").AddComponent<JuegoSokoban>();
        var errores = new List<string>();
        var camino = new NavMeshPath();
        try
        {
            for (int n = 0; n < Niveles.Mapas.Length; n++)
            {
                juego.Cargar(n);
                foreach (var o in juego.Raiz.GetComponentsInChildren<NavMeshObstacle>()) Object.DestroyImmediate(o);
                juego.Raiz.GetComponentInChildren<NavMeshSurface>().BuildNavMesh(); // re-hornear sin los recortes de los obstáculos
                var mapa = Niveles.Mapas[n];
                var celdas = Enumerable.Range(0, mapa.Length)
                    .SelectMany(y => Enumerable.Range(0, mapa[y].Length).Select(x => (x, y))).ToList();
                var (px, py) = celdas.First(c => mapa[c.y][c.x] == 'P');
                foreach (var (x, y) in celdas.Where(c => !"#^o ".Contains(mapa[c.y][c.x])))
                {
                    bool ok = NavMesh.SamplePosition(new Vector3(x, 0, -y), out var punto, 0.2f, NavMesh.AllAreas) &&
                              NavMesh.CalculatePath(new Vector3(px, 0, -py), punto.position, NavMesh.AllAreas, camino) &&
                              camino.status == NavMeshPathStatus.PathComplete;
                    if (!ok) errores.Add($"Nivel {n + 1}: celda ({x},{y}) '{mapa[y][x]}' inalcanzable");
                }
                Object.DestroyImmediate(juego.Raiz.gameObject);
            }
        }
        finally
        {
            Object.DestroyImmediate(juego.gameObject);
        }
        if (errores.Count > 0) throw new System.Exception(string.Join("\n", errores));
        Debug.Log("Rutas OK en todos los niveles");
    }
}
