using System;
using System.Collections.Generic;
using System.Linq;

public enum Uso { Nada, FaltaHerramienta, SinEquipar, Golpe, Talar, Picar, Puente, Abrir }

// Reglas del nivel concepto: cuadrícula con alturas, cajas que se empujan/jalan/caen, herramientas e islas.
// Única fuente de verdad: la usan el juego (JuegoConcepto) y el solver de los tests.
// Coordenadas (x, y): x = columna (este +), y = fila (sur +).
public class Tablero
{
    // Caminables (H = puente, / = rampa, n = nieve, u = tocón, $ = tesoro, v = cornisa). F (fogata) y M (tienda) bloquean.
    // La cornisa v está 1 o 2 más alta que su vecino: se sube con la ayuda del compañero (Aupar); bajar es como un borde.
    // Cajas de color R A Y van a sus placas r a y; la caja B y la placa T son comodines.
    public const string Suelos = ".,=\"*CfnuPBTEKwsch$/HRAYrayv";
    public const string Recogibles = "wschK$";
    const string SinIsla = " ~H#^"; // vacío, cañones, puentes y muros fijos no unen islas
    const string SueloParaCaja = ".,=\"*CfnuPBTHRAYrayv"; // nunca en rampas, puertas, salida, campamento ni recogibles
    public static readonly (int x, int y)[] Dirs = { (1, 0), (-1, 0), (0, 1), (0, -1) };
    public static readonly Dictionary<char, Objeto> Objetos =
        new() { ['w'] = Objeto.Madera, ['s'] = Objeto.Piedra, ['c'] = Objeto.Cuerda, ['h'] = Objeto.Hierro, ['K'] = Objeto.Llave, ['$'] = Objeto.Tesoro };

    public readonly int Ancho, Alto;
    readonly char[][] celdas;
    readonly int[][] alturas, islas;
    readonly Dictionary<(int x, int y), (int x, int y)> rampas; // rampa → dirección hacia su lado alto
    readonly List<(int x, int y)> placas;

    public HashSet<(int x, int y)> Cajas = new();
    public (int x, int y) Panda;
    public bool SobreCaja;
    public Inventario Inventario = new();
    public Objeto? Equipada; // lo que está en la mano: E solo usa eso
    public static readonly Objeto[] DeMano = { Objeto.Hacha, Objeto.Pico, Objeto.Puente, Objeto.Llave }; // casillas 1-4 de la barra
    public const int GolpesParaRomper = 3;
    Dictionary<(int x, int y), int> danio = new();
    Dictionary<(int x, int y), char> colores = new(); // caja de color → 'R', 'A' o 'Y'

    public Tablero(string[] mapa, string[] altura)
    {
        if (mapa.Length != altura.Length || mapa.Where((f, i) => f.Length != altura[i].Length).Any())
            throw new ArgumentException("El mapa y las alturas deben tener el mismo tamaño");
        Alto = mapa.Length;
        Ancho = mapa.Max(f => f.Length);
        celdas = mapa.Select(f => f.ToCharArray()).ToArray();
        alturas = altura.Select(f => f.Select(c => c == ' ' ? 0 : c - '0').ToArray()).ToArray();
        placas = new List<(int, int)>();
        rampas = new Dictionary<(int, int), (int, int)>();
        islas = Enumerable.Range(0, Alto).Select(_ => Enumerable.Repeat(-1, Ancho).ToArray()).ToArray();
        int n = 0; // se numeran de oeste a este
        for (int x = 0; x < Ancho; x++)
        for (int y = 0; y < Alto; y++)
        {
            if (islas[y][x] >= 0 || SinIsla.Contains(Celda((x, y)))) continue;
            var cola = new List<(int x, int y)> { (x, y) };
            islas[y][x] = n;
            for (int i = 0; i < cola.Count; i++)
                foreach (var v in Dirs.Select(d => Mas(cola[i], d)))
                    if (Dentro(v) && islas[v.y][v.x] < 0 && !SinIsla.Contains(Celda(v)))
                    {
                        islas[v.y][v.x] = n;
                        cola.Add(v);
                    }
            n++;
        }
        foreach (var c in TodasLasCeldas())
        {
            char ch = Celda(c);
            if (ch == 'P') Panda = c;
            if ("BRAY".Contains(ch)) Cajas.Add(c);
            if ("RAY".Contains(ch)) colores[c] = ch;
            if ("Tray".Contains(ch)) placas.Add(c);
            if (ch != '/') continue;
            var altos = Dirs.Where(d => Caminable(Mas(c, d)) && Altura(Mas(c, d)) == Altura(c) + 1).ToList();
            if (altos.Count != 1 || Altura(Mas(c, Menos(altos[0]))) != Altura(c) ||
                Dirs.Where(d => d != altos[0] && d != Menos(altos[0])).Any(d => Caminable(Mas(c, d)) && Altura(Mas(c, d)) > Altura(c)))
                throw new ArgumentException($"Rampa mal formada en {c}: un solo vecino alto, el opuesto a su altura y lados no más altos");
            rampas[c] = altos[0];
        }
    }

    Tablero(Tablero t)
    {
        (Ancho, Alto, alturas, islas, rampas, placas) = (t.Ancho, t.Alto, t.alturas, t.islas, t.rampas, t.placas);
        celdas = t.celdas.Select(f => (char[])f.Clone()).ToArray();
        Cajas = new HashSet<(int, int)>(t.Cajas);
        (Panda, SobreCaja, Inventario, Equipada) = (t.Panda, t.SobreCaja, t.Inventario.Copia(), t.Equipada);
        danio = new Dictionary<(int x, int y), int>(t.danio);
        colores = new Dictionary<(int x, int y), char>(t.colores);
    }

    public Tablero Copia() => new(this);

    public static (int x, int y) Mas((int x, int y) a, (int x, int y) b) => (a.x + b.x, a.y + b.y);
    public static (int x, int y) Menos((int x, int y) a) => (-a.x, -a.y);
    public IEnumerable<(int x, int y)> TodasLasCeldas() => Enumerable.Range(0, Alto).SelectMany(y => Enumerable.Range(0, celdas[y].Length).Select(x => (x, y)));
    bool Dentro((int x, int y) c) => c.y >= 0 && c.y < Alto && c.x >= 0 && c.x < celdas[c.y].Length;
    public char Celda((int x, int y) c) => Dentro(c) ? celdas[c.y][c.x] : ' ';
    public int Altura((int x, int y) c) => Dentro(c) ? alturas[c.y][c.x] : 0;
    public int Isla((int x, int y) c) => Dentro(c) ? islas[c.y][c.x] : -1;
    public int Islas => islas.Max(f => f.Max()) + 1;
    public bool EsRampa((int x, int y) c, out (int x, int y) alto) => rampas.TryGetValue(c, out alto);
    public bool EsPlaca((int x, int y) c) => placas.Contains(c);
    public int Nivel => Altura(Panda) + (SobreCaja ? 1 : 0);
    public bool Gano => Celda(Panda) == 'E';
    public char ColorCaja((int x, int y) c) => colores.TryGetValue(c, out var k) ? k : '\0';
    // Placa T: cualquier caja; placa de color: solo la caja de su color.
    public bool PlacaCubierta((int x, int y) p) => Cajas.Contains(p) && (Celda(p) == 'T' || ColorCaja(p) == char.ToUpper(Celda(p)));
    public bool PuertaAbierta(int isla) => placas.Where(p => Isla(p) == isla).All(PlacaCubierta);
    public bool Caminable((int x, int y) c) => Suelos.Contains(Celda(c)) || (Celda(c) == 'D' && PuertaAbierta(Isla(c)));
    public string Estado() =>
        string.Concat(celdas.Select(f => new string(f))) + "|" + string.Join(";", Cajas.OrderBy(c => c).Select(c => $"{c}{ColorCaja(c)}")) + "|" + Inventario.Clave();

    // Pasos posibles del panda desde (c, sobreCaja): caminar, bajar de un borde, rampas y subir a una caja.
    public IEnumerable<((int x, int y) celda, bool sobreCaja)> Pasos((int x, int y) c, bool sobreCaja)
    {
        if (!sobreCaja && rampas.TryGetValue(c, out var alto))
        {
            foreach (var (d, nivel) in new[] { (alto, Altura(c) + 1), (Menos(alto), Altura(c)) })
                if (Entrar(c, d, nivel, out var s)) yield return (Mas(c, d), s);
            yield break;
        }
        foreach (var d in Dirs)
            if (Entrar(c, d, Altura(c) + (sobreCaja ? 1 : 0), out var s)) yield return (Mas(c, d), s);
            else if (!sobreCaja && Cornisa(c, d)) yield return (Mas(c, d), false);
    }

    // Cornisa enfrente, 1 o 2 más alta y libre: con ayuda del compañero se sube.
    bool Cornisa((int x, int y) desde, (int x, int y) d)
    {
        var n = Mas(desde, d);
        int alto = Altura(n) - Altura(desde);
        return Celda(n) == 'v' && alto is 1 or 2 && !Cajas.Contains(n) && !rampas.ContainsKey(desde);
    }

    public bool PuedeAupar((int x, int y) d) => !SobreCaja && Cornisa(Panda, d);

    public bool Aupar((int x, int y) d)
    {
        if (!PuedeAupar(d)) return false;
        Panda = Mas(Panda, d);
        return true;
    }

    bool Entrar((int x, int y) desde, (int x, int y) d, int nivel, out bool sobreCaja)
    {
        var n = Mas(desde, d);
        sobreCaja = false;
        if (rampas.TryGetValue(n, out var alto))
            return !Cajas.Contains(n) && ((d == alto && nivel == Altura(n)) || (d == Menos(alto) && nivel == Altura(n) + 1));
        if (!Caminable(n)) return false;
        sobreCaja = Cajas.Contains(n);
        if (sobreCaja && Altura(n) == nivel && rampas.ContainsKey(desde)) return false; // no se salta a una caja desde una rampa
        return Altura(n) <= nivel; // con caja: arriba al ras o un salto de +1 sobre ella; sin caja: igual o más bajo
    }

    bool PuedeActuar((int x, int y) d, out (int x, int y) caja) => PuedeActuarDesde(Panda, d, out caja) && !SobreCaja;

    bool PuedeActuarDesde((int x, int y) desde, (int x, int y) d, out (int x, int y) caja) =>
        Cajas.Contains(caja = Mas(desde, d)) && !rampas.ContainsKey(desde) && Altura(caja) == Altura(desde);

    // Empuja la caja de enfrente una celda. Cae si llega a un borde más bajo, al cañón o al vacío.
    public bool Empujar((int x, int y) d, out bool cayoAlVacio)
    {
        cayoAlVacio = false;
        if (!PuedeActuar(d, out var b) || !EmpujarCaja(b, d, out cayoAlVacio)) return false;
        Panda = b;
        return true;
    }

    // El compañero empuja desde "desde" (no lo lleva el Tablero: solo se valida); la caja no puede caer sobre el panda.
    public bool Empujar((int x, int y) desde, (int x, int y) d, out bool cayoAlVacio)
    {
        cayoAlVacio = false;
        return Caminable(desde) && PuedeActuarDesde(desde, d, out var b) && Mas(b, d) != Panda && EmpujarCaja(b, d, out cayoAlVacio);
    }

    bool EmpujarCaja((int x, int y) b, (int x, int y) d, out bool cayoAlVacio)
    {
        var t = Mas(b, d);
        if (cayoAlVacio = Celda(t) is '~' or ' ')
        {
            MoverCaja(b, null);
            return true;
        }
        if (Cajas.Contains(t) || !SueloParaCaja.Contains(Celda(t)) || Altura(t) > Altura(b)) return false;
        MoverCaja(b, t);
        return true;
    }

    // Jala la caja de enfrente: el panda retrocede una celda y la caja ocupa su lugar.
    public bool Jalar((int x, int y) d)
    {
        var atras = Mas(Panda, Menos(d));
        if (!PuedeActuar(d, out var b) || Cajas.Contains(atras) || rampas.ContainsKey(atras) || !Caminable(atras) ||
            Altura(atras) != Altura(Panda) || !SueloParaCaja.Contains(Celda(Panda))) return false;
        MoverCaja(b, Panda);
        Panda = atras;
        return true;
    }

    // La caja (y su color) pasa a "hasta"; null = cayó al vacío.
    void MoverCaja((int x, int y) desde, (int x, int y)? hasta)
    {
        Cajas.Remove(desde);
        bool deColor = colores.Remove(desde, out var color);
        if (hasta is not { } h) return;
        Cajas.Add(h);
        if (deColor) colores[h] = color;
    }

    // Salto corto a la caja de enfrente cuando su tapa queda un nivel arriba del panda.
    public bool Subir((int x, int y) d)
    {
        var b = Mas(Panda, d);
        if (!Cajas.Contains(b) || Altura(b) != Nivel || rampas.ContainsKey(Panda)) return false;
        (Panda, SobreCaja) = (b, true);
        return true;
    }

    // Equipa una herramienta que se tenga (o null = manos vacías).
    public bool Equipar(Objeto? herramienta)
    {
        if (herramienta is Objeto h && Inventario.Cantidad(h) == 0) return false;
        Equipada = herramienta;
        return true;
    }

    public int Danio((int x, int y) c) => danio.TryGetValue(c, out var n) ? n : 0;

    public Objeto? Recoger() => SobreCaja ? null : Recoger(Panda);

    // Recoge lo que haya en la celda (el panda la pisa o el compañero va por ello).
    public Objeto? Recoger((int x, int y) c)
    {
        if (!Objetos.TryGetValue(Celda(c), out var objeto)) return null;
        celdas[c.y][c.x] = '.';
        Inventario.Agregar(objeto);
        return objeto;
    }

    // Usa lo que está en la mano sobre la celda de enfrente. Hacha y Pico dan un golpe (a los 3 se rompe) y no se
    // gastan; Puente y Llave se gastan y, si se acaban, la mano queda vacía.
    public (Uso uso, Objeto herramienta, List<(int x, int y)> celdas) Usar((int x, int y) d) => Usar(Mas(Panda, d), Nivel, Equipada);

    // Igual, sobre la celda c desde un nivel dado y con "enMano" (el compañero toma la herramienta de la mochila común).
    public (Uso uso, Objeto herramienta, List<(int x, int y)> celdas) Usar((int x, int y) c, int nivel, Objeto? enMano)
    {
        char ch = Celda(c);
        (Objeto herramienta, Uso uso) = ch switch
        {
            't' => (Objeto.Hacha, Uso.Talar),
            'o' or '%' => (Objeto.Pico, Uso.Picar),
            '~' => (Objeto.Puente, Uso.Puente),
            'L' => (Objeto.Llave, Uso.Abrir),
            _ => (default(Objeto), Uso.Nada),
        };
        var afectadas = new List<(int x, int y)> { c };
        if (uso == Uso.Nada || Altura(c) != nivel) return (Uso.Nada, herramienta, afectadas);
        if (Inventario.Cantidad(herramienta) == 0) return (Uso.FaltaHerramienta, herramienta, afectadas);
        if (enMano != herramienta) return (Uso.SinEquipar, herramienta, afectadas);
        if (uso is Uso.Talar or Uso.Picar && (danio[c] = Danio(c) + 1) < GolpesParaRomper) return (Uso.Golpe, herramienta, afectadas);
        danio.Remove(c);
        if (uso is Uso.Talar or Uso.Picar) Inventario.Desgastar(herramienta); // a 0 se rompe (y la mano queda vacía abajo)
        switch (uso)
        {
            case Uso.Talar:
                celdas[c.y][c.x] = 'u';
                Inventario.Agregar(Objeto.Madera);
                Inventario.Agregar(Objeto.Madera);
                break;
            case Uso.Picar:
                celdas[c.y][c.x] = ch == 'o' ? '*' : '.';
                Inventario.Agregar(Objeto.Piedra);
                break;
            case Uso.Puente: // un puente cubre todo el cañón: las ~ conectadas
                for (int i = 0; i < afectadas.Count; i++)
                    foreach (var v in Dirs.Select(dd => Mas(afectadas[i], dd)))
                        if (Celda(v) == '~' && !afectadas.Contains(v)) afectadas.Add(v);
                foreach (var v in afectadas) celdas[v.y][v.x] = 'H';
                Inventario.Gastar(Objeto.Puente);
                break;
            case Uso.Abrir:
                celdas[c.y][c.x] = '.';
                Inventario.Gastar(Objeto.Llave);
                break;
        }
        if (Inventario.Cantidad(herramienta) == 0) Equipada = null;
        return (uso, herramienta, afectadas);
    }
}
