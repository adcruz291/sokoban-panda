using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

// El compañero (otro animalito) y sus órdenes al estilo Brothers in Arms: mantener clic derecho o Q y apuntar muestra
// qué hará; al soltar, lo hace. Recoger, empujar una caja desde la cara apuntada, talar o romper (y craftear la
// herramienta si falta), agacharse para ayudarte a subir a una cornisa (v) o esperar en un lugar. F: "sígueme".
// Las reglas son las mismas del Tablero; el compañero solo es otra celda desde donde se actúa.
public partial class JuegoConcepto
{
    static readonly Color Orden = new(1f, 0.85f, 0.4f);
    Panda amigo;
    Companero companero;
    Transform anillo, manoAmigo;
    string nombreAmigo;
    Coroutine orden;
    readonly List<GameObject> enlaces = new();

    void CrearCompanero()
    {
        int skin = Progreso.Personaje == 0 ? 1 : 0; // con el panda viene el zorro; con cualquier otro, el panda
        nombreAmigo = Panda.Skins[skin].Nombre;
        var inicio = NavMesh.SamplePosition(panda.transform.position + new Vector3(-0.8f, 0, 0.6f), out var punto, 2f, NavMesh.AllAreas)
            ? punto.position : panda.transform.position;
        amigo = Panda.Crear(raiz, inicio, rts: true, skin);
        amigo.name = "Companero";
        companero = amigo.gameObject.AddComponent<Companero>();
        companero.Lider = panda.transform;
        anillo = JuegoSokoban.Pieza(PrimitiveType.Cylinder, raiz, Vector3.zero, new(0.9f, 0.02f, 0.9f), Orden);
        anillo.GetComponent<Renderer>().sharedMaterial = Bioma.Mat(Orden, true);
        anillo.gameObject.SetActive(false);
    }

    // Mantener clic derecho / Q: vista previa de la orden; al soltar se da. F: sígueme.
    void Ordenes()
    {
        var k = Keyboard.current;
        var m = Mouse.current;
        if (k == null) return;
        bool libre = !Ocupado && !gano && !EnMenu;
        if (k.fKey.wasPressedThisFrame && libre)
        {
            CancelarOrden();
            Decir("¡Voy contigo!");
        }
        bool apuntando = libre && (m?.rightButton.isPressed == true || k.qKey.isPressed);
        bool solto = libre && (m?.rightButton.wasReleasedThisFrame == true || k.qKey.wasReleasedThisFrame);
        var plan = apuntando || solto ? Apuntar() : null;
        anillo.gameObject.SetActive(apuntando && plan != null);
        if (apuntando)
        {
            if (plan is { } p)
            {
                anillo.position = Mundo(p.celda) + Vector3.up * 0.06f;
                hud.Indicacion = $"{nombreAmigo}: {p.texto} (suelta para ordenar)";
            }
            else hud.Indicacion = $"Apunta a algo para {nombreAmigo}";
        }
        if (!solto || plan is not { } elegido) return;
        CancelarOrden();
        Sonidos.Silbido();
        orden = StartCoroutine(Cumplir(elegido.accion()));
    }

    IEnumerator Cumplir(IEnumerator accion)
    {
        yield return accion;
        QuitarHerramientaAmigo();
        companero.Ocupado = false;
        orden = null;
    }

    void CancelarOrden()
    {
        if (orden != null) StopCoroutine(orden);
        orden = null;
        QuitarHerramientaAmigo();
        amigo.Restablecer();
        amigo.Agachado = false;
        companero.Ocupado = companero.Esperando = false;
    }

    void ReiniciarCompanero()
    {
        CancelarOrden();
        amigo.Empujando = false;
        companero.Pausar(false);
        companero.Alcanzar();
    }

    // Qué haría el compañero con lo que está bajo el mouse.
    ((int x, int y) celda, string texto, Func<IEnumerator> accion)? Apuntar()
    {
        if (Mouse.current == null || !Physics.Raycast(Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue()), out var hit, 300f)) return null;
        var c = ConstructorIslas.Celda(hit.point - hit.normal * 0.05f);
        char ch = tablero.Celda(c);
        if (tablero.Cajas.Contains(c))
        {
            // Empuja desde la cara apuntada; si se apunta la tapa, la aleja del panda.
            var d = ControlPanda.Cardinal(Mathf.Abs(hit.normal.y) > 0.7f ? Mundo(c) - panda.transform.position : -hit.normal);
            return (c, "empujar esta caja", () => OrdenEmpujar(c, d));
        }
        if (Tablero.Recogibles.Contains(ch)) return (c, $"recoger {Inventario.Nombre(Tablero.Objetos[ch])}", () => OrdenRecoger(c));
        if (Necesaria(ch) is Objeto h && h is Objeto.Hacha or Objeto.Pico)
        {
            string falta = tablero.Inventario.Cantidad(h) == 0 ? $" (craftea {Inventario.Nombre(h)})" : "";
            return (c, (ch == 't' ? "talar este pino" : "romper esto") + falta, () => OrdenRomper(c, h));
        }
        if (ch == 'v') return (c, "ayudarte a subir aquí", () => OrdenAupar(c));
        if (tablero.Caminable(c)) return (c, "ir aquí y esperar", () => OrdenIr(c));
        return null;
    }

    IEnumerator OrdenIr((int x, int y) c)
    {
        yield return companero.Ir(Mundo(c));
        if (!companero.Llego)
        {
            Decir("No puedo llegar ahí");
            yield break;
        }
        companero.Esperando = true;
        Decir("Espero aquí (F: sígueme)");
    }

    IEnumerator OrdenRecoger((int x, int y) c)
    {
        yield return companero.Ir(Mundo(c));
        if (!companero.Llego) Decir("No puedo llegar ahí");
        else if (tablero.Recoger(c) is Objeto objeto) Recogido(c, objeto, amigo, $"{nombreAmigo}: ");
    }

    IEnumerator OrdenEmpujar((int x, int y) c, (int x, int y) d)
    {
        var origen = Tablero.Mas(c, Tablero.Menos(d));
        if (!tablero.Caminable(origen) || tablero.Cajas.Contains(origen) || tablero.Altura(origen) != tablero.Altura(c))
        {
            Decir("No puedo empujarla desde ese lado");
            yield break;
        }
        yield return companero.Ir(Mundo(origen));
        if (!companero.Llego)
        {
            Decir("No llego a ese lado de la caja");
            yield break;
        }
        companero.Mirar(Mundo(c));
        while (Ocupado) yield return null; // el panda termina lo suyo primero
        if (!tablero.Empujar(origen, d, out bool alVacio))
        {
            Decir("No se mueve");
            yield break;
        }
        // Aparte: si llega otra orden, la caja termina de moverse igual.
        StartCoroutine(MoverCaja(c, Tablero.Mas(c, d), alVacio, amigo.transform, Mundo(c)));
        yield return null;
        while (Ocupado) yield return null;
    }

    IEnumerator OrdenRomper((int x, int y) c, Objeto h)
    {
        var receta = Inventario.Herramientas.First(r => r.Resultado == h);
        if (tablero.Inventario.Cantidad(h) == 0 && !tablero.Inventario.PuedeCraftear(receta))
        {
            Decir($"Para {Inventario.Nombre(h)} nos falta: {tablero.Inventario.Faltante(receta)}");
            yield break;
        }
        var junto = Tablero.Dirs.Select(d => Tablero.Mas(c, d))
            .Where(a => tablero.Caminable(a) && !tablero.Cajas.Contains(a) && tablero.Altura(a) == tablero.Altura(c) && !tablero.EsRampa(a, out _))
            .OrderBy(a => Vector3.Distance(Mundo(a), amigo.transform.position)).ToList();
        if (junto.Count == 0)
        {
            Decir("No llego a eso");
            yield break;
        }
        yield return companero.Ir(Mundo(junto[0]));
        if (!companero.Llego)
        {
            Decir("No llego a eso");
            yield break;
        }
        if (tablero.Inventario.Cantidad(h) == 0 && tablero.Inventario.Craftear(receta)) // la craftea él con la mochila común
        {
            Sonidos.Craftear();
            amigo.Celebrar();
            Decir($"¡Hice {Inventario.Nombre(h)}!");
            yield return new WaitForSeconds(0.8f);
        }
        companero.Mirar(Mundo(c));
        manoAmigo = Cinematicas.Herramienta(amigo.transform.GetChild(0), h == Objeto.Hacha);
        (manoAmigo.localPosition, manoAmigo.localRotation) = (new Vector3(0.33f, 0.42f, 0.12f), Panda.Reposo);
        amigo.Mano = manoAmigo;
        char antes = tablero.Celda(c);
        while (tablero.Celda(c) == antes && tablero.Inventario.Cantidad(h) > 0)
        {
            yield return amigo.Golpe(() => Impactar(c, tablero.Usar(c, tablero.Altura(c), h), amigo.transform.position));
            yield return new WaitForSeconds(0.15f);
        }
    }

    // Se pone al pie de la cornisa y se agacha; el jugador sube con Espacio (Aupar).
    IEnumerator OrdenAupar((int x, int y) c)
    {
        var pies = Tablero.Dirs.Select(d => Tablero.Mas(c, d))
            .Where(p => tablero.Caminable(p) && !tablero.Cajas.Contains(p) && tablero.Altura(c) - tablero.Altura(p) is 1 or 2 && !tablero.EsRampa(p, out _))
            .OrderBy(p => Vector3.Distance(Mundo(p), amigo.transform.position)).ToList();
        if (pies.Count == 0)
        {
            Decir("Por ahí no se sube");
            yield break;
        }
        var hacia = Mundo(c) - Mundo(pies[0]);
        hacia.y = 0;
        yield return companero.Ir(Mundo(pies[0]) + hacia * 0.25f);
        if (!companero.Llego)
        {
            Decir("No puedo llegar ahí");
            yield break;
        }
        companero.Mirar(Mundo(c));
        amigo.Agachado = true;
        companero.Esperando = true;
        Decir("Me agacho: ponte aquí y pulsa Espacio frente a la cornisa");
    }

    // Espacio frente a una cornisa: el compañero se agacha junto a la pared, el panda sube por su espalda y desde
    // arriba lo jala.
    IEnumerator Aupar((int x, int y) d)
    {
        Ocupado = true;
        cc.enabled = false;
        CancelarOrden();
        var hacia = new Vector3(d.x, 0, -d.y);
        Vector3 pie = Mundo(tablero.Panda), arriba = Mundo(Tablero.Mas(tablero.Panda, d));
        panda.transform.rotation = Quaternion.LookRotation(hacia);
        var junto = pie + hacia * 0.3f;
        if (Vector3.Distance(amigo.transform.position, junto) > 0.4f) yield return companero.Ir(junto);
        companero.Ocupado = true;
        companero.Pausar(true);
        amigo.transform.SetPositionAndRotation(junto, Quaternion.LookRotation(hacia));
        amigo.Agachado = true;
        yield return Arco(panda.transform, pie + hacia * 0.1f + Vector3.up * 0.55f, 0.3f, 0.4f); // a su espalda
        yield return new WaitForSeconds(0.15f);
        yield return Arco(panda.transform, arriba + Vector3.up * 0.05f, 0.35f, 0.5f); // a la cornisa
        tablero.Aupar(d);
        amigo.Agachado = false;
        panda.transform.rotation = Quaternion.LookRotation(-hacia); // se voltea y le da la mano
        panda.Saltito();
        yield return new WaitForSeconds(0.25f);
        yield return Arco(amigo.transform, arriba + hacia * 0.35f, 0.4f, 0.6f);
        companero.Pausar(false);
        companero.Ocupado = false;
        cc.enabled = true;
        Ocupado = false;
        hud.Avisar($"¡Arriba! {nombreAmigo} te ayudó a subir");
    }

    void QuitarHerramientaAmigo()
    {
        if (manoAmigo) Destroy(manoAmigo.gameObject);
        amigo.Mano = null;
    }

    void Decir(string texto) => hud.Avisar($"{nombreAmigo}: {texto}", 3f);

    // Los puentes no están en el NavMesh (se dibujan aparte y algunos se construyen jugando): un enlace por tramo
    // une las orillas para que el compañero cruce.
    void Enlazar()
    {
        foreach (var e in enlaces) Destroy(e);
        enlaces.Clear();
        foreach (var h in tablero.TodasLasCeldas().Where(c => tablero.Celda(c) == 'H'))
            foreach (var eje in new[] { (1, 0), (0, 1) })
            {
                var antes = Tablero.Mas(h, Tablero.Menos(eje));
                if (tablero.Celda(antes) == 'H' || !tablero.Caminable(antes)) continue; // solo desde el inicio del tramo
                var fin = h;
                while (tablero.Celda(Tablero.Mas(fin, eje)) == 'H') fin = Tablero.Mas(fin, eje);
                var despues = Tablero.Mas(fin, eje);
                if (tablero.Celda(despues) == 'H' || !tablero.Caminable(despues)) continue;
                var go = new GameObject("Enlace del puente");
                go.transform.SetParent(dinamicos, false);
                var enlace = go.AddComponent<NavMeshLink>();
                (enlace.startPoint, enlace.endPoint, enlace.width, enlace.bidirectional) = (Mundo(antes), Mundo(despues), 0.6f, true);
                enlace.UpdateLink();
                enlaces.Add(go);
            }
    }

    // Cajas, rocas, pinos talables y puertas recortan el NavMesh: el compañero los rodea.
    static void Obstaculo(GameObject go, Vector3 centro, Vector3 tamano)
    {
        var o = go.AddComponent<NavMeshObstacle>();
        (o.shape, o.center, o.size, o.carving) = (NavMeshObstacleShape.Box, centro, tamano * 0.95f, true);
    }
}
