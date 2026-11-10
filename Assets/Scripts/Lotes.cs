using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Miles de mallas chicas (matitas, losetas, pinitos del valle) combinadas en una malla por color:
// una llamada de dibujo por color en lugar de una por objeto.
public class Lotes
{
    readonly Dictionary<Color, List<CombineInstance>> porColor = new();

    public void Poner(Mesh malla, Vector3 pos, Quaternion giro, Vector3 escala, Color color)
    {
        if (!porColor.TryGetValue(color, out var lista)) porColor[color] = lista = new List<CombineInstance>();
        lista.Add(new CombineInstance { mesh = malla, transform = Matrix4x4.TRS(pos, giro, escala) });
    }

    public void Combinar(Transform padre, string nombre, bool sombras = false, Material material = null)
    {
        foreach (var (color, lista) in porColor)
        {
            var malla = new Mesh { name = nombre, indexFormat = IndexFormat.UInt32 };
            malla.CombineMeshes(lista.ToArray(), true, true);
            var go = new GameObject(nombre, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(padre, false);
            go.GetComponent<MeshFilter>().sharedMesh = malla;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = material ? material : Bioma.Mat(color);
            r.shadowCastingMode = sombras ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }
        porColor.Clear();
    }
}
