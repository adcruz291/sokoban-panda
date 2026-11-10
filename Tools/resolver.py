#!/usr/bin/env python3
"""Verifica que cada nivel clásico de Assets/Scripts/Logica/Niveles.cs tenga solución.

BFS sobre estados (región del panda, bloques, barreras abiertas, recogidos, inventario).
Reglas espejo de JuegoSokoban.cs: recoger al pasar, craftear, usar objetos en ~ % L
(un abismo = todas las ~ conectadas; 4+ celdas necesitan Puente colgante), empujar bloques
(un bloque empujado a un abismo sin puente se cae), puerta D abierta solo con todas las
placas cubiertas. Además verifica que todo el hierro (h) sea alcanzable.
Uso: python3 Tools/resolver.py
"""
import re
import sys
from collections import deque
from pathlib import Path

INV = ['w', 's', 'c', 'h', 'puente', 'colgante', 'pico', 'llave']
RECETAS = {'puente': {'w': 2, 'c': 1}, 'colgante': {'w': 3, 'c': 2, 'h': 1}, 'pico': {'w': 1, 's': 2}}
CAMINABLE = '.PBTEwschK,'
RECOGIBLES = 'wschK'
LARGO_COLGANTE = 4
D4 = [(1, 0), (-1, 0), (0, 1), (0, -1)]


def leer_niveles(ruta):
    texto = Path(ruta).read_text(encoding='utf-8')
    texto = texto[texto.index('Mapas'):texto.index('Nivel concepto')]  # solo los clásicos; el concepto lo verifican los tests C#
    return [re.findall(r'"([^"]*)"', g) for g in re.findall(r'new\[\]\s*\{(.*?)\}', texto, re.S)]


def resolver(mapa, objetivo='salida'):
    """Número mínimo de acciones (empujes + crafteos + usos) para llegar a la salida
    (o para recoger todo el hierro si objetivo='hierro'); None si no se puede."""
    g = {(x, y): ch for y, fila in enumerate(mapa) for x, ch in enumerate(fila)}
    de = lambda chars: frozenset(p for p, ch in g.items() if ch in chars)
    inicio, salida = next(iter(de('P'))), next(iter(de('E')))
    placas, recogibles, hierros = de('T'), de(RECOGIBLES), de('h')
    grupos = []  # (celdas, objeto necesario)
    for p in de('~'):
        if any(p in g for g, _ in grupos):
            continue
        grupo, cola = {p}, [p]
        for x, y in cola:
            for dx, dy in D4:
                n = (x + dx, y + dy)
                if g.get(n) == '~' and n not in grupo:
                    grupo.add(n)
                    cola.append(n)
        grupos.append((frozenset(grupo), 'colgante' if len(grupo) >= LARGO_COLGANTE else 'puente'))
    grupos += [(frozenset([p]), 'pico') for p in de('%')] + [(frozenset([p]), 'llave') for p in de('L')]

    def pisable(p, bloques, abiertas):
        ch = g.get(p, ' ')
        if p in bloques:
            return False
        if ch in CAMINABLE:
            return True
        if ch == 'D':
            return placas <= bloques
        return ch in '~%L' and p in abiertas

    def libre_bloque(p, bloques, abiertas, recogidos):
        ch = g.get(p, ' ')
        if p in bloques:
            return False
        return ch in '.PBT,~' or (ch in '%L' and p in abiertas) or (ch in RECOGIBLES and p in recogidos)

    def region(p, bloques, abiertas):
        vistos, cola = {p}, [p]
        for x, y in cola:
            for dx, dy in D4:
                n = (x + dx, y + dy)
                if n not in vistos and pisable(n, bloques, abiertas):
                    vistos.add(n)
                    cola.append(n)
        return vistos

    def normalizar(p, bloques, abiertas, recogidos, inv):
        r = region(p, bloques, abiertas)
        inv = list(inv)
        for q in (recogibles & r) - recogidos:  # recoger nunca perjudica: se recoge todo lo alcanzable
            inv[INV.index('llave' if g[q] == 'K' else g[q])] += 1
        recogidos = recogidos | (recogibles & r)
        return (min(r), bloques, abiertas, recogidos, tuple(inv)), r

    inicial, _ = normalizar(inicio, de('B'), frozenset(), frozenset(), (0,) * len(INV))
    vistos, cola = {inicial}, deque([(inicial, 0)])
    while cola:
        estado, k = cola.popleft()
        p, bloques, abiertas, recogidos, inv = estado
        r = region(p, bloques, abiertas)
        if (salida in r) if objetivo == 'salida' else hierros <= recogidos:
            return k
        sucesores = []
        for objeto, costo in RECETAS.items():
            if all(inv[INV.index(m)] >= n for m, n in costo.items()):
                nuevo = list(inv)
                for m, n in costo.items():
                    nuevo[INV.index(m)] -= n
                nuevo[INV.index(objeto)] += 1
                sucesores.append((p, bloques, abiertas, recogidos, tuple(nuevo)))
        for grupo, objeto in grupos:
            i = INV.index(objeto)
            if inv[i] and not grupo <= abiertas and any((x + dx, y + dy) in r for x, y in grupo for dx, dy in D4):
                nuevo = list(inv)
                nuevo[i] -= 1
                sucesores.append((p, bloques, abiertas | grupo, recogidos, tuple(nuevo)))
        for bx, by in bloques:
            for dx, dy in D4:
                destino = (bx + dx, by + dy)
                if (bx - dx, by - dy) in r and libre_bloque(destino, bloques, abiertas, recogidos):
                    cae = g[destino] == '~' and destino not in abiertas
                    nuevos = bloques - {(bx, by)} | (set() if cae else {destino})
                    sucesores.append(((bx, by), frozenset(nuevos), abiertas, recogidos, inv))
        for s in sucesores:
            s, _ = normalizar(*s)
            if s not in vistos:
                vistos.add(s)
                cola.append((s, k + 1))
    return None


if __name__ == '__main__':
    # Autoprueba: bloque pegado al muro izquierdo no puede llegar a la placa.
    assert resolver(["#######", "#B.P.T#", "###D###", "###E###"]) is None
    assert resolver(["#######", "#.BPT.#", "###D###", "###E###"]) is None  # empujar a la izquierda no sirve
    assert resolver(["#######", "#PB.T.#", "###D###", "###E###"]) == 2
    # abismo de 4: con material solo para Puente normal no se cruza; con hierro y más material, sí
    assert resolver(["#PwwcBT~~~~.E#", "#####D########"]) is None
    assert resolver(["#PwwwcchBT~~~~.E#", "########D########"]) is not None

    ruta = Path(__file__).resolve().parent.parent / 'Assets' / 'Scripts' / 'Logica' / 'Niveles.cs'
    fallo = False
    for i, mapa in enumerate(leer_niveles(ruta), 1):
        pasos = resolver(mapa)
        hierro = resolver(mapa, 'hierro') if any('h' in f for f in mapa) else 0
        print(f"Nivel {i}: {'SIN SOLUCIÓN' if pasos is None else f'OK ({pasos} acciones)'}"
              f"{'' if hierro == 0 else ' · hierro INALCANZABLE' if hierro is None else f' · hierro en {hierro} acciones'}")
        fallo |= pasos is None or hierro is None
    sys.exit(1 if fallo else 0)
