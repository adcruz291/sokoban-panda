using System.Collections.Generic;
using UnityEngine;

// Icono de cada objeto: una cámara oculta fotografía su modelo 3D (Bioma.ModeloObjeto) sobre fondo transparente.
// Así la barra rápida y el crafteo tienen el mismo estilo que el mundo, sin imágenes externas.
public static class Iconos
{
    const int Tam = 128;
    static readonly Dictionary<Objeto, Texture2D> hechos = new();

    public static Texture2D De(Objeto objeto)
    {
        if (hechos.TryGetValue(objeto, out var icono) && icono) return icono;
        var estudio = new GameObject("Estudio de iconos").transform;
        estudio.position = new Vector3(0, -300, 0); // lejos de todo lo demás
        var modelo = new GameObject("Modelo").transform;
        modelo.SetParent(estudio, false);
        modelo.localRotation = Quaternion.Euler(0, 35, 0);
        Bioma.ModeloObjeto(modelo, objeto, false);
        var limites = Bioma.Limites(modelo.gameObject);

        var camara = new GameObject("Camara de iconos").AddComponent<Camera>();
        camara.transform.SetParent(estudio, false);
        camara.transform.position = limites.center + new Vector3(0, 0.6f, -1f).normalized * 5f;
        camara.transform.LookAt(limites.center);
        (camara.orthographic, camara.orthographicSize) = (true, Mathf.Max(limites.extents.x, limites.extents.y, limites.extents.z) * 1.25f);
        (camara.clearFlags, camara.backgroundColor) = (CameraClearFlags.SolidColor, Color.clear);
        (camara.nearClipPlane, camara.farClipPlane) = (0.1f, 12f);
        var rt = RenderTexture.GetTemporary(Tam, Tam, 24, RenderTextureFormat.ARGB32);
        camara.targetTexture = rt;
        camara.Render();

        var anterior = RenderTexture.active;
        RenderTexture.active = rt;
        icono = new Texture2D(Tam, Tam, TextureFormat.RGBA32, false) { name = "Icono " + objeto };
        icono.ReadPixels(new Rect(0, 0, Tam, Tam), 0, 0);
        icono.Apply();
        RenderTexture.active = anterior;
        camara.targetTexture = null;
        RenderTexture.ReleaseTemporary(rt);
        Object.DestroyImmediate(estudio.gameObject); // inmediato: el siguiente icono del mismo frame no debe ver este modelo
        return hechos[objeto] = icono;
    }
}
