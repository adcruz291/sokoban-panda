using System.Collections;
using UnityEngine;

// Pino talable, roca o muro que se rompe a golpes: grietas en sprite por etapa (texturas dibujadas por código),
// temblor con aplastamiento y astillas/hojas en cada golpe, y el modelo cambia por etapa (pino: corte del hacha que se
// hace más hondo y se ladea; roca: se parte). Al romperse el pino cae girando; la roca estalla y deja escombro.
public class Destructible : MonoBehaviour
{
    const int CapaSinRaycast = 2;
    public bool EsPino;
    public Color ColorAstillas = Bioma.ObjMadera;
    Transform modelo;
    Renderer grietas;
    static Material[] etapas;

    void Awake() => modelo = transform.Find("Modelo");

    // Golpe que no rompe: etapa = golpes recibidos (1 o 2).
    public void Golpe(int etapa, Vector3 desde)
    {
        if (!grietas) grietas = CrearSprite();
        grietas.sharedMaterial = Etapas()[Mathf.Clamp(etapa - 1, 0, 2)];
        StartCoroutine(Temblar());
        Astillas(4, desde);
        Etapa(etapa, desde);
    }

    void Etapa(int etapa, Vector3 desde)
    {
        var hacia = Vector3.ProjectOnPlane(desde - transform.position, Vector3.up).normalized;
        if (hacia == Vector3.zero) hacia = Vector3.back;
        var local = modelo.InverseTransformDirection(hacia);
        if (EsPino)
        {
            // Corte en cuña del lado del panda, de madera clara; en la segunda etapa más hondo y el pino se ladea.
            var corte = JuegoSokoban.Pieza(PrimitiveType.Cube, modelo, local * (0.15f - etapa * 0.03f) + Vector3.up * 0.28f, Vector3.one * (0.1f + etapa * 0.04f), Bioma.ObjCuerda);
            corte.localRotation = Quaternion.LookRotation(local) * Quaternion.Euler(0, 0, 45) * Quaternion.Euler(45, 0, 0);
            if (etapa >= 2) modelo.localRotation = Quaternion.AngleAxis(-7f, Vector3.Cross(Vector3.up, local));
        }
        else if (etapa >= 2)
            // Partida en dos: una hendidura oscura que la cruza de frente al panda.
            JuegoSokoban.Pieza(PrimitiveType.Cube, modelo, Vector3.up * 0.4f, new(0.07f, 0.9f, 1f), Bioma.AcantiladoOscuro).localRotation =
                Quaternion.LookRotation(Vector3.Cross(Vector3.up, local)) * Quaternion.Euler(0, 0, 12);
    }

    // Último golpe: se rompe y se destruye solo al terminar la animación.
    public IEnumerator Romper(Vector3 desde)
    {
        if (grietas) grietas.sharedMaterial = Etapas()[2];
        foreach (var c in GetComponentsInChildren<Collider>()) Destroy(c); // se puede pasar de inmediato
        var marcador = transform.Find("Marcador");
        if (marcador) marcador.gameObject.SetActive(false);
        Astillas(8, desde);
        if (EsPino)
        {
            // Cae hacia el lado contrario al panda, acelerando, y luego se encoge.
            var lejos = Vector3.ProjectOnPlane(transform.position - desde, Vector3.up).normalized;
            var eje = Vector3.Cross(Vector3.up, lejos);
            var inicio = modelo.rotation;
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.7f)
            {
                modelo.rotation = Quaternion.AngleAxis(88f * t * t, eje) * inicio;
                yield return null;
            }
            Astillas(6, transform.position + lejos);
            for (float t = 1; t > 0; t -= Time.deltaTime / 0.35f)
            {
                modelo.localScale = Vector3.one * t;
                yield return null;
            }
        }
        else
        {
            for (int i = 0; i < 7; i++) Trozo(transform.position + Vector3.up * 0.5f + Random.insideUnitSphere * 0.3f, Random.Range(0.2f, 0.35f), desde, 4f);
            modelo.gameObject.SetActive(false);
            // Escombro: guijarros chicos en el suelo.
            // shortcut: el escombro no es parte de la vista; si se reinicia la isla queda bajo la roca nueva. Pasarlo a Dibujar si molesta.
            var escombro = new GameObject("Escombro").transform;
            (escombro.parent, escombro.position) = (transform.parent, transform.position);
            for (int i = 0; i < 4; i++)
                Bioma.Malla(escombro, Bioma.Guijarro(i), new(Random.Range(-0.3f, 0.3f), 0, Random.Range(-0.3f, 0.3f)), Vector3.one * Random.Range(0.14f, 0.24f), ColorAstillas * 0.95f);
        }
        if (grietas) grietas.gameObject.SetActive(false);
        yield return new WaitForSeconds(0.2f);
        Destroy(gameObject);
    }

    void LateUpdate()
    {
        if (!grietas || !Camera.main) return;
        var cam = Camera.main.transform;
        var centro = transform.position + Vector3.up * (EsPino ? 0.6f : 0.45f);
        grietas.transform.SetPositionAndRotation(centro - cam.forward * 0.55f, cam.rotation); // siempre de frente a la cámara
    }

    IEnumerator Temblar()
    {
        for (float t = 0; t < 0.22f; t += Time.deltaTime)
        {
            float k = 1 - t / 0.22f;
            modelo.localPosition = Random.insideUnitSphere * 0.05f * k;
            modelo.localScale = new Vector3(1 + 0.1f * k, 1 - 0.1f * k, 1 + 0.1f * k); // aplastamiento
            yield return null;
        }
        (modelo.localPosition, modelo.localScale) = (Vector3.zero, Vector3.one);
    }

    void Astillas(int cantidad, Vector3 desde)
    {
        var hacia = Vector3.ProjectOnPlane(desde - transform.position, Vector3.up).normalized;
        for (int i = 0; i < cantidad; i++)
        {
            var color = EsPino && i % 2 == 0 ? Bioma.PinoTalable : ColorAstillas;
            Trozo(transform.position + Vector3.up * Random.Range(0.4f, 1f) + Random.insideUnitSphere * 0.2f, Random.Range(0.07f, 0.13f), transform.position - hacia, 2.5f, color);
        }
    }

    // Trocito con física que sale despedido alejándose de "desde" y desaparece.
    void Trozo(Vector3 pos, float tam, Vector3 desde, float fuerza, Color? color = null)
    {
        var trozo = JuegoSokoban.Pieza(PrimitiveType.Cube, null, pos, Vector3.one * tam, color ?? ColorAstillas, true);
        trozo.gameObject.layer = CapaSinRaycast;
        var cuerpo = trozo.gameObject.AddComponent<Rigidbody>();
        cuerpo.AddForce((Vector3.ProjectOnPlane(pos - desde, Vector3.up).normalized + Vector3.up * 1.2f + Random.insideUnitSphere * 0.4f) * fuerza, ForceMode.Impulse);
        cuerpo.AddTorque(Random.insideUnitSphere * 3f, ForceMode.Impulse);
        Destroy(trozo.gameObject, 1.4f);
    }

    Renderer CrearSprite()
    {
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(quad.GetComponent<Collider>());
        quad.name = "Grietas";
        quad.transform.SetParent(transform, false);
        quad.transform.localScale = Vector3.one * (EsPino ? 1.2f : 1.05f);
        return quad.GetComponent<Renderer>();
    }

    // Tres etapas de grietas acumulativas: caminos aleatorios que salen del centro (misma semilla → cada etapa
    // contiene a la anterior).
    static Material[] Etapas()
    {
        if (etapas != null && etapas[0]) return etapas;
        var baseSprite = Resources.Load<Material>("Grietas");
        etapas = new Material[3];
        var rnd = new System.Random(42);
        const int tam = 128;
        var pixeles = new Color32[tam * tam];
        for (int e = 0; e < 3; e++)
        {
            for (int g = 0; g < 3 + e * 3; g++) // cada etapa agrega grietas nuevas
            {
                float x = tam / 2f, y = tam / 2f, angulo = (float)rnd.NextDouble() * Mathf.PI * 2;
                int largo = 18 + rnd.Next(14) + e * 10;
                for (int paso = 0; paso < largo; paso++)
                {
                    angulo += ((float)rnd.NextDouble() - 0.5f) * 0.9f;
                    x += Mathf.Cos(angulo) * 1.5f;
                    y += Mathf.Sin(angulo) * 1.5f;
                    for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        int px = (int)x + dx, py = (int)y + dy;
                        if (px < 0 || py < 0 || px >= tam || py >= tam) continue;
                        bool nucleo = dx == 0 && dy == 0;
                        var actual = pixeles[py * tam + px];
                        pixeles[py * tam + px] = nucleo ? new Color32(55, 38, 30, 235) : actual.a > 200 ? actual : new Color32(255, 248, 235, 150); // trazo oscuro con borde claro
                    }
                }
            }
            var textura = new Texture2D(tam, tam, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            textura.SetPixels32(pixeles);
            textura.Apply();
            etapas[e] = new Material(baseSprite) { mainTexture = textura };
        }
        return etapas;
    }
}
