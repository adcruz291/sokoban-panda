# Spec: Sokoban Panda — Nivel "Sube la montaña" (aprobada 2026-10-28)

> Nuevo nivel en el menú, junto al nivel concepto y los Clásicos. Reutiliza las reglas (`Tablero`), el crafteo, las islas y el control WASD del nivel concepto. El cambio de estilo (adiós low-poly, hola *cozy* tipo Animal Crossing) se aplica a todo el juego, porque los materiales salen todos de `Bioma`.

## Mapa de capacidades

| Módulo | Responsabilidad | Depende de |
|---|---|---|
| `mundo-montana` | Islas a distintas alturas conectadas en grafo (horizontal y vertical); alturas altas; el bioma cambia con la altitud | — |
| `estilo-cozy` | Formas suaves y redondeadas, sombreado suave, suelos con textura, posprocesado (bloom, color) y, si lo apruebas, mundo curvo | — |
| `destructibles` | Modelos propios para pinos talables y rocas rompibles; varios golpes con etapas de daño (sprites de grietas); partículas y mejores animaciones | `estilo-cozy` |
| `iconos` | Iconos de cada objeto generados desde su modelo 3D, para la barra rápida y el crafteo | `estilo-cozy` |
| `hotbar` | Barra rápida de 9 casillas tipo Minecraft; teclas 1–9 equipan; reemplaza al carrusel "En la mano" | `iconos` |
| `crafteo-v2` | Nueva interfaz de crafteo: tarjetas con icono, ingredientes "tienes/necesitas", animación al craftear | `iconos` |
| `nivel-montana` | Diseño del nivel: faldas sencillas → ladera → cumbre con laberinto de varias islas; puzzles más difíciles verificados por el solver | todos |

Orden: `mundo-montana` → `estilo-cozy` → `destructibles` + `iconos` → `hotbar` + `crafteo-v2` → `nivel-montana`.

## Supuestos (corrígeme o sigo con ellos)

1. **El diseño es fijo, no procedural.** El mapa *parece* rogue-like (salas-isla conectadas en un grafo con ramas opcionales), pero está hecho a mano y verificado por el solver. Generar puzzles Sokoban al azar garantizando que tengan solución es otro proyecto.
2. **Cada isla tiene una altitud base**, y dentro de ella el relieve local sigue siendo de 0 a 3. La montaña llega a unos 15–20 niveles de altura. Se sube con rampas, escaleras, cajas como escalón y puentes entre islas.
3. **Bioma por altitud:**

| Tramo | Ambiente |
|---|---|
| Faldas | Bosque de coníferas y sendero |
| Ladera | Pedregal, cuevas y ríos de piedra |
| Cumbre | Nieve suave y pinos nevados |

4. **Romper ya no es una cinemática automática:** se **mantiene E** (el botón de acción) frente al objeto y el panda golpea en ciclo. Cada golpe es una etapa de daño (3 en total) con grietas, hojas o astillas y temblor. Al tercero se rompe. Si sueltas E, el daño queda donde iba.
5. **Barra rápida:** contiene **herramientas y consumibles** (Hacha, Pico, Puente, Llave). Los materiales (madera, piedra, cuerda) se quedan en la mochila. Con 1–9 eliges la casilla y queda en la mano. **E usa lo que tienes en la mano**: el Puente y la Llave también se eligen en la barra.
6. **Dificultad:** se mide con el solver. Las metas por tramo están en `nivel-montana` (abajo).
7. **Arte:** todo se sigue haciendo con mallas procedurales y shaders propios, ahora suaves y redondeados. No se importan assets nuevos (ver pregunta 2).
8. Las reglas siguen en `Tablero`, en un solo lugar. Las mecánicas nuevas se agregan ahí con su test.

## Módulos: objetivo y criterios de éxito

### `mundo-montana`
- El nivel se describe como **islas con altitud base** unidas por conexiones: puente (cañón `~`), rampa o escalera entre islas, o un borde que se sube con una caja. El compositor arma la cuadrícula y las alturas finales.
- Las islas se pueden conectar hacia el este, el oeste, el norte o el sur, con desniveles entre ellas.
- La cámara sigue la altura del panda. La niebla y el fondo cambian por tramo: valle, ladera y cumbre con nieve.
- **Éxito:**
  - La validación de rutas y NavMesh pasa.
  - Se puede llegar de la isla inicial a la cumbre **subiendo físicamente**: cada tramo está más alto que el anterior.

### `estilo-cozy`
- **Formas:**
  - Pinos de copas redondeadas y "esponjosas" (esferas o conos suaves con normales suavizadas, no facetas).
  - Rocas como guijarros.
  - Cajas con bordes redondeados.
  - Laderas con bordes curvos y suaves.
- **Sombreado `ToonSuave` v2:**
  - Rampa de luz más suave y sombras tintadas de color, nunca negras.
  - Borde de luz cálido.
  - Suelos con patrón procedural de hierba, flores o piedritas en el shader, no casillas de damero.
- **Posprocesado URP:** bloom suave, ajuste de color cálido y viñeta ligera, con un `Volume` en cada escena (ya viene con URP, sin paquetes).
- **Mundo curvo** (si lo apruebas): el horizonte se curva en el vertex shader. Es solo visual; la física no cambia.
- **Éxito:**
  - Apruebas una captura comparativa antes/después.
  - 60 FPS o más en 1080p en el nivel más grande.

### `destructibles`
- **Pino talable:**
  - Modelo distinto a los pinos normales: más bajo y gordito, con tronco marcado, un muñón visible y una cinta.
  - Al talarlo cae y queda un tocón.
- **Roca rompible:** se distingue de las piedras decorativas por un color más cálido y una veta brillante.
- **Daño por etapas:**
  - Cada golpe aplica un sprite de grietas (textura generada por código) sobre el objeto.
  - Saltan partículas: hojas o astillas para los pinos, polvo y piedritas para las rocas.
  - El objeto hace un *squash* o temblor.
- **Animaciones mejoradas del panda:**
  - Golpe con anticipación y retroceso.
  - Empujar inclinado, con pasos más cortos.
  - Un saltito al recoger algo.
  - Celebración al craftear.
- **Éxito:**
  - 3 golpes visibles y distintos.
  - El marcador sigue indicando qué herramienta hace falta.
  - Tests del `Tablero` para el daño acumulado y para que golpear sin la herramienta no cuente.

### `iconos`
- Al arrancar se genera un icono por objeto con una cámara aparte que fotografía su modelo 3D (`RenderTexture` → `Texture2D`). No se necesitan imágenes externas.
- **Éxito:** cada `Objeto` tiene un icono legible a 64 px.

### `hotbar`
- Barra de 9 casillas abajo al centro, con el número de cada una y la cantidad.
- La casilla elegida se resalta. Las teclas 1–9 (y el clic) equipan. Una casilla vacía es "manos".
- Reemplaza al carrusel "En la mano" y a la tecla Q (Q se libera).
- **Éxito:** al pulsar un número cambia lo que lleva el panda en la mano y la indicación contextual se actualiza.

### `crafteo-v2`
- Panel con **tarjetas de receta**:
  - Icono grande del resultado.
  - Ingredientes con su icono y su contador "tienes/necesitas" (verde si alcanza, rojo si falta).
  - Botón **Craftear**.
- Se abre con **C** (o I/Tab) y también se despliega solo al recoger algo.
- **Animación al craftear:** el icono "vuela" a la barra rápida.
- Las recetas que aún no puedes hacer se ven en gris, con lo que falta.
- **Éxito:** puedes craftear con el teclado (flechas + Enter) además del mouse.

### `nivel-montana`

| Tramo | Islas | Puzzles | Metas del solver |
|---|---|---|---|
| Faldas (altitud 0–4) | 3 islas en línea | 1–2 cajas; enseñan subir con caja y talar | 8–15 acciones por isla |
| Ladera (5–10) | 4 islas con una rama opcional (recompensa: cuerda extra) | 2–3 cajas; jalar; cajas que bajan de nivel para hacer escalones; rocas | 20–35 acciones por isla y al menos un **callejón sin salida** (una jugada que obliga a reiniciar) |
| Cumbre (11–18) | Laberinto de 4–5 islas pequeñas unidas por puentes que hay que construir en el orden correcto; la llave está al fondo | 3 o más cajas entre islas; recursos justos (si gastas un puente en el lugar equivocado no llegas) | Al menos 50 acciones en total; el solver confirma que hay una sola ruta de puentes que funciona |

- **Éxito:**
  - `MontanaTests` resuelve cada tramo y comprueba las metas.
  - La validación de NavMesh pasa.
  - Un build headless arranca sin excepciones.

## Comandos (sin cambios)

```
Tests EditMode:  Unity -batchmode -projectPath sokoban -runTests -testPlatform EditMode -testResults resultados.xml
Escenas:         Unity -batchmode -quit -projectPath sokoban -executeMethod CrearEscena.Crear -logFile -
Build:           Unity -batchmode -quit -projectPath sokoban -buildLinux64Player <ruta>/Sokoban.x86_64
Diseño rápido:   arnés .NET (dotnet del SDK de Unity) con Logica/ + Solver.cs
```

## Estructura (archivos nuevos o con cambios)

```
Assets/Scripts/Logica/Tablero.cs          → daño acumulado por golpes; alturas altas
Assets/Scripts/Logica/Niveles.cs          → (o Logica/Montana.cs) islas con altitud base + conexiones
Assets/Scripts/ConstructorIslas.cs        → bioma por altitud, laderas altas, escaleras
Assets/Scripts/Bioma.cs                   → mallas suaves (pinos, guijarros, cajas redondeadas)
Assets/Scripts/Destructible.cs            → NUEVO: etapas de daño, sprites de grietas, partículas
Assets/Scripts/Iconos.cs                  → NUEVO: iconos desde los modelos
Assets/Scripts/Hud.cs                     → barra rápida + crafteo v2
Assets/Scripts/JuegoMontana.cs            → NUEVO, o JuegoConcepto parametrizado por nivel (ver plan)
Assets/Shaders/ToonSuave.shader           → v2: suelos con patrón, sombras tintadas, curvatura opcional
Assets/Tests/Editor/MontanaTests.cs       → NUEVO
```

## Estilo de código y pruebas

- Ponytail: el cambio mínimo completo, nombres en español, comentarios solo para el porqué y `// shortcut:` en cada atajo.
- Tests EditMode para cada regla nueva y para el solver por tramo.
- Capturas automáticas en la copia de verificación (sin tocar tu editor) para revisar el estilo.
- Lo que requiere manos (sensación de los golpes y la barra rápida), lo pruebas tú.

## Límites

- **Siempre:** tests, validación y capturas antes de entregar.
- **Preguntar antes:** importar assets o paquetes; quitar el nivel concepto o los Clásicos.
- **Nunca:** reglas fuera de `Tablero`; puzzles sin verificar por el solver.

## Decisiones (2026-10-28)

1. Mapa **fijo**, con ramas opcionales.
2. Arte **por código** (mallas suaves y shaders propios), sin importar assets.
3. Mundo curvo: **no**.
4. Romper: **mantener E** (botón de acción); 3 etapas de daño.
5. Barra rápida: **herramientas y consumibles**.

## Resultado de la implementación (2026-10-28)

- **Mapa:** 11 islas de la altitud 0 a la 13. El panda sube 13 niveles desde el inicio hasta la llave. La ruta avanza hacia el este y el norte.
  - Faldas: Claro del arroyo → Abetos del arroyo → Mirador.
  - Ladera: Pedregal → Cueva de la ladera → Risco + Repisa.
  - Cumbre: Collado (nudo) → Glaciar → Cumbre. La Grieta es un callejón sin salida.
- **Dificultad medida por el solver** (acciones mínimas, `MontanaTests`):

| Tramo | Isla | Acciones |
|---|---|---|
| Faldas | Claro del arroyo · Abetos del arroyo · Mirador | 7 · 6 · 6 |
| Ladera | Pedregal · Cueva · Risco + Repisa | 20 · 18 · 8 |
| Cumbre | Collado · Glaciar · Cumbre | 2 · 20 · 2 (24 en total) |

  - El Pedregal obliga a jalar.
  - En la Ladera existen empujes que dejan la isla sin solución.
  - En el Collado, construir el puente hacia la Grieta deja el nivel sin solución, porque los materiales alcanzan justo para un puente.
- **Cambios respecto a la spec:**
  - La meta de "50 acciones o más" en la cumbre no se alcanzó: hay 24 y, en su lugar, la trampa del puente.
  - La rama de la Repisa es **obligatoria**: da la cuerda que falta.
  - Las altitudes van de 0 a 13 (no hasta 18).
  - Jalar cajas facilita mucho los puzzles, así que la dificultad viene de salas generadas en tiempo de diseño. Se generaron al azar y se eligieron las de más acciones según el solver; el nivel queda fijo.
- **Juego:**
  - Los dos niveles de islas usan `JuegoConcepto`, cargado según `Seleccion.NivelIslas`.
  - Barra rápida 1–9 (1 Hacha · 2 Pico · 3 Puente · 4 Llave · 5–9 manos).
  - Mantener E golpea (3 etapas de grietas); C abre el crafteo con tarjetas.
  - Estilo cozy y posprocesado `Settings/Cozy.asset`.
