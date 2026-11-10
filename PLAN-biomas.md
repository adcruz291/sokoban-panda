# Planeación: biomas nuevos y sus puzzles

Cada bioma agrega **una** regla nueva al `Tablero` (con su test) y se verifica con el solver, igual que la montaña.
Todos usan lo que ya existe: islas a distintas alturas, cañones y puentes, crafteo, durabilidad, tesoros en islas saltables.

| Bioma | Paleta | Suelos y decoración | Regla nueva |
|---|---|---|---|
| Lago helado | celestes, blanco, lila suave | hielo (`i`), nieve, pinos nevados, muñecos de nieve | Sobre hielo la caja **se desliza hasta chocar** |
| Bosque otoñal | naranjas, ocres, rojo vino | hojarasca, hongos, troncos huecos, calabazas | **Ráfagas de viento** cada N movimientos empujan las cajas una casilla en la dirección del viento |
| Volcán dormido | grises cálidos, terracota, brillo naranja | roca volcánica, géiseres, lava enfriada | **Placas con tiempo**: la puerta solo queda abierta K movimientos tras soltar la placa |
| Pantano de nenúfares | verde musgo, turquesa, rosa | agua baja, nenúfares (`l`), juncos, ranas | El nenúfar **se hunde** si la caja se queda encima más de un turno |
| Cueva de cristales | morados, cian, dorado | cristales, estalactitas, farolillos | **Luz y espejos**: cajas-espejo desvían un rayo hasta un cristal que abre la puerta |

## Puzzles por bioma (2–3 cada uno, todos verificables con el solver)

**Lago helado**
1. *Pista de patinaje*: una sola caja que hay que frenar contra otra para que pare sobre la placa.
2. *Orilla de nieve*: la nieve frena; llevar la caja por un camino de nieve en zigzag.
3. *Cañón helado*: deslizar la caja al vacío la pierde; romper un bloque de hielo (Pico) crea un tope.

**Bosque otoñal**
1. *Calma y ráfaga*: aprovechar el viento para mover una caja que no se puede empujar desde ese lado.
2. *Cortavientos*: talar o no talar un pino cambia por dónde pega el viento.
3. *Hojarasca*: montones de hojas que se recogen como material nuevo (Hojas → Lona para la tienda).

**Volcán dormido**
1. *Carrera*: placa lejos de la puerta; hay que llegar en K movimientos.
2. *Relevo*: dos placas, una caja; dejar la caja en la segunda y correr.
3. *Géiser*: casillas que empujan al panda hacia arriba (atajo a otra altura).

**Pantano de nenúfares**
1. *Paso a paso*: cruzar con la caja sin detenerse sobre los nenúfares.
2. *Puente vivo*: hundir un nenúfar a propósito para crear suelo firme (caja hundida = piso).
3. *Juncos*: material nuevo (Junco → Balsa, un puente que flota en agua baja).

**Cueva de cristales**
1. *Primer reflejo*: girar una caja-espejo para llevar la luz a un cristal.
2. *Dos espejos*: la luz da vuelta a una esquina.
3. *Sombra*: una caja normal bloquea la luz; hay que apartarla primero.

## Personajes (si en el futuro tienen habilidades)

Hoy son solo apariencia. Ideas para después, una por personaje y sin romper puzzles ya verificados (se activarían
solo en biomas diseñados para ellas):

| Personaje | Habilidad posible |
|---|---|
| Panda | Ninguna extra (el estándar con el que se diseñan los niveles) |
| Zorro | Ve los tesoros a través de la niebla (marcador en las islas saltables) |
| Mapache | Recoge un material extra en los puntos de recolección (una vez por isla) |
| Conejo | Salta un hueco de una casilla sin puente (solo en el Bosque otoñal) |
| Oso polar | No resbala en el hielo (Lago helado) |

## Orden sugerido

1. **Lago helado**: la regla más simple y la que más ideas de puzzle da con el solver actual.
2. **Cueva de cristales**: reutiliza los farolillos y la cueva de la Ladera.
3. **Bosque otoñal**, **Volcán** y **Pantano**: necesitan turnos o tiempo, así que el solver tiene que contar movimientos.
