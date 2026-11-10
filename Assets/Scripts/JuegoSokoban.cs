using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

// Reglas del juego: control RTS por clics, lógica Sokoban en cuadrícula, recolección, crafteo y uso de objetos.
// La construcción del nivel, las cinemáticas y la interfaz están en los otros archivos parciales.
public partial class JuegoSokoban : MonoBehaviour
{
    const string Caminable = ".PBTEwschK,";
    static readonly Dictionary<char, Objeto> Recolectables = new()
        { ['w'] = Objeto.Madera, ['s'] = Objeto.Piedra, ['c'] = Objeto.Cuerda, ['h'] = Objeto.Hierro, ['K'] = Objeto.Llave };
    static readonly Vector2Int[] Dirs = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

    [Tooltip("Rocas del SimpleNaturePack (las asigna CrearEscena)")] public GameObject[] rocas;
    [Tooltip("Flora del SimpleNaturePack (las asigna CrearEscena)")] public GameObject[] flora;

    int nivel, empujes;
    char[][] celdas;
    Transform raiz;
    Panda panda;
    NavMeshAgent agente;
    CamaraRTS camara;
    Inventario inventario;
    readonly Dictionary<Vector2Int, Transform> bloques = new();
    readonly Dictionary<Vector2Int, Renderer> placas = new();
    readonly Dictionary<Vector2Int, GameObject> barreras = new(); // ~ (una por celda) % L
    readonly Dictionary<Vector2Int, GameObject> recogibles = new();
    readonly List<GameObject> puertas = new();
    Vector2Int salida, destinoAccion;
    Action accion;
    bool puertaAbierta, empujando, cinematica, completado, reiniciar;
    string aviso;
    float avisoHasta;

    public Transform Raiz => raiz;

    void Start() => Cargar(Seleccion.NivelClasico);

    public void Cargar(int n)
    {
        if (raiz)
        {
            raiz.gameObject.SetActive(false); // quita el NavMesh viejo ya, antes de hornear el nuevo
            Destroy(raiz.gameObject);
        }
        StopAllCoroutines();
        nivel = n;
        celdas = Niveles.Mapas[n].Select(f => f.ToCharArray()).ToArray();
        inventario = new Inventario();
        empujes = 0;
        puertaAbierta = empujando = cinematica = completado = reiniciar = menuAbierto = false;
        accion = null;
        avisoHasta = 0;
        bloques.Clear();
        placas.Clear();
        barreras.Clear();
        recogibles.Clear();
        puertas.Clear();

        var inicio = Construir(n);

        panda = Panda.Crear(raiz, AMundo(inicio), true, Progreso.Personaje);
        agente = panda.GetComponent<NavMeshAgent>();
        RevisarPlacas();

        int ancho = celdas.Max(f => f.Length);
        camara = Camera.main ? Camera.main.GetComponent<CamaraRTS>() : null;
        if (camara)
            camara.Configurar(panda.transform, new Vector3((ancho - 1) * 0.5f, 0, -(celdas.Length - 1) * 0.5f),
                Mathf.Max(ancho, celdas.Length));
    }

    void Update()
    {
        var mouse = Mouse.current;
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(Seleccion.EscenaMenu);
            return;
        }
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            Cargar(nivel);
            return;
        }
        ActualizarMenu();
        if (completado)
        {
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && !SobreInterfaz(mouse.position.ReadValue()))
                Cargar((nivel + 1) % Niveles.Mapas.Length);
            return;
        }
        if (empujando || cinematica) return;

        if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame) &&
            !SobreInterfaz(mouse.position.ReadValue()) &&
            Physics.Raycast(Camera.main.ScreenPointToRay(mouse.position.ReadValue()), out var golpe, 500f, ~(1 << 2)))
            Clic(ACelda(golpe.collider.transform.position));

        if (accion != null && !agente.pathPending)
        {
            if (agente.pathStatus != NavMeshPathStatus.PathComplete) accion = null;
            else if (Plano(panda.transform.position - AMundo(destinoAccion)).sqrMagnitude < 0.01f)
            {
                var a = accion;
                accion = null;
                a();
            }
        }

        Recoger();
        if (Plano(panda.transform.position - AMundo(salida)).sqrMagnitude < 0.09f)
        {
            completado = true;
            agente.ResetPath();
        }
    }

    void Clic(Vector2Int c)
    {
        accion = null;
        menuAbierto = false;
        char ch = Celda(c);
        if (bloques.ContainsKey(c)) IntentarEmpuje(c);
        else if (ch == '~')
        {
            var abismo = Abismo(c);
            IntentarUsar(abismo, abismo.Count >= Inventario.LargoAbismoColgante ? Objeto.PuenteColgante : Objeto.Puente);
        }
        else if (ch == '%') IntentarUsar(new List<Vector2Int> { c }, Objeto.Pico);
        else if (ch == 'L') IntentarUsar(new List<Vector2Int> { c }, Objeto.Llave);
        else if (ch == 'D' && !puertaAbierta) Avisar("Cubre todas las placas rojas para abrir la puerta");
        else if (Transitable(c)) agente.SetDestination(AMundo(c));
    }

    void Programar(Vector2Int destino, Action a)
    {
        destinoAccion = destino;
        accion = a;
        agente.SetDestination(AMundo(destino));
    }

    // Elige la dirección de empuje que mejor se alinea con la posición del panda y lo manda al lado opuesto del bloque.
    void IntentarEmpuje(Vector2Int b)
    {
        var delta = b - ACelda(panda.transform.position);
        foreach (var d in Dirs.Where(d => Punto(d, delta) > 0).OrderByDescending(d => Punto(d, delta)))
        {
            if (!Transitable(b - d) || !LibreParaBloque(b + d)) continue;
            Programar(b - d, () => StartCoroutine(Empujar(b, d)));
            return;
        }
    }

    // Empuja una celda; mientras el botón siga presionado, sigue empujando en la misma dirección.
    IEnumerator Empujar(Vector2Int b, Vector2Int d)
    {
        empujando = true;
        agente.enabled = false;
        panda.Empujando = true;
        var paso = AMundo(d) - AMundo(Vector2Int.zero);
        panda.transform.rotation = Quaternion.LookRotation(paso);
        while (true)
        {
            var bloque = bloques[b];
            bloques.Remove(b);
            bloques[b + d] = bloque;
            Vector3 p0 = panda.transform.position, b0 = bloque.position;
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.35f)
            {
                panda.transform.position = Vector3.Lerp(p0, AMundo(b), t);
                bloque.position = b0 + paso * t;
                yield return null;
            }
            bloque.position = b0 + paso;
            panda.transform.position = AMundo(b);
            empujes++;
            b += d;

            if (Celda(b) == '~') // abismo sin puente: el bloque cae al vacío
            {
                bloques.Remove(b);
                for (float t = 0; t < 1.2f; t += Time.deltaTime)
                {
                    bloque.position += Vector3.down * (Time.deltaTime * 12f * t);
                    yield return null;
                }
                Destroy(bloque.gameObject);
                if (bloques.Count < placas.Count) reiniciar = true;
                else Avisar("Un bloque cayó al abismo");
                RevisarPlacas();
                break;
            }
            RevisarPlacas();
            if (!BotonSostenido() || placas.ContainsKey(b) || !LibreParaBloque(b + d)) break;
        }
        yield return null; // deja que el NavMesh actualice el hueco del bloque antes de reactivar al agente

        agente.enabled = true;
        agente.Warp(panda.transform.position);
        panda.Empujando = false;
        empujando = false;
    }

    void IntentarUsar(List<Vector2Int> objetivo, Objeto objeto)
    {
        if (inventario.Cantidad(objeto) == 0)
        {
            Avisar(objeto switch
            {
                Objeto.Llave => "Necesitas la llave",
                Objeto.PuenteColgante => "Este abismo es largo: necesitas un Puente colgante",
                _ => $"Necesitas un {Inventario.Nombre(objeto)} (clic en el inventario para craftear)",
            });
            return;
        }
        if (VecinoMasCercano(objetivo) is Vector2Int v) Programar(v, () => Usar(objetivo, objeto));
        else Avisar("No puedes llegar ahí");
    }

    void Usar(List<Vector2Int> objetivo, Objeto objeto)
    {
        inventario.Gastar(objeto);
        var desde = ACelda(panda.transform.position);
        switch (Celda(objetivo[0]))
        {
            case '~': StartCoroutine(ConstruirPuente(objetivo, desde, objeto == Objeto.PuenteColgante)); break;
            case '%': StartCoroutine(RomperMuro(objetivo[0])); break;
            default:
                Abrir(objetivo[0]);
                Avisar("Abriste la cerradura");
                break;
        }
    }

    void Abrir(Vector2Int c)
    {
        Destroy(barreras[c]);
        barreras.Remove(c);
        celdas[c.y][c.x] = '.';
    }

    // Todas las celdas ~ conectadas a c: un abismo se cruza con un solo puente.
    List<Vector2Int> Abismo(Vector2Int c)
    {
        var lista = new List<Vector2Int> { c };
        for (int i = 0; i < lista.Count; i++)
            foreach (var d in Dirs)
                if (Celda(lista[i] + d) == '~' && !lista.Contains(lista[i] + d)) lista.Add(lista[i] + d);
        return lista;
    }

    // Celda transitable junto al objetivo con la ruta más corta desde el panda.
    Vector2Int? VecinoMasCercano(List<Vector2Int> objetivo)
    {
        Vector2Int? mejor = null;
        float mejorLargo = float.MaxValue;
        var camino = new NavMeshPath();
        foreach (var v in objetivo.SelectMany(c => Dirs.Select(d => c + d)).Distinct())
        {
            if (objetivo.Contains(v) || !Transitable(v) ||
                !NavMesh.CalculatePath(panda.transform.position, AMundo(v), NavMesh.AllAreas, camino) ||
                camino.status != NavMeshPathStatus.PathComplete) continue;
            float largo = 0;
            for (int i = 1; i < camino.corners.Length; i++) largo += Vector3.Distance(camino.corners[i - 1], camino.corners[i]);
            if (largo < mejorLargo)
            {
                mejorLargo = largo;
                mejor = v;
            }
        }
        return mejor;
    }

    void Recoger()
    {
        var c = ACelda(panda.transform.position);
        if (!recogibles.TryGetValue(c, out var go) || Plano(panda.transform.position - AMundo(c)).sqrMagnitude > 0.16f) return;
        var objeto = Recolectables[Celda(c)];
        inventario.Agregar(objeto);
        Destroy(go);
        recogibles.Remove(c);
        celdas[c.y][c.x] = '.';
        Avisar($"+1 {Inventario.Nombre(objeto)}");
        if (objeto != Objeto.Llave) AbrirMenu();
    }

    void RevisarPlacas()
    {
        foreach (var p in placas) p.Value.sharedMaterial = Bioma.Mat(bloques.ContainsKey(p.Key) ? ColorPlacaActiva : ColorPlaca);
        puertaAbierta = placas.Keys.All(bloques.ContainsKey);
        foreach (var p in puertas) p.SetActive(!puertaAbierta);
    }

    void Avisar(string texto)
    {
        aviso = texto;
        avisoHasta = Time.time + 2.5f;
    }

    static bool BotonSostenido() => Mouse.current != null && (Mouse.current.leftButton.isPressed || Mouse.current.rightButton.isPressed);
    char Celda(Vector2Int c) => c.y >= 0 && c.y < celdas.Length && c.x >= 0 && c.x < celdas[c.y].Length ? celdas[c.y][c.x] : ' ';
    bool Transitable(Vector2Int c) => !bloques.ContainsKey(c) && (Caminable.Contains(Celda(c)) || (puertaAbierta && Celda(c) == 'D'));
    bool LibreParaBloque(Vector2Int c) => !bloques.ContainsKey(c) && ".PBT,~".Contains(Celda(c)); // nunca a puerta, salida ni recogibles
    static int Punto(Vector2Int a, Vector2Int b) => a.x * b.x + a.y * b.y;
    static Vector3 Plano(Vector3 v) => new(v.x, 0, v.z);
    static Vector3 AMundo(Vector2Int c) => new(c.x, 0, -c.y);
    static Vector2Int ACelda(Vector3 p) => new(Mathf.RoundToInt(p.x), Mathf.RoundToInt(-p.z));

    public static Transform Pieza(PrimitiveType tipo, Transform padre, Vector3 pos, Vector3 escala, Color color, bool colision = false)
    {
        var go = GameObject.CreatePrimitive(tipo);
        if (!colision) DestroyImmediate(go.GetComponent<Collider>()); // inmediato: no debe entrar al NavMesh ni a los raycasts
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localScale = escala;
        go.GetComponent<Renderer>().sharedMaterial = Bioma.Mat(color);
        return go.transform;
    }
}
