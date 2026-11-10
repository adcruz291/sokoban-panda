using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Cinemáticas de los Clásicos: la animación está en Cinematicas; aquí se aplican los cambios de reglas.
public partial class JuegoSokoban
{
    IEnumerator ConstruirPuente(List<Vector2Int> abismo, Vector2Int desde, bool colgante)
    {
        cinematica = true;
        yield return Cinematicas.Puente(camara, raiz, abismo.Select(AMundo).ToList(), AMundo(desde), colgante);
        foreach (var c in abismo) Abrir(c);
        Avisar($"Construiste un {Inventario.Nombre(colgante ? Objeto.PuenteColgante : Objeto.Puente)}");
        cinematica = false;
    }

    IEnumerator RomperMuro(Vector2Int c)
    {
        cinematica = true;
        yield return Cinematicas.Golpes(this, camara, panda.transform, barreras[c], raiz, false);
        Abrir(c);
        Avisar("¡Rompiste el muro!");
        cinematica = false;
    }
}
