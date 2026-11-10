using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// Personaje del jugador (panda u otro animalito, según la skin) hecho con primitivas suaves, estilo cozy: proporciones de
// animalito (cuerpo más grande que la cabeza, nada chibi), ojos de punto, hocico, mejillas, mochila y bufanda.
// Animación procedural Idle / Walk / Push y golpes; la skin solo cambia la apariencia.
public class Panda : MonoBehaviour
{
    public enum Orejas { Redondas, Puntiagudas, Largas }
    public enum Cola { Corta, Esponjosa, Rayada, Pompon }

    public class Skin
    {
        public string Nombre;
        public int Tesoros; // tesoros necesarios para desbloquearla
        public Color Pelaje, Pecho, Extremidades, Hocico, Interior;
        public Orejas Orejas;
        public Cola Cola;
        public bool ParchesDeOjos, Antifaz;
    }

    static readonly Color Rosa = new(1f, 0.72f, 0.76f), Negro = new(0.12f, 0.11f, 0.12f);
    public static readonly Skin[] Skins =
    {
        new() { Nombre = "Panda", Pelaje = new(0.96f, 0.95f, 0.92f), Pecho = new(0.98f, 0.97f, 0.95f), Extremidades = new(0.16f, 0.15f, 0.17f),
            Hocico = new(0.99f, 0.98f, 0.95f), Interior = new(0.16f, 0.15f, 0.17f), Orejas = Orejas.Redondas, Cola = Cola.Corta, ParchesDeOjos = true },
        new() { Nombre = "Zorro", Pelaje = new(0.93f, 0.56f, 0.28f), Pecho = new(0.99f, 0.95f, 0.88f), Extremidades = new(0.36f, 0.24f, 0.2f),
            Hocico = new(0.99f, 0.95f, 0.88f), Interior = new(0.36f, 0.24f, 0.2f), Orejas = Orejas.Puntiagudas, Cola = Cola.Esponjosa },
        new() { Nombre = "Mapache", Tesoros = 1, Pelaje = new(0.62f, 0.62f, 0.65f), Pecho = new(0.85f, 0.85f, 0.86f), Extremidades = new(0.3f, 0.29f, 0.32f),
            Hocico = new(0.92f, 0.92f, 0.92f), Interior = new(0.3f, 0.29f, 0.32f), Orejas = Orejas.Redondas, Cola = Cola.Rayada, Antifaz = true },
        new() { Nombre = "Conejo", Tesoros = 2, Pelaje = new(0.97f, 0.92f, 0.86f), Pecho = new(1f, 0.97f, 0.94f), Extremidades = new(0.97f, 0.92f, 0.86f),
            Hocico = new(1f, 0.97f, 0.94f), Interior = Rosa, Orejas = Orejas.Largas, Cola = Cola.Pompon },
        new() { Nombre = "Oso polar", Tesoros = 3, Pelaje = new(0.95f, 0.97f, 0.99f), Pecho = new(0.97f, 0.98f, 1f), Extremidades = new(0.9f, 0.93f, 0.96f),
            Hocico = new(0.98f, 0.98f, 0.98f), Interior = new(0.82f, 0.86f, 0.9f), Orejas = Orejas.Redondas, Cola = Cola.Corta },
    };

    public bool Empujando;
    public bool Agachado; // el compañero se agacha para que el jugador suba a una cornisa
    NavMeshAgent agente;
    CharacterController controlador;
    Transform cuerpo;

    // rts: lo mueve un NavMeshAgent con clics (Clásicos y futuros compañeros); si no, un CharacterController (WASD).
    public static Panda Crear(Transform padre, Vector3 posicion, bool rts = true, int skin = 0)
    {
        var raiz = new GameObject("Panda");
        raiz.transform.SetParent(padre);
        raiz.transform.position = posicion;
        var cuerpo = new GameObject("Cuerpo").transform;
        cuerpo.SetParent(raiz.transform, false);
        Modelo(cuerpo, Skins[Mathf.Clamp(skin, 0, Skins.Length - 1)]);

        if (!rts)
        {
            var cc = raiz.AddComponent<CharacterController>();
            (cc.radius, cc.height, cc.center, cc.stepOffset, cc.slopeLimit) = (0.3f, 1f, new Vector3(0, 0.5f, 0), 0.3f, 50f);
            return raiz.AddComponent<Panda>();
        }
        var agente = raiz.AddComponent<NavMeshAgent>();
        agente.radius = 0.25f;
        agente.height = 1f;
        agente.speed = 3.5f;
        agente.angularSpeed = 720f;
        agente.acceleration = 20f;
        agente.stoppingDistance = 0f;
        return raiz.AddComponent<Panda>();
    }

    void Awake()
    {
        agente = GetComponent<NavMeshAgent>();
        controlador = GetComponent<CharacterController>();
        cuerpo = transform.GetChild(0);
    }

    // Capas que suman las animaciones puntuales (golpe, saltito, celebración) a la base (respirar/caminar/empujar).
    float salto, giro, inclinacion;
    Vector3 aplastar = Vector3.one;

    // Lo que el panda lleva en la mano (la herramienta elegida en la barra); el golpe la anima.
    public Transform Mano;

    void Update()
    {
        float t = Time.time;
        var velocidad = agente ? (agente.enabled ? agente.velocity : Vector3.zero) : controlador.enabled ? controlador.velocity : Vector3.zero;
        bool caminando = Empujando || Vector3.ProjectOnPlane(velocidad, Vector3.up).sqrMagnitude > 0.01f;
        float ritmo = Empujando ? 16f : 12f; // empujar: pasos cortos y rápidos
        cuerpo.localPosition = Vector3.up * ((caminando ? Mathf.Abs(Mathf.Sin(t * ritmo)) * (Empujando ? 0.04f : 0.08f) : Mathf.Sin(t * 2f) * 0.015f) + salto);
        cuerpo.localRotation = Quaternion.Euler((Empujando ? 24f : 0f) + inclinacion, giro, caminando ? Mathf.Sin(t * ritmo) * 6f : 0f);
        cuerpo.localScale = Agachado ? new Vector3(1.15f, 0.62f, 1.15f) : aplastar;
    }

    // Golpe con anticipación (alza la herramienta y se echa atrás), impacto (se inclina y se aplasta) y retroceso.
    // Devuelve el control en el momento del impacto para que el juego aplique el daño ahí.
    public IEnumerator Golpe(System.Action alImpactar)
    {
        for (float t = 0; t < 1f; t += Time.deltaTime / 0.16f) // anticipación
        {
            Poner(Mathf.Lerp(-25f, -115f, t), -8f * t, Vector3.one);
            yield return null;
        }
        for (float t = 0; t < 1f; t += Time.deltaTime / 0.07f) // golpe rápido
        {
            Poner(Mathf.Lerp(-115f, 70f, t), Mathf.Lerp(-8f, 18f, t), Vector3.one);
            yield return null;
        }
        alImpactar?.Invoke();
        for (float t = 0; t < 1f; t += Time.deltaTime / 0.2f) // retroceso con aplastamiento que rebota
        {
            float k = 1 - t;
            Poner(Mathf.Lerp(70f, -25f, t), 18f * k, new Vector3(1 + 0.1f * k, 1 - 0.12f * k, 1 + 0.1f * k));
            yield return null;
        }
        Poner(-25f, 0f, Vector3.one);

        void Poner(float mano, float cuerpoX, Vector3 escala)
        {
            if (Mano) Mano.localRotation = Quaternion.Euler(mano, 0, 0);
            (inclinacion, aplastar) = (cuerpoX, escala);
        }
    }

    // Tras reiniciar a mitad de una animación: todo a su pose de reposo.
    public void Restablecer()
    {
        StopAllCoroutines();
        (salto, giro, inclinacion, aplastar) = (0f, 0f, 0f, Vector3.one);
        if (Mano) Mano.localRotation = Reposo;
    }

    public void Saltito() => StartCoroutine(Animar(0.3f, k => salto = Mathf.Sin(k * Mathf.PI) * 0.25f));

    // Salto con giro completo al craftear.
    public void Celebrar() => StartCoroutine(Animar(0.7f, k =>
    {
        salto = Mathf.Sin(k * Mathf.PI) * 0.5f;
        giro = 360f * Mathf.SmoothStep(0, 1, k);
    }));

    IEnumerator Animar(float duracion, System.Action<float> paso)
    {
        for (float t = 0; t < 1f; t += Time.deltaTime / duracion)
        {
            paso(t);
            yield return null;
        }
        paso(1f);
        (salto, giro) = (0f, 0f);
    }

    public static Quaternion Reposo => Quaternion.Euler(-25f, 0, 0); // ángulo de la mano en reposo (igual que el final del golpe)

    // Arma el modelo de la skin dentro de "cuerpo" (frente = +z, pies en y=0, alto ~1.15).
    public static void Modelo(Transform cuerpo, Skin k)
    {
        Transform E(Vector3 pos, Vector3 escala, Color color) => JuegoSokoban.Pieza(PrimitiveType.Sphere, cuerpo, pos, escala, color);
        Transform Copa(Vector3 pos, Vector3 escala, Color color, Vector3 giro)
        {
            var t = Bioma.Malla(cuerpo, Bioma.CopaRedonda(), pos, escala, color);
            t.localRotation = Quaternion.Euler(giro);
            return t;
        }
        foreach (float x in new[] { -1f, 1f })
        {
            E(new(x * 0.13f, 0.1f, 0.02f), new(0.19f, 0.22f, 0.22f), k.Extremidades);                                     // pierna
            E(new(x * 0.31f, 0.45f, 0.04f), new(0.15f, 0.32f, 0.15f), k.Extremidades).localRotation = Quaternion.Euler(0, 0, x * 14f); // brazo
        }
        E(new(0, 0.42f, 0), new(0.58f, 0.64f, 0.5f), k.Pelaje);                     // cuerpo
        E(new(0, 0.4f, 0.17f), new(0.38f, 0.42f, 0.2f), k.Pecho);                   // pecho
        E(new(0, 0.93f, 0.03f), Vector3.one * 0.42f, k.Pelaje);                     // cabeza (más chica que el cuerpo)
        E(new(0, 0.86f, 0.2f), new(0.21f, 0.15f, 0.15f), k.Hocico);                // hocico
        E(new(0, 0.9f, 0.28f), Vector3.one * 0.065f, Negro);                       // nariz
        foreach (float x in new[] { -1f, 1f })
        {
            if (k.ParchesDeOjos) E(new(x * 0.095f, 0.965f, 0.165f), new(0.12f, 0.14f, 0.07f), k.Extremidades);
            E(new(x * 0.09f, 0.97f, 0.2f), Vector3.one * 0.055f, Negro);                               // ojo de punto
            E(new(x * 0.083f, 0.982f, 0.222f), Vector3.one * 0.018f, Color.white);                     // brillo
            E(new(x * 0.145f, 0.885f, 0.16f), new(0.085f, 0.05f, 0.04f), Rosa);                        // mejilla
            switch (k.Orejas)
            {
                case Orejas.Redondas:
                    E(new(x * 0.16f, 1.1f, 0), Vector3.one * 0.14f, k.ParchesDeOjos ? k.Extremidades : k.Pelaje);
                    E(new(x * 0.16f, 1.1f, 0.045f), new(0.08f, 0.08f, 0.03f), k.Interior);
                    break;
                case Orejas.Puntiagudas:
                    Copa(new(x * 0.13f, 1.04f, 0), new(0.085f, 0.21f, 0.085f), k.Pelaje, new(0, 0, -x * 16f));
                    Copa(new(x * 0.17f, 1.19f, 0), new(0.035f, 0.08f, 0.035f), k.Interior, new(0, 0, -x * 16f));
                    break;
                case Orejas.Largas:
                    E(new(x * 0.09f, 1.24f, -0.02f), new(0.1f, 0.36f, 0.075f), k.Pelaje).localRotation = Quaternion.Euler(0, 0, -x * 8f);
                    E(new(x * 0.09f, 1.24f, 0.015f), new(0.05f, 0.26f, 0.03f), k.Interior).localRotation = Quaternion.Euler(0, 0, -x * 8f);
                    break;
            }
        }
        if (k.Antifaz) E(new(0, 0.97f, 0.17f), new(0.36f, 0.1f, 0.1f), k.Extremidades);
        switch (k.Cola)
        {
            case Cola.Corta: E(new(0, 0.26f, -0.26f), Vector3.one * 0.12f, k.Pelaje); break;
            case Cola.Pompon: E(new(0, 0.28f, -0.27f), Vector3.one * 0.17f, Color.white); break;
            case Cola.Esponjosa:
                Copa(new(0, 0.24f, -0.22f), new(0.15f, 0.38f, 0.15f), k.Pelaje, new(-115, 0, 0));
                E(new(0, 0.1f, -0.55f), Vector3.one * 0.13f, k.Pecho);
                break;
            case Cola.Rayada:
                for (int i = 0; i < 4; i++) E(new(0, 0.24f + i * 0.02f, -0.26f - i * 0.09f), Vector3.one * 0.14f, i % 2 == 0 ? k.Pelaje : k.Extremidades);
                break;
        }
        // Mochila de explorador y bufanda (todos los personajes).
        Bioma.Malla(cuerpo, Bioma.CajaRedonda(), new(0, 0.5f, -0.24f), new(0.36f, 0.38f, 0.18f), new(0.62f, 0.44f, 0.28f));
        Bioma.Malla(cuerpo, Bioma.CajaRedonda(), new(0, 0.66f, -0.25f), new(0.37f, 0.11f, 0.2f), new(0.5f, 0.34f, 0.22f));
        JuegoSokoban.Pieza(PrimitiveType.Cylinder, cuerpo, new(0, 0.73f, 0.02f), new(0.38f, 0.04f, 0.38f), new(0.88f, 0.36f, 0.36f));
        Bioma.Malla(cuerpo, Bioma.CajaRedonda(), new(0.1f, 0.62f, 0.21f), new(0.08f, 0.18f, 0.04f), new(0.88f, 0.36f, 0.36f));
    }
}
