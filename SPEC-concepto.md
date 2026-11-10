# Spec: Sokoban Panda — Nivel concepto (aprobada 2026-10-21)

> Reemplaza a `SPEC-iteracion-3.md`. De la iteración 3 se conservan: el bioma (skybox, pinos, pack de flora), el inventario y crafteo, las cinemáticas de puente y pico, y el menú desplegable. Se descartan: los mapas planos de 40×30 y el control por clics del panda.

## Mapa de capacidades

| Módulo | Responsabilidad | Depende de |
|---|---|---|
| `menu-inicio` | Escena de inicio con título y selección de nivel | — |
| `reglas-tablero` | Reglas de la cuadrícula en C# puro y probado: alturas, empujar y arrastrar cajas, caídas, puentes, barreras, recolección. También un solver en los tests | — |
| `control-wasd` | Panda con WASD (movimiento libre), interacción con cajas y uso de herramientas sin mouse | `reglas-tablero` |
| `mundo-islas` | Formato de nivel por islas con capa de alturas; construcción del terreno 3D con desniveles, rampas, cañones, puentes y tipos de suelo (sendero, pasto, pedregal, cueva) | `reglas-tablero` |
| `estilo-ac` | Look Animal Crossing: paleta pastel, sombreado suave tipo toon, formas redondeadas, cámara inclinada de seguimiento | `mundo-islas` |
| `nivel-concepto` | Un nivel de 5 islas en línea (oeste → este), cada una con su puzzle, que muestra todas las mecánicas | todos |
| `rts-reservado` | Se guarda el control RTS (clic + NavMesh) como código aparte y desactivado, para los compañeros futuros | — |

Orden: `reglas-tablero` → `control-wasd` + `mundo-islas` → `estilo-ac` → `nivel-concepto` → `menu-inicio`. `rts-reservado` va en paralelo y es casi solo mover código.

## Supuestos (corrígeme o sigo con ellos)

1. **Movimiento libre del panda, cajas en cuadrícula.** El panda se mueve suave en 8 direcciones (como en el Zelda de Game Boy). Las cajas siempre ocupan una celda y se mueven de celda en celda. El acertijo sigue siendo Sokoban.
2. **Alturas por niveles enteros (0–3).** Una rampa o escalera une dos alturas contiguas. Un desnivel de 1 sin rampa es un borde: el panda puede **bajar de un salto** pero no subir, salvo usando una caja como escalón.
3. **Cajas y alturas:**
   - Empujar una caja más allá de un borde la hace caer al nivel de abajo.
   - Una caja junto a un borde de 1 nivel sirve de escalón.
   - Empujar una caja a un cañón la hace caer al vacío.
4. **Arrastrar = jalar.** Esto cambia el GDD, que decía "no se pueden tirar". Se mantiene presionada una tecla mirando la caja y se camina hacia atrás. La caja se mueve una celda por paso.
5. **El crafteo se vuelve de herramientas:**
   - **Hacha:** tala los pinos marcados y da madera.
   - **Pico:** rompe las rocas grandes y los muros agrietados, y da piedra.
   - **Puente:** se construye sobre un cañón.
   - Se quitan los materiales sueltos de la iteración 3 (salvo la cuerda y el hierro, que siguen en el escenario como recompensa de los puzzles).
6. **Islas en línea:** cada isla mide más o menos una "pantalla" del Zelda de Game Boy, entre 10×8 y 20×16 celdas. Se pasa a la siguiente cruzando un puente sobre un cañón. Una isla no se termina sin resolver su puzzle.
7. **Los 3 niveles anteriores se quedan** como "Clásicos" en el menú: su escena (`Sokoban.unity`) sigue igual, con control RTS por clics.
8. **Cámara de seguimiento inclinada**, sin cambios de pantalla tipo Zelda. Los cambios de pantalla se pueden agregar después.
9. **El RTS no se borra:** sigue funcionando en los Clásicos (`JuegoSokoban`) y el NavMesh se sigue horneando en el nivel concepto. Separarlo como `ControlRTS` se hace cuando lleguen los compañeros.

## Objetivo y criterios de éxito por módulo

### `reglas-tablero`
- Hay una clase `Tablero`, en C# puro y en el asmdef `Sokoban.Logica`, que es la única fuente de las reglas. El juego y los tests la usan.
- Entradas: el mapa (símbolos + alturas), la posición del panda y una acción (mover, empujar, jalar, usar herramienta, craftear).
- Salida: el nuevo estado y los eventos (la caja cayó, se construyó un puente, se recogió algo).
- **Éxito:** tests EditMode para cada regla (empujar, jalar, caer de un borde, escalón con caja, caer al cañón, talar, picar, puente) y un solver en C# que resuelve cada isla del nivel concepto. Con esto **se retira `Tools/resolver.py`**, porque las reglas quedan en un solo lugar.

### `control-wasd`
- WASD o flechas para moverse, con `CharacterController` (choca con muros y desniveles).
- **Empujar:** caminar contra una caja durante unos 0.2 s la empuja una celda. Si sigues caminando, se sigue empujando.
- **Jalar:** mantener **Shift** frente a una caja y caminar hacia atrás.
- **Usar herramienta / interactuar:** tecla **E** sobre lo que está enfrente (pino marcado, roca, muro agrietado, borde de cañón, cerradura).
- Teclas **I** o **Tab** para el inventario y crafteo (el menú desplegable de la iteración 3), y **R** para reiniciar la isla actual.
- **Éxito:** el panda no atraviesa paredes ni cajas; sube por rampas, no por bordes; y las animaciones Idle, Walk y Push siguen funcionando.

### `mundo-islas`
- **Formato de nivel:** cada isla lleva dos bloques de texto del mismo tamaño, `mapa` (símbolos) y `altura` (dígitos 0–3), más el lado por donde conecta con la siguiente.
- **Símbolos nuevos:**

| Símbolo | Significado |
|---|---|
| `=` | Sendero de tierra |
| `"` | Pasto alto |
| `*` | Pedregal |
| `C` | Suelo de cueva (techo oscuro y luz tenue) |
| `/` | Rampa (la dirección sale de las alturas vecinas) |
| `^` | Pino |
| `t` | Pino talable |
| `o` | Roca rompible |

  Se mantienen `# . B T D E K L % ~` y los recolectables.
- **Terreno:** columnas por celda según la altura, con los bordes redondeados (se reutiliza `Esquinas.cs`). Laderas de roca bajo cada isla, cañones con niebla entre islas y montañas al fondo.
- **Éxito:** el nivel concepto se genera sin huecos y el NavMesh cubre todas las celdas caminables (se reutiliza la validación de rutas).

### `estilo-ac`
- Paleta pastel: verde menta, beige de sendero, gris cálido de piedra, azul cielo suave.
- Shader URP con sombreado de **rampa de 2–3 tonos**, contorno de luz suave y cielo con nubes redondas (se ajusta el skybox actual).
- Formas: pinos de conos gorditos, rocas redondeadas y cajas con bordes biselados.
- Cámara a unos 45°, distancia corta, seguimiento suave y un leve efecto de **mundo curvo** (opcional, ver preguntas).
- **Éxito:** captura comparativa aprobada por ti y **60 FPS o más** en 1080p.

### `nivel-concepto` (5 islas, oeste → este)

| Isla | Entorno | Puzzle que enseña |
|---|---|---|
| 1 · Claro del sendero | Sendero + pasto | Mover con WASD, empujar una caja a una placa, recoger cuerda |
| 2 · Ladera de pinos | Pasto en desnivel con rampas | Hacha (talar pinos), empujar una caja por un borde para crear un escalón |
| 3 · Pedregal | Pedregal | Pico, jalar cajas fuera de una esquina, rocas que bloquean el paso |
| 4 · Cueva | Cueva oscura | 2 cajas + 2 placas en un espacio estrecho; hay hierro dentro |
| 5 · Cañón y cumbre | Pasto + cañón largo | Puente sobre el cañón, llave flotante, cerradura y salida |

Cada isla se conecta con la siguiente por un cañón que se cruza con un puente. El primero ya está construido; los demás se craftean.

### `menu-inicio`
- Escena `Menu.unity` con el título, un fondo animado (la isla 1 de fondo con cámara lenta) y botones: **Nivel concepto**, Salir.
- La selección pasa el nivel elegido a la escena de juego. Esc dentro del juego vuelve al menú.
- **Éxito:** la build abre el menú; al elegir el nivel carga el juego y Esc regresa.

### `rts-reservado`
- El código de clic → NavMesh pasa a `ControlRTS.cs`, desactivado y sin usarse en el nivel concepto.
- **Éxito:** compila y el NavMesh se sigue horneando.

## Comandos

```
Compilar + escenas + validación de rutas: Unity -batchmode -quit -projectPath sokoban -executeMethod CrearEscena.Crear -logFile -
Tests EditMode (reglas + solver):         Unity -batchmode -projectPath sokoban -runTests -testPlatform EditMode -testResults resultados.xml
Build de prueba:                          Unity -batchmode -quit -projectPath sokoban -buildLinux64Player <ruta>/Sokoban.x86_64
```

(Si el editor tiene el proyecto abierto, la verificación en batch se hace sobre una copia.)

## Estructura

```
Assets/Scripts/Logica/Tablero.cs        → NUEVO: reglas puras (alturas, cajas, herramientas)
Assets/Scripts/Logica/Inventario.cs     → recetas de herramientas
Assets/Scripts/ControlPanda.cs          → NUEVO: WASD, empujar/jalar, E, I/Tab
Assets/Scripts/ControlRTS.cs            → NUEVO: lo que hoy hace el clic (desactivado)
Assets/Scripts/ConstructorIslas.cs      → NUEVO: terreno con alturas, rampas, cañones y suelos (reemplaza JuegoSokoban.Construccion)
Assets/Scripts/JuegoSokoban*.cs         → se adelgaza: orquesta Tablero + vista + UI + cinemáticas
Assets/Scripts/Menu.cs                  → NUEVO: menú de inicio
Assets/Scripts/Logica/Niveles.cs        → nivel concepto (islas: mapa + altura)
Assets/Shaders/ToonSuave.shader         → NUEVO: rampa de tonos estilo AC
Assets/Tests/Editor/TableroTests.cs     → NUEVO: reglas + solver de cada isla
```

## Estilo de código (ponytail)

- La solución mínima completa: nada de capas ni opciones que nadie pidió.
- Nombres en español, como el resto del proyecto.
- Comentarios solo para el porqué.
- Cada atajo se marca con `// shortcut: <límite>, <cuándo mejorarlo>`.

```csharp
public bool PuedeEmpujar(Vector2Int caja, Vector2Int dir) =>
    LibreParaCaja(caja + dir) && Altura(caja + dir) <= Altura(caja); // bajar sí, subir no
```

## Estrategia de pruebas

- **EditMode:** `Tablero` (una prueba por regla) e `Inventario`, más el solver BFS que resuelve cada isla. Reemplaza a `resolver.py`.
- **Validación en `CrearEscena`:** mapas bien formados y rutas del NavMesh.
- **Build headless:** el menú y el nivel arrancan sin excepciones.
- **Manual (tú):** manejo con WASD, sensación de empujar y jalar, y el estilo visual.

## Límites

- **Siempre:** tests y validación en verde antes de entregar; marcar los `shortcut:`.
- **Preguntar antes:** agregar paquetes (Cinemachine, ProBuilder, assets de pago); cambiar a uGUI o UI Toolkit; borrar algo de la iteración 3 que no esté en esta spec.
- **Nunca:** reglas duplicadas fuera de `Tablero`; borrar el RTS.

## Decisiones (2026-10-21)

1. Jalar cajas: **sí**, con Shift.
2. Mundo curvo: **después**. Por ahora, paleta pastel, toon suave y formas redondeadas.
3. Interfaz: **UI Toolkit** (menú de inicio y HUD del nivel concepto).
4. Niveles anteriores: **se quedan** como "Clásicos" (escena actual con RTS).

## Cambios durante la implementación (2026-10-22)

- `Niveles.cs` se movió a `Logica/` (C# puro) para que los tests puedan usar el nivel concepto. `resolver.py` sigue verificando solo los clásicos.
- No hay UXML: el menú y el HUD se arman en C# (`Menu.cs`, `Hud.cs`) con una hoja `Resources/Estilo.uss`.
- Las cinemáticas se extrajeron a `Cinematicas.cs` y las usan los dos juegos; también hay una animación con el hacha.
- Se agregó **Espacio = subir a una caja** (el salto corto de la regla del escalón).
- `ProjectSettings/NavMeshAreas.asset`: `agentSlope` 50, porque las rampas miden 45° exactos.
- Economía del concepto: Hacha = 1 Madera + 1 Piedra, Pico = 2 Madera + 1 Piedra, Puente = 2 Madera + 1 Cuerda. Hacha y Pico no se gastan; un pino da 2 de madera y una roca 1 de piedra.

## Herramientas en la mano y marcadores (2026-10-22, por prueba manual: la isla 2 no se entendía)

- **Regla:** Hacha y Pico solo se usan si están **equipados** (`Tablero.Equipada`, `Uso.SinEquipar`). Puente y Llave no se equipan.
- **Carrusel** abajo a la izquierda ("En la mano"): Manos + herramientas que tengas. Se cambia con **Q** o con clic. Una herramienta recién crafteada se equipa sola.
- El panda **lleva la herramienta equipada en la mano**.
- **Marcadores** flotantes con el icono de la herramienta sobre cada destructible (`t` pino talable, `o` roca, `%` muro agrietado). El anillo es **verde** si la tienes en la mano, **amarillo** si está en la mochila y **blanco** si falta craftearla.
- **Indicación contextual** abajo al centro según lo que haya enfrente: "E: talar el pino", "Q: ponte el Hacha en la mano…", "Para talar el pino necesitas: Hacha (craftéalo con I)", o las acciones de la caja.
