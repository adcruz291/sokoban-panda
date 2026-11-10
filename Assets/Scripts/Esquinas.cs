using System;
using System.Collections.Generic;
using UnityEngine;

// Esquinas redondeadas sobre la cuadrícula: puntas de muro convexas en cuarto de cilindro y
// rellenos curvos en las esquinas cóncavas. Contornos en el plano (x, z) relativos al centro de la celda.
public static class Esquinas
{
    const int Segmentos = 8; // curvas suaves (estilo cozy)
    public static readonly (int sx, int sz)[] Diagonales = { (-1, -1), (1, -1), (1, 1), (-1, 1) }; // antihorario

    // Esquinas de un muro con piso a ambos lados y en la diagonal (puntas que se redondean).
    public static List<(int sx, int sz)> Convexas(Func<int, int, bool> abierto)
    {
        var lista = new List<(int, int)>();
        foreach (var (sx, sz) in Diagonales)
            if (abierto(sx, 0) && abierto(0, sz) && abierto(sx, sz)) lista.Add((sx, sz));
        return lista;
    }

    // Cuadrado de 1x1 con las esquinas indicadas redondeadas (radio 0.5, centro en la celda). Es convexo.
    public static List<Vector2> ContornoMuro(List<(int sx, int sz)> redondas)
    {
        var contorno = new List<Vector2>();
        foreach (var (sx, sz) in Diagonales)
        {
            if (!redondas.Contains((sx, sz)))
            {
                contorno.Add(new Vector2(sx, sz) * 0.5f);
                continue;
            }
            float a0 = Mathf.Atan2(sz, sx) - Mathf.PI / 4;
            for (int i = 0; i <= Segmentos; i++)
            {
                float a = a0 + i * Mathf.PI / 2 / Segmentos;
                contorno.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.5f);
            }
        }
        return contorno;
    }

    // Esquina (sx, sz) de la celda menos un cuarto de círculo de radio r: Q, A, arco, B. Estrellado desde Q (índice 0).
    public static List<Vector2> ContornoRelleno(int sx, int sz, float r)
    {
        var q = new Vector2(sx, sz) * 0.5f;
        var c = q - new Vector2(sx, sz) * r;
        float desde = Mathf.Atan2(sz, 0) * Mathf.Rad2Deg, hasta = Mathf.Atan2(0, sx) * Mathf.Rad2Deg;
        var contorno = new List<Vector2> { q };
        for (int i = 0; i <= Segmentos; i++)
        {
            float a = (desde + Mathf.DeltaAngle(desde, hasta) * i / Segmentos) * Mathf.Deg2Rad;
            contorno.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
        }
        return contorno;
    }

    // Extruye el contorno hacia arriba y reemplaza la malla y el collider de la pieza.
    public static void AplicarPrisma(Transform pieza, List<Vector2> contorno, float alto)
    {
        if (Area(contorno) < 0) contorno.Reverse(1, contorno.Count - 1); // antihorario, conservando el centro del abanico
        var v = new List<Vector3>();
        int n = contorno.Count;
        Vector3 Abajo(int i) => new(contorno[i % n].x, 0, contorno[i % n].y);
        Vector3 Arriba(int i) => Abajo(i) + Vector3.up * alto;
        for (int i = 1; i < n - 1; i++) v.AddRange(new[] { Arriba(0), Arriba(i + 1), Arriba(i) });
        for (int i = 0; i < n; i++) v.AddRange(new[] { Abajo(i), Arriba(i), Arriba(i + 1), Abajo(i), Arriba(i + 1), Abajo(i + 1) });

        var malla = new Mesh { name = "Curva" };
        malla.SetVertices(v);
        var indices = new int[v.Count];
        for (int i = 0; i < indices.Length; i++) indices[i] = i;
        malla.SetTriangles(indices, 0);
        malla.SetNormals(Normales(contorno, n));
        malla.RecalculateBounds();

        pieza.localScale = Vector3.one;
        pieza.GetComponent<MeshFilter>().sharedMesh = malla;
        if (pieza.TryGetComponent<Collider>(out var anterior)) UnityEngine.Object.DestroyImmediate(anterior);
        pieza.gameObject.AddComponent<MeshCollider>().sharedMesh = malla;
    }

    // Tapa hacia arriba; en los costados, normales suavizadas entre caras de menos de 60° (curvas suaves, esquinas nítidas).
    static List<Vector3> Normales(List<Vector2> contorno, int n)
    {
        var lados = new Vector3[n];
        for (int i = 0; i < n; i++)
        {
            var e = contorno[(i + 1) % n] - contorno[i];
            lados[i] = new Vector3(e.y, 0, -e.x).normalized;
        }
        for (int vuelta = 0; vuelta < 2; vuelta++) // aristas de largo cero (puntos repetidos) copian la normal vecina
            for (int i = 0; i < n; i++)
                if (lados[i] == Vector3.zero) lados[i] = lados[(i - 1 + n) % n];
        Vector3 EnVertice(int lado, int vecino) =>
            Vector3.Angle(lados[lado], lados[vecino]) < 60f ? (lados[lado] + lados[vecino]).normalized : lados[lado];
        var normales = new List<Vector3>();
        for (int i = 1; i < n - 1; i++) normales.AddRange(new[] { Vector3.up, Vector3.up, Vector3.up });
        for (int i = 0; i < n; i++)
        {
            Vector3 a = EnVertice(i, (i - 1 + n) % n), b = EnVertice(i, (i + 1) % n);
            normales.AddRange(new[] { a, a, b, a, b, b });
        }
        return normales;
    }

    static float Area(List<Vector2> p)
    {
        float a = 0;
        for (int i = 0; i < p.Count; i++) a += p[i].x * p[(i + 1) % p.Count].y - p[(i + 1) % p.Count].x * p[i].y;
        return a / 2;
    }
}
