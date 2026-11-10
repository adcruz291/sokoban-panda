using System.Linq;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

// Construcción del nivel: islotes de pasto con acantilados, ruinas, bosque, objetos del juego y paisaje de fondo.
public partial class JuegoSokoban
{
    static readonly Color ColorBloque = new(1f, 0.55f, 0.1f), ColorPlaca = new(0.9f, 0.2f, 0.2f),
        ColorPlacaActiva = new(0.2f, 0.9f, 0.35f), ColorPuerta = new(0.55f, 0.2f, 0.85f), ColorSalida = new(1f, 0.85f, 0.1f),
        ColorAgrietado = new(0.6f, 0.58f, 0.55f), ColorGrieta = new(0.2f, 0.18f, 0.17f), ColorCerradura = new(0.75f, 0.55f, 0.15f);

    // Devuelve la celda inicial del panda.
    Vector2Int Construir(int n)
    {
        raiz = new GameObject("Nivel " + (n + 1)).transform;
        var piso = new GameObject("Piso").transform; // solo lo de aquí entra al NavMesh
        piso.SetParent(raiz);
        var deco = new GameObject("Decoracion").transform;
        deco.SetParent(raiz);
        var rnd = new System.Random(1234 + n); // misma decoración cada vez que se carga el nivel
        var inicio = Vector2Int.zero;

        for (int y = 0; y < celdas.Length; y++)
        for (int x = 0; x < celdas[y].Length; x++)
        {
            char c = celdas[y][x];
            var celda = new Vector2Int(x, y);
            var pos = AMundo(celda);
            if (c == ' ') continue;
            if (c != '~' && Dirs.Any(d => " ~".Contains(Celda(celda + d)))) Bioma.CrearAcantilado(deco, pos, rnd);
            var tonoPasto = Bioma.Pasto * (0.92f + (float)rnd.NextDouble() * 0.1f);
            tonoPasto.a = 1;

            switch (c)
            {
                case '#':
                    Muro(celda, pos, piso);
                    continue;
                case '^': // pino: bloquea como un muro, sobre pasto que no entra al NavMesh
                case 'o':
                    Pieza(PrimitiveType.Cube, raiz, pos + Vector3.down * 0.05f, new(1f, 0.1f, 1f), tonoPasto, true);
                    if (c == '^') Bioma.CrearPino(deco, pos, 1.8f + (float)rnd.NextDouble() * 1.2f, rnd);
                    else Bioma.Decorar(deco, Elegir(rocas, rnd), pos, 0.9f + (float)rnd.NextDouble() * 0.3f, rnd);
                    continue;
                case '~': // abismo: collider invisible en el NavMesh (lo recorta un obstáculo hasta que hay puente)
                    var hueco = Pieza(PrimitiveType.Cube, piso, pos + Vector3.down * 0.05f, new(1f, 0.1f, 1f), Color.black, true);
                    DestroyImmediate(hueco.GetComponent<MeshRenderer>());
                    Obstaculo(hueco.gameObject, new Vector3(1f, 10f, 1f));
                    barreras[celda] = hueco.gameObject;
                    continue;
            }

            Pieza(PrimitiveType.Cube, piso, pos + Vector3.down * 0.05f, new(1f, 0.1f, 1f), tonoPasto, true);
            if (c != 'D' && c != '%' && c != 'L') Rellenos(celda, pos, piso);
            switch (c)
            {
                case 'P': inicio = celda; break;
                case ',':
                    for (int i = rnd.Next(1, 3); i > 0; i--)
                        Bioma.Decorar(deco, Elegir(flora, rnd), pos + new Vector3((float)rnd.NextDouble() - 0.5f, 0, (float)rnd.NextDouble() - 0.5f) * 0.6f,
                            0.3f + (float)rnd.NextDouble() * 0.25f, rnd);
                    break;
                case 'B':
                    var bloque = Pieza(PrimitiveType.Cube, raiz, pos + Vector3.up * 0.45f, Vector3.one * 0.9f, ColorBloque, true);
                    Obstaculo(bloque.gameObject, Vector3.one).carveOnlyStationary = false; // el hueco sigue al bloque mientras se empuja
                    bloques[celda] = bloque;
                    break;
                case 'T':
                    placas[celda] = Pieza(PrimitiveType.Cube, raiz, pos + Vector3.up * 0.01f, new(0.8f, 0.02f, 0.8f), ColorPlaca)
                        .GetComponent<Renderer>();
                    break;
                case 'D': puertas.Add(Puerta(celda, pos, ColorPuerta)); break;
                case 'L': barreras[celda] = Puerta(celda, pos, ColorCerradura); break;
                case '%':
                    var agrietado = Pieza(PrimitiveType.Cube, raiz, pos + Vector3.up * 0.5f, Vector3.one * 0.98f, ColorAgrietado, true);
                    Pieza(PrimitiveType.Cube, agrietado, Vector3.zero, new(1.02f, 0.06f, 1.02f), ColorGrieta).localRotation = Quaternion.Euler(0, 45, 25);
                    Pieza(PrimitiveType.Cube, agrietado, new(0, 0.2f, 0), new(1.02f, 0.05f, 1.02f), ColorGrieta).localRotation = Quaternion.Euler(0, -30, -20);
                    Obstaculo(agrietado.gameObject, Vector3.one);
                    barreras[celda] = agrietado.gameObject;
                    break;
                case 'E':
                    salida = celda;
                    Pieza(PrimitiveType.Cylinder, raiz, pos + Vector3.up * 0.02f, new(0.7f, 0.02f, 0.7f), ColorSalida);
                    break;
                default:
                    if (Recolectables.TryGetValue(c, out var objeto)) recogibles[celda] = Bioma.Recogible(raiz, pos, objeto);
                    break;
            }
        }

        var superficie = piso.gameObject.AddComponent<NavMeshSurface>();
        superficie.collectObjects = CollectObjects.Children;
        superficie.useGeometry = NavMeshCollectGeometry.PhysicsColliders; // las mallas primitivas no son legibles en builds
        superficie.BuildNavMesh();

        int ancho = celdas.Max(f => f.Length);
        var radio = Mathf.Max(ancho, celdas.Length) * 0.75f;
        Bioma.Paisaje(deco, new Vector3((ancho - 1) * 0.5f, 0, -(celdas.Length - 1) * 0.5f), radio, radio, rnd);
        return inicio;
    }

    static GameObject Elegir(GameObject[] lista, System.Random rnd) => lista is { Length: > 0 } ? lista[rnd.Next(lista.Length)] : null;

    // Ruina de piedra con tapa de musgo; las puntas expuestas se redondean.
    void Muro(Vector2Int celda, Vector3 pos, Transform piso)
    {
        var muro = Pieza(PrimitiveType.Cube, raiz, pos + Vector3.up * 0.5f, Vector3.one, Bioma.Ruina, true);
        var musgo = Pieza(PrimitiveType.Cube, muro, new(0, 0.52f, 0), new(1.02f, 0.06f, 1.02f), Bioma.Musgo);
        var convexas = Esquinas.Convexas((dx, dz) => Abierta(celda + new Vector2Int(dx, -dz)));
        if (convexas.Count == 0) return;
        muro.localPosition = pos;
        Esquinas.AplicarPrisma(muro, Esquinas.ContornoMuro(convexas), 1f);
        musgo.localPosition = Vector3.up;
        Esquinas.AplicarPrisma(musgo, Esquinas.ContornoMuro(convexas), 0.06f);
        DestroyImmediate(musgo.GetComponent<Collider>());
        foreach (var (sx, sz) in convexas) // pasto en el hueco que deja la punta redondeada
            Esquinas.AplicarPrisma(Pieza(PrimitiveType.Cube, piso, pos + Vector3.down * 0.1f, Vector3.one, Bioma.Pasto, true),
                Esquinas.ContornoRelleno(sx, sz, 0.5f), 0.1f);
    }

    // Relleno curvo en cada esquina cóncava contra ruinas; queda dentro de la celda y deja libre su centro.
    void Rellenos(Vector2Int celda, Vector3 pos, Transform piso)
    {
        bool EsMuro(int dx, int dz) => Celda(celda + new Vector2Int(dx, -dz)) == '#';
        foreach (var (sx, sz) in Esquinas.Diagonales)
            if (EsMuro(sx, 0) && EsMuro(0, sz) && EsMuro(sx, sz))
                Esquinas.AplicarPrisma(Pieza(PrimitiveType.Cube, piso, pos, Vector3.one, Bioma.Ruina, true),
                    Esquinas.ContornoRelleno(sx, sz, 0.8f), 1f);
    }

    GameObject Puerta(Vector2Int celda, Vector3 pos, Color color)
    {
        var puerta = Pieza(PrimitiveType.Cube, raiz, pos + Vector3.up * 0.6f, new(1f, 1.2f, 0.3f), color, true);
        if ("#^o".Contains(Celda(celda + Vector2Int.up)) || "#^o".Contains(Celda(celda + Vector2Int.down)))
            puerta.Rotate(0, 90, 0); // pasillo horizontal: la puerta cruza en x
        Obstaculo(puerta.gameObject, Vector3.one);
        return puerta.gameObject;
    }

    static NavMeshObstacle Obstaculo(GameObject go, Vector3 tamano)
    {
        var o = go.AddComponent<NavMeshObstacle>();
        o.shape = NavMeshObstacleShape.Box;
        o.size = tamano;
        o.carving = true;
        return o;
    }

    bool Abierta(Vector2Int c) => !"#^o ~".Contains(Celda(c));
}
