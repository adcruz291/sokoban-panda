using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Cinemáticas de construcción compartidas por los Clásicos y el nivel concepto: la cámara se acerca,
// se anima la acción y la cámara vuelve a su modo anterior. Quien llama aplica el cambio de reglas.
public static class Cinematicas
{
    const int CapaSinRaycast = 2; // "Ignore Raycast": los escombros no deben recibir clics
    static readonly Color Madera = new(0.6f, 0.4f, 0.2f), Cuerda = new(0.92f, 0.82f, 0.55f), Metal = new(0.62f, 0.62f, 0.68f);

    // Tablones que caen en su lugar uno por uno desde el lado del panda; el colgante lleva cuerdas y postes.
    public static IEnumerator Puente(CamaraRTS camara, Transform padre, List<Vector3> celdas, Vector3 desde, bool colgante)
    {
        var centro = celdas.Aggregate(Vector3.zero, (s, c) => s + c) / celdas.Count;
        if (camara) camara.Enfocar(centro, 4f + celdas.Count * 0.7f);
        yield return new WaitForSeconds(0.6f);

        bool cruzaEnX = celdas.Any(c => Mathf.Abs(c.z - desde.z) < 0.1f && Mathf.Abs(Mathf.Abs(c.x - desde.x) - 1f) < 0.1f);
        Vector3 Lado(float a, float b) => cruzaEnX ? new Vector3(a, 0, b) : new Vector3(b, 0, a);
        var orden = celdas.OrderBy(c => (c - desde).sqrMagnitude).ToList();
        for (int i = 0; i < orden.Count; i++)
        {
            var tramo = new GameObject("Puente").transform;
            tramo.SetParent(padre);
            tramo.position = orden[i] + Vector3.up * 0.8f;
            for (int k = -1; k <= 1; k++) // tablones perpendiculares al cruce
                JuegoSokoban.Pieza(PrimitiveType.Cube, tramo, Lado(k * 0.32f, 0) + Vector3.up * 0.02f, Lado(0.28f, 0.98f) + Vector3.up * 0.05f, Madera);
            if (colgante)
                foreach (float lado in new[] { -0.48f, 0.48f })
                {
                    JuegoSokoban.Pieza(PrimitiveType.Cylinder, tramo, Lado(0, lado) + Vector3.up * 0.5f, new(0.04f, 0.5f, 0.04f), Cuerda)
                        .localRotation = cruzaEnX ? Quaternion.Euler(0, 0, 90) : Quaternion.Euler(90, 0, 0);
                    if (i == 0 || i == orden.Count - 1)
                        JuegoSokoban.Pieza(PrimitiveType.Cube, tramo, Lado(0, lado) + Vector3.up * 0.3f, new(0.1f, 0.6f, 0.1f), Madera);
                }
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.15f) // cae en su lugar
            {
                tramo.position = orden[i] + Vector3.up * (0.8f * (1 - t) * (1 - t));
                yield return null;
            }
            tramo.position = orden[i];
        }
        yield return new WaitForSeconds(0.4f);
        if (camara) camara.Soltar();
    }

    // El panda golpea 3 veces con el pico o el hacha; el objetivo tiembla y se oscurece y al final estalla en
    // fragmentos con física. Deja el objetivo desactivado: quien llama lo destruye.
    public static IEnumerator Golpes(MonoBehaviour anfitrion, CamaraRTS camara, Transform panda, GameObject objetivo, Transform padre, bool hacha)
    {
        var renders = objetivo.GetComponentsInChildren<Renderer>();
        var color = renders.Length > 0 ? renders[0].sharedMaterial.color : Color.gray;
        var origen = objetivo.transform.position;
        var dir = Vector3.ProjectOnPlane(origen - panda.position, Vector3.up).normalized;
        panda.rotation = Quaternion.LookRotation(dir);
        if (camara) camara.Enfocar(Vector3.Lerp(panda.position, origen, 0.5f), 4.5f);

        var pivote = Herramienta(panda.GetChild(0), hacha); // desde el hombro derecho
        pivote.localPosition = new(0.3f, 0.55f, 0.1f);
        yield return new WaitForSeconds(0.5f);

        for (int golpe = 0; golpe < 3; golpe++)
        {
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.25f)
            {
                pivote.localRotation = Quaternion.Euler(Mathf.Lerp(-80f, 70f, t * t), 0, 0);
                yield return null;
            }
            foreach (var r in renders) r.material.color *= 0.85f; // instancias propias para oscurecer
            for (int i = 0; i < 3; i++) anfitrion.StartCoroutine(Polvo(padre, origen - dir * 0.5f + Random.insideUnitSphere * 0.25f));
            for (float t = 0; t < 0.15f; t += Time.deltaTime)
            {
                objetivo.transform.position = origen + Random.insideUnitSphere * 0.06f;
                yield return null;
            }
            objetivo.transform.position = origen;
            pivote.localRotation = Quaternion.Euler(-80f, 0, 0);
            yield return new WaitForSeconds(0.12f);
        }
        Object.Destroy(pivote.gameObject);

        for (int i = 0; i < 7; i++)
        {
            var trozo = JuegoSokoban.Pieza(PrimitiveType.Cube, padre, origen + Vector3.up * 0.5f + Random.insideUnitSphere * 0.3f,
                Vector3.one * Random.Range(0.2f, 0.4f), color, true);
            trozo.gameObject.layer = CapaSinRaycast;
            var cuerpo = trozo.gameObject.AddComponent<Rigidbody>();
            cuerpo.AddForce((Random.insideUnitSphere + Vector3.up + dir * 1.5f) * 4f, ForceMode.Impulse);
            cuerpo.AddTorque(Random.insideUnitSphere * 5f, ForceMode.Impulse);
            Object.Destroy(trozo.gameObject, 3f);
        }
        for (int i = 0; i < 6; i++) anfitrion.StartCoroutine(Polvo(padre, origen + Random.insideUnitSphere * 0.4f));
        objetivo.SetActive(false);
        yield return new WaitForSeconds(0.7f);
        if (camara) camara.Soltar();
    }

    // Modelo de hacha o pico con el pivote en la empuñadura (lo usan los golpes, la mano del panda y los marcadores).
    public static Transform Herramienta(Transform padre, bool hacha)
    {
        var pivote = new GameObject(hacha ? "Hacha" : "Pico").transform;
        pivote.SetParent(padre, false);
        JuegoSokoban.Pieza(PrimitiveType.Cylinder, pivote, new(0, 0.25f, 0), new(0.05f, 0.25f, 0.05f), Madera);
        if (hacha) JuegoSokoban.Pieza(PrimitiveType.Cube, pivote, new(0, 0.45f, 0.1f), new(0.05f, 0.22f, 0.2f), Metal);
        else JuegoSokoban.Pieza(PrimitiveType.Cube, pivote, new(0, 0.5f, 0.05f), new(0.07f, 0.07f, 0.4f), Metal);
        return pivote;
    }

    static IEnumerator Polvo(Transform padre, Vector3 pos)
    {
        var nube = JuegoSokoban.Pieza(PrimitiveType.Sphere, padre, pos, Vector3.one * 0.15f, new Color(0.9f, 0.87f, 0.8f));
        for (float t = 0; t < 1f && nube; t += Time.deltaTime / 0.6f)
        {
            nube.position = pos + Vector3.up * (0.5f * t);
            nube.localScale = Vector3.one * (0.15f + 0.35f * Mathf.Sin(t * Mathf.PI));
            yield return null;
        }
        if (nube) Object.Destroy(nube.gameObject);
    }
}
