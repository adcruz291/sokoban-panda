using System.Linq;
using NUnit.Framework;

// "Tutorial: la Falda": cada isla tiene solución y exige la mecánica que enseña.
public class TutorialTests
{
    static readonly NivelIslas Nivel = Niveles.Tutorial;

    static System.Func<(int x, int y), bool> Zona(Tablero t, params string[] islas) =>
        c => Nivel.NombreEn(c) is string n ? islas.Contains(n) : t.Celda(c) is '~' or 'H';

    // Estado al llegar a la isla "destino" resolviendo en orden desde el inicio.
    static Tablero Hasta(string destino)
    {
        var ruta = Niveles.RutaFalda.Select(r => r.islas[0]).ToArray();
        var t = new Tablero(Nivel.Mapa, Nivel.Altura);
        for (int i = 0; ruta[i] != destino; i++)
        {
            string siguiente = ruta[i + 1];
            t = Solver.Resolver(t, x => Nivel.NombreEn(x.Panda) == siguiente && !x.SobreCaja, zona: Zona(t, ruta[i], siguiente));
            Assert.IsNotNull(t, $"{ruta[i]} no tiene solución");
        }
        return t;
    }

    [Test]
    public void CadaIslaTieneSolucionYSeLlegaALaBandera()
    {
        var t = Hasta("Isla zen");
        Assert.IsNotNull(Solver.Resolver(t, x => x.Gano, zona: Zona(t, "Isla zen")));
    }

    [Test]
    public void EnElLaberintoSinJalarNoHaySolucion()
    {
        var t = Hasta("Laberinto");
        var zona = Zona(t, "Laberinto", "Isla zen");
        Assert.IsNull(Solver.Resolver(t, x => Nivel.NombreEn(x.Panda) == "Isla zen", jalar: false, zona: zona));
        Assert.IsNotNull(Solver.Resolver(t, x => Nivel.NombreEn(x.Panda) == "Isla zen", zona: zona));
    }

    [Test]
    public void SinPuenteNoSeSaleDelClaroYSinPicoNoSeSaleDelTaller()
    {
        var t = new Tablero(Nivel.Mapa, Nivel.Altura);
        Assert.IsFalse(Solver.Region(t).Any(c => Nivel.NombreEn(c.celda) == "Taller"), "el cañón separa el Claro del Taller");

        // La roca es el único paso: si fuera muro, el Taller no tendría salida (la solución normal la cubre el otro test).
        var roca = t.TodasLasCeldas().Single(c => Nivel.NombreEn(c) == "Taller" && t.Celda(c) == 'o');
        var mapa = Nivel.Mapa.Select(f => f.ToCharArray()).ToArray();
        mapa[roca.y][roca.x] = '#';
        var sinRoca = new Tablero(mapa.Select(f => new string(f)).ToArray(), Nivel.Altura);
        sinRoca = Solver.Resolver(sinRoca, x => Nivel.NombreEn(x.Panda) == "Taller", zona: Zona(sinRoca, "Claro", "Taller"));
        Assert.IsNotNull(sinRoca);
        Assert.IsNull(Solver.Resolver(sinRoca, x => Nivel.NombreEn(x.Panda) == "Laberinto", zona: Zona(sinRoca, "Taller", "Laberinto")));
    }

    [Test]
    public void LaBanderaSoloSeAlcanzaConAyudaDelCompanero()
    {
        var t = Hasta("Isla zen");
        var cornisa = t.TodasLasCeldas().Single(c => t.Celda(c) == 'v' && Nivel.NombreEn(c) == "Isla zen");
        var mapa = Nivel.Mapa.Select(f => f.ToCharArray()).ToArray();
        mapa[cornisa.y][cornisa.x] = '.'; // sin cornisa: una pared normal
        var sinCornisa = new Tablero(mapa.Select(f => new string(f)).ToArray(), Nivel.Altura) { Panda = t.Panda };
        Assert.IsNull(Solver.Resolver(sinCornisa, x => x.Gano, zona: Zona(sinCornisa, "Isla zen")));
    }

    [Test]
    public void ElIsloteDelTesoroEsOpcional()
    {
        var t = new Tablero(Nivel.Mapa, Nivel.Altura);
        Assert.AreEqual(1, t.TodasLasCeldas().Count(c => t.Celda(c) == '$' && Nivel.NombreEn(c) == "Islote del tesoro"));
        Assert.IsFalse(Niveles.RutaFalda.Any(r => r.islas.Contains("Islote del tesoro")), "la ruta no pasa por el islote");
    }
}
