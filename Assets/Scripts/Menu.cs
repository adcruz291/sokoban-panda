using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

// Menú de inicio (UI Toolkit): elegir nivel y personaje. De fondo, la primera isla con el personaje elegido y la
// cámara girando. Los personajes se desbloquean con los tesoros de las islas saltables.
[RequireComponent(typeof(UIDocument))]
public class Menu : MonoBehaviour
{
    [Tooltip("Flora del SimpleNaturePack (las asigna CrearEscena)")] public GameObject[] flora;
    Vector3 centro, inicio;
    Transform personaje;
    Label nombre, estado;
    int vista;

    void Start()
    {
        var tablero = new Tablero(Niveles.Concepto.Mapa, Niveles.Concepto.Altura);
        ConstructorIslas.Terreno(tablero, flora);
        inicio = ConstructorIslas.Mundo(tablero, tablero.Panda);
        centro = inicio + new Vector3(1.5f, 0.5f, -0.5f);

        var raiz = GetComponent<UIDocument>().rootVisualElement;
        raiz.styleSheets.Add(Resources.Load<StyleSheet>("Estilo"));
        var panel = new VisualElement();
        panel.AddToClassList("panel");
        panel.AddToClassList("menu");
        raiz.Add(panel);
        panel.Add(Clase(new Label("Sokoban Panda"), "titulo"));
        panel.Add(Clase(new Label("Aventura en el bosque de la montaña"), "subtitulo"));
        for (int i = 0; i < Niveles.DeIslas.Length; i++)
        {
            int n = i;
            panel.Add(Clase(new Button(() =>
            {
                Seleccion.NivelIslas = n;
                SceneManager.LoadScene(Seleccion.EscenaConcepto);
            }) { text = n == 0 ? "Nivel concepto" : Niveles.DeIslas[n].Nombre }, "opcion"));
        }
        for (int i = 0; i < Niveles.Nombres.Length; i++)
        {
            int n = i;
            panel.Add(Clase(new Button(() =>
            {
                Seleccion.NivelClasico = n;
                SceneManager.LoadScene(Seleccion.EscenaClasicos);
            }) { text = $"Clásico {n + 1}: {Niveles.Nombres[n]}" }, "opcion", "secundaria"));
        }
        panel.Add(Clase(new Button(Application.Quit) { text = "Salir" }, "opcion", "secundaria"));

        var carrusel = Clase(new VisualElement(), "panel", "personajes");
        raiz.Add(carrusel);
        carrusel.Add(Clase(new Label("Personaje"), "titulo"));
        var fila = Clase(new VisualElement(), "fila");
        carrusel.Add(fila);
        fila.Add(Clase(new Button(() => Mostrar(vista - 1)) { text = "◀" }, "flecha"));
        nombre = Clase(new Label(), "nombre-personaje");
        fila.Add(nombre);
        fila.Add(Clase(new Button(() => Mostrar(vista + 1)) { text = "▶" }, "flecha"));
        estado = Clase(new Label(), "ayuda");
        carrusel.Add(estado);
        carrusel.Add(Clase(new Label($"Tesoros encontrados: {Progreso.TotalTesoros()}"), "tesoros"));
        Mostrar(Progreso.Personaje);
    }

    // Muestra la skin i en la isla; si está desbloqueada queda elegida para jugar.
    void Mostrar(int i)
    {
        vista = (i + Panda.Skins.Length) % Panda.Skins.Length;
        var skin = Panda.Skins[vista];
        int faltan = skin.Tesoros - Progreso.TotalTesoros();
        if (faltan <= 0) Progreso.Personaje = vista;
        nombre.text = skin.Nombre;
        estado.text = faltan <= 0 ? "¡Listo para la aventura!" : faltan == 1 ? "Bloqueado: falta 1 tesoro" : $"Bloqueado: faltan {faltan} tesoros";
        if (personaje) Destroy(personaje.gameObject);
        personaje = new GameObject("Personaje").transform;
        (personaje.position, personaje.localScale) = (inicio, Vector3.one * 1.4f);
        var cuerpo = new GameObject("Cuerpo").transform;
        cuerpo.SetParent(personaje, false);
        Panda.Modelo(cuerpo, skin);
        if (faltan > 0) // silueta: bloqueado
            foreach (var r in personaje.GetComponentsInChildren<Renderer>()) r.sharedMaterial = Bioma.Mat(new Color(0.35f, 0.38f, 0.45f));
    }

    void Update()
    {
        var cam = Camera.main.transform;
        cam.position = centro + Quaternion.Euler(30f, Time.time * 6f, 0f) * Vector3.back * 12f;
        cam.LookAt(centro);
        if (personaje) personaje.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(cam.position - personaje.position, Vector3.up)); // mira a la cámara
    }

    static T Clase<T>(T e, params string[] clases) where T : VisualElement
    {
        foreach (var c in clases) e.AddToClassList(c);
        return e;
    }
}
