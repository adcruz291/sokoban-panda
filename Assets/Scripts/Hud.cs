using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

// HUD de los niveles de islas (UI Toolkit): título, mochila (materiales), barra rápida de 9 casillas (1-9),
// crafteo con tarjetas (←/→ + Enter o mouse), indicación de qué hacer con lo que hay enfrente y avisos.
[RequireComponent(typeof(UIDocument))]
public class Hud : MonoBehaviour
{
    static readonly Objeto[] Materiales = { Objeto.Madera, Objeto.Piedra, Objeto.Cuerda, Objeto.Hierro };

    Label titulo, aviso, indicacion, tesoros;
    VisualElement raiz, mochila, crafteo, tarjetas, barra;
    readonly List<VisualElement> casillas = new();
    Inventario actual;
    string clave;
    int elegida;
    string crafteables = ""; // recetas que se podían craftear al refrescar: si aparece una nueva, la mochila brilla
    float avisoHasta;
    (VisualElement icono, Vector2 desde, Vector2 hasta, float inicio, int casilla)? vuelo;

    public Action<Receta> AlCraftear;
    public Action<int> AlElegir;

    public string Titulo { set => titulo.text = value; }

    public string Tesoros
    {
        set
        {
            tesoros.text = value;
            tesoros.EnableInClassList("oculto", value == "");
        }
    }

    public string Indicacion
    {
        set
        {
            indicacion.text = value;
            indicacion.EnableInClassList("visible", value != "");
        }
    }

    public bool CrafteoAbierto => crafteo.ClassListContains("abierto");

    void OnEnable()
    {
        raiz = GetComponent<UIDocument>().rootVisualElement;
        raiz.styleSheets.Add(Resources.Load<StyleSheet>("Estilo"));
        raiz.AddToClassList("pantalla");
        var izquierda = Elemento(raiz, "panel", "arriba-izquierda");
        titulo = Etiqueta(izquierda, "titulo");
        tesoros = Etiqueta(izquierda, "tesoros");
        Etiqueta(izquierda, "ayuda").text =
            "WASD: mover · E (mantener): usar/romper · 1-9: elegir · C: craftear\n" +
            "Caja: camina contra ella · Shift + atrás: jalar · Espacio: subirte · R: reiniciar isla · Esc: menú\n" +
            "Clic derecho o Q (mantener y apuntar): orden a tu amigo · F: sígueme";
        mochila = new Button(AlternarCrafteo);
        mochila.AddToClassList("panel");
        mochila.AddToClassList("mochila");
        raiz.Add(mochila);
        crafteo = Elemento(raiz, "panel", "crafteo");
        var cabecera = Elemento(crafteo, "cabecera");
        Etiqueta(cabecera, "titulo").text = "Crafteo";
        Etiqueta(cabecera, "ayuda").text = "←/→ elegir · Enter craftear · C cerrar";
        tarjetas = Elemento(crafteo, "tarjetas");
        barra = Elemento(raiz, "barra");
        for (int i = 0; i < 9; i++)
        {
            int n = i;
            var casilla = Elemento(barra, "casilla");
            casilla.RegisterCallback<ClickEvent>(_ => AlElegir?.Invoke(n));
            casillas.Add(casilla);
        }
        indicacion = Etiqueta(raiz, "indicacion");
        aviso = Etiqueta(raiz, "aviso");
    }

    void Update()
    {
        aviso.EnableInClassList("visible", Time.time < avisoHasta);
        if (vuelo is not { } v) return;
        var (icono, desde, hasta, inicio, n) = v;
        float t = Mathf.Clamp01((Time.time - inicio) / 0.55f);
        var p = Vector2.Lerp(desde, hasta, t) + Vector2.down * Mathf.Sin(t * Mathf.PI) * 80f; // arco hacia arriba
        (icono.style.left, icono.style.top) = (p.x - 32, p.y - 32);
        if (t < 1f) return;
        icono.RemoveFromHierarchy();
        casillas[n].AddToClassList("pulso");
        casillas[n].schedule.Execute(() => casillas[n].RemoveFromClassList("pulso")).StartingIn(300);
        vuelo = null;
    }

    public void Avisar(string texto, float segundos = 2.5f)
    {
        aviso.text = texto;
        avisoHasta = Time.time + segundos;
    }

    // Solo se abre a pedido (C, I, Tab o clic en la mochila); abrirlo apaga el brillo.
    public void AlternarCrafteo()
    {
        crafteo.ToggleInClassList("abierto");
        mochila.RemoveFromClassList("brilla");
        clave = null;
    }

    public void Navegar(int delta)
    {
        elegida = (elegida + delta + Inventario.Herramientas.Length) % Inventario.Herramientas.Length;
        clave = null; // forzar redibujo
    }

    public void Confirmar() => AlCraftear?.Invoke(Inventario.Herramientas[elegida]);

    // El icono vuela desde su tarjeta hasta su casilla de la barra.
    public void Volar(Objeto objeto)
    {
        int n = Array.IndexOf(Tablero.DeMano, objeto), t = Array.FindIndex(Inventario.Herramientas, r => r.Resultado == objeto);
        if (n < 0 || t < 0 || t >= tarjetas.childCount) return;
        vuelo?.icono.RemoveFromHierarchy();
        var icono = new Image { image = Iconos.De(objeto) };
        icono.AddToClassList("volando");
        raiz.Add(icono);
        vuelo = (icono, tarjetas[t].worldBound.center, casillas[n].worldBound.center, Time.time, n);
    }

    // Se llama cada frame; solo reconstruye cuando cambia el inventario, la mano o la tarjeta elegida.
    public void Refrescar(Inventario inv, Objeto? enMano)
    {
        string nueva = inv.Clave() + enMano + elegida;
        if (inv == actual && nueva == clave) return;
        (actual, clave) = (inv, nueva);

        string ahora = string.Concat(Inventario.Herramientas.Select(r => inv.PuedeCraftear(r) ? "1" : "0"));
        if (!CrafteoAbierto && ahora.Where((c, i) => c == '1' && (i >= crafteables.Length || crafteables[i] == '0')).Any()) mochila.AddToClassList("brilla");
        if (!ahora.Contains('1')) mochila.RemoveFromClassList("brilla");
        crafteables = ahora;

        mochila.Clear();
        Etiqueta(mochila, "titulo").text = mochila.ClassListContains("brilla") ? "Mochila · C: ¡craftear!" : "Mochila (C)";
        var fila = Elemento(mochila, "fila");
        foreach (var m in Materiales.Where(m => inv.Cantidad(m) > 0))
            Contador(fila, m, $"{inv.Cantidad(m)}", "");
        if (fila.childCount == 0) Etiqueta(fila, "ayuda").text = "vacía";

        for (int i = 0; i < casillas.Count; i++)
        {
            var casilla = casillas[i];
            casilla.Clear();
            Etiqueta(casilla, "numero").text = $"{i + 1}";
            casilla.EnableInClassList("elegida", i < Tablero.DeMano.Length ? enMano == Tablero.DeMano[i] : enMano == null && i == Tablero.DeMano.Length);
            if (i >= Tablero.DeMano.Length) continue;
            var objeto = Tablero.DeMano[i];
            var icono = new Image { image = Iconos.De(objeto) };
            icono.AddToClassList("icono");
            icono.EnableInClassList("falta", inv.Cantidad(objeto) == 0);
            casilla.Add(icono);
            if (objeto is Objeto.Puente or Objeto.Llave && inv.Cantidad(objeto) > 0) Etiqueta(casilla, "cantidad").text = $"{inv.Cantidad(objeto)}";
            if (objeto is Objeto.Hacha or Objeto.Pico && inv.Cantidad(objeto) > 0) // durabilidad: una rayita por uso que le queda
            {
                var usos = Elemento(casilla, "durabilidad");
                for (int u = 0; u < Inventario.DurabilidadMaxima; u++) Elemento(usos, "uso").EnableInClassList("gastado", u >= inv.Durabilidad(objeto));
            }
        }

        tarjetas.Clear();
        for (int i = 0; i < Inventario.Herramientas.Length; i++)
        {
            var receta = Inventario.Herramientas[i];
            bool puede = inv.PuedeCraftear(receta);
            var tarjeta = Elemento(tarjetas, "tarjeta");
            tarjeta.EnableInClassList("elegida", i == elegida);
            tarjeta.EnableInClassList("bloqueada", !puede);
            var grande = new Image { image = Iconos.De(receta.Resultado) };
            grande.AddToClassList("icono-grande");
            tarjeta.Add(grande);
            Etiqueta(tarjeta, "nombre").text = Inventario.Nombre(receta.Resultado);
            var ingredientes = Elemento(tarjeta, "fila");
            foreach (var (objeto, cantidad) in receta.Costo)
                Contador(ingredientes, objeto, $"{inv.Cantidad(objeto)}/{cantidad}", inv.Cantidad(objeto) >= cantidad ? "alcanza" : "falta");
            var boton = new Button(() => AlCraftear?.Invoke(receta)) { text = puede ? "Craftear" : "Te falta material" };
            boton.AddToClassList("boton-craftear");
            boton.SetEnabled(puede);
            tarjeta.Add(boton);
        }
    }

    static void Contador(VisualElement padre, Objeto objeto, string texto, string clase)
    {
        var item = Elemento(padre, "contador");
        var icono = new Image { image = Iconos.De(objeto) };
        icono.AddToClassList("icono-chico");
        item.Add(icono);
        var l = Etiqueta(item, "cuenta");
        l.text = texto;
        if (clase != "") l.AddToClassList(clase);
    }

    static VisualElement Elemento(VisualElement padre, params string[] clases)
    {
        var e = new VisualElement();
        foreach (var c in clases) e.AddToClassList(c);
        padre.Add(e);
        return e;
    }

    static Label Etiqueta(VisualElement padre, string clase)
    {
        var l = new Label();
        if (clase != "") l.AddToClassList(clase);
        padre.Add(l);
        return l;
    }
}
