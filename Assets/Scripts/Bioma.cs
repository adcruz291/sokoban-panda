using System.Collections.Generic;
using UnityEngine;

// Bioma de bosque de coníferas en la montaña, estilo cozy: paleta pastel, materiales compartidos y mallas suaves
// generadas por código (copas redondeadas, guijarros, cajas redondeadas) y los modelos de cada objeto.
public static class Bioma
{
    // Paleta pastel estilo Animal Crossing.
    public static readonly Color Pasto = Hex(0x8DCF7E), Pino = Hex(0x3F7A55), PinoClaro = Hex(0x55966A), Tronco = Hex(0x8A6046),
        Ruina = Hex(0xBDB7AC), Musgo = Hex(0x7DBF6E), Acantilado = Hex(0xB59474), AcantiladoOscuro = Hex(0x957A60),
        Montana = Hex(0xA8C3E8), Nieve = Hex(0xF7F9FC), Niebla = Hex(0xBFD9E8), Sombra = Hex(0x6FA463),
        Sendero = Hex(0xEBD8AE), PastoAlto = Hex(0x74BE69), Pedregal = Hex(0xC6C0B4), Cueva = Hex(0x625A55), RocaCueva = Hex(0x7A6E64),
        PinoTalable = Hex(0x6AAE6E), RocaRompible = Hex(0xD3A47C), Veta = Hex(0xFFE08A), Cinta = Hex(0xF06A6A);

    public static readonly Color ObjMadera = new(0.6f, 0.4f, 0.2f), ObjPiedra = new(0.66f, 0.66f, 0.72f), ObjCuerda = new(0.92f, 0.82f, 0.55f),
        ObjHierro = new(0.45f, 0.75f, 1f), ObjLlave = new(1f, 0.8f, 0.1f);

    // Patrones de suelo del shader (_Patron): 0 liso, 1 hierba con florecitas, 2 piedritas, 3 nieve con brillos.
    public const int SinPatron = 0, Hierba = 1, Piedritas = 2, Escarcha = 3;

    static readonly Dictionary<(Color, bool, int), Material> materiales = new();
    static readonly Dictionary<Texture, Material> texturizados = new();
    static readonly Mesh[] guijarros = new Mesh[3];
    static Material baseLit;
    static Mesh cono, cuna, copa, caja;

    public static Color Hex(int rgb) => new(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);

    // Un material por color, brillo y patrón: menos materiales = mejor batching del SRP.
    public static Material Mat(Color c, bool brillo = false, int patron = SinPatron)
    {
        if (materiales.TryGetValue((c, brillo, patron), out var m) && m) return m;
        m = new Material(Base()) { color = c, enableInstancing = true };
        if (brillo) m.SetColor("_EmissionColor", c * 0.6f);
        m.SetFloat("_Patron", patron);
        return materiales[(c, brillo, patron)] = m;
    }

    // Material de un modelo del pack con su textura pero con el sombreado toon.
    public static Material Mat(Texture textura)
    {
        if (!textura) return Mat(Color.white);
        if (texturizados.TryGetValue(textura, out var m) && m) return m;
        m = new Material(Base()) { mainTexture = textura, color = Color.white, enableInstancing = true };
        return texturizados[textura] = m;
    }

    // Toon (Resources/Toon.mat, lo crea CrearEscena) o, si no existe, el material por defecto del pipeline.
    static Material Base()
    {
        if (baseLit) return baseLit;
        baseLit = Resources.Load<Material>("Toon");
        if (baseLit) return baseLit;
        var temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
        baseLit = temp.GetComponent<Renderer>().sharedMaterial;
        Object.DestroyImmediate(temp);
        return baseLit;
    }

    static Mesh Armar(string nombre, List<Vector3> v, List<int> t)
    {
        var m = new Mesh { name = nombre };
        m.SetVertices(v);
        m.SetTriangles(t, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    // Cono facetado (lo usan los Clásicos para sus montañas de fondo).
    public static Mesh Cono()
    {
        if (cono) return cono;
        const int lados = 7;
        Vector3 Borde(int i) => new(Mathf.Cos(i * 2 * Mathf.PI / lados), 0, Mathf.Sin(i * 2 * Mathf.PI / lados));
        var v = new List<Vector3>();
        for (int i = 0; i < lados; i++)
        {
            v.AddRange(new[] { Borde(i), Vector3.up, Borde(i + 1) });
            v.AddRange(new[] { Vector3.zero, Borde(i), Borde(i + 1) });
        }
        var t = new List<int>();
        for (int i = 0; i < v.Count; i++) t.Add(i);
        return cono = Armar("Cono", v, t);
    }

    // Copa redondeada (torno): base de radio 1 con borde abultado y punta suave en y=1. Normales suaves.
    public static Mesh CopaRedonda()
    {
        if (copa) return copa;
        var perfil = new[] { (0f, 0f), (0.82f, 0f), (1f, 0.1f), (0.97f, 0.24f), (0.75f, 0.52f), (0.42f, 0.8f), (0.14f, 0.96f), (0f, 1f) };
        const int lados = 20;
        var v = new List<Vector3>();
        var t = new List<int>();
        foreach (var (r, y) in perfil)
            for (int i = 0; i <= lados; i++)
            {
                float a = i * 2 * Mathf.PI / lados;
                v.Add(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r));
            }
        for (int p = 0; p < perfil.Length - 1; p++)
        for (int i = 0; i < lados; i++)
        {
            int a = p * (lados + 1) + i, b = a + lados + 1;
            t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
        }
        return copa = Armar("Copa", v, t);
    }

    // Guijarro: esfera deformada con ruido suave (3 variantes).
    public static Mesh Guijarro(int variante)
    {
        variante = Mathf.Abs(variante) % guijarros.Length;
        if (guijarros[variante]) return guijarros[variante];
        var temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        var esfera = temp.GetComponent<MeshFilter>().sharedMesh;
        Object.DestroyImmediate(temp);
        var v = new List<Vector3>();
        esfera.GetVertices(v);
        var semilla = new Vector3(variante * 3.1f, variante * 1.7f, variante * 2.3f);
        for (int i = 0; i < v.Count; i++)
        {
            var n = v[i].normalized;
            float bulto = 1f + 0.18f * (Mathf.PerlinNoise(n.x * 1.7f + semilla.x, n.z * 1.7f + semilla.z) - 0.5f) * 2f;
            v[i] = Vector3.Scale(v[i] * bulto, new Vector3(1f, 0.72f, 0.9f)) + Vector3.up * 0.36f; // achatado y apoyado en y=0
        }
        var m = Object.Instantiate(esfera);
        m.name = "Guijarro";
        m.SetVertices(v);
        m.RecalculateNormals();
        m.RecalculateBounds();
        return guijarros[variante] = m;
    }

    // Cubo de 1x1x1 centrado con bordes redondeados (radio 0.12).
    public static Mesh CajaRedonda()
    {
        if (caja) return caja;
        const int n = 6;
        const float r = 0.12f, interior = 0.5f - r;
        var v = new List<Vector3>();
        var t = new List<int>();
        Vector3[] normales = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
        foreach (var normal in normales)
        {
            var u = new Vector3(normal.y, normal.z, normal.x); // dos ejes del plano de la cara
            var w = Vector3.Cross(normal, u);
            int inicio = v.Count;
            for (int i = 0; i <= n; i++)
            for (int j = 0; j <= n; j++)
            {
                var p = normal * 0.5f + u * (i / (float)n - 0.5f) + w * (j / (float)n - 0.5f);
                var dentro = new Vector3(Mathf.Clamp(p.x, -interior, interior), Mathf.Clamp(p.y, -interior, interior), Mathf.Clamp(p.z, -interior, interior));
                v.Add(dentro + (p - dentro).normalized * r);
            }
            for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
            {
                int a = inicio + i * (n + 1) + j, b = a + n + 1;
                t.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
            }
        }
        var m = Armar("CajaRedonda", v, t);
        // Si la cara salió al revés (orientación de u×w), invertir: se comprueba con la normal de la primera cara.
        if (Vector3.Dot(m.normals[0], normales[0]) < 0)
        {
            t.Reverse();
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
        }
        return caja = m;
    }

    // Caja de madera del bosquejo: marcos arriba y abajo y un refuerzo en diagonal en cada cara (los triángulos).
    public static void Refuerzos(Transform caja, Color color)
    {
        foreach (float y in new[] { -0.4f, 0.4f }) Malla(caja, CajaRedonda(), new(0, y, 0), new(1.04f, 0.14f, 1.04f), color);
        for (int i = 0; i < 4; i++)
        {
            var cara = Quaternion.Euler(0, i * 90, 0);
            var tabla = JuegoSokoban.Pieza(PrimitiveType.Cube, caja, cara * new Vector3(0, 0, 0.5f), new(0.12f, 1.15f, 0.04f), color);
            tabla.localRotation = cara * Quaternion.Euler(0, 0, 45);
        }
    }

    // Cuña de rampa: base 1x1 en y=0, sube a y=1 hacia +z. Sombreado plano.
    public static Mesh Cuna()
    {
        if (cuna) return cuna;
        Vector3 a = new(-0.5f, 0, -0.5f), b = new(0.5f, 0, -0.5f), c = new(0.5f, 1, 0.5f), d = new(-0.5f, 1, 0.5f),
            e = new(-0.5f, 0, 0.5f), f = new(0.5f, 0, 0.5f);
        var v = new List<Vector3> { a, d, c, a, c, b, f, c, d, f, d, e, b, c, f, e, d, a }; // rampa, fondo y costados
        var t = new List<int>();
        for (int i = 0; i < v.Count; i++) t.Add(i);
        return cuna = Armar("Cuna", v, t);
    }

    public static Transform Malla(Transform padre, Mesh malla, Vector3 pos, Vector3 escala, Color color, bool brillo = false)
    {
        var go = new GameObject(malla.name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localScale = escala;
        go.GetComponent<MeshFilter>().sharedMesh = malla;
        go.GetComponent<MeshRenderer>().sharedMaterial = Mat(color, brillo);
        return go.transform;
    }

    // Pino de copas redondeadas en capas; nevado = con un gorrito de nieve en cada capa.
    public static void CrearPino(Transform padre, Vector3 pos, float altura, System.Random rnd, bool nevado = false)
    {
        var pino = new GameObject("Pino").transform;
        pino.SetParent(padre, false);
        pino.localPosition = pos;
        pino.localRotation = Quaternion.Euler(0, rnd.Next(360), 0);
        JuegoSokoban.Pieza(PrimitiveType.Cylinder, pino, new(0, altura * 0.12f, 0), new(0.16f, altura * 0.12f, 0.16f), Tronco);
        for (int i = 0; i < 3; i++)
        {
            float r = altura * 0.38f * (1 - i * 0.24f), y = altura * (0.18f + i * 0.22f), h = altura * 0.42f;
            Malla(pino, CopaRedonda(), new(0, y, 0), new(r, h, r), i % 2 == 0 ? Pino : PinoClaro);
            if (nevado) Malla(pino, CopaRedonda(), new(0, y + h * 0.42f, 0), new(r * 0.62f, h * 0.6f, r * 0.62f), Nieve);
        }
    }

    // Pino que se puede talar: más bajo y gordito, verde claro, tronco visible con cinta roja y una muesca.
    public static Transform CrearPinoTalable(Transform padre)
    {
        var pino = new GameObject("Modelo").transform;
        pino.SetParent(padre, false);
        JuegoSokoban.Pieza(PrimitiveType.Cylinder, pino, new(0, 0.35f, 0), new(0.26f, 0.35f, 0.26f), Tronco);
        JuegoSokoban.Pieza(PrimitiveType.Cylinder, pino, new(0, 0.32f, 0), new(0.28f, 0.05f, 0.28f), Cinta);
        JuegoSokoban.Pieza(PrimitiveType.Cube, pino, new(0, 0.5f, -0.12f), new(0.12f, 0.1f, 0.06f), AcantiladoOscuro).localRotation = Quaternion.Euler(0, 0, 45);
        Malla(pino, CopaRedonda(), new(0, 0.62f, 0), new(0.62f, 0.75f, 0.62f), PinoTalable);
        Malla(pino, CopaRedonda(), new(0, 1.05f, 0), new(0.45f, 0.6f, 0.45f), PinoTalable * 1.08f);
        return pino;
    }

    // Roca que se puede romper: guijarro cálido con una veta brillante.
    public static Transform CrearRocaRompible(Transform padre)
    {
        var roca = new GameObject("Modelo").transform;
        roca.SetParent(padre, false);
        Malla(roca, Guijarro(1), Vector3.zero, new(0.95f, 1f, 0.9f), RocaRompible);
        Malla(roca, Guijarro(2), new(0.05f, 0.35f, -0.05f), new(0.55f, 0.35f, 0.5f), Veta, true);
        return roca;
    }

    public static Transform CrearTocon(Transform padre)
    {
        var tocon = JuegoSokoban.Pieza(PrimitiveType.Cylinder, padre, new(0, 0.12f, 0), new(0.3f, 0.12f, 0.3f), Tronco);
        JuegoSokoban.Pieza(PrimitiveType.Cylinder, tocon, new(0, 1.02f, 0), new(0.8f, 0.04f, 0.8f), ObjCuerda);
        return tocon;
    }

    // Columna de roca bajo el borde de un islote (Clásicos).
    public static void CrearAcantilado(Transform padre, Vector3 pos, System.Random rnd)
    {
        float alto1 = 2f + (float)rnd.NextDouble() * 1.5f, alto2 = 2.5f + (float)rnd.NextDouble() * 3f;
        JuegoSokoban.Pieza(PrimitiveType.Cube, padre, pos + Vector3.down * (0.1f + alto1 / 2), new(1f, alto1, 1f), Acantilado);
        var desvio = new Vector3((float)rnd.NextDouble() - 0.5f, 0, (float)rnd.NextDouble() - 0.5f) * 0.25f;
        JuegoSokoban.Pieza(PrimitiveType.Cube, padre, pos + desvio + Vector3.down * (0.1f + alto1 + alto2 / 2),
            new(0.8f, alto2, 0.8f), AcantiladoOscuro);
    }

    // Fondo: el valle muy abajo (Valle) y tres cordilleras nevadas en anillos; cuanto más lejos, más claras y azuladas
    // (perspectiva aérea), para que el vacío se lea como la vista desde una montaña alta.
    public static void Paisaje(Transform padre, Vector3 centro, float radioX, float radioZ, System.Random rnd)
    {
        Valle.Crear(padre, centro, rnd);
        var lotes = new Lotes();
        var capas = new[] { (distancia: 40f, cantidad: 16, alto: 34f, lejania: 0f), (95f, 20, 52f, 0.35f), (170f, 24, 75f, 0.65f) };
        foreach (var (distancia, cantidad, alto0, lejania) in capas)
        {
            var roca = Color.Lerp(Montana, Niebla, lejania);
            var nieve = Color.Lerp(Nieve, Niebla, lejania * 0.6f);
            for (int i = 0; i < cantidad; i++)
            {
                float a = (i + (float)rnd.NextDouble() * 0.6f) * Mathf.PI * 2 / cantidad, r = distancia + (float)rnd.NextDouble() * 25;
                float alto = alto0 + (float)rnd.NextDouble() * alto0 * 0.6f, ancho = alto * (0.42f + (float)rnd.NextDouble() * 0.15f);
                var basePos = centro + new Vector3(Mathf.Cos(a) * (radioX + r), Valle.Profundidad, Mathf.Sin(a) * (radioZ + r));
                lotes.Poner(CopaRedonda(), basePos, Quaternion.identity, new(ancho, alto, ancho), roca);
                lotes.Poner(CopaRedonda(), basePos + Vector3.up * alto * 0.62f, Quaternion.identity, new(ancho * 0.42f, alto * 0.39f, ancho * 0.42f), nieve);
            }
        }
        lotes.Combinar(padre, "Cordilleras");
    }

    // Instancia un prefab del pack sin colisiones, con giro aleatorio, escalado a "tamano" y apoyado en pos.
    public static void Decorar(Transform padre, GameObject prefab, Vector3 pos, float tamano, System.Random rnd)
    {
        if (!prefab) return;
        var go = Object.Instantiate(prefab, padre);
        foreach (var c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        foreach (var r in go.GetComponentsInChildren<Renderer>())
            r.sharedMaterials = System.Array.ConvertAll(r.sharedMaterials, m => Mat(m ? m.mainTexture : null));
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, rnd.Next(360), 0));
        var limites = Limites(go);
        if (limites.size == Vector3.zero) return;
        go.transform.localScale *= tamano / Mathf.Max(limites.size.x, limites.size.y, limites.size.z);
        go.transform.position += Vector3.up * (pos.y - Limites(go).min.y);
    }

    public static Bounds Limites(GameObject go)
    {
        var renders = go.GetComponentsInChildren<Renderer>();
        if (renders.Length == 0) return default;
        var b = renders[0].bounds;
        foreach (var r in renders) b.Encapsulate(r.bounds);
        return b;
    }

    // Modelo de un objeto (recogibles flotantes, mano del panda e iconos), centrado en el origen del padre.
    public static void ModeloObjeto(Transform padre, Objeto objeto, bool brillo)
    {
        Transform P(PrimitiveType t, Vector3 p, Vector3 e, Color c)
        {
            var pieza = JuegoSokoban.Pieza(t, padre, p, e, c);
            if (brillo) pieza.GetComponent<Renderer>().sharedMaterial = Mat(c, true);
            return pieza;
        }
        switch (objeto)
        {
            case Objeto.Hacha:
            case Objeto.Pico:
                Cinematicas.Herramienta(padre, objeto == Objeto.Hacha).localPosition = new Vector3(0, -0.3f, 0);
                break;
            case Objeto.Madera:
                P(PrimitiveType.Cylinder, Vector3.zero, new(0.2f, 0.28f, 0.2f), ObjMadera).localRotation = Quaternion.Euler(0, 30, 90);
                break;
            case Objeto.Piedra:
                Malla(padre, Guijarro(0), new(0, -0.12f, 0), new(0.38f, 0.38f, 0.34f), ObjPiedra, brillo);
                break;
            case Objeto.Cuerda:
                P(PrimitiveType.Cylinder, Vector3.zero, new(0.38f, 0.05f, 0.38f), ObjCuerda);
                P(PrimitiveType.Cylinder, new(0, 0.07f, 0), new(0.28f, 0.05f, 0.28f), ObjCuerda);
                break;
            case Objeto.Hierro:
                P(PrimitiveType.Cube, Vector3.zero, new(0.42f, 0.16f, 0.22f), ObjHierro);
                P(PrimitiveType.Cube, new(0, 0.14f, 0), new(0.3f, 0.12f, 0.18f), ObjHierro);
                break;
            case Objeto.Puente:
            case Objeto.PuenteColgante:
                for (int i = -1; i <= 1; i++) P(PrimitiveType.Cube, new(i * 0.13f, 0, 0), new(0.11f, 0.05f, 0.45f), ObjMadera);
                P(PrimitiveType.Cube, new(0, 0.03f, 0.12f), new(0.42f, 0.04f, 0.05f), ObjCuerda);
                P(PrimitiveType.Cube, new(0, 0.03f, -0.12f), new(0.42f, 0.04f, 0.05f), ObjCuerda);
                break;
            case Objeto.Llave:
                P(PrimitiveType.Cylinder, new(-0.15f, 0, 0), new(0.25f, 0.03f, 0.25f), ObjLlave).localRotation = Quaternion.Euler(90, 0, 0);
                P(PrimitiveType.Cube, new(0.1f, 0, 0), new(0.35f, 0.07f, 0.07f), ObjLlave);
                P(PrimitiveType.Cube, new(0.22f, -0.07f, 0), new(0.06f, 0.12f, 0.07f), ObjLlave);
                break;
            case Objeto.Tesoro: // bellota dorada: siempre brilla
                Malla(padre, CopaRedonda(), new(0, 0.02f, 0), new(0.26f, 0.34f, 0.26f), new(1f, 0.82f, 0.3f), true).localRotation = Quaternion.Euler(180, 0, 0);
                Malla(padre, CopaRedonda(), new(0, -0.02f, 0), new(0.3f, 0.16f, 0.3f), new(0.86f, 0.6f, 0.22f), true);
                P(PrimitiveType.Cylinder, new(0, 0.16f, 0), new(0.04f, 0.05f, 0.04f), new(0.6f, 0.4f, 0.18f));
                break;
        }
    }

    // Material u objeto flotante con brillo y una sombra circular en el piso.
    public static GameObject Recogible(Transform padre, Vector3 pos, Objeto objeto)
    {
        var raizObjeto = new GameObject("Recogible " + objeto).transform;
        raizObjeto.SetParent(padre);
        raizObjeto.position = pos;
        JuegoSokoban.Pieza(PrimitiveType.Cylinder, raizObjeto, new(0, 0.015f, 0), new(0.45f, 0.01f, 0.45f), Sombra);
        var flotante = new GameObject("Flotante").transform;
        flotante.SetParent(raizObjeto, false);
        flotante.gameObject.AddComponent<Flotante>().Altura = objeto == Objeto.Llave ? 0.7f : 0.55f;
        ModeloObjeto(flotante, objeto, true);
        return raizObjeto.gameObject;
    }
}
