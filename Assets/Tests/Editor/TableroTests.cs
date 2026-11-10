using System.Linq;
using NUnit.Framework;

public class TableroTests
{
    static readonly (int x, int y) Este = (1, 0), Oeste = (-1, 0);

    // Fila única entre muros; las alturas van en una cadena paralela.
    static Tablero Fila(string fila, string altura) =>
        new(new[] { new string('#', fila.Length), fila, new string('#', fila.Length) },
            new[] { new string('0', fila.Length), altura, new string('0', fila.Length) });

    [Test]
    public void EmpujarMueveCajaYPanda()
    {
        var t = Fila("#PB.#", "00000");
        Assert.IsTrue(t.Empujar(Este, out var cayo));
        Assert.IsFalse(cayo);
        Assert.IsTrue(t.Cajas.Contains((3, 1)));
        Assert.AreEqual((2, 1), t.Panda);
    }

    [Test]
    public void EmpujarBloqueadoPorMuroOCaja()
    {
        Assert.IsFalse(Fila("#PB#", "0000").Empujar(Este, out _));
        Assert.IsFalse(Fila("#PBB.#", "000000").Empujar(Este, out _));
    }

    [Test]
    public void CajaCaeDeUnBordeYNoSube()
    {
        var t = Fila("#PB.#", "01100");
        Assert.IsTrue(t.Empujar(Este, out var cayo));
        Assert.IsFalse(cayo);
        Assert.AreEqual(0, t.Altura((3, 1)));
        Assert.IsFalse(Fila("#PB.#", "00010").Empujar(Este, out _));
    }

    [Test]
    public void CajaCaeAlCanon()
    {
        var t = Fila("#PB~#", "00000");
        Assert.IsTrue(t.Empujar(Este, out var cayo));
        Assert.IsTrue(cayo);
        Assert.AreEqual(0, t.Cajas.Count);
    }

    [Test]
    public void JalarRetrocedeConLaCaja()
    {
        var t = Fila("#.PB#", "00000");
        Assert.IsTrue(t.Jalar(Este));
        Assert.AreEqual((1, 1), t.Panda);
        Assert.IsTrue(t.Cajas.Contains((2, 1)));
        Assert.IsFalse(Fila("#PB.#", "00000").Jalar(Este)); // pared detrás
    }

    [Test]
    public void SubirAUnaCajaYCruzarALaCornisa()
    {
        var t = Fila("#PB.#", "00011");
        Assert.IsFalse(Solver.Region(t, subir: false).Any(n => n.celda == (3, 1)), "sin subir a la caja no se llega a la cornisa");
        Assert.IsTrue(t.Subir(Este));
        Assert.AreEqual(1, t.Nivel);
        Assert.IsTrue(t.Pasos(t.Panda, true).Contains(((3, 1), false)), "desde la caja se pasa a la cornisa");
    }

    [Test]
    public void RampaConectaAlturas()
    {
        var t = Fila("#P/.#", "00011");
        Assert.IsTrue(Solver.Region(t).Any(n => n.celda == (3, 1)));
        Assert.IsFalse(Solver.Region(Fila("#P..#", "00011")).Any(n => n.celda == (3, 1)));
    }

    [Test]
    public void HerramientasTalarPicarPuenteYCerradura()
    {
        var t = Fila("#Pt#", "0000");
        Assert.AreEqual(Uso.FaltaHerramienta, t.Usar(Este).uso);
        t.Inventario.Agregar(Objeto.Hacha);
        Assert.AreEqual(Uso.SinEquipar, t.Usar(Este).uso, "hay que tenerla en la mano");
        Assert.IsFalse(t.Equipar(Objeto.Pico), "no se equipa lo que no se tiene");
        Assert.IsTrue(t.Equipar(Objeto.Hacha));
        Assert.AreEqual(Uso.Golpe, t.Usar(Este).uso);
        Assert.AreEqual(Uso.Golpe, t.Usar(Este).uso);
        Assert.AreEqual(2, t.Danio((2, 1)));
        Assert.AreEqual(Uso.Talar, t.Usar(Este).uso, "al tercer golpe se tala");
        Assert.AreEqual(2, t.Inventario.Cantidad(Objeto.Madera));
        Assert.AreEqual(1, t.Inventario.Cantidad(Objeto.Hacha), "el hacha no se gasta");
        Assert.IsTrue(t.Caminable((2, 1)), "queda un tocón que se pisa");
        Assert.AreEqual('u', t.Celda((2, 1)));

        var p = Fila("#P~~.#", "000000");
        p.Inventario.Agregar(Objeto.Puente);
        Assert.AreEqual(Uso.SinEquipar, p.Usar(Este).uso, "el puente también se elige en la barra");
        p.Equipar(Objeto.Puente);
        var uso = p.Usar(Este);
        Assert.AreEqual(Uso.Puente, uso.uso);
        CollectionAssert.AreEquivalent(new[] { (2, 1), (3, 1) }, uso.celdas);
        Assert.AreEqual(0, p.Inventario.Cantidad(Objeto.Puente));
        Assert.IsNull(p.Equipada, "consumible agotado: mano vacía");

        var c = Fila("#PL.#", "00000");
        c.Inventario.Agregar(Objeto.Llave);
        c.Equipar(Objeto.Llave);
        Assert.AreEqual(Uso.Abrir, c.Usar(Este).uso);
        Assert.IsTrue(c.Caminable((2, 1)));
    }

    [Test]
    public void PuertaDependeDeLasPlacasDeSuIsla()
    {
        var t = Fila("#PBT.D~D#", "000000000");
        Assert.IsFalse(t.Caminable((5, 1)));
        Assert.IsTrue(t.Caminable((7, 1)), "la otra isla no tiene placas");
        t.Empujar(Este, out _);
        Assert.IsTrue(t.Caminable((5, 1)));
    }

    [Test]
    public void SolverEncuentraYDescartaSoluciones()
    {
        Assert.IsNotNull(Solver.Resolver(Fila("#PB.T.D.E#", "0000000000"), t => t.Gano));
        var contraLaPared = Fila("#BP.T.D.E#", "0000000000");
        Assert.IsNull(Solver.Resolver(contraLaPared, t => t.Gano, jalar: false), "sin jalar la caja no sale de la pared");
        Assert.IsNotNull(Solver.Resolver(contraLaPared, t => t.Gano), "jalando sí");
    }

    [Test]
    public void ElDanioSeConservaEntreCopiasYSinHerramientaNoCuenta()
    {
        var t = Fila("#Po#", "0000");
        Assert.AreEqual(Uso.FaltaHerramienta, t.Usar(Este).uso);
        Assert.AreEqual(0, t.Danio((2, 1)));
        t.Inventario.Agregar(Objeto.Pico);
        t.Equipar(Objeto.Pico);
        t.Usar(Este);
        var copia = t.Copia(); // así lo guarda R al entrar a una isla
        Assert.AreEqual(1, copia.Danio((2, 1)));
        copia.Usar(Este);
        Assert.AreEqual(1, t.Danio((2, 1)), "la copia es independiente");
    }

    [Test]
    public void LaPlacaDeColorSoloAceptaSuCaja()
    {
        var roja = Fila("#PR.r.D~D#", "0000000000");
        roja.Empujar(Este, out _);
        roja.Empujar(Este, out _);
        Assert.AreEqual('R', roja.ColorCaja((4, 1)), "el color viaja con la caja");
        Assert.IsTrue(roja.PuertaAbierta(roja.Isla((1, 1))));

        var azul = Fila("#PA.r.D#", "00000000");
        azul.Empujar(Este, out _);
        azul.Empujar(Este, out _);
        Assert.IsFalse(azul.PuertaAbierta(azul.Isla((1, 1))), "la caja azul no activa la placa roja");

        var comodin = Fila("#PR.T.D#", "00000000");
        comodin.Empujar(Este, out _);
        comodin.Empujar(Este, out _);
        Assert.IsTrue(comodin.PuertaAbierta(comodin.Isla((1, 1))), "la placa T acepta cualquier caja");
    }

    [Test]
    public void LaHerramientaSeGastaYSeRompeALaTercera()
    {
        var t = Fila("#Pttt#", "000000");
        t.Inventario.Agregar(Objeto.Hacha);
        t.Equipar(Objeto.Hacha);
        for (int pino = 0; pino < 3; pino++)
        {
            Assert.AreEqual(Inventario.DurabilidadMaxima - pino, t.Inventario.Durabilidad(Objeto.Hacha));
            while (t.Usar(Este).uso == Uso.Golpe) { }
            t.Panda = Tablero.Mas(t.Panda, Este);
        }
        Assert.AreEqual(0, t.Inventario.Cantidad(Objeto.Hacha), "a la tercera se rompe");
        Assert.IsNull(t.Equipada, "y la mano queda vacía");
        Assert.AreEqual(6, t.Inventario.Cantidad(Objeto.Madera));
        t.Inventario.Agregar(Objeto.Piedra);
        Assert.IsTrue(t.Inventario.Craftear(Inventario.Herramientas[0]), "con lo sobrante se craftea otra");
        Assert.AreEqual(Inventario.DurabilidadMaxima, t.Inventario.Durabilidad(Objeto.Hacha), "nueva");
    }

    [Test]
    public void ElTesoroSeRecogeYNoEsMaterial()
    {
        var t = Fila("#P$#", "0000");
        t.Panda = (2, 1);
        Assert.AreEqual(Objeto.Tesoro, t.Recoger());
        Assert.IsFalse(Inventario.Herramientas.Any(r => r.Costo.Any(c => c.objeto == Objeto.Tesoro)));
    }

    [Test]
    public void ConAyudaSeSubeALaCornisaPeroNoAUnaParedNiMuyAlta()
    {
        var t = Fila("#Pv.#", "00110");
        Assert.IsTrue(t.Aupar(Este));
        Assert.AreEqual((2, 1), t.Panda);
        Assert.IsTrue(Solver.Region(t).Any(c => c.celda == (1, 1)), "bajar de la cornisa es como cualquier borde");
        Assert.IsFalse(Fila("#P..#", "00110").Aupar(Este), "sin cornisa, una pared no se sube");
        Assert.IsFalse(Fila("#Pv.#", "00330").Aupar(Este), "3 de alto es demasiado");
        Assert.IsTrue(Fila("#Pv.#", "00220").Aupar(Este));
        Assert.IsTrue(Solver.Region(Fila("#Pv.#", "00110")).Any(c => c.celda == (3, 1)), "el solver la usa");
    }

    [Test]
    public void ElCompaneroEmpujaRecogeYGolpeaDesdeSuCelda()
    {
        var t = Fila("#P.B.w#", "0000000");
        Assert.IsTrue(t.Empujar((2, 1), Este, out var cayo));
        Assert.IsFalse(cayo);
        Assert.IsTrue(t.Cajas.Contains((4, 1)));
        Assert.AreEqual((1, 1), t.Panda, "el panda no se mueve");
        Assert.AreEqual(Objeto.Madera, t.Recoger((5, 1)));

        var u = Fila("#P.t#", "00000");
        u.Inventario.Agregar(Objeto.Hacha);
        Assert.AreEqual(Uso.Golpe, u.Usar((3, 1), 0, Objeto.Hacha).uso, "usa la herramienta de la mochila común sin que el panda la tenga en la mano");
    }

    [Test]
    public void ElCompaneroNoEmpujaLaCajaSobreElPanda()
    {
        var t = Fila("#.BP#", "00000");
        Assert.IsFalse(t.Empujar((1, 1), Este, out _));
    }
}
