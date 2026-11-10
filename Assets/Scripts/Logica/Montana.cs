using System.Collections.Generic;
using System.Linq;

// Nivel "Sube la montaña": islas a distintas alturas que avanzan hacia el este y el norte (Falda → Ladera → Cumbre).
// Cada isla tiene su altitud base; dentro de ella el relieve local va de 0 a 3. Las conexiones son cañones (~) que se
// cruzan con un puente crafteado (o ya hecho: H). Verificado por MontanaTests (solver por isla, en orden de avance).
public static partial class Niveles
{
    public const string NombreMontana = "Sube la montaña";

    // Orden de avance por pasos (islas de cada paso → tramo). MontanaTests resuelve un paso tras otro: la meta de cada
    // paso es pisar la primera isla del siguiente. Risco y Repisa van juntos (la rama da la cuerda que falta).
    public static readonly (string[] islas, string tramo)[] RutaMontana = RutaFalda.Concat(new (string[] islas, string tramo)[]
    {
        (new[] { "Pedregal" }, "Ladera"), (new[] { "Cueva de la ladera" }, "Ladera"), (new[] { "Risco", "Repisa" }, "Ladera"),
        (new[] { "Collado" }, "Cumbre"), (new[] { "Glaciar" }, "Cumbre"), (new[] { "Cumbre" }, "Cumbre"),
    }).ToArray();

    static IEnumerable<NivelIslas.Pieza> PiezasLaderaYCumbre()
    {
        // ---------------- Ladera: salas de cajas más difíciles (generadas y medidas con el solver) ----------------
        yield return new NivelIslas.Pieza(32, 31, 4, new[]
        {
            "^^^^^^^^^^^^^^^",
            "^#########^^^^^",
            "^#...#T..#^^^^^",
            "....#.T..#^^^^^",
            "^#B..#...#^^^^^",
            "^#~.B##..#^^^^^",
            "^#.......D/./..",
            "^#########^^^^^",
            "^^^^^^^^^^^^^^^",
        }, new[]
        {
            "000000000000000",
            "000000000000000",
            "000000000000000",
            "000000000000000",
            "000000000000000",
            "000000000000000",
            "000000000001122",
            "000000000000000",
            "000000000000000",
        }, "Pedregal");
        yield return new NivelIslas.Pieza(47, 37, 6, new[] { "HHH" });

        yield return new NivelIslas.Pieza(50, 31, 6, new[]
        {
            "^^^^^.^^^^^",
            "^^^^^/^^^^^",
            "^^^^^.^^^^^",
            "^^^^^/^^^^^",
            "^####D####^",
            "^#CC#CCCC#^",
            "CCCCCCCfC#^",
            "^#CC#C#CC#^",
            "^#CCBC#TT#^",
            "^#BCC#CCC#^",
            "^#########^",
        }, new[]
        {
            "00000200000",
            "00000100000",
            "00000100000",
            "00000000000",
            "00000000000",
            "00000000000",
            "00000000000",
            "00000000000",
            "00000000000",
            "00000000000",
            "00000000000",
        }, "Cueva de la ladera");
        yield return new NivelIslas.Pieza(55, 28, 8, new[] { "H", "H", "H" });

        yield return new NivelIslas.Pieza(49, 20, 8, new[]
        {
            "^^^^^^^^^^^^",
            "^^t.*o*..^^^",
            ".o**B.*.t**.",
            "^**..^^*..*^",
            "^*...B..*.^^",
            "^^*...*o..^^",
            "^^^*.*..*^^^",
            "^^^^^^.^^^^^",
        }, new[]
        {
            "111111111111",
            "111111111111",
            "111111111111",
            "000000000000",
            "000000000000",
            "000000000000",
            "000000000000",
            "000000000000",
        }, "Risco");
        yield return new NivelIslas.Pieza(61, 22, 9, new[] { "HHH" });
        yield return new NivelIslas.Pieza(64, 20, 9, new[]
        {
            "^^^^^^^^",
            "^$..*.c^",
            "....*.w^",
            "^,*..*,^",
            "^^^^^^^^",
        }, null, "Repisa");
        yield return new NivelIslas.Pieza(45, 22, 9, new[] { "~~~~" });

        // ---------------- Cumbre: laberinto de islas; en el Collado alcanza para UN puente: la Grieta es un callejón ----------------
        yield return new NivelIslas.Pieza(33, 18, 9, new[]
        {
            "^^^^^.^^^^^^",
            "^nw,nnc^^^^^",
            "^nnnnnn^^^^^",
            ".nnnnnn/...^",
            "^^^^^^^^....",
            "^^^^^^^^^^^^",
        }, new[]
        {
            "111111100000",
            "111111100000",
            "111111100000",
            "111111100000",
            "000000000000",
            "000000000000",
        }, "Collado");
        yield return new NivelIslas.Pieza(29, 21, 10, new[] { "~~~~" });
        yield return new NivelIslas.Pieza(21, 18, 10, new[]
        {
            "^^^^^^^^",
            "^nn,s.n^",
            "^n^^n.w^",
            "^nnBn...",
            "^n$n.nn^",
            "^^^^^^^^",
        }, null, "Grieta");
        yield return new NivelIslas.Pieza(38, 15, 10, new[] { "~", "~", "~" });
        yield return new NivelIslas.Pieza(35, 7, 10, new[]
        {
            "^^#########^",
            "^^#wnnn#nn#^",
            "./DnBn#nnn#^",
            "^^#nB#TnnT#^",
            "^^#nn##nnn#^",
            "^^#nnncnnw#^",
            "^^#n#######^",
            "^^^n^^^^^^^^",
        }, new[]
        {
            "000000000000",
            "000000000000",
            "100000000000",
            "000000000000",
            "000000000000",
            "000000000000",
            "000000000000",
            "000000000000",
        }, "Glaciar");
        yield return new NivelIslas.Pieza(31, 9, 11, new[] { "~~~~" });
        yield return new NivelIslas.Pieza(19, 5, 11, new[]
        {
            "^^^^^^^^^^^^",
            "^nKn^^^^^^^^",
            "^nnnnBnnn^^^",
            "^^^^nnnnn/n^",
            "^ELnnnnnnnnn",
            "^^^^^^^^^^^^",
        }, new[]
        {
            "000000000000",
            "022200000000",
            "022211111000",
            "000011111000",
            "000000000000",
            "000000000000",
        }, "Cumbre");
    }

    // La Falda (sin bandera) abajo a la izquierda; la Ladera y la Cumbre se corren 11 al este para empalmar con la isla zen.
    public static readonly NivelIslas Montana = new(NombreMontana, PiezasFalda(0, 32, tutorial: false)
        .Concat(PiezasLaderaYCumbre().Select(p => new NivelIslas.Pieza(p.X + 11, p.Y, p.Altitud, p.Mapa, p.Altura, p.Nombre))));
}
