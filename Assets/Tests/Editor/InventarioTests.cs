using NUnit.Framework;

public class InventarioTests
{
    static Receta Puente => Inventario.Recetas[0];

    [Test]
    public void RecogerSumaUno()
    {
        var inv = new Inventario();
        inv.Agregar(Objeto.Madera);
        Assert.AreEqual(1, inv.Cantidad(Objeto.Madera));
    }

    [Test]
    public void NoCrafteaSinMaterialesNiDescuenta()
    {
        var inv = new Inventario();
        inv.Agregar(Objeto.Madera);
        inv.Agregar(Objeto.Cuerda);
        Assert.IsFalse(inv.Craftear(Puente));
        Assert.AreEqual(1, inv.Cantidad(Objeto.Madera));
        Assert.AreEqual(1, inv.Cantidad(Objeto.Cuerda));
        Assert.AreEqual(0, inv.Cantidad(Objeto.Puente));
    }

    [Test]
    public void CrafteaYDescuentaMateriales()
    {
        var inv = new Inventario();
        inv.Agregar(Objeto.Madera);
        inv.Agregar(Objeto.Madera);
        inv.Agregar(Objeto.Cuerda);
        Assert.IsTrue(inv.Craftear(Puente));
        Assert.AreEqual(0, inv.Cantidad(Objeto.Madera));
        Assert.AreEqual(0, inv.Cantidad(Objeto.Cuerda));
        Assert.AreEqual(1, inv.Cantidad(Objeto.Puente));
    }

    [Test]
    public void UsarObjetoLoGasta()
    {
        var inv = new Inventario();
        Assert.IsFalse(inv.Gastar(Objeto.Pico));
        inv.Agregar(Objeto.Pico);
        Assert.IsTrue(inv.Gastar(Objeto.Pico));
        Assert.AreEqual(0, inv.Cantidad(Objeto.Pico));
    }

    [Test]
    public void PuenteColganteNecesitaHierroYDiceQueFalta()
    {
        var inv = new Inventario();
        for (int i = 0; i < 3; i++) inv.Agregar(Objeto.Madera);
        inv.Agregar(Objeto.Cuerda);
        inv.Agregar(Objeto.Cuerda);
        var colgante = Inventario.Recetas[1];
        Assert.IsFalse(inv.Craftear(colgante));
        Assert.AreEqual("1 Hierro", inv.Faltante(colgante));
        inv.Agregar(Objeto.Hierro);
        Assert.IsTrue(inv.Craftear(colgante));
        Assert.AreEqual(1, inv.Cantidad(Objeto.PuenteColgante));
        Assert.AreEqual("1 Madera, 2 Piedra", inv.Faltante(Inventario.Recetas[2])); // el colgante gastó toda la madera
    }
}
