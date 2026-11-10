# Spec: Sokoban Panda — Iteración 3: Bosque de coníferas e islotes (propuesta, pendiente de aprobación)

## Mapa de capacidades

| Módulo | Responsabilidad | Depende de |
|---|---|---|
| `mundo-islotes` | Mapas más grandes: islote principal e islotes secundarios sobre el vacío, con acantilados; abismos largos (`~` en hilera) entre montañas | — |
| `bioma-bosque` | Skybox propio, niebla, iluminación y paleta; muros de ruina con musgo; pinos, rocas y flora como decoración; montañas de fondo; materiales flotantes | `mundo-islotes` |
| `crafteo-desplegable` | Menú desplegable que se abre al recoger un material (reemplaza la tecla C); material raro y receta nueva | — |
| `cinematicas` | Zoom de cámara y animación al construir el puente y al romper el muro agrietado con el pico | `mundo-islotes`, `crafteo-desplegable` |
| `niveles-v3` | Rediseño de los 3 niveles con islotes, puzzles propios y más lotes de materiales; resolver actualizado | todos |

Orden: `mundo-islotes` → `bioma-bosque` → `crafteo-desplegable` → `cinematicas` → `niveles-v3`.

## Supuestos (corrígeme o sigo con ellos)

1. **Todo el terreno caminable está a la misma altura.** La sensación de montaña viene de acantilados de roca bajo cada islote, niebla en el vacío y montañas nevadas de fondo. El NavMesh y los puentes siguen planos.
2. **Un Puente cubre un abismo completo**, es decir, toda la hilera de `~` entre dos orillas, sin importar su largo.
3. Se mantienen **3 niveles**, ahora de unos 40×30 celdas, con un islote principal y 1–2 islotes secundarios cada uno.
4. La lógica Sokoban sigue en cuadrícula. Los niveles siguen escritos como texto en `Niveles.cs`.
5. La interfaz sigue en IMGUI, pero con estilo propio: paneles con fondo, colores del bioma y animación de despliegue.
6. Las decoraciones de flora no tienen colisión ni afectan rutas. Los pinos y las rocas grandes solo bloquean si el mapa los marca como muro.

## 1. `mundo-islotes`

- **Nuevos símbolos en el mapa:**

| Símbolo | Significado |
|---|---|
| `' '` | Vacío: cielo entre montañas. No se puede cruzar ni construir encima |
| `~` | Abismo construible. Una hilera de `~` entre dos orillas es **un solo abismo** |
| `^` | Pino: bloquea, como un muro, pero del bioma |
| `o` | Roca grande: bloquea |
| `,` | Pasto con flora: caminable, solo decorativo |

- **Islotes:** cada región conectada de celdas no vacías se dibuja como una meseta de pasto. Bajo sus bordes hay acantilados de roca de baja poligonización que bajan unas 6 unidades y se pierden en la niebla.
- **Bloque empujado a cualquier `~`:** cae, igual que ahora.

**Criterios de éxito**
- Desde la cámara en vista general se distinguen el islote principal, los islotes secundarios y los abismos entre ellos.
- La validación de rutas sigue pasando: con todo abierto, cada celda caminable es alcanzable.

## 2. `bioma-bosque`

- **Skybox propio:** shader procedural estilizado, con un degradado de cielo (azul cenit → durazno en el horizonte), disco de sol y bandas de nubes suaves. Se asigna como skybox en la configuración de iluminación de la escena. Se agrega niebla lineal azulada para dar profundidad al vacío.
- **Paleta:**

| Elemento | Color |
|---|---|
| Pasto | Verde `#5DA34A` |
| Pinos | Verde oscuro `#2F5D3A` |
| Rocas | Gris azulado |
| Ruinas | Piedra gris con tapa de musgo |
| Acantilados | Gris pardo |

- **Decoración procedural**, con una semilla fija por nivel para que se vea igual cada vez:
  - Pinos de 2–3 conos apilados (de 6 lados) con tronco.
  - Rocas facetadas.
  - Helechos, hongos rojos, flores silvestres, arbustos de moras, troncos caídos y tocones.
  - Se distribuyen en `,`, en los bordes de los islotes y alrededor del laberinto, nunca en celdas de juego.
- **Montañas de fondo:** un anillo de conos grandes con cumbre nevada alrededor del nivel.
- **Materiales flotantes:** suben y bajan, giran despacio y tienen un brillo suave (emisivo) con una sombra circular en el piso. Los materiales raros tienen otro color de brillo.

**Criterios de éxito**
- El nivel más grande corre a **60 FPS o más en 1080p** en tu máquina. Para eso los materiales se comparten por color y las decoraciones usan GPU instancing.
- Ninguna decoración tapa un material, un bloque o una placa vistos desde la cámara de seguimiento.

## 3. `crafteo-desplegable`

- **Al recoger un material**, se despliega un menú animado bajo el inventario con **todas las recetas**:
  - Las que puedes craftear quedan resaltadas, con su botón activo.
  - Las demás aparecen en gris, con la lista de materiales que faltan.
- Se cierra con ✕, al hacer clic en el mundo o tras 6 s sin que el cursor esté encima.
- Se puede reabrir haciendo clic en el inventario. **Se elimina la tecla C.**
- **Material raro:** Hierro (`h`), solo en islotes secundarios, protegido por su propio puzzle.
- **Receta nueva:** Puente colgante = 3 madera + 2 cuerda + 1 hierro. Es la única forma de cruzar **abismos largos** (4 o más celdas). Los abismos cortos (1–3) siguen usando el Puente normal.
- **Más lotes:** más puntos de material por nivel, con algo de sobra para que no todo esté contado.

**Criterios de éxito**
- Recoger cualquier material abre el menú, y este refleja el inventario actualizado.
- Un abismo largo rechaza el Puente normal con un aviso que menciona el Puente colgante.

## 4. `cinematicas`

- **Construir un puente** (normal o colgante):
  - El input se bloquea.
  - La cámara se acerca al abismo en unos 0.6 s.
  - Los tablones aparecen uno por uno desde la orilla del panda (unos 0.15 s cada uno). El colgante además lleva cuerdas laterales.
  - La cámara regresa al modo y zoom que tenías antes.
- **Romper el muro agrietado:**
  - La cámara se acerca y el panda da 3 golpes con el pico (animación procedural del brazo).
  - El muro tiembla y se oscurece en cada golpe.
  - Al final se parte en 6–8 fragmentos que salen volando y caen al vacío, con un poco de polvo.
- Pulsar R durante una cinemática reinicia el nivel sin dejar la cámara trabada.

**Criterios de éxito**
- Cada cinemática dura entre 1.5 y 3 s y la cámara vuelve exactamente a su modo anterior.
- Durante una cinemática no se puede mover al panda.

## 5. `niveles-v3`

| Nivel | Contenido |
|---|---|
| 1 · Introducción | Islote principal más un abismo corto con puente. Un islote secundario pequeño con un bloque y una placa que guarda 1 hierro (sirve de tutorial del material raro, aunque no hace falta para terminar) |
| 2 · Laberinto Básico | Laberinto de ruinas y pinos. Hace falta el pico. Un islote secundario con un puzzle de 2 bloques guarda el hierro necesario para el **Puente colgante** que lleva a la salida |
| 3 · Acertijos Complejos | Dos islotes secundarios. Uno guarda hierro y el otro la ruta a la llave. Se usan ambos puentes y el pico; abismos junto a rutas de empuje |

- El resolver se extiende con: abismo como hilera completa, hierro, Puente colgante, `^`, `o` y `,`.

## Comandos (sin cambios)

```
Verificar niveles: python3 Tools/resolver.py
Escena + validación de rutas: Unity -batchmode -quit -projectPath sokoban -executeMethod CrearEscena.Crear -logFile -
Tests EditMode: Unity -batchmode -projectPath sokoban -runTests -testPlatform EditMode -testResults resultados.xml
Build de prueba: Unity -batchmode -quit -projectPath sokoban -buildLinux64Player <ruta>/Sokoban.x86_64
```

(Si el editor tiene el proyecto abierto, la verificación en batch se hace sobre una copia, como en la iteración 2.)

## Estructura

```
Assets/Scripts/JuegoSokoban.cs    → reglas, input y construcción (se mueven partes a los archivos nuevos)
Assets/Scripts/Bioma.cs           → NUEVO: paleta, materiales compartidos, pinos, rocas, flora, acantilados, montañas
Assets/Scripts/Cinematicas.cs     → NUEVO: corrutinas de puente y pico + control de cámara
Assets/Scripts/MenuCrafteo.cs     → NUEVO: menú desplegable (IMGUI con estilo)
Assets/Scripts/Logica/Inventario.cs → + Hierro, + Puente colgante
Assets/Shaders/CieloEstilizado.shader → NUEVO: skybox procedural
Assets/Tests/Editor/InventarioTests.cs → + receta nueva
Tools/resolver.py                 → reglas nuevas
```

## Estrategia de pruebas

- **Resolver:** los 3 niveles tienen solución, y cada islote con hierro tiene un puzzle que se puede resolver.
- **Validación de rutas** en `CrearEscena`: ninguna decoración ni acantilado bloquea una celda caminable.
- **EditMode:** recetas, incluida la del Puente colgante.
- **Build headless:** arranca sin excepciones.
- **Manual (tú):** que se vea bien, el menú desplegable, las cinemáticas y los FPS.

## Límites

- **Siempre:** resolver y validación de rutas en verde antes de entregar.
- **Preguntar antes:** importar assets externos; cambiar a uGUI o UI Toolkit; agregar niveles.
- **Nunca:** permitir jalar bloques; dejar decoraciones con colisión en celdas caminables.

## Preguntas abiertas

1. **Arte:** el proyecto `nav_mesh_rts` trae *SimpleNaturePack* (rocas, hongos, flores, arbustos, tocones y árboles low-poly). ¿Lo reutilizo para rocas y flora y hago los **pinos procedurales** (mi recomendación, para controlar el verde oscuro y la forma de conífera)? ¿O lo hago todo procedural?
2. **Material raro:** ¿te parece el Hierro, usado para el Puente colgante en los abismos largos? ¿O prefieres otro uso, por ejemplo que sea parte de la llave?
3. **Menú desplegable:** ¿se cierra solo a los 6 s o se queda abierto hasta que lo cierres?
4. **Altura:** ¿te basta con que todo lo caminable esté a la misma altura (la montaña se nota por los acantilados y el fondo)? ¿O quieres islotes a distintas alturas con rampas? Eso es bastante más trabajo y más riesgo para el NavMesh.
