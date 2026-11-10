using UnityEngine;

// El vacío visto desde muy alto: un valle 45 unidades abajo con praderas, manchas de bosque, arroyos y lagos
// (textura pintada por código con ruido), pinitos en el bosque y nubes bajo las islas. Todo combinado en pocas mallas.
public static class Valle
{
    public const float Profundidad = -45f;
    const float Tamano = 700f;
    const int Lados = 90, Pixeles = 256;
    static readonly Color Pradera = Bioma.Hex(0xA6D98E), Prado = Bioma.Hex(0xC4E39A), Bosque = Bioma.Hex(0x4F9163),
        BosqueOscuro = Bioma.Hex(0x3F7A55), Agua = Bioma.Hex(0x86CBEA), Orilla = Bioma.Hex(0xE6DDB4), Nube = Bioma.Hex(0xF6F9FC);
    static Material material;

    // Qué hay en un punto (u, v en 0..1): bosque 0..1, agua 0..1 (arroyo o lago).
    static (float bosque, float agua) Mapa(float u, float v)
    {
        float bosque = Mathf.PerlinNoise(u * 9f + 3.1f, v * 9f + 7.7f);
        float rio = Mathf.Abs(Mathf.PerlinNoise(u * 3.2f + 11f, v * 3.2f + 5f) - 0.5f); // curva de nivel del ruido = arroyo serpenteante
        float lago = Mathf.PerlinNoise(u * 5f + 21f, v * 5f + 2f);
        float agua = Mathf.Max(Mathf.InverseLerp(0.018f, 0.008f, rio), Mathf.InverseLerp(0.74f, 0.77f, lago));
        return (bosque, agua);
    }

    public static void Crear(Transform padre, Vector3 centro, System.Random rnd)
    {
        var raiz = new GameObject("Valle").transform;
        raiz.SetParent(padre, false);
        raiz.position = new Vector3(centro.x, Profundidad, centro.z);
        Terreno(raiz);

        var lotes = new Lotes();
        for (int i = 0; i < 9000; i++) // pinitos solo donde hay bosque
        {
            float u = (float)rnd.NextDouble(), v = (float)rnd.NextDouble();
            var (bosque, agua) = Mapa(u, v);
            if (bosque < 0.55f || agua > 0) continue;
            var pos = new Vector3((u - 0.5f) * Tamano, Altura(u, v), (v - 0.5f) * Tamano);
            float alto = 3f + (float)rnd.NextDouble() * 3f;
            lotes.Poner(Bioma.Cono(), pos, Quaternion.Euler(0, (float)rnd.NextDouble() * 360, 0), new(alto * 0.32f, alto, alto * 0.32f), bosque > 0.65f ? BosqueOscuro : Bosque);
        }
        lotes.Combinar(raiz, "Bosque del valle");

        for (int i = 0; i < 22; i++) // nubes bajo las islas, entre ellas y el valle
        {
            float a = (float)rnd.NextDouble() * Mathf.PI * 2, r = 25f + (float)rnd.NextDouble() * 110f;
            var pos = new Vector3(Mathf.Cos(a) * r, 20f + (float)rnd.NextDouble() * 12f, Mathf.Sin(a) * r);
            for (int k = rnd.Next(4, 7); k > 0; k--)
            {
                float tam = 4f + (float)rnd.NextDouble() * 5f;
                lotes.Poner(Bioma.CopaRedonda(), pos + new Vector3((float)rnd.NextDouble() * 12f - 6f, 0, (float)rnd.NextDouble() * 6f - 3f), Quaternion.identity,
                    new(tam, tam * 0.45f, tam * 0.8f), Nube);
            }
        }
        lotes.Combinar(raiz, "Nubes");
    }

    static float Altura(float u, float v)
    {
        var (_, agua) = Mapa(u, v);
        return Mathf.PerlinNoise(u * 4f + 40f, v * 4f + 40f) * 8f - agua * 1.2f;
    }

    // Malla de colinas suaves con la textura del mapa.
    static void Terreno(Transform raiz)
    {
        var vertices = new Vector3[(Lados + 1) * (Lados + 1)];
        var uvs = new Vector2[vertices.Length];
        var triangulos = new int[Lados * Lados * 6];
        for (int y = 0, i = 0; y <= Lados; y++)
        for (int x = 0; x <= Lados; x++, i++)
        {
            float u = x / (float)Lados, v = y / (float)Lados;
            vertices[i] = new Vector3((u - 0.5f) * Tamano, Altura(u, v), (v - 0.5f) * Tamano);
            uvs[i] = new Vector2(u, v);
        }
        for (int y = 0, t = 0; y < Lados; y++)
        for (int x = 0; x < Lados; x++, t += 6)
        {
            int a = y * (Lados + 1) + x, b = a + Lados + 1;
            (triangulos[t], triangulos[t + 1], triangulos[t + 2], triangulos[t + 3], triangulos[t + 4], triangulos[t + 5]) = (a, b, a + 1, a + 1, b, b + 1);
        }
        var malla = new Mesh { name = "Valle", vertices = vertices, uv = uvs, triangles = triangulos };
        malla.RecalculateNormals();
        var go = new GameObject("Terreno del valle", typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(raiz, false);
        go.GetComponent<MeshFilter>().sharedMesh = malla;
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = Pintura();
        (r.shadowCastingMode, r.receiveShadows) = (UnityEngine.Rendering.ShadowCastingMode.Off, false); // sin la sombra de las islas
    }

    static Material Pintura()
    {
        if (material) return material;
        var colores = new Color[Pixeles * Pixeles];
        for (int y = 0; y < Pixeles; y++)
        for (int x = 0; x < Pixeles; x++)
        {
            float u = x / (Pixeles - 1f), v = y / (Pixeles - 1f);
            var (bosque, agua) = Mapa(u, v);
            var suelo = Color.Lerp(Pradera, Prado, Mathf.PerlinNoise(u * 20f, v * 20f) > 0.62f ? 1f : 0f);
            suelo = Color.Lerp(suelo, Bosque, Mathf.InverseLerp(0.5f, 0.56f, bosque));
            var (_, cerca) = Mapa(u + 0.004f, v + 0.004f); // orilla de arena junto al agua
            if (cerca > 0.5f && agua < 0.5f) suelo = Orilla;
            colores[y * Pixeles + x] = Color.Lerp(suelo, Agua, agua);
        }
        var textura = new Texture2D(Pixeles, Pixeles, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        textura.SetPixels(colores);
        textura.Apply();
        return material = Bioma.Mat(textura);
    }
}
