using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEngine;

// Terreno estático del nivel concepto a partir del Tablero: columnas por altura con bordes redondeados donde el
// vecino es más bajo, rampas, ruinas, bosque, cuevas (techo que solo proyecta sombra + farolillos), límites
// invisibles al borde del vacío y paisaje de fondo. Lo que cambia con las reglas lo dibuja JuegoConcepto.
public static class ConstructorIslas
{
    const float Fondo = -4f;  // base de las islas (abajo, el valle)
    const float Losa = 0.25f; // grosor de la capa de suelo de color
    const string Vacio = " ~H";
    const int CapaSinRaycast = 2;

    public static Vector3 Mundo(Tablero t, (int x, int y) c) => new(c.x, t.Altura(c), -c.y);
    public static (int x, int y) Celda(Vector3 p) => (Mathf.RoundToInt(p.x), Mathf.RoundToInt(-p.z));
    static IEnumerable<(int x, int y)> Vecinos8((int x, int y) c) =>
        from dx in new[] { -1, 0, 1 } from dy in new[] { -1, 0, 1 } where dx != 0 || dy != 0 select (c.x + dx, c.y + dy);

    // Suelo que se ve: el propio o, si la celda tiene algo encima, el más común entre sus vecinos.
    public static char Suelo(Tablero t, (int x, int y) c)
    {
        const string suelos = ".,=\"*Cn";
        char Base(char ch) => ch == 'f' ? 'C' : ch;
        if (suelos.Contains(Base(t.Celda(c)))) return Base(t.Celda(c));
        var vecinos = Vecinos8(c).Select(v => Base(t.Celda(v))).Where(suelos.Contains).ToList();
        return vecinos.Count == 0 ? '.' : vecinos.GroupBy(v => v).OrderByDescending(g => g.Count()).First().Key;
    }

    static Color ColorSuelo(char s) => s switch
    {
        '=' => Bioma.Sendero, '"' => Bioma.PastoAlto, '*' => Bioma.Pedregal, 'C' => Bioma.Cueva, 'n' => Bioma.Nieve, _ => Bioma.Pasto,
    };

    static int PatronSuelo(char s) => s switch { '*' => Bioma.Piedritas, 'n' => Bioma.Escarcha, 'C' or '=' => Bioma.SinPatron, _ => Bioma.Hierba };

    static Color ColorLadera(char s) => s switch { 'C' => Bioma.RocaCueva, '*' or 'n' => Bioma.Pedregal * 0.85f, _ => Bioma.Acantilado };

    public static Transform Terreno(Tablero t, GameObject[] flora)
    {
        var raiz = new GameObject("Nivel concepto").transform;
        var terreno = Hijo(raiz, "Terreno"); // solo esto entra al NavMesh
        var deco = Hijo(raiz, "Decoracion");
        var limites = Hijo(raiz, "Limites");
        var rnd = new System.Random(7); // misma decoración cada vez
        var detalle = new Lotes();

        foreach (var c in t.TodasLasCeldas())
        {
            char ch = t.Celda(c);
            if (Vacio.Contains(ch))
            {
                if (ch == ' ' && Tablero.Dirs.Any(d => !Vacio.Contains(t.Celda(Tablero.Mas(c, d))))) Limite(limites, c);
                continue;
            }
            char suelo = Suelo(t, c);
            Columna(t, terreno, c, suelo);
            var pos = Mundo(t, c);
            if (suelo == 'C') // techo invisible que solo da sombra: la cueva queda oscura y la iluminan los farolillos
                JuegoSokoban.Pieza(PrimitiveType.Cube, deco, pos + Vector3.up * 2.6f, new(1.02f, 0.2f, 1.02f), Color.black)
                    .GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;

            if (".,\"=*n".Contains(ch)) Detalle(t, c, ch, pos, detalle, rnd);
            switch (ch)
            {
                case 'F':
                    Fogata(deco, pos);
                    Bloqueo(terreno, pos);
                    break;
                case 'M':
                    Tienda(deco, pos);
                    Bloqueo(terreno, pos);
                    break;
                case '/':
                    t.EsRampa(c, out var alto);
                    var rampa = Bioma.Malla(terreno, Bioma.Cuna(), pos, Vector3.one, ColorSuelo(suelo));
                    rampa.rotation = Quaternion.LookRotation(new Vector3(alto.x, 0, -alto.y));
                    rampa.gameObject.AddComponent<MeshCollider>().sharedMesh = Bioma.Cuna();
                    break;
                case '#':
                    Muro(t, terreno, deco, c, suelo, rnd);
                    break;
                case '^':
                    Bioma.CrearPino(deco, pos, 1.8f + (float)rnd.NextDouble(), rnd, suelo == 'n');
                    Bloqueo(terreno, pos);
                    break;
                case 'f':
                    Farolillo(deco, pos);
                    break;
                case 'v':
                    Enredadera(t, deco, c);
                    break;
                case ',':
                    for (int i = rnd.Next(1, 3); i > 0; i--) Bioma.Decorar(deco, Elegir(flora, rnd), pos + Desvio(rnd, 0.6f), 0.3f + (float)rnd.NextDouble() * 0.2f, rnd);
                    break;
                case '"':
                    for (int i = 0; i < 3; i++) Bioma.Decorar(deco, Elegir(flora, rnd), pos + Desvio(rnd, 0.7f), 0.45f, rnd);
                    break;
                case '*':
                    for (int i = rnd.Next(0, 3); i > 0; i--) // guijarros suaves (las rocas del pack son low-poly)
                        Bioma.Malla(deco, Bioma.Guijarro(rnd.Next(3)), pos + Desvio(rnd, 0.6f), Vector3.one * (0.18f + (float)rnd.NextDouble() * 0.12f), Bioma.Pedregal * 0.9f);
                    break;
            }
        }

        detalle.Combinar(deco, "Detalle del suelo");

        var superficie = terreno.gameObject.AddComponent<NavMeshSurface>();
        superficie.collectObjects = CollectObjects.Children;
        superficie.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders; // mallas primitivas no legibles en builds
        superficie.minRegionArea = 0.2f; // una cornisa (v) es una región de menos de 2 m² y no debe descartarse
        superficie.BuildNavMesh(); // shortcut: sin obstáculos en pinos talables/rocas/puertas; agregarlos cuando lleguen los compañeros RTS

        Bioma.Paisaje(deco, new Vector3((t.Ancho - 1) * 0.5f, 0, -(t.Alto - 1) * 0.5f), t.Ancho / 2f + 14f, t.Alto / 2f + 14f, rnd);
        return raiz;
    }

    // Columna de tierra hasta la altura de la celda con una losa de suelo encima. Donde el vecino es más bajo (o vacío)
    // la punta se redondea; la parte bajo el vecino más bajo queda cuadrada porque no se ve.
    static void Columna(Tablero t, Transform padre, (int x, int y) c, char suelo)
    {
        int h = t.Altura(c);
        bool Bajo((int x, int y) v) => Vacio.Contains(t.Celda(v)) || (t.Altura(v) < h && !t.EsRampa(v, out _)); // la rampa sube hasta aquí: sin redondear ni hueco
        float hBajo = Vecinos8(c).Min(v => Vacio.Contains(t.Celda(v)) ? Fondo : Mathf.Min(t.Altura(v), h));
        var convexas = Esquinas.Convexas((dx, dz) => Bajo((c.x + dx, c.y - dz)));
        var piso = new Vector3(c.x, 0, -c.y);
        if (convexas.Count == 0) hBajo = Fondo; // sin puntas redondas: una sola caja hasta la losa

        if (hBajo > Fondo) JuegoSokoban.Pieza(PrimitiveType.Cube, padre, piso + Vector3.up * (Fondo + hBajo) / 2, new(1, hBajo - Fondo, 1), ColorLadera(suelo), true);
        float alto = h - Losa - hBajo;
        if (alto > 0.01f) Bloque(padre, piso + Vector3.up * hBajo, alto, ColorLadera(suelo), convexas);
        Bloque(padre, piso + Vector3.up * (h - Losa), Losa, ColorSuelo(suelo), convexas).GetComponent<Renderer>().sharedMaterial =
            Bioma.Mat(ColorSuelo(suelo), false, PatronSuelo(suelo)); // el patrón (hierba, piedritas, nieve) lo dibuja el shader
    }

    // Prisma de 1x1 desde "abajo" con "alto" de altura; con esquinas redondeadas si hay convexas.
    static Transform Bloque(Transform padre, Vector3 abajo, float alto, Color color, List<(int sx, int sz)> convexas)
    {
        var pieza = JuegoSokoban.Pieza(PrimitiveType.Cube, padre, abajo + Vector3.up * alto / 2, new(1, alto, 1), color, true);
        if (convexas.Count == 0) return pieza;
        pieza.localPosition = abajo;
        Esquinas.AplicarPrisma(pieza, Esquinas.ContornoMuro(convexas), alto);
        return pieza;
    }

    // Ruina con tapa de musgo (o roca de cueva con estalagmitas); las puntas expuestas al vacío o al camino se redondean.
    // La colisión es una caja sólida: un MeshCollider hueco dejaría NavMesh dentro del muro.
    static void Muro(Tablero t, Transform terreno, Transform deco, (int x, int y) c, char suelo, System.Random rnd)
    {
        bool cueva = suelo == 'C';
        var pos = Mundo(t, c);
        var convexas = Esquinas.Convexas((dx, dz) => !"#^".Contains(t.Celda((c.x + dx, c.y - dz))));
        var muro = Bloque(terreno, pos, 1f, cueva ? Bioma.RocaCueva : Bioma.Ruina, convexas);
        if (muro.TryGetComponent<MeshCollider>(out var malla))
        {
            Object.DestroyImmediate(malla);
            muro.gameObject.AddComponent<BoxCollider>();
        }
        if (!cueva)
            Object.DestroyImmediate(Bloque(deco, pos + Vector3.up, 0.08f, suelo == 'n' ? Bioma.Nieve : Bioma.Musgo, convexas).GetComponent<Collider>()); // en la cumbre, nieve
        else if (rnd.NextDouble() < 0.35)
            Bioma.Malla(deco, Bioma.Cono(), pos + Vector3.up + Desvio(rnd, 0.4f), new(0.15f, 0.35f, 0.15f), Bioma.RocaCueva * 1.2f);
    }

    static readonly Color[] Matas = { Bioma.Hex(0x7CC36E), Bioma.Hex(0x69B562), Bioma.Hex(0x93D47F) },
        Flores = { Bioma.Hex(0xFFB3C6), Bioma.Hex(0xFFE27A), Color.white, Bioma.Hex(0xC9B6F2) };
    static readonly Color Trebol = Bioma.Hex(0x5FAF5A), Loseta = Bioma.Hex(0xD9C8A0), Pinocha = Bioma.Hex(0xA9774F), Huella = Bioma.Hex(0xDCE4EE);

    // Detalle cozy por celda de suelo: matitas, tréboles, flores en los bordes, piñas bajo los pinos, losetas en el
    // sendero y ventisqueros con huellitas en la nieve. Va a "lotes" (se combina en una malla por color).
    static void Detalle(Tablero t, (int x, int y) c, char suelo, Vector3 pos, Lotes lotes, System.Random rnd)
    {
        float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        Vector3 Punto(float radio) => pos + new Vector3(R(-radio, radio), 0, R(-radio, radio));
        Quaternion Giro() => Quaternion.Euler(0, R(0, 360), 0);
        void Matita(Vector3 p, float alto)
        {
            var color = Matas[rnd.Next(Matas.Length)];
            for (int i = 0; i < 3; i++)
                lotes.Poner(Bioma.Cono(), p + new Vector3(R(-0.04f, 0.04f), 0, R(-0.04f, 0.04f)), Quaternion.Euler(R(-18, 18), R(0, 360), R(-18, 18)),
                    new(0.028f, alto * R(0.7f, 1.1f), 0.028f), color);
        }
        bool borde = Tablero.Dirs.Any(d => Vacio.Contains(t.Celda(Tablero.Mas(c, d))) || t.Altura(Tablero.Mas(c, d)) < t.Altura(c));
        bool bajoPino = Vecinos8(c).Any(v => t.Celda(v) is '^' or 't');
        switch (suelo)
        {
            case '.' or ',':
                for (int i = rnd.Next(2, 5); i > 0; i--) Matita(Punto(0.42f), 0.16f);
                if (rnd.NextDouble() < 0.25)
                {
                    var p = Punto(0.35f);
                    for (int i = 0; i < 3; i++)
                        lotes.Poner(Bioma.Guijarro(0), p + Quaternion.Euler(0, i * 120, 0) * Vector3.forward * 0.045f, Quaternion.identity, new(0.06f, 0.025f, 0.06f), Trebol);
                }
                break;
            case '"':
                for (int i = rnd.Next(4, 7); i > 0; i--) Matita(Punto(0.45f), 0.28f);
                break;
            case '=':
                for (int i = rnd.Next(1, 4); i > 0; i--) lotes.Poner(Bioma.Guijarro(i), Punto(0.32f), Giro(), new(R(0.16f, 0.22f), 0.025f, R(0.13f, 0.18f)), Loseta);
                break;
            case 'n':
                if (rnd.NextDouble() < 0.4) lotes.Poner(Bioma.CopaRedonda(), Punto(0.3f), Giro(), new(R(0.25f, 0.4f), R(0.08f, 0.14f), R(0.18f, 0.28f)), Bioma.Nieve);
                if (rnd.NextDouble() < 0.25)
                {
                    var p = Punto(0.25f);
                    var paso = Giro() * Vector3.forward * 0.16f;
                    for (int i = 0; i < 3; i++)
                        lotes.Poner(Bioma.Guijarro(0), p + paso * i + Vector3.Cross(paso, Vector3.up).normalized * (i % 2 == 0 ? 0.05f : -0.05f) + Vector3.up * 0.003f,
                            Quaternion.LookRotation(paso), new(0.05f, 0.01f, 0.07f), Huella);
                }
                break;
        }
        if (borde && suelo is '.' or ',' or '"' && rnd.NextDouble() < 0.55)
            for (int i = rnd.Next(1, 3); i > 0; i--)
            {
                var p = Punto(0.4f);
                lotes.Poner(Bioma.Cono(), p, Quaternion.identity, new(0.015f, 0.2f, 0.015f), Matas[0]);
                lotes.Poner(Bioma.Guijarro(i), p + Vector3.up * 0.15f, Giro(), Vector3.one * 0.08f, Flores[rnd.Next(Flores.Length)]);
            }
        if (bajoPino && suelo != 'n')
            for (int i = rnd.Next(1, 3); i > 0; i--) lotes.Poner(Bioma.Guijarro(i), Punto(0.4f), Giro(), new(0.06f, 0.07f, 0.09f), Pinocha);
    }

    // Cornisa: enredaderas y piedras-asidero en las caras que dan a un vecino más bajo (por ahí se sube con ayuda).
    static void Enredadera(Tablero t, Transform padre, (int x, int y) c)
    {
        var arriba = Mundo(t, c);
        foreach (var d in Tablero.Dirs)
        {
            var n = Tablero.Mas(c, d);
            float alto = t.Altura(c) - t.Altura(n);
            if (Vacio.Contains(t.Celda(n)) || alto < 1) continue;
            var normal = new Vector3(d.x, 0, -d.y);
            var lado = Vector3.Cross(Vector3.up, normal);
            var giro = Quaternion.LookRotation(normal);
            foreach (float k in new[] { -0.3f, 0f, 0.28f })
            {
                var tira = JuegoSokoban.Pieza(PrimitiveType.Cube, padre, arriba + normal * 0.51f + lado * k + Vector3.down * alto * 0.45f,
                    new(0.07f, alto * 0.9f, 0.03f), Bioma.Musgo);
                tira.rotation = giro;
                for (int i = 0; i < 2; i++)
                    Bioma.Malla(padre, Bioma.Guijarro(i), arriba + normal * 0.53f + lado * (k + 0.05f) + Vector3.down * alto * (0.25f + i * 0.4f),
                        new(0.14f, 0.09f, 0.1f), Bioma.PinoTalable);
            }
            Bioma.Malla(padre, Bioma.Guijarro(2), arriba + normal * 0.52f + lado * 0.15f + Vector3.down * alto * 0.6f, new(0.16f, 0.1f, 0.12f), Bioma.Pedregal);
        }
    }

    // Fogata del campamento: anillo de piedras, troncos cruzados, llama que brilla y luz cálida.
    // shortcut: la llama no parpadea; agregar un componente que module la luz si hace falta más vida.
    static void Fogata(Transform padre, Vector3 pos)
    {
        for (int i = 0; i < 7; i++)
            Bioma.Malla(padre, Bioma.Guijarro(i), pos + Quaternion.Euler(0, i * 360f / 7, 0) * Vector3.forward * 0.32f, new(0.16f, 0.14f, 0.16f), Bioma.Pedregal * 0.85f);
        foreach (float giro in new[] { 30f, -30f })
            JuegoSokoban.Pieza(PrimitiveType.Cylinder, padre, pos + Vector3.up * 0.08f, new(0.09f, 0.26f, 0.09f), Bioma.Tronco).rotation = Quaternion.Euler(90, giro, 0);
        var llama = Bioma.Malla(padre, Bioma.CopaRedonda(), pos + Vector3.up * 0.1f, new(0.18f, 0.42f, 0.18f), new Color(1f, 0.55f, 0.25f), true);
        Bioma.Malla(llama, Bioma.CopaRedonda(), Vector3.up * 0.02f, new(0.55f, 0.6f, 0.55f), new Color(1f, 0.88f, 0.4f), true);
        var luz = new GameObject("Luz").AddComponent<Light>();
        luz.transform.SetParent(padre);
        luz.transform.position = pos + Vector3.up * 0.7f;
        (luz.type, luz.range, luz.intensity, luz.color) = (LightType.Point, 6f, 2.5f, new Color(1f, 0.7f, 0.4f));
    }

    // Tienda de campaña en "A": dos cuñas espalda con espalda, con la entrada oscura y un banderín.
    static void Tienda(Transform padre, Vector3 pos)
    {
        var tienda = new GameObject("Tienda").transform;
        (tienda.parent, tienda.position) = (padre, pos);
        var lona = Bioma.Hex(0xF2A65A);
        foreach (int lado in new[] { -1, 1 })
            Bioma.Malla(tienda, Bioma.Cuna(), new(0, 0, lado * 0.23f), new(0.9f, 0.85f, 0.46f), lado < 0 ? lona : lona * 0.92f)
                .localRotation = Quaternion.Euler(0, lado < 0 ? 0 : 180, 0);
        JuegoSokoban.Pieza(PrimitiveType.Cube, tienda, new(0.455f, 0.25f, 0), new(0.02f, 0.45f, 0.22f), Bioma.Hex(0x7A5236));
        JuegoSokoban.Pieza(PrimitiveType.Cylinder, tienda, new(-0.4f, 1f, 0), new(0.03f, 0.18f, 0.03f), Bioma.Tronco);
        JuegoSokoban.Pieza(PrimitiveType.Cube, tienda, new(-0.4f, 1.1f, 0.1f), new(0.02f, 0.1f, 0.18f), Bioma.Cinta);
    }

    static void Farolillo(Transform padre, Vector3 pos)
    {
        JuegoSokoban.Pieza(PrimitiveType.Cylinder, padre, pos + new Vector3(0.35f, 0.4f, 0.35f), new(0.08f, 0.4f, 0.08f), Bioma.Tronco);
        var lampara = JuegoSokoban.Pieza(PrimitiveType.Cube, padre, pos + new Vector3(0.35f, 0.9f, 0.35f), Vector3.one * 0.22f, Color.white);
        lampara.GetComponent<Renderer>().sharedMaterial = Bioma.Mat(new Color(1f, 0.78f, 0.45f), true);
        var luz = new GameObject("Luz").AddComponent<Light>();
        luz.transform.SetParent(lampara, false);
        (luz.type, luz.range, luz.intensity, luz.color) = (LightType.Point, 5f, 3f, new Color(1f, 0.8f, 0.5f));
    }

    static void Limite(Transform padre, (int x, int y) c)
    {
        var go = new GameObject("Limite") { layer = CapaSinRaycast };
        go.transform.SetParent(padre);
        go.transform.position = new Vector3(c.x, 1, -c.y);
        go.AddComponent<BoxCollider>().size = new Vector3(1, 10, 1);
    }

    // Caja invisible que impide pasar (pinos): bloquea al CharacterController y al NavMesh.
    public static void Bloqueo(Transform padre, Vector3 pos)
    {
        var go = new GameObject("Bloqueo");
        go.transform.SetParent(padre);
        go.transform.position = pos + Vector3.up;
        go.AddComponent<BoxCollider>().size = new Vector3(0.9f, 2f, 0.9f);
    }

    static Transform Hijo(Transform padre, string nombre)
    {
        var t = new GameObject(nombre).transform;
        t.SetParent(padre);
        return t;
    }

    static Vector3 Desvio(System.Random rnd, float tamano) =>
        new Vector3((float)rnd.NextDouble() - 0.5f, 0, (float)rnd.NextDouble() - 0.5f) * tamano;

    static GameObject Elegir(GameObject[] lista, System.Random rnd) => lista is { Length: > 0 } ? lista[rnd.Next(lista.Length)] : null;
}
