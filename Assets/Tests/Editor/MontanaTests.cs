using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// "Sube la montaña": se resuelve paso a paso como juega el jugador (el estado final de un paso es el inicio del
// siguiente) y se comprueban las metas de dificultad de la spec, la subida física y las trampas de diseño.
public class MontanaTests
{
    static readonly NivelIslas Nivel = Niveles.Montana;

    // Zona de un paso: sus islas, la primera del paso siguiente y los cañones/puentes.
    static Func<(int x, int y), bool> Zona(Tablero t, int paso, params string[] extra)
    {
        var ruta = Niveles.RutaMontana;
        var islas = ruta[paso].islas.Concat(paso + 1 < ruta.Length ? ruta[paso + 1].islas.Take(1) : Array.Empty<string>()).Concat(extra).ToHashSet();
        return c => Nivel.NombreEn(c) is string n ? islas.Contains(n) : t.Celda(c) is '~' or 'H';
    }

    static Func<Tablero, bool> Meta(int paso)
    {
        var ruta = Niveles.RutaMontana;
        string siguiente = paso + 1 < ruta.Length ? ruta[paso + 1].islas[0] : null;
        return x => siguiente == null ? x.Gano : Nivel.NombreEn(x.Panda) == siguiente && !x.SobreCaja;
    }

    // Estado al empezar cada paso (índice = paso) y acciones mínimas de cada uno; se calcula una vez.
    static List<Tablero> inicios;
    static List<int> acciones;

    static void Recorrer()
    {
        if (inicios != null) return;
        (inicios, acciones) = (new List<Tablero>(), new List<int>());
        var t = new Tablero(Nivel.Mapa, Nivel.Altura);
        for (int paso = 0; paso < Niveles.RutaMontana.Length; paso++)
        {
            inicios.Add(t);
            var fin = Solver.Resolver(t, Meta(paso), out int n, zona: Zona(t, paso), limite: 400000);
            Assert.IsNotNull(fin, $"el paso {string.Join("+", Niveles.RutaMontana[paso].islas)} no tiene solución");
            acciones.Add(n);
            t = fin;
        }
        Assert.IsTrue(t.Gano);
    }

    static int Paso(string isla) => Array.FindIndex(Niveles.RutaMontana, r => r.islas.Contains(isla));

    [Test]
    public void SeSubeLaMontanaYCadaTramoCumpleSuDificultad()
    {
        Recorrer();
        var ruta = Niveles.RutaMontana;
        for (int i = 0; i < ruta.Length; i++)
            TestContext.WriteLine($"{ruta[i].tramo,-7} {string.Join("+", ruta[i].islas),-22} {acciones[i]} acciones");

        Assert.IsTrue(Enumerable.Range(0, ruta.Length).Where(i => ruta[i].tramo == "Falda").All(i => acciones[i] >= 1 && acciones[i] <= 15), "falda: tutorial sencillo");
        Assert.GreaterOrEqual(acciones[Paso("Pedregal")], 18, "ladera: salas de cajas difíciles");
        Assert.GreaterOrEqual(acciones[Paso("Cueva de la ladera")], 18);
        Assert.GreaterOrEqual(Enumerable.Range(0, ruta.Length).Where(i => ruta[i].tramo == "Cumbre").Sum(i => acciones[i]), 20, "cumbre");

        var t = new Tablero(Nivel.Mapa, Nivel.Altura);
        var llave = t.TodasLasCeldas().First(c => t.Celda(c) == 'K');
        Assert.GreaterOrEqual(t.Altura(llave) - t.Altura(t.Panda), 12, "se sube físicamente: la llave está mucho más alta que el inicio");
    }

    [Test]
    public void EnLaLaderaHayEmpujesQueObliganAReiniciar()
    {
        Recorrer();
        int paso = Paso("Pedregal");
        var t = inicios[paso];
        var zona = Zona(t, paso);
        int muertos = 0;
        foreach (var (c, s) in Solver.Region(t, zona: zona))
            foreach (var d in Tablero.Dirs)
            {
                var u = t.Copia();
                (u.Panda, u.SobreCaja) = (c, s);
                if (u.Empujar(d, out _) && Solver.Resolver(u, Meta(paso), zona: zona, limite: 400000) == null) muertos++;
            }
        Assert.Greater(muertos, 0, "debe existir al menos un empuje que deje la isla sin solución");
    }

    [Test]
    public void EnElColladoElPuenteEquivocadoDejaElNivelSinSolucion()
    {
        Recorrer();
        int paso = Paso("Collado");
        var t = inicios[paso];
        var oeste = t.TodasLasCeldas().First(c => Nivel.NombreEn(c) == "Collado" && t.Celda(Tablero.Mas(c, (-1, 0))) == '~');
        var cumbre = new[] { "Collado", "Grieta", "Glaciar", "Cumbre" };
        bool EnCumbre((int x, int y) c) => Nivel.NombreEn(c) is string n ? cumbre.Contains(n) : t.Celda(c) is '~' or 'H';

        var u = Solver.Resolver(t, x => x.Panda == oeste && !x.SobreCaja, zona: EnCumbre); // llegar a la orilla de la Grieta
        Assert.IsNotNull(u);
        Assert.IsTrue(u.Inventario.Craftear(Inventario.Herramientas.First(r => r.Resultado == Objeto.Puente)), "alcanza para un puente");
        u.Equipar(Objeto.Puente);
        Assert.AreEqual(Uso.Puente, u.Usar((-1, 0)).uso);
        Assert.IsNull(Solver.Resolver(u, x => x.Gano, zona: EnCumbre, limite: 400000), "gastar el puente en la Grieta deja sin material para el Glaciar");
    }
}
