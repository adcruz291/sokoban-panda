using System;
using System.Linq;
using UnityEngine;

// Interfaz IMGUI con estilo del bioma: textos de ayuda, inventario y menú desplegable de crafteo.
public partial class JuegoSokoban
{
    const float MenuSegundos = 6f, AnchoMenu = 360f, AltoReceta = 56f;
    bool menuAbierto;
    float menuHasta, menuAnim;
    GUIStyle estilo, estiloPanel, estiloInventario, estiloReceta, estiloRecetaGris, estiloCerrar;

    Objeto[] ObjetosConCantidad => Enum.GetValues(typeof(Objeto)).Cast<Objeto>().Where(o => inventario.Cantidad(o) > 0).ToArray();
    Rect RectInventario => new(Screen.width - 270, 10, 260, 40 + 24 * Mathf.Max(1, ObjetosConCantidad.Length));
    Rect RectMenu => new(Screen.width - AnchoMenu - 10, RectInventario.yMax + 6, AnchoMenu, 40 + AltoReceta * Inventario.Recetas.Length);

    void AbrirMenu()
    {
        menuAbierto = true;
        menuHasta = Time.time + MenuSegundos;
    }

    void ActualizarMenu()
    {
        if (menuAbierto && Time.time > menuHasta) menuAbierto = false;
        menuAnim = Mathf.MoveTowards(menuAnim, menuAbierto ? 1f : 0f, Time.deltaTime * 5f);
    }

    bool SobreInterfaz(Vector2 p)
    {
        var q = new Vector2(p.x, Screen.height - p.y); // Input System tiene el origen abajo; IMGUI arriba
        return RectInventario.Contains(q) || (menuAnim > 0f && RectMenu.Contains(q));
    }

    static Texture2D Fondo(Color c)
    {
        var t = new Texture2D(1, 1);
        t.SetPixel(0, 0, c);
        t.Apply();
        return t;
    }

    void CrearEstilos()
    {
        estilo = new GUIStyle(GUI.skin.label) { fontSize = 18, normal = { textColor = Color.white } };
        estiloPanel = new GUIStyle(GUI.skin.box) { normal = { background = Fondo(new Color(0.08f, 0.16f, 0.1f, 0.82f)) } };
        estiloInventario = new GUIStyle(estilo)
        {
            fontSize = 17, alignment = TextAnchor.UpperLeft, padding = new RectOffset(12, 12, 8, 8),
            normal = { background = Fondo(new Color(0.08f, 0.16f, 0.1f, 0.82f)), textColor = Color.white },
            hover = { background = Fondo(new Color(0.14f, 0.26f, 0.16f, 0.9f)), textColor = Color.white },
        };
        estiloReceta = new GUIStyle(GUI.skin.button)
        {
            fontSize = 16, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(12, 12, 4, 4), wordWrap = true,
            normal = { background = Fondo(new Color(0.28f, 0.55f, 0.25f)), textColor = Color.white },
            hover = { background = Fondo(new Color(0.36f, 0.68f, 0.3f)), textColor = Color.white },
            active = { background = Fondo(new Color(0.22f, 0.45f, 0.2f)), textColor = Color.white },
        };
        estiloRecetaGris = new GUIStyle(estiloReceta)
        {
            normal = { background = Fondo(new Color(0.25f, 0.27f, 0.25f, 0.9f)), textColor = new Color(0.75f, 0.75f, 0.75f) },
        };
        estiloRecetaGris.hover = estiloRecetaGris.normal;
        estiloRecetaGris.active = estiloRecetaGris.normal;
        estiloCerrar = new GUIStyle(estilo) { alignment = TextAnchor.MiddleCenter, hover = { textColor = new Color(1f, 0.6f, 0.5f) } };
    }

    void OnGUI()
    {
        if (estilo == null) CrearEstilos();

        GUI.Box(new Rect(10, 10, 760, 92), GUIContent.none, estiloPanel);
        GUI.Label(new Rect(20, 14, 740, 28), $"Nivel {nivel + 1}: {Niveles.Nombres[nivel]}    Empujes: {empujes}", estilo);
        GUI.Label(new Rect(20, 40, 740, 60),
            "Clic: mover · Clic/mantener en bloque: empujar · Clic en obstáculo: usar objeto\n" +
            $"Clic en el inventario: craftear · V: cámara ({(camara && camara.Siguiendo ? "seguir" : "vista general")}) · R: reiniciar · Esc: menú",
            estilo);

        var objetos = ObjetosConCantidad;
        var lista = objetos.Length == 0 ? "Inventario vacío"
            : "Inventario (clic: craftear)\n" + string.Join("\n", objetos.Select(o => $"  {Inventario.Nombre(o)}: {inventario.Cantidad(o)}"));
        if (GUI.Button(RectInventario, lista, estiloInventario))
        {
            if (menuAbierto) menuAbierto = false;
            else AbrirMenu();
        }

        if (menuAnim > 0f) DibujarMenu();

        string mensaje = completado
            ? (nivel + 1 < Niveles.Mapas.Length ? "¡Nivel completado! Clic para continuar." : "¡Ganaste! Clic para jugar de nuevo.")
            : reiniciar ? "El bloque cayó al abismo. Es necesario reiniciar el nivel (R)."
            : Time.time < avisoHasta ? aviso : null;
        if (mensaje != null)
        {
            var r = new Rect(Screen.width / 2f - 330, Screen.height - 70, 660, 46);
            GUI.Box(r, GUIContent.none, estiloPanel);
            GUI.Label(r, mensaje, new GUIStyle(estilo) { alignment = TextAnchor.MiddleCenter, fontSize = 20 });
        }
    }

    // Menú que se despliega hacia abajo (recorte animado) con todas las recetas.
    void DibujarMenu()
    {
        var r = RectMenu;
        if (r.Contains(Event.current.mousePosition)) menuHasta = Time.time + MenuSegundos; // con el cursor encima no se cierra
        GUI.BeginGroup(new Rect(r.x, r.y, r.width, r.height * menuAnim));
        GUI.Box(new Rect(0, 0, r.width, r.height), GUIContent.none, estiloPanel);
        GUI.Label(new Rect(12, 6, r.width - 50, 28), "Crafteo", estilo);
        if (GUI.Button(new Rect(r.width - 36, 4, 30, 30), "X", estiloCerrar)) menuAbierto = false;
        for (int i = 0; i < Inventario.Recetas.Length; i++)
        {
            var receta = Inventario.Recetas[i];
            bool puede = inventario.PuedeCraftear(receta);
            var texto = puede ? receta.ToString() : $"{receta}\nFalta: {inventario.Faltante(receta)}";
            if (GUI.Button(new Rect(10, 38 + i * AltoReceta, r.width - 20, AltoReceta - 6), texto, puede ? estiloReceta : estiloRecetaGris) &&
                puede && inventario.Craftear(receta))
                Avisar($"Crafteaste: {Inventario.Nombre(receta.Resultado)}");
        }
        GUI.EndGroup();
    }
}
