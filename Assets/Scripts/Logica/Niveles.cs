using System.Collections.Generic;
using System.Linq;

// Leyenda: # muro, . piso, P panda, B bloque, T placa de presión, D puerta (se abre con todas las placas cubiertas),
// E salida, ' ' vacío, w madera, s piedra, c cuerda, ~ abismo (Puente), % muro agrietado (Pico), K llave, L cerradura.
// Una fila = una fila de la cuadrícula (z negativo hacia abajo). Verificar con: python3 Tools/resolver.py
public static partial class Niveles
{
    public static readonly string[] Nombres = { "Introducción", "Laberinto Básico", "Acertijos Complejos" };

    public static readonly string[][] Mapas =
    {
        new[]
        {
            "######################",
            "#.....#######........#",
            "#.P...#######........#",
            "#......~.....B....T..#",
            "#..w..#######........#",
            "#.w.c.#######........#",
            "#############D####L###",
            "############.K.###E###",
            "############...#######",
            "######################",
        },
        new[]
        {
            "##########################",
            "#P.....#.........#......w#",
            "#......#.........#.......#",
            "#..##..#..#####..#..###..#",
            "#..##.....#####.....###..#",
            "#..##.....##s##.....###..#",
            "#..#######.....#######..##",
            "#w.#######.....#######..##",
            "#..........#.....s......##",
            "#c.........#............w#",
            "######%###################",
            "#.........#####E##########",
            "#..B......D..K#L##########",
            "#.........#####.##########",
            "#.....T...~.....##########",
            "##########################",
        },
        new[]
        {
            "##############################",
            "#P......#......#.......s.....#",
            "#.......#......#.............#",
            "#..w....#..##..#..######.....#",
            "#.......#..##.....######..c..#",
            "##..#####..##.....######.....#",
            "##..#####..#####..############",
            "#s.............#..#.........w#",
            "#.................~..B...~...#",
            "#..s......w....#..#.....T....#",
            "#######################%######",
            "#################.....#.....##",
            "#################..B..#.....##",
            "#################.........T.##",
            "#################D###L########",
            "################.K.##E########",
            "##############################",
        },
    };

    // ---------------- Nivel concepto: 5 islas de oeste a este, cada una con su puzzle ----------------
    // Símbolos extra: = sendero, " pasto alto, * pedregal, C cueva, f farolillo, / rampa (sube hacia el vecino
    // un nivel más alto), ^ pino, t pino talable, o roca rompible, H puente construido. La altura va en otra
    // cuadrícula del mismo tamaño (dígitos 0-3).
    public const string NombreConcepto = "Bosque de la montaña";

    static readonly (string[] mapa, string[] altura)[] Islas =
    {
        ( // 1 · Claro del sendero: empujar una caja a la placa; materiales para el Hacha
            new[]
            {
                "  ^^^^^^^^^^^   ",
                " ^^,,......,^^  ",
                "^^,P..===....^^ ",
                "^,...=...=..w.^^",
                "^..,=..^..=....^",
                "^...=..B..=..T.D",
                "^,..=.....====.^",
                "^^..====.....,^^",
                " ^,....s...c.^^ ",
                " ^^,........^^  ",
                "  ^^^^^^^^^^^   ",
            },
            new[]
            {
                "  00000000000   ",
                " 000000000000   ",
                "00000000000000  ",
                "0000000000000000",
                "0000000000000000",
                "0000000000000000",
                "0000000000000000",
                "0000000000000000",
                " 00000000000000 ",
                " 000000000000   ",
                "  00000000000   ",
            }),
        ( // 2 · Ladera de pinos: Hacha para llegar a la rampa; tirar la caja por el borde y usarla de escalón
            new[]
            {
                " ^^^^^^^^^^^^^  ",
                "^^,..^,.....^^^ ",
                "^...t/......^^  ",
                "^,..^^.....B^^^^",
                "^.....^^^...,..^",
                "...,..,^^.....w^",
                "^,..........,..^",
                "^^...s..........",
                "^,...,....^^..^^",
                " ^^........^^^^ ",
                "  ^^^^^^^^^^    ",
            },
            new[]
            {
                " 00000111111111 ",
                "000000111111111 ",
                "00000011111111  ",
                "0000001111111111",
                "0000000000001111",
                "0000000000001111",
                "0000000000001111",
                "0000000000001111",
                "0000000000001111",
                " 00000000000111 ",
                "  0000000000    ",
            }),
        ( // 3 · Pedregal: jalar la caja fuera del nicho hasta la placa; Pico para la roca que guarda la cuerda
            new[]
            {
                "  ^^^^^^^^^^^   ",
                " ^^*..###*^^^^  ",
                "^^*t*.#B#*^wc^^ ",
                "^,**.......^o^^ ",
                "^**..*..*....*.^",
                "^*...*...*..*..D",
                "^.*..**T..*....^",
                "...*.......*..^^",
                "^^**..*...*.^^  ",
                " ^^*.....**s^^  ",
                "  ^^^^^^^^^^^   ",
            },
            new[]
            {
                "  11111111111   ",
                " 1111111111111  ",
                "11111111111111  ",
                "11111111111111  ",
                "1111111111111111",
                "1111111111111111",
                "1111111111111111",
                "1111111111111111",
                "11111111111111  ",
                " 1111111111111  ",
                "  11111111111   ",
            }),
        ( // 4 · Cueva: 2 cajas a 2 placas en poco espacio; la puerta guarda el material del último puente
            new[]
            {
                " ^^^^^^^^^^^^^^ ",
                "^^############^^",
                "^#fCCC#CCCC#wcw#",
                "^#CBCC#CBCC#CCC#",
                "^#CCCCCCCCT#CfC#",
                "CCCC#CC#CCCDCCCC",
                "^#CC#CTCCCC#CCC#",
                "^#fCCCCC#CC#####",
                "^##########^^^^ ",
                " ^^^^^^^^^^^    ",
                "                ",
            },
            new[]
            {
                " 11111111111111 ",
                "1111111111111111",
                "1111111111111111",
                "1111111111111111",
                "1111111111111111",
                "1111111111111111",
                "1111111111111111",
                "1111111111111111",
                "111111111111111 ",
                " 11111111111    ",
                "                ",
            }),
        ( // 5 · Cañón y cumbre: Pico para liberar la rampa, subir a la cumbre por la llave, cerradura y salida
            new[]
            {
                " ^^^^^^^^^^^^ ",
                "^^,..^^,....^^",
                "^,.K.^......,^",
                "^^.../......^^",
                "^^^^^^^...,.^^",
                "......../...^^",
                "^,..s...o...,^",
                "^...,......,LE",
                "^^,......,..^^",
                " ^^^^^^^^^^^^ ",
                "              ",
            },
            new[]
            {
                " 333322222222 ",
                "33333222222222",
                "33333222222222",
                "33333222222222",
                "11111122222222",
                "11111111111111",
                "11111111111111",
                "11111111111111",
                "11111111111111",
                " 111111111111 ",
                "              ",
            }),
    };

    // Cañones entre islas: fila (en coordenadas de isla), altura del cruce, ancho y si el puente ya está hecho.
    static readonly (int fila, int altura, int ancho, bool hecho)[] Canones = { (5, 0, 3, true), (7, 1, 4, false), (5, 1, 4, false), (5, 1, 4, false) };
    static readonly string[] NombresConcepto = { "Claro del sendero", "Ladera de pinos", "Pedregal", "Cueva", "Cañón y cumbre" };

    public static readonly NivelIslas Concepto = new(NombreConcepto, PiezasConcepto());

    // Islas en línea de oeste a este con un cañón entre cada par.
    static IEnumerable<NivelIslas.Pieza> PiezasConcepto()
    {
        int x = 0;
        for (int i = 0; i < Islas.Length; i++)
        {
            yield return new NivelIslas.Pieza(x, 0, 0, Islas[i].mapa, Islas[i].altura, NombresConcepto[i]);
            x += Islas[i].mapa.Max(f => f.Length);
            if (i == Canones.Length) yield break;
            var c = Canones[i];
            yield return new NivelIslas.Pieza(x, c.fila, c.altura, new[] { new string(c.hecho ? 'H' : '~', c.ancho) });
            x += c.ancho;
        }
    }

    // Niveles que se juegan con JuegoConcepto (Seleccion.NivelIslas es el índice).
    public static NivelIslas[] DeIslas => new[] { Concepto, Tutorial, Montana };
}
