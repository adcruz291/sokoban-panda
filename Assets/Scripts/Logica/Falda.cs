using System.Collections.Generic;

// La Falda (bosquejo "tutorial de nivel vertical"): 4 islas que enseñan una mecánica cada una
// (1 Claro: recolectar y construir el puente · 2 Taller: craftear herramientas, empujar y romper · 3 Laberinto:
// llevar cajas a su color jalando · 4 Isla zen: campamento) más un islote opcional con un tesoro.
// Se define una vez y se usa en dos niveles: el tutorial (la isla zen termina en la bandera E) y la montaña
// (la isla zen sigue por un cañón hacia la Ladera). Verificado por TutorialTests y MontanaTests.
public static partial class Niveles
{
    public const string NombreTutorial = "Tutorial: la Falda";

    public static (string[] islas, string tramo)[] RutaFalda => new[]
    {
        (new[] { "Claro" }, "Falda"), (new[] { "Taller" }, "Falda"), (new[] { "Laberinto" }, "Falda"), (new[] { "Isla zen" }, "Falda"),
    };

    // (dx, dy): desplazamiento de toda la Falda. Salida de la isla zen (montaña): celda (38 + dx, 2 + dy) a altitud 4.
    static IEnumerable<NivelIslas.Pieza> PiezasFalda(int dx, int dy, bool tutorial)
    {
        NivelIslas.Pieza P(int x, int y, int altitud, string[] mapa, string[] altura = null, string nombre = null) =>
            new(x + dx, y + dy, altitud, mapa, altura, nombre);

        // 1 · Claro: madera y cuerda a los lados del panda; el cañón del este se cruza con el Puente (2 madera + 1 cuerda).
        yield return P(0, 8, 0, new[]
        {
            "^^^^^^^^^",
            "^^,..,.^^",
            "^w..,..c^",
            "^,..P...,",
            "^^.,..w^^",
            "^^^^^^^^^",
        }, null, "Claro");
        yield return P(9, 11, 0, new[] { "~~~" });

        // 2 · Taller: Hacha (1 madera + 1 piedra) → talar el pino da la madera del Pico (2 + 1) → la roca libera la rampa.
        // La caja a su placa abre la puerta. Tras el pino, un puente lleva al islote del tesoro.
        yield return P(12, 6, 0, new[]
        {
            "^^^^^^.^^^^^",
            "^^,s..t^^^^^",
            "^^.....^^^^^",
            "^^.B...^^^^^",
            "^^....^^^^^^",
            "......D.o/..",
            "^^w.T.^^^^^^",
            "^^,.s.^^^^^^",
            "^^^^^^^^^^^^",
        }, new[]
        {
            "000000000000",
            "000000000000",
            "000000000000",
            "000000000000",
            "000000000000",
            "000000000011",
            "000000000000",
            "000000000000",
            "000000000000",
        }, "Taller");
        yield return P(18, 4, 0, new[] { "H", "H" });
        yield return P(16, 0, 0, new[]
        {
            "^^^^^",
            "^.$,^",
            "^,..^",
            "^^.^^",
        }, null, "Islote del tesoro");
        yield return P(24, 11, 1, new[] { "HHH" });

        // 3 · Laberinto: la caja roja está en un nicho (solo sale jalando: Shift) y la azul pegada a la pared;
        // cada una va a la placa de su color, y las dos abren la puerta.
        yield return P(27, 7, 1, new[]
        {
            "^^^^^^^^.^^",
            "^^#R#^^^/^^",
            "^^...A..D^^",
            "^^.r..a..^^",
            "./.......^^",
            "^^^.,..,.^^",
            "^^^^^^^^^^^",
        }, new[]
        {
            "11111111211",
            "11111111111",
            "11111111111",
            "11111111111",
            "00111111111",
            "11111111111",
            "11111111111",
        }, "Laberinto");
        yield return P(35, 5, 3, new[] { "H", "H" });

        // 4 · Isla zen: fogata, tienda y material para otro puente. Enseña a subir con ayuda del compañero: en el
        // tutorial la bandera está sobre una cornisa (v); en la montaña la cornisa da al cañón de la Ladera.
        yield return P(31, 0, 3, new[]
        {
            "^^^^^^^^",
            "^wM.,c^^",
            tutorial ? "^,.F..vE" : "^,.F..v.",
            "^^,.w,^^",
            "^^^^.^^^",
        }, new[]
        {
            "00000000",
            "00000000",
            "00000011",
            "00000000",
            "00000000",
        }, "Isla zen");
        if (!tutorial) yield return P(39, 2, 4, new[] { "~~~~" });
    }

    public static readonly NivelIslas Tutorial = new(NombreTutorial, PiezasFalda(0, 0, tutorial: true));
}
