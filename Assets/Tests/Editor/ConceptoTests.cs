using System;
using NUnit.Framework;

public class ConceptoTests
{
    // Resuelve isla por isla: el estado final de una es el inicio de la siguiente (como juega el jugador).
    [Test]
    public void CadaIslaTieneSolucionYLaPedregalExigeJalar()
    {
        var t = new Tablero(Niveles.Concepto.Mapa, Niveles.Concepto.Altura);
        Assert.AreEqual(5, t.Islas);
        for (int i = 0; i < t.Islas; i++)
        {
            int isla = i, siguiente = i + 1;
            var actual = t;
            Func<(int x, int y), bool> zona = c => actual.Isla(c) == isla || actual.Isla(c) == siguiente || actual.Isla(c) < 0;
            Func<Tablero, bool> meta = x => x.Gano || (x.Isla(x.Panda) == siguiente && !x.SobreCaja);
            if (i == 2) Assert.IsNull(Solver.Resolver(t, meta, jalar: false, zona: zona), "la isla 3 debe necesitar jalar");
            t = Solver.Resolver(t, meta, zona: zona);
            Assert.IsNotNull(t, $"la isla {i + 1} no tiene solución");
        }
        Assert.IsTrue(t.Gano);
    }
}
