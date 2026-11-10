using System.Collections.Generic;
using System.Linq;

// Un nivel de islas: piezas (islas, cañones, conectores) estampadas en un lienzo con posición y altitud base.
// Produce el mapa y las alturas que lee Tablero (altura codificada como '0' + h) y el nombre de la isla de cada celda.
public class NivelIslas
{
    public class Pieza
    {
        public readonly int X, Y, Altitud;
        public readonly string[] Mapa, Altura; // Altura null = todo a la altitud base
        public readonly string Nombre;         // null en cañones y conectores

        public Pieza(int x, int y, int altitud, string[] mapa, string[] altura = null, string nombre = null) =>
            (X, Y, Altitud, Mapa, Altura, Nombre) = (x, y, altitud, mapa, altura, nombre);
    }

    public readonly string Nombre;
    public readonly string[] Mapa, Altura;
    readonly string[][] nombres;

    public NivelIslas(string nombre, IEnumerable<Pieza> piezas, int margen = 2)
    {
        Nombre = nombre;
        var lista = piezas.ToList();
        int ancho = lista.Max(p => p.X + p.Mapa.Max(f => f.Length)) + 2 * margen, alto = lista.Max(p => p.Y + p.Mapa.Length) + 2 * margen;
        var mapa = Enumerable.Range(0, alto).Select(_ => Enumerable.Repeat(' ', ancho).ToArray()).ToArray();
        var altura = Enumerable.Range(0, alto).Select(_ => Enumerable.Repeat(' ', ancho).ToArray()).ToArray();
        nombres = Enumerable.Range(0, alto).Select(_ => new string[ancho]).ToArray();
        foreach (var p in lista)
            for (int y = 0; y < p.Mapa.Length; y++)
            for (int x = 0; x < p.Mapa[y].Length; x++)
            {
                if (p.Mapa[y][x] == ' ') continue; // el vacío de una pieza no tapa a otra
                int gx = p.X + x + margen, gy = p.Y + y + margen;
                mapa[gy][gx] = p.Mapa[y][x];
                altura[gy][gx] = (char)('0' + p.Altitud + (p.Altura == null ? 0 : p.Altura[y][x] - '0'));
                if (p.Nombre != null) nombres[gy][gx] = p.Nombre;
            }
        Mapa = mapa.Select(f => new string(f)).ToArray();
        Altura = altura.Select(f => new string(f)).ToArray();
    }

    public string NombreEn((int x, int y) c) => c.y >= 0 && c.y < nombres.Length && c.x >= 0 && c.x < nombres[c.y].Length ? nombres[c.y][c.x] : null;
}
