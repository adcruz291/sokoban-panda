# Spec: "Sube la montaña" v2 — Falda tutorial, mundo vivo, personajes (aprobada 2026-10-29)

Fuente: tu bosquejo `tutorial de nivel vertical (falda de montaña).pdf` y los ajustes del 2026-10-29. Se mantiene todo lo que ya funciona: reglas en `Tablero`, solver en los tests, barra rápida, crafteo, estilo cozy y la Ladera y la Cumbre actuales.

## Mapa de capacidades

| Módulo | Responsabilidad | Depende de |
|---|---|---|
| `falda-tutorial` | Rediseñar las Faldas según el bosquejo: 4 islas tutorial (recolectar → puente · herramientas + rampa + romper · laberinto de cajas a puntos de color · isla zen) | — |
| `cielo-y-vacio` | El vacío se vuelve un **valle visto desde muy alto**: bosques, arroyos, lagos y nubes bajo las islas; skybox de alta montaña con cordilleras lejanas | — |
| `sonido` | Sonido de obtención al recoger, más un set mínimo de efectos (golpe, craftear, puente, caja), sintetizados por código | — |
| `crafteo-a-pedido` | El crafteo **ya no se abre solo** al recoger; la mochila hace un "brillo" discreto cuando hay algo crafteable | — |
| `exploracion` | Las islas que se pueden saltar dan **recompensas valiosas** (tesoros); un contador de tesoros | `falda-tutorial` |
| `detalle-cozy` | Más detalle en el suelo (matas, tréboles, hojas caídas, piedras del sendero, flores en los bordes) y en el panda (hocico, mejillas, brillo en los ojos, colita, mochila y bufanda) | — |
| `personajes` | Elegir personaje (skin) en el menú, con otros animales en el mismo estilo; la elección se guarda | `detalle-cozy` |
| `durabilidad` | Hacha y Pico se desgastan y se rompen: hay que volver a craftearlas con lo que sobra; gestionar recursos importa | — |
| `planeacion-biomas` | Documento de planeación: biomas nuevos y sus puzzles, y qué aporta cada personaje | — |

Orden propuesto: `crafteo-a-pedido` + `sonido` (rápido) → `detalle-cozy` → `personajes` → `cielo-y-vacio` → `falda-tutorial` → `exploracion` → `planeacion-biomas` (documento).

## Supuestos (corrígeme o sigo con ellos)

1. **La Falda tutorial reemplaza a las 3 islas actuales de las Faldas.** La Ladera y la Cumbre se quedan como están: te gustó el layout.
2. **Puntos de color = cajas de color con placa del mismo color.** Una caja roja solo activa una placa roja. Las cajas y placas de siempre siguen siendo "comodín". Esto requiere una regla nueva en `Tablero`, con su test.
3. **La isla zen es un campamento** al final del tutorial:
   - Fogata (punto de descanso: R vuelve ahí).
   - Tienda.
   - Bandera de victoria que celebra "¡Terminaste la Falda!".
   - Después se sigue hacia la Ladera.
4. **Sprites de destrucción como en el bosquejo:**
   - Pino: sano → con el corte del hacha → tocón con astillas.
   - Roca: entera → agrietada → escombro.
   - Son **cambios de modelo** por etapa, además de las grietas actuales.
   - La caja de madera lleva refuerzos en diagonal (los triángulos del dibujo).
   - El puente lleva postes y cuerdas.
5. **Tesoros:** objeto nuevo `Tesoro` (bellota dorada, flor de montaña o cristal) que **no sirve para craftear**. Así recompensa la exploración **sin romper** la trampa del Collado ni los recursos justos. Se cuentan por nivel y se guardan.
6. **Personajes:**
   - Son **cosméticos** por ahora, todos hechos con el mismo constructor de primitivas.
   - Opciones: **Panda** (base), **Zorro**, **Mapache**, **Conejo** y **Oso polar**.
   - El panda y el zorro están disponibles desde el inicio; los otros **se desbloquean con tesoros** (ver pregunta 2).
   - La elección se guarda en `PlayerPrefs`.
7. **Sonido 100% sintetizado** (`AudioClip.Create` con ondas y envolventes): sin archivos ni paquetes nuevos.
8. **El valle de abajo** es una maqueta generada lejos de las islas (unas 40 unidades más abajo):
   - Terreno con shader de manchas de bosque y arroyos serpenteantes.
   - Pinitos instanciados.
   - Una capa de nubes suaves entre las islas y el valle.
   - Cordilleras en 2–3 capas de distancia.
   - Niebla que aclara lo lejano.

## Módulos: criterios de éxito

### `falda-tutorial` (4 islas, del bosquejo)

| Isla | Enseña | Contenido |
|---|---|---|
| 1 · Claro | Recolectar y construir el puente | Bosque alrededor; dos puntos de recolección (consumibles) a los lados del panda que dan madera y cuerda; cañón al este: craftear el Puente y construirlo |
| 2 · Taller | Craftear herramientas, empujar y romper | Pino talable y roca; consumibles para Hacha y Pico; una caja que se empuja a su objetivo; rampa al este bloqueada por una roca (Pico) |
| 3 · Laberinto simple | Jalar y llevar cajas a su color | 2–3 cajas de color a placas de su color; algún tramo que solo se resuelve jalando |
| 4 · Isla zen | Descanso y cierre | Fogata, tienda, bandera de victoria; mensaje de fin del tutorial; conexión a la Ladera |

- **Al menos una isla saltable con tesoro** en la Falda (por ejemplo, una repisa tras la isla 2).
- **Éxito:**
  - El solver resuelve cada isla.
  - En la isla 3, sin jalar no hay solución.
  - Cada isla exige la mecánica que enseña: sin Puente la 1 no se pasa, sin Pico la 2 tampoco.

### `cielo-y-vacio`
- Mirar hacia el vacío muestra un valle verde con bosques y arroyos azules muy abajo, nubes bajo las islas y montañas en capas al fondo.
- Ya no se ve gris ni plano.
- **Éxito:** captura aprobada por ti; sin bajar de 60 FPS.

### `sonido`
- **Recoger:** un "plink" ascendente y alegre, ligeramente distinto por material.
- **También:** golpe de herramienta (madera o piedra), craftear (acorde), puente (tablones), caja que se asienta y victoria.
- Volumen moderado.
- **Éxito:** cada evento suena una vez; no hay sonidos encimados en bucle.

### `crafteo-a-pedido`
- Recoger ya no abre el panel.
- Si con lo recogido **se puede craftear algo nuevo**, la mochila brilla y muestra "C: craftear" hasta que lo abras.
- **Éxito:** el panel solo se abre con C, I, Tab o clic en la mochila.

### `exploracion`
- **Tesoros** en las islas saltables: Repisa, Grieta y las nuevas de la Falda.
- Contador "Tesoros x/y" en el HUD y en el menú.
- **Éxito:** recogerlos no cambia la solución de ninguna isla (el solver los ignora) y la trampa del Collado sigue funcionando.

### `detalle-cozy`
- **Suelo:**
  - Matitas de pasto en 3D (instanciadas) en pasto y pasto alto.
  - Tréboles y flores en los bordes de los acantilados.
  - Losetas redondas en el sendero.
  - Hojas caídas bajo los pinos.
  - Nieve con huellitas y ventisqueros redondeados.
- **Panda:**
  - Hocico claro, nariz, brillo en los ojos y mejillas rosadas.
  - Interior de las orejas, colita y patitas.
  - Mochila de explorador y bufanda.
- **Éxito:** captura aprobada; el panda sigue legible desde la cámara del juego.

### `personajes`
- En el menú, un carrusel de personajes con vista previa 3D girando, nombre y estado (bloqueado: "faltan N tesoros").
- El juego usa el personaje elegido.
- **Éxito:** el personaje elegido aparece en el nivel concepto, en la montaña y en los clásicos, y la elección persiste al reiniciar el juego.

### `planeacion-biomas` (documento, sin código)
- `PLAN-biomas.md` con cada bioma: paleta, suelos, decoración, mecánica nueva y 2–3 ideas de puzzle verificables con el solver.
- **Biomas propuestos:**
  - **Lago helado:** cajas que se deslizan hasta chocar.
  - **Bosque otoñal:** viento que empuja cajas.
  - **Volcán dormido:** placas de presión con tiempo.
  - **Pantano de nenúfares:** plataformas que se hunden.
  - **Cueva de cristales:** luz y espejos.
- También qué podría aportar cada personaje si en el futuro tienen habilidades (ver pregunta 1).

## Archivos que se tocan (estimado)

```
Logica/Tablero.cs (+ colores de caja/placa, tesoros) · Logica/Inventario.cs (+ Tesoro) · Logica/Montana.cs (Falda nueva)
Bioma.cs (detalle de suelo, modelos de etapas, caja con refuerzos) · ConstructorIslas.cs (matitas, bordes, valle)
Destructible.cs (cambio de modelo por etapa) · Panda.cs → Personaje (skins) · Sonidos.cs (NUEVO) · Valle.cs (NUEVO)
Hud.cs (sin auto-abrir, brillo de mochila, tesoros) · Menu.cs (carrusel de personajes) · Seleccion.cs (personaje)
Shaders/CieloEstilizado.shader · Shaders/Valle.shader (NUEVO) · Tests/Editor/*Tests.cs · PLAN-biomas.md (NUEVO)
```

## Pruebas

- **EditMode:** placas de color, tesoros que no afectan la solución y el nuevo tramo de la Falda (`MontanaTests`).
- **Validación de NavMesh** de los niveles de islas.
- **Build headless.**
- **Capturas:** valle, suelo, personajes y menú.
- **Tú:** sonidos, sensación y FPS.

## Límites

- **Siempre:** reglas en `Tablero` con test; el solver verifica cada isla.
- **Preguntar antes:** assets o paquetes externos; quitar islas que te gustaron.
- **Nunca:** recompensas que rompan la solución o la trampa del Collado.

## Decisiones (2026-10-29)

1. **Personajes solo de apariencia.** Estilo cozy como Animal Crossing, **no chibi ni anime**: proporciones de animalito (cuerpo más grande que la cabeza, sin ojos enormes), ojos de punto, formas redondeadas.
2. **Se desbloquean con tesoros** de las islas saltables.
3. **Puntos de color: sí**, "caja de color → placa de su color".
4. **Sonido: set completo** (recoger, golpe, craftear, puente, caja, herramienta rota, victoria).
5. **Isla zen: ambos.** Hay un nivel **"Tutorial: la Falda"** en el menú que termina en la isla zen con la bandera de victoria. En "Sube la montaña", las mismas 4 islas son el inicio y la isla zen es el descanso antes de la Ladera.
6. **Nueva: durabilidad de herramientas.**
   - Hacha y Pico aguantan un número de objetos rotos (3 de inicio). Al llegar a 0 se rompen y hay que craftearlas otra vez.
   - Los niveles se diseñan para que los materiales sobrantes alcancen **si no se desperdician** (por ejemplo, rompiendo rocas que no hacen falta).
   - La barra rápida muestra la durabilidad.

## Resultados (2026-10-29)

Tests EditMode: **27/27** en verde (incluye `TutorialTests` y los nuevos de `TableroTests`).

| Paso | Tramo | Acciones mínimas (solver) |
|---|---|---|
| Claro | Falda | 2 (craftear el puente y construirlo) |
| Taller | Falda | 8 (Hacha → talar → Pico → caja a la placa → romper la roca) |
| Laberinto | Falda | 4 (sin jalar no hay solución) |
| Isla zen | Falda | 2 (otro puente hacia la Ladera) |
| Pedregal | Ladera | 20 |
| Cueva de la ladera | Ladera | 18 |
| Risco + Repisa | Ladera | 6 |
| Collado · Glaciar · Cumbre | Cumbre | 2 · 20 · 2 (la trampa del Collado sigue) |

- La Falda se define una vez (`Logica/Falda.cs`). El tutorial termina en la bandera de la isla zen; en la montaña, la Ladera y la Cumbre se corrieron 11 casillas al este para empalmar.
- **Tesoros (3):** islote del Taller (opcional), Repisa y Grieta.
  - El de la Grieta es una tentación: si gastas el puente ahí, te lo llevas, pero tienes que reiniciar la isla.
- **Desbloqueo de personajes:** Mapache con 1 tesoro, Conejo con 2 y Oso polar con 3, para que los 5 se puedan conseguir con los 3 tesoros que hay hoy.
- **Cambios frente al plan:**
  - El valle usa una textura pintada por código con el material toon, en lugar de un shader nuevo: es más simple y se ve igual.
  - El cielo no se tocó: la niebla, más lejana (60–340), ya da la perspectiva aérea.
