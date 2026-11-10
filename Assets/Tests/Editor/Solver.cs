using System;
using System.Collections.Generic;
using System.Linq;

// BFS sobre acciones (empujar, jalar, usar herramienta, craftear); entre acciones el panda recorre libre su región.
public static class Solver
{
    public static Tablero Resolver(Tablero inicio, Func<Tablero, bool> meta, bool jalar = true, bool subir = true, int limite = 200000,
        Func<(int x, int y), bool> zona = null) => Resolver(inicio, meta, out _, jalar, subir, limite, zona);

    // acciones: cuántas acciones (empujar, jalar, romper, construir, craftear) usa la solución más corta.
    public static Tablero Resolver(Tablero inicio, Func<Tablero, bool> meta, out int acciones, bool jalar = true, bool subir = true,
        int limite = 200000, Func<(int x, int y), bool> zona = null) // zona: celdas por las que puede andar el panda (por defecto, todas)
    {
        var vistos = new HashSet<string>();
        var cola = new Queue<(Tablero t, int n)>();
        int nivel = 0;
        Encolar(inicio.Copia());
        while (cola.Count > 0)
        {
            var (t, n) = cola.Dequeue();
            nivel = n + 1;
            var region = Region(t, subir, zona);
            foreach (var (c, s) in region)
            {
                var aqui = Con(t, c, s);
                if (!meta(aqui)) continue;
                acciones = n;
                return aqui;
            }
            foreach (var (c, s) in region)
            foreach (var d in Tablero.Dirs)
            {
                var u = Con(t, c, s);
                if (u.Empujar(d, out _)) Encolar(u);
                u = Con(t, c, s);
                if (jalar && u.Jalar(d)) Encolar(u);
                u = Con(t, c, s);
                u.Equipar(Necesita(u.Celda(Tablero.Mas(c, d)))); // elegir en la barra no cuesta
                var uso = u.Usar(d).uso;
                while (uso == Uso.Golpe) uso = u.Usar(d).uso; // romper = mantener E hasta el último golpe
                if (uso is Uso.Talar or Uso.Picar or Uso.Puente or Uso.Abrir) Encolar(u);
            }
            // Craftear solo si no se tiene: siempre se puede craftear justo antes de usarlo, así que no se pierden soluciones.
            foreach (var r in Inventario.Herramientas.Where(r => t.Inventario.Cantidad(r.Resultado) == 0 && t.Inventario.PuedeCraftear(r)))
            {
                var u = t.Copia();
                u.Inventario.Craftear(r);
                Encolar(u);
            }
            if (vistos.Count > limite) throw new InvalidOperationException($"El solver pasó de {limite} estados");
        }
        acciones = -1;
        return null;

        void Encolar(Tablero t)
        {
            foreach (var (c, s) in Region(t, subir, zona).Where(n => !n.sobreCaja)) // recoger nunca perjudica
            {
                t.Panda = c;
                t.Recoger();
            }
            var minimo = Region(t, subir, zona).OrderBy(n => n.celda).ThenBy(n => n.sobreCaja).First();
            (t.Panda, t.SobreCaja) = minimo;
            if (vistos.Add(t.Estado() + minimo)) cola.Enqueue((t, nivel));
        }
    }

    static Objeto? Necesita(char c) => c switch { 't' => Objeto.Hacha, 'o' or '%' => Objeto.Pico, '~' => Objeto.Puente, 'L' => Objeto.Llave, _ => null };

    static Tablero Con(Tablero t, (int x, int y) c, bool s)
    {
        var u = t.Copia();
        (u.Panda, u.SobreCaja) = (c, s);
        return u;
    }

    public static List<((int x, int y) celda, bool sobreCaja)> Region(Tablero t, bool subir = true, Func<(int x, int y), bool> zona = null)
    {
        var lista = new List<((int x, int y), bool)> { (t.Panda, t.SobreCaja) };
        var vistos = new HashSet<((int x, int y), bool)>(lista);
        for (int i = 0; i < lista.Count; i++)
        {
            var (c, s) = lista[i];
            int nivel = t.Altura(c) + (s ? 1 : 0);
            foreach (var paso in t.Pasos(c, s))
                if ((subir || !paso.sobreCaja || t.Altura(paso.celda) < nivel) && (zona == null || zona(paso.celda)) && vistos.Add(paso))
                    lista.Add(paso);
        }
        return lista;
    }
}
