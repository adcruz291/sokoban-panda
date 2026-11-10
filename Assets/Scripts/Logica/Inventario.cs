using System.Collections.Generic;
using System.Linq;

public enum Objeto { Madera, Piedra, Cuerda, Hierro, Puente, PuenteColgante, Pico, Llave, Hacha, Tesoro }

public class Receta
{
    public readonly Objeto Resultado;
    public readonly (Objeto objeto, int cantidad)[] Costo;

    public Receta(Objeto resultado, params (Objeto, int)[] costo)
    {
        Resultado = resultado;
        Costo = costo;
    }

    public override string ToString() =>
        $"{Inventario.Nombre(Resultado)} = " + string.Join(" + ", Costo.Select(c => $"{c.cantidad} {Inventario.Nombre(c.objeto)}"));
}

// Materiales y objetos del panda en el nivel actual. C# puro para poder probarlo en EditMode.
public class Inventario
{
    public const int LargoAbismoColgante = 4; // abismos de 4+ celdas necesitan Puente colgante

    public static readonly Receta[] Recetas =
    {
        new(Objeto.Puente, (Objeto.Madera, 2), (Objeto.Cuerda, 1)),
        new(Objeto.PuenteColgante, (Objeto.Madera, 3), (Objeto.Cuerda, 2), (Objeto.Hierro, 1)),
        new(Objeto.Pico, (Objeto.Madera, 1), (Objeto.Piedra, 2)),
    };

    // Nivel concepto: herramientas que no se gastan (Hacha, Pico) y el Puente, que sí.
    public static readonly Receta[] Herramientas =
    {
        new(Objeto.Hacha, (Objeto.Madera, 1), (Objeto.Piedra, 1)),
        new(Objeto.Pico, (Objeto.Madera, 2), (Objeto.Piedra, 1)),
        new(Objeto.Puente, (Objeto.Madera, 2), (Objeto.Cuerda, 1)),
    };

    // Usos (objetos rotos) que aguanta una herramienta recién crafteada.
    public const int DurabilidadMaxima = 3;

    readonly Dictionary<Objeto, int> cantidad = new();
    readonly Dictionary<Objeto, int> usos = new(); // usos que le quedan a la herramienta en uso (si falta: nueva)

    public Inventario Copia()
    {
        var copia = new Inventario();
        foreach (var par in cantidad) copia.cantidad[par.Key] = par.Value;
        foreach (var par in usos) copia.usos[par.Key] = par.Value;
        return copia;
    }

    public int Durabilidad(Objeto o) => Cantidad(o) == 0 ? 0 : usos.TryGetValue(o, out var n) ? n : DurabilidadMaxima;

    // Gasta un uso de la herramienta; al llegar a 0 se rompe (se pierde una). Devuelve true si se rompió.
    public bool Desgastar(Objeto o)
    {
        int quedan = Durabilidad(o) - 1;
        if (quedan > 0)
        {
            usos[o] = quedan;
            return false;
        }
        usos.Remove(o);
        Gastar(o);
        return true;
    }

    public string Clave() => string.Join(",", cantidad.Where(p => p.Value > 0).OrderBy(p => p.Key).Select(p => $"{p.Key}{p.Value}")) +
        string.Concat(usos.OrderBy(p => p.Key).Select(p => $"·{p.Key}{p.Value}"));

    public static string Nombre(Objeto o) => o == Objeto.PuenteColgante ? "Puente colgante" : o.ToString();
    public int Cantidad(Objeto o) => cantidad.TryGetValue(o, out var n) ? n : 0;
    public void Agregar(Objeto o) => cantidad[o] = Cantidad(o) + 1;
    public bool PuedeCraftear(Receta r) => r.Costo.All(c => Cantidad(c.objeto) >= c.cantidad);

    // Texto con lo que falta para la receta, vacío si se puede craftear.
    public string Faltante(Receta r) =>
        string.Join(", ", r.Costo.Where(c => Cantidad(c.objeto) < c.cantidad)
            .Select(c => $"{c.cantidad - Cantidad(c.objeto)} {Nombre(c.objeto)}"));

    public bool Craftear(Receta r)
    {
        if (!PuedeCraftear(r)) return false;
        foreach (var c in r.Costo) cantidad[c.objeto] -= c.cantidad;
        Agregar(r.Resultado);
        return true;
    }

    public bool Gastar(Objeto o)
    {
        if (Cantidad(o) == 0) return false;
        cantidad[o]--;
        return true;
    }
}
