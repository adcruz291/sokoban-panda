# Plan — "Sube la montaña" v2

Fuente: `SPEC-montana-v2.md` (aprobada el 2026-10-29).

## Decisiones técnicas

| Tema | Decisión | Por qué |
|---|---|---|
| Cajas de color | `Tablero.Cajas` pasa de conjunto a diccionario celda → color (`'\0'` = caja normal). Símbolos: cajas `R` `A` `Y` (roja, azul, amarilla) con sus placas `r` `a` `y`. Una placa de color solo cuenta con su caja; `T` acepta cualquiera | Regla en un solo lugar; el solver la usa sin cambios |
| Durabilidad | La lleva `Inventario`: `Durabilidad(h)` y `Desgastar(h)`. Romper un objeto gasta 1; a 0 la herramienta se pierde (`Cantidad` baja) y la mano queda vacía. Volver a craftear la deja nueva. Máximo 3 (constante). Entra en `Clave()` para el solver | La gestión de recursos se vuelve parte del puzzle y el solver la verifica |
| Tesoros | `Objeto.Tesoro` (símbolo `$`, flota y brilla). No entra en ninguna receta. Se guardan en `PlayerPrefs` por nivel y celda; el total desbloquea personajes | Recompensa sin tocar la solución ni la trampa del Collado |
| Niveles | Las 4 islas de la Falda se definen una vez, con desplazamiento: `Niveles.Tutorial` = Falda (la isla zen con bandera `E`); `Niveles.Montana` = Falda (isla zen sin `E`, con cañón hacia el Pedregal) + Ladera + Cumbre actuales | Sin duplicar mapas; te gustó el layout de la Ladera y la Cumbre |
| Isla zen | Símbolos nuevos de decoración: `F` fogata (cálida, con luz; caminable alrededor) y `M` tienda. Al pisarla, R vuelve ahí (ya pasa al entrar a una isla) | Lo pide el bosquejo y no requiere reglas nuevas |
| Etapas de destrucción | `Destructible` cambia de modelo en cada golpe: pino sano → con el corte del hacha (cuña y astillas) → tocón; roca entera → partida en dos → escombro. Se mantienen las grietas en sprite | Fiel al bosquejo (sprite 1/2/3) |
| Caja y puente | Caja de madera con refuerzos en diagonal (los triángulos del dibujo); puente con postes en los extremos y cuerdas | Igual |
| Sonido | `Sonidos` (estático): clips sintetizados con `AudioClip.Create` (ondas, envolventes, ruido filtrado) y una sola `AudioSource` en la cámara. Eventos: recoger (tono por material), golpe (madera/piedra), craftear, puente, caja, herramienta rota y victoria | Sin archivos ni paquetes; cozy y breve |
| Crafteo a pedido | Se quita la apertura automática. La mochila recibe la clase `brilla` cuando una receta pasa de "no se puede" a "se puede", y se apaga al abrir el panel | Lo pediste |
| Valle | `Valle` (estático) reemplaza al mar de niebla: un terreno grande 45 unidades abajo con el shader `Sokoban/Valle` (bosque, claros, arroyos y lagos por ruido); pinitos y nubes como mallas combinadas; 3 anillos de cordillera con perspectiva aérea | El vacío se ve como una montaña alta; combinar mallas mantiene pocas llamadas de dibujo |
| Detalle de suelo | Matitas, tréboles, hojas caídas, losetas del sendero, flores de borde y ventisqueros. Se generan por celda y se **combinan en una malla por material y por isla** (`Mesh.CombineMeshes`) | Miles de detalles sin perder FPS |
| Personajes | `Panda` → `Personaje` con la definición de una skin (colores, orejas, cola, máscara, hocico). Proporciones no chibi: cabeza ~0.7× el ancho del cuerpo, cuerpo más alto, ojos de punto. Todos llevan mochila y bufanda. Skins: Panda, Zorro (libres); Mapache (2 tesoros), Conejo (4), Oso polar (6) | Mismo rig, solo apariencia |
| Menú | Carrusel ◀ ▶ con nombre y estado ("faltan N tesoros"); el personaje elegido aparece en la isla de fondo y la cámara lo rodea. Elección en `PlayerPrefs` | Vista previa sin otra cámara |

## Riesgos

| Riesgo | Mitigación |
|---|---|
| Cambiar `Cajas` a diccionario toca muchas líneas | Se hace primero, con todos los tests como red |
| La durabilidad deja sin solución niveles ya verificados | El solver ya la incluye: si algo falla, se ajusta el material sobrante; los tests lo detectan |
| El valle cuesta FPS | Mallas combinadas y shader sin texturas; medir con capturas |
| Los personajes se ven raros desde la cámara del juego | Capturas de los 5 desde la cámara del juego y del menú antes de cerrar |

## Puntos de verificación

1. Reglas (color, durabilidad, tesoros): tests en verde; el concepto y la montaña siguen con solución.
2. Sonido y crafteo a pedido: build sin excepciones (los sonidos los pruebas tú).
3. Detalle cozy, personajes y valle: capturas para que las apruebes.
4. Falda tutorial (nivel aparte y dentro de la montaña) y tesoros: tests y capturas.
5. `PLAN-biomas.md`.
