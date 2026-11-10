using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Juego de los niveles de islas (nivel concepto y "Sube la montaña", según Seleccion.NivelIslas): une el Tablero
// (reglas) con su vista. El terreno es estático (ConstructorIslas); aquí se dibuja lo que cambia (cajas, pinos
// talables, rocas, puertas, cerraduras, cañones y puentes, recogibles, placas) y se animan las acciones.
[RequireComponent(typeof(Hud))]
public partial class JuegoConcepto : MonoBehaviour
{
    const float AltitudCumbre = 18f;
    static readonly Color Caja = new(0.95f, 0.66f, 0.38f), Franja = new(0.8f, 0.5f, 0.28f), Placa = new(0.94f, 0.5f, 0.48f),
        PlacaActiva = new(0.5f, 0.84f, 0.55f), Puerta = new(0.7f, 0.56f, 0.86f), Cerradura = new(0.9f, 0.72f, 0.32f),
        Oscuro = new(0.3f, 0.24f, 0.2f), Salida = new(1f, 0.86f, 0.4f), Liston = new(0.94f, 0.4f, 0.4f),
        Equipable = new(0.45f, 0.85f, 0.45f), EnMochila = new(1f, 0.82f, 0.35f), Falta = new(0.94f, 0.94f, 0.94f),
        NieblaCumbre = new(0.9f, 0.93f, 0.97f);

    [Tooltip("Flora del SimpleNaturePack (las asigna CrearEscena)")] public GameObject[] flora;

    NivelIslas nivel;
    Tablero tablero, alEntrar;
    Transform raiz, dinamicos, enMano;
    Panda panda;
    ControlPanda control;
    CharacterController cc;
    CamaraRTS camara;
    Hud hud;
    readonly Dictionary<(int x, int y), GameObject> vista = new();
    readonly Dictionary<(int x, int y), Transform> cajas = new();
    readonly List<(Renderer anillo, Objeto herramienta)> marcadores = new();
    List<(int x, int y)> placasYPuertas;
    int isla;
    bool gano, golpeando;

    public bool Ocupado { get; private set; }
    public bool EnMenu => hud.CrafteoAbierto;

    void Start()
    {
        nivel = Niveles.DeIslas[Mathf.Clamp(Seleccion.NivelIslas, 0, Niveles.DeIslas.Length - 1)];
        tablero = new Tablero(nivel.Mapa, nivel.Altura);
        alEntrar = tablero.Copia();
        isla = tablero.Isla(tablero.Panda);
        placasYPuertas = tablero.TodasLasCeldas().Where(c => tablero.Celda(c) is 'T' or 'r' or 'a' or 'y' or 'D').ToList();
        raiz = ConstructorIslas.Terreno(tablero, flora);
        dinamicos = new GameObject("Dinamicos").transform;
        dinamicos.SetParent(raiz);
        panda = Panda.Crear(raiz, Mundo(tablero.Panda), rts: false, Progreso.Personaje);
        cc = panda.GetComponent<CharacterController>();
        control = panda.gameObject.AddComponent<ControlPanda>();
        control.Juego = this;
        CrearCompanero();
        camara = Camera.main.GetComponent<CamaraRTS>();
        camara.Configurar(panda.transform, new Vector3(tablero.Ancho / 2f, 0, -tablero.Alto / 2f), Mathf.Max(tablero.Ancho, tablero.Alto) * 0.5f, 58f);
        hud = GetComponent<Hud>();
        hud.AlCraftear = Craftear;
        hud.AlElegir = Elegir;
        hud.Titulo = Titulo(tablero.Panda);
        hud.Tesoros = TextoTesoros();
        DibujarTodo();
        Enlazar();
    }

    void Update()
    {
        var k = Keyboard.current;
        if (k != null && k.escapeKey.wasPressedThisFrame)
        {
            SceneManager.LoadScene(Seleccion.EscenaMenu);
            return;
        }
        if (k != null && k.rKey.wasPressedThisFrame) Reiniciar();
        if (k != null && (k.cKey.wasPressedThisFrame || k.iKey.wasPressedThisFrame || k.tabKey.wasPressedThisFrame)) hud.AlternarCrafteo();
        if (k != null && EnMenu)
        {
            if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) hud.Navegar(-1);
            if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) hud.Navegar(1);
            if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) hud.Confirmar();
        }
        hud.Refrescar(tablero.Inventario, tablero.Equipada);
        marcadores.RemoveAll(m => !m.anillo);
        foreach (var (anillo, herramienta) in marcadores) // verde: en la mano · amarillo: en la mochila · blanco: falta craftearla
            anillo.sharedMaterial = Bioma.Mat(tablero.Equipada == herramienta ? Equipable : tablero.Inventario.Cantidad(herramienta) > 0 ? EnMochila : Falta, true);
        hud.Indicacion = Ocupado || gano || EnMenu ? "" : Indicacion(Tablero.Mas(tablero.Panda, control.Mirada));
        RenderSettings.fogColor = Color.Lerp(Bioma.Niebla, NieblaCumbre, panda.transform.position.y / AltitudCumbre); // el aire se aclara al subir
        Ordenes();
        if (Ocupado || gano) return;

        var c = ConstructorIslas.Celda(panda.transform.position);
        tablero.Panda = c;
        tablero.SobreCaja = cajas.ContainsKey(c) && panda.transform.position.y > tablero.Altura(c) + 0.5f;
        if (tablero.Recoger() is Objeto objeto) Recogido(c, objeto, panda, "");
        if (tablero.Isla(c) is int i && i >= 0 && i != isla) // entró a otra isla: R vuelve aquí
        {
            isla = i;
            alEntrar = tablero.Copia();
            hud.Titulo = Titulo(c);
        }
        if (tablero.Gano)
        {
            gano = true;
            panda.Celebrar();
            Sonidos.Victoria();
            hud.Avisar($"¡Completaste {nivel.Nombre}! Esc para volver al menú", 9999f);
        }
        if (panda.transform.position.y < -3f) Reiniciar(); // red de seguridad: los límites deberían impedir caer
    }

    // Lo recogió el panda o el compañero (quien dice de quién es el aviso).
    void Recogido((int x, int y) c, Objeto objeto, Panda quien, string prefijo)
    {
        Dibujar(c);
        quien.Saltito();
        Sonidos.Recoger(objeto);
        if (objeto == Objeto.Tesoro)
        {
            Progreso.Registrar(nivel.Nombre, c);
            hud.Tesoros = TextoTesoros();
            hud.Avisar($"{prefijo}¡Tesoro! Llevas {Progreso.TotalTesoros()} (desbloquean personajes en el menú)", 3.5f);
        }
        else hud.Avisar($"{prefijo}+1 {Inventario.Nombre(objeto)}");
    }

    string TextoTesoros()
    {
        int total = nivel.Mapa.Sum(fila => fila.Count(ch => ch == '$'));
        return total == 0 ? "" : $"Tesoros {Progreso.Encontrados(nivel.Nombre).Count}/{total}";
    }

    string Titulo((int x, int y) c) => nivel.NombreEn(c) is string isla ? $"{nivel.Nombre} · {isla}" : nivel.Nombre;

    public bool CajaEnfrente((int x, int y) d) => !tablero.SobreCaja && tablero.Cajas.Contains(Tablero.Mas(tablero.Panda, d));

    public void Empujar((int x, int y) d)
    {
        var b = Tablero.Mas(tablero.Panda, d);
        if (tablero.Empujar(d, out bool alVacio)) StartCoroutine(MoverCaja(b, Tablero.Mas(b, d), alVacio, panda.transform, Mundo(b)));
    }

    public bool Jalar((int x, int y) d)
    {
        var antes = tablero.Panda;
        if (!tablero.Jalar(d)) return false;
        StartCoroutine(MoverCaja(Tablero.Mas(antes, d), antes, false, panda.transform, Mundo(tablero.Panda)));
        return true;
    }

    public void Subir((int x, int y) d)
    {
        if (tablero.Subir(d)) StartCoroutine(Saltar(Mundo(tablero.Panda) + Vector3.up));
        else if (tablero.PuedeAupar(d)) StartCoroutine(Aupar(d));
    }

    // E presionada. Frente a algo que se rompe y con la herramienta en la mano: golpes en ciclo (devuelve true para que
    // el panda no camine). Si no, al pulsar E se usa lo que esté en la mano (puente, llave) o se explica qué falta.
    public bool Accion((int x, int y) d, bool recienPulsada)
    {
        var frente = Tablero.Mas(tablero.Panda, d);
        if (Necesaria(tablero.Celda(frente)) is Objeto h && h is Objeto.Hacha or Objeto.Pico && tablero.Equipada == h && vista.ContainsKey(frente))
        {
            if (!golpeando) StartCoroutine(Golpear(frente, d));
            return true;
        }
        if (recienPulsada) Usar(d);
        return golpeando;
    }

    void Usar((int x, int y) d)
    {
        var c = Tablero.Mas(tablero.Panda, d);
        var (uso, herramienta, celdas) = tablero.Usar(d);
        switch (uso)
        {
            case Uso.SinEquipar:
                hud.Avisar($"Elige {Inventario.Nombre(herramienta)} en la barra (tecla {System.Array.IndexOf(Tablero.DeMano, herramienta) + 1})");
                break;
            case Uso.FaltaHerramienta:
                hud.Avisar(herramienta == Objeto.Llave ? "Necesitas la llave" : $"Necesitas: {Inventario.Nombre(herramienta)} (C para craftear)");
                break;
            case Uso.Puente:
                StartCoroutine(ConstruirPuente(celdas, tablero.Panda));
                break;
            case Uso.Abrir:
                Dibujar(c);
                ActualizarMano();
                hud.Avisar("¡Cerradura abierta!");
                break;
        }
    }

    // Un golpe: el panda alza la herramienta y, en el impacto, el Tablero suma daño; al tercero se rompe.
    IEnumerator Golpear((int x, int y) c, (int x, int y) d)
    {
        golpeando = true;
        panda.transform.rotation = Quaternion.LookRotation(new Vector3(d.x, 0, -d.y));
        yield return panda.Golpe(() => Impactar(c, tablero.Usar(d), panda.transform.position));
        yield return new WaitForSeconds(0.1f); // respiro entre golpes
        golpeando = false;
    }

    // El golpe de una herramienta (del panda o del compañero) ya aplicado en el Tablero: sonido, grietas o se rompe.
    void Impactar((int x, int y) c, (Uso uso, Objeto herramienta, List<(int x, int y)> celdas) r, Vector3 desde)
    {
        var (uso, herramienta, _) = r;
        if (uso is not (Uso.Golpe or Uso.Talar or Uso.Picar) || !vista.TryGetValue(c, out var go)) return;
        var objetivo = go.GetComponent<Destructible>();
        Sonidos.Golpe(herramienta == Objeto.Hacha);
        if (uso == Uso.Golpe)
        {
            objetivo.Golpe(tablero.Danio(c), desde);
            return;
        }
        vista.Remove(c); // el destructible se anima y se destruye solo
        StartCoroutine(objetivo.Romper(desde));
        Dibujar(c); // tocón o nada
        if (tablero.Inventario.Cantidad(herramienta) == 0) // se gastó con este golpe
        {
            Sonidos.Rota();
            ActualizarMano();
            hud.Avisar($"¡Se rompió {Inventario.Nombre(herramienta)}! Craftea otro con C", 4f);
        }
        else hud.Avisar(uso == Uso.Talar ? "+2 Madera" : "+1 Piedra");
    }

    // Desliza la caja (y a quien empuja o jala: panda o compañero); si su destino es más bajo cae, y si es el vacío se pierde.
    IEnumerator MoverCaja((int x, int y) desde, (int x, int y) hasta, bool alVacio, Transform quien, Vector3 destino)
    {
        Ocupado = true;
        bool esPanda = quien == panda.transform;
        if (esPanda) cc.enabled = false;
        else companero.Pausar(true);
        var animado = quien.GetComponent<Panda>();
        animado.Empujando = true;
        var caja = cajas[desde];
        cajas.Remove(desde);
        Vector3 p0 = quien.position, c0 = caja.position, c1 = new(hasta.x, c0.y, -hasta.y);
        for (float t = 0; t < 1f; t += Time.deltaTime / 0.3f)
        {
            float suave = Mathf.SmoothStep(0, 1, t);
            quien.position = Vector3.Lerp(p0, destino, suave);
            caja.position = Vector3.Lerp(c0, c1, suave);
            yield return null;
        }
        quien.position = destino;
        caja.position = c1;
        float suelo = alVacio ? -15f : tablero.Altura(hasta) + 0.48f;
        for (float v = 0; caja.position.y > suelo + 0.001f;)
        {
            v += 25f * Time.deltaTime;
            caja.position = new Vector3(c1.x, Mathf.Max(suelo, caja.position.y - v * Time.deltaTime), c1.z);
            yield return null;
        }
        if (alVacio)
        {
            Destroy(caja.gameObject);
            hud.Avisar("La caja cayó al vacío. R para reiniciar la isla");
        }
        else
        {
            cajas[hasta] = caja;
            Sonidos.Caja();
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.15f) // rebote al asentarse
            {
                float k = Mathf.Sin(t * Mathf.PI) * 0.08f;
                caja.localScale = new Vector3(0.96f + k, 0.96f - k, 0.96f + k);
                yield return null;
            }
            caja.localScale = Vector3.one * 0.96f;
        }
        foreach (var c in placasYPuertas) Dibujar(c);
        if (esPanda) cc.enabled = true;
        else companero.Pausar(false);
        animado.Empujando = false;
        Ocupado = false;
    }

    IEnumerator Saltar(Vector3 destino)
    {
        Ocupado = true;
        cc.enabled = false;
        yield return Arco(panda.transform, destino, 0.25f, 0.6f);
        cc.enabled = true;
        Ocupado = false;
    }

    // Salto en arco de "quien" hasta "destino".
    static IEnumerator Arco(Transform quien, Vector3 destino, float segundos, float alto)
    {
        var origen = quien.position;
        for (float t = 0; t < 1f; t += Time.deltaTime / segundos)
        {
            quien.position = Vector3.Lerp(origen, destino, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * alto;
            yield return null;
        }
        quien.position = destino;
    }

    IEnumerator ConstruirPuente(List<(int x, int y)> celdas, (int x, int y) desde)
    {
        Ocupado = true;
        ActualizarMano(); // el puente se gastó
        var animacion = new GameObject("Construyendo").transform;
        Sonidos.Puente();
        yield return Cinematicas.Puente(camara, animacion, celdas.Select(Mundo).ToList(), Mundo(desde), false);
        Destroy(animacion.gameObject);
        foreach (var c in celdas) Dibujar(c);
        Enlazar();
        hud.Avisar("¡Construiste un puente!");
        Ocupado = false;
    }

    void Reiniciar()
    {
        StopAllCoroutines();
        tablero = alEntrar.Copia();
        Ocupado = gano = golpeando = false;
        camara.Soltar();
        panda.Restablecer();
        DibujarTodo();
        ActualizarMano();
        cc.enabled = false;
        panda.transform.position = Mundo(tablero.Panda) + Vector3.up * ((tablero.SobreCaja ? 1f : 0f) + 0.05f);
        panda.Empujando = false;
        cc.enabled = true;
        ReiniciarCompanero();
        Enlazar();
        hud.Avisar("Isla reiniciada");
    }

    void DibujarTodo()
    {
        foreach (var go in vista.Values) Destroy(go);
        foreach (var caja in cajas.Values) Destroy(caja.gameObject);
        vista.Clear();
        cajas.Clear();
        foreach (var c in tablero.TodasLasCeldas()) Dibujar(c);
        foreach (var c in tablero.Cajas)
        {
            var caja = Bioma.Malla(dinamicos, Bioma.CajaRedonda(), Mundo(c) + Vector3.up * 0.48f, Vector3.one * 0.96f, Caja);
            caja.gameObject.AddComponent<BoxCollider>();
            Obstaculo(caja.gameObject, Vector3.zero, Vector3.one);
            Bioma.Refuerzos(caja, tablero.ColorCaja(c) is char color and not '\0' ? DeColor(color) : Franja);
            cajas[c] = caja;
        }
    }

    // Dibuja (o redibuja) lo que hay en la celda según el Tablero.
    void Dibujar((int x, int y) c)
    {
        if (vista.Remove(c, out var viejo)) Destroy(viejo);
        char ch = tablero.Celda(c);
        var pos = Mundo(c);
        Transform go = null;
        Transform Nuevo(string nombre, Vector3 tamanoColision)
        {
            var t = new GameObject(nombre).transform;
            t.SetParent(dinamicos);
            t.position = pos;
            if (tamanoColision != Vector3.zero)
            {
                var col = t.gameObject.AddComponent<BoxCollider>();
                (col.center, col.size) = (Vector3.up * tamanoColision.y / 2, tamanoColision);
                Obstaculo(t.gameObject, col.center, col.size); // el compañero los rodea
            }
            return t;
        }
        void Rompible(Transform objeto, float altoMarcador, Objeto herramienta, bool pino, Color astillas)
        {
            Marcador(objeto, altoMarcador, herramienta);
            var d = objeto.gameObject.AddComponent<Destructible>();
            (d.EsPino, d.ColorAstillas) = (pino, astillas);
        }
        switch (ch)
        {
            case 't':
                go = Nuevo("Pino talable", new(0.9f, 2f, 0.9f));
                Bioma.CrearPinoTalable(go);
                Rompible(go, 2.1f, Objeto.Hacha, true, Bioma.ObjMadera);
                break;
            case 'o':
                go = Nuevo("Roca", new(0.95f, 1f, 0.95f));
                Bioma.CrearRocaRompible(go);
                Rompible(go, 1.5f, Objeto.Pico, false, Bioma.RocaRompible);
                break;
            case '%':
                go = Nuevo("Muro agrietado", new(1f, 1f, 1f));
                var muro = new GameObject("Modelo").transform;
                muro.SetParent(go, false);
                Bioma.Malla(muro, Bioma.CajaRedonda(), new(0, 0.5f, 0), Vector3.one * 0.98f, Bioma.Ruina * 0.88f);
                JuegoSokoban.Pieza(PrimitiveType.Cube, muro, new(0, 0.5f, 0), new(1.02f, 0.06f, 1.02f), Oscuro).localRotation = Quaternion.Euler(0, 45, 25);
                Rompible(go, 1.6f, Objeto.Pico, false, Bioma.Ruina);
                break;
            case 'u':
                go = Nuevo("Tocon", Vector3.zero);
                Bioma.CrearTocon(go);
                break;
            case 'D' when !tablero.PuertaAbierta(tablero.Isla(c)):
                go = Nuevo("Puerta", new(1f, 1.2f, 1f));
                Bioma.Malla(go, Bioma.CajaRedonda(), new(0, 0.6f, 0), new(1f, 1.2f, 0.3f), Puerta).localRotation = Orientacion(c);
                break;
            case 'L':
                go = Nuevo("Cerradura", new(1f, 1.2f, 1f));
                var reja = Bioma.Malla(go, Bioma.CajaRedonda(), new(0, 0.6f, 0), new(1f, 1.2f, 0.3f), Cerradura);
                reja.localRotation = Orientacion(c);
                JuegoSokoban.Pieza(PrimitiveType.Cube, reja, Vector3.zero, new(0.15f, 0.25f, 1.1f), Oscuro);
                break;
            case '~': // cañón sin puente: un límite invisible
                go = Nuevo("Canon", Vector3.zero);
                go.gameObject.layer = 2;
                var limite = go.gameObject.AddComponent<BoxCollider>();
                (limite.center, limite.size) = (Vector3.up, new Vector3(1, 10, 1));
                break;
            case 'H':
                go = Nuevo("Puente", Vector3.zero);
                var piso = go.gameObject.AddComponent<BoxCollider>();
                (piso.center, piso.size) = (Vector3.down * 0.1f, new Vector3(1, 0.2f, 1));
                bool enX = tablero.Celda((c.x - 1, c.y)) != ' ' || tablero.Celda((c.x + 1, c.y)) != ' ';
                for (int i = -1; i <= 1; i++)
                    JuegoSokoban.Pieza(PrimitiveType.Cube, go, enX ? new(i * 0.32f, -0.03f, 0) : new(0, -0.03f, i * 0.32f),
                        enX ? new(0.28f, 0.06f, 1f) : new(1f, 0.06f, 0.28f), Bioma.ObjMadera);
                foreach (float lado in new[] { -0.48f, 0.48f })
                    JuegoSokoban.Pieza(PrimitiveType.Cylinder, go, enX ? new(0, 0.5f, lado) : new(lado, 0.5f, 0), new(0.04f, 0.5f, 0.04f), Bioma.ObjCuerda)
                        .localRotation = enX ? Quaternion.Euler(0, 0, 90) : Quaternion.Euler(90, 0, 0);
                foreach (int paso in new[] { -1, 1 }) // postes donde el puente toca tierra
                {
                    var vecino = enX ? (c.x + paso, c.y) : (c.x, c.y + paso);
                    if (tablero.Celda(vecino) == 'H') continue;
                    foreach (float lado in new[] { -0.48f, 0.48f })
                        JuegoSokoban.Pieza(PrimitiveType.Cylinder, go, enX ? new(paso * 0.45f, 0.35f, lado) : new(lado, 0.35f, -paso * 0.45f), new(0.09f, 0.45f, 0.09f), Bioma.Tronco);
                }
                break;
            case 'T' or 'r' or 'a' or 'y':
                go = Nuevo("Placa", Vector3.zero);
                JuegoSokoban.Pieza(PrimitiveType.Cylinder, go, new(0, 0.02f, 0), new(0.8f, 0.02f, 0.8f), tablero.PlacaCubierta(c) ? PlacaActiva : Placa);
                if (ch != 'T') JuegoSokoban.Pieza(PrimitiveType.Cylinder, go, new(0, 0.035f, 0), new(0.5f, 0.02f, 0.5f), DeColor(char.ToUpper(ch)));
                break;
            case 'E':
                go = Nuevo("Salida", Vector3.zero);
                JuegoSokoban.Pieza(PrimitiveType.Cylinder, go, new(0, 0.02f, 0), new(0.75f, 0.02f, 0.75f), Salida);
                JuegoSokoban.Pieza(PrimitiveType.Cylinder, go, new(0.3f, 0.6f, 0.3f), new(0.05f, 0.6f, 0.05f), Bioma.Tronco);
                JuegoSokoban.Pieza(PrimitiveType.Cube, go, new(0.5f, 1f, 0.3f), new(0.4f, 0.25f, 0.03f), Liston);
                break;
            default:
                if (Tablero.Recogibles.Contains(ch)) go = Bioma.Recogible(dinamicos, pos, Tablero.Objetos[ch]).transform;
                break;
        }
        if (go) vista[c] = go.gameObject;
    }

    void Craftear(Receta receta)
    {
        if (!tablero.Inventario.Craftear(receta)) return;
        hud.Volar(receta.Resultado);
        Sonidos.Craftear();
        panda.Celebrar();
        Equipar(receta.Resultado); // lo recién crafteado va directo a la mano
        hud.Avisar(receta.Resultado switch
        {
            Objeto.Hacha => "¡Hacha lista! Mantén E frente a un pino con marcador",
            Objeto.Pico => "¡Pico listo! Mantén E frente a una roca con marcador",
            _ => $"¡{Inventario.Nombre(receta.Resultado)} listo! Pulsa E frente a un cañón",
        }, 4f);
    }

    // Tecla 1-9 o clic en la barra. Las casillas 1-4 son Hacha, Pico, Puente y Llave; el resto, manos vacías.
    public void Elegir(int casilla)
    {
        Objeto? h = casilla < Tablero.DeMano.Length ? Tablero.DeMano[casilla] : null;
        if (h is Objeto o && tablero.Inventario.Cantidad(o) == 0)
        {
            hud.Avisar($"Aún no tienes {Inventario.Nombre(o)}" + (o == Objeto.Llave ? "" : " (C para craftear)"));
            return;
        }
        Equipar(h);
    }

    void Equipar(Objeto? objeto)
    {
        if (tablero.Equipar(objeto)) ActualizarMano();
    }

    // El panda lleva en la mano derecha lo que está elegido en la barra.
    void ActualizarMano()
    {
        if (enMano) Destroy(enMano.gameObject);
        panda.Mano = null;
        if (tablero.Equipada is not Objeto h) return;
        if (h is Objeto.Hacha or Objeto.Pico) enMano = Cinematicas.Herramienta(panda.transform.GetChild(0), h == Objeto.Hacha);
        else
        {
            enMano = new GameObject("En la mano").transform;
            enMano.SetParent(panda.transform.GetChild(0), false);
            var modelo = new GameObject("Modelo").transform;
            modelo.SetParent(enMano, false);
            (modelo.localPosition, modelo.localScale) = (new Vector3(0, 0.3f, 0.05f), Vector3.one * 0.7f);
            Bioma.ModeloObjeto(modelo, h, false);
        }
        (enMano.localPosition, enMano.localRotation) = (new Vector3(0.33f, 0.42f, 0.12f), Panda.Reposo);
        panda.Mano = enMano;
    }

    // Icono flotante con la herramienta que destruye el objeto; el color del anillo se actualiza en Update.
    void Marcador(Transform objeto, float alto, Objeto herramienta)
    {
        var m = new GameObject("Marcador").transform;
        m.SetParent(objeto, false);
        m.gameObject.AddComponent<Flotante>().Altura = alto;
        var anillo = JuegoSokoban.Pieza(PrimitiveType.Cylinder, m, Vector3.zero, new(0.6f, 0.03f, 0.6f), Falta).GetComponent<Renderer>();
        var icono = Cinematicas.Herramienta(m, herramienta == Objeto.Hacha);
        (icono.localPosition, icono.localRotation) = (new Vector3(0, 0.08f, 0), Quaternion.Euler(0, 0, -20f));
        marcadores.Add((anillo, herramienta));
    }

    static Color DeColor(char caja) => caja switch { 'R' => new(0.92f, 0.42f, 0.4f), 'A' => new(0.42f, 0.62f, 0.92f), _ => new(0.98f, 0.82f, 0.32f) };

    static Objeto? Necesaria(char ch) => ch switch { 't' => Objeto.Hacha, 'o' or '%' => Objeto.Pico, '~' => Objeto.Puente, 'L' => Objeto.Llave, _ => null };

    // Qué hacer con lo que hay enfrente del panda.
    string Indicacion((int x, int y) frente)
    {
        if (tablero.Cajas.Contains(frente))
            return tablero.SobreCaja ? "" : "Caja: camina contra ella para empujar · Shift + atrás: jalar · Espacio: subirte";
        char ch = tablero.Celda(frente);
        if (Necesaria(ch) is not Objeto h) return "";
        string accion = ch switch { 't' => "talar el pino", 'o' => "romper la roca", '%' => "romper el muro", '~' => "construir un puente", _ => "abrir la cerradura" };
        if (tablero.Inventario.Cantidad(h) == 0)
            return h == Objeto.Llave ? "Necesitas la llave" : $"Para {accion} necesitas {Inventario.Nombre(h)}: craftéalo con C";
        if (tablero.Equipada != h) return $"{System.Array.IndexOf(Tablero.DeMano, h) + 1}: elige {Inventario.Nombre(h)} para {accion}";
        return h is Objeto.Hacha or Objeto.Pico ? $"Mantén E: {accion}" : $"E: {accion}";
    }

    // Las puertas cruzan el pasillo: si hay paredes arriba/abajo el pasillo es horizontal.
    Quaternion Orientacion((int x, int y) c) =>
        tablero.Caminable((c.x, c.y - 1)) || tablero.Caminable((c.x, c.y + 1)) ? Quaternion.identity : Quaternion.Euler(0, 90, 0);

    Vector3 Mundo((int x, int y) c) => ConstructorIslas.Mundo(tablero, c);
}
