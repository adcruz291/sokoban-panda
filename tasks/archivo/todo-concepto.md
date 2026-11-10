# Tareas — Nivel concepto

## A · reglas-tablero
- [x] A1. `Tablero`: celdas, alturas, cajas, posición del panda; consultas `Caminable`, `PuedeEmpujar`, `PuedeJalar`, `PuedeSubir` y las acciones correspondientes
  - Aceptación: un test por regla (empujar, bloqueado por muro o caja, caer de un borde, caer al cañón, jalar, no jalar hacia una pared, subir a una caja, no subir a una cornisa sin caja)
  - Verificar: `-runTests -testPlatform EditMode`
  - Archivos: `Logica/Tablero.cs`, `Tests/Editor/TableroTests.cs`
- [x] A2. Herramientas en el `Tablero` e `Inventario`: recetas Hacha y Pico; acciones talar, picar, puente y cerradura; recoger
  - Aceptación: tests de talar → madera, picar → piedra, puente sobre la hilera de `~`, cerradura con llave
  - Verificar: tests EditMode
  - Archivos: `Logica/Tablero.cs`, `Logica/Inventario.cs`, `Tests/Editor/TableroTests.cs`, `Tests/Editor/InventarioTests.cs`
- [x] A3. Solver BFS por isla (en los tests) usando `Tablero`
  - Aceptación: resuelve una isla de prueba; da "sin solución" en una isla imposible
  - Verificar: tests EditMode
  - Archivos: `Tests/Editor/Solver.cs`, `Tests/Editor/SolverTests.cs`

## B · mundo-islas
- [x] B1. `ConstructorIslas`: terreno por alturas con bordes redondeados, rampas, laderas, cañones, suelos (`= " * C . ,`), pinos (`^`, `t`), rocas (`o`), cajas, placas, puertas, recolectables flotantes y NavMesh
  - Aceptación: una isla de prueba se genera sin huecos; la validación de rutas pasa
  - Verificar: `CrearEscena.Crear` en batch
  - Archivos: `ConstructorIslas.cs`, `Bioma.cs`, `Editor/CrearEscena.cs`
- [x] B2. Extraer las cinemáticas (puente y pico) a una clase estática usada por los dos juegos
  - Aceptación: los Clásicos siguen compilando y validando
  - Verificar: batch + `python3 Tools/resolver.py`
  - Archivos: `Cinematicas.cs`, `JuegoSokoban.Cinematicas.cs`

## C · control-wasd
- [x] C1. `ControlPanda`: WASD/flechas con `CharacterController`; empujar al caminar contra una caja durante 0.2 s; Shift + retroceder para jalar; salto corto a una caja; gravedad en los bordes
  - Aceptación: compila; tú puedes mover, empujar, jalar, subir a una caja y bajar de un borde en la isla de prueba
  - Verificar: manual + build headless
  - Archivos: `ControlPanda.cs`, `Panda.cs`
- [x] C2. `JuegoConcepto`: orquesta `Tablero` + vista + cámara; E para usar la herramienta, R para reiniciar la isla (copia del `Tablero` al entrar), Esc para volver al menú
  - Aceptación: R deja la isla como estaba al entrar; E tala, pica, construye y abre
  - Verificar: manual
  - Archivos: `JuegoConcepto.cs`, `CamaraRTS.cs`

## D · estilo-ac
- [x] D1. `ToonSuave.shader` (rampa de 2–3 tonos, sombras, ambiente) aplicado al terreno, a los objetos y al pack de flora; paleta pastel en `Bioma`; skybox con nubes redondas
  - Aceptación: captura aprobada por ti; 60 FPS o más en 1080p
  - Verificar: manual
  - Archivos: `Shaders/ToonSuave.shader`, `Bioma.cs`, `Shaders/CieloEstilizado.shader`
- [x] D2. Formas AC: pinos gorditos, cajas biseladas, rocas redondeadas, farolillos de cueva; cámara a ~45°
  - Aceptación: captura aprobada por ti
  - Verificar: manual
  - Archivos: `Bioma.cs`, `ConstructorIslas.cs`, `CamaraRTS.cs`

## E · nivel-concepto
- [x] E1. Diseñar las 5 islas (mapa + alturas) en `Niveles.Concepto`, con su puzzle cada una
  - Aceptación: el solver resuelve las 5 islas; en cada isla hace falta la mecánica que enseña; la validación de rutas pasa
  - Verificar: tests EditMode + `CrearEscena.Crear`
  - Archivos: `Logica/Niveles.cs`, `Tests/Editor/ConceptoTests.cs`

## F · interfaz (UI Toolkit)
- [x] F1. HUD: inventario, crafteo desplegable (se abre al recoger; I/Tab) y avisos
  - Aceptación: el crafteo de Hacha, Pico y Puente funciona desde el HUD
  - Verificar: manual
  - Archivos: `UI/Hud.uxml`, `UI/Estilo.uss`, `JuegoConcepto.cs`
- [x] F2. Menú de inicio: título, fondo animado, botones Nivel concepto, Clásicos 1–3 y Salir; Esc en el juego vuelve al menú
  - Aceptación: la build abre el menú y lleva a los 4 niveles
  - Verificar: build headless + manual
  - Archivos: `UI/Menu.uxml`, `Menu.cs`, `Seleccion.cs`, `JuegoSokoban.cs`, `Editor/CrearEscena.cs`

## Cierre
- [x] G1. Actualizar `SPEC-concepto.md`, la checklist de pruebas manuales y la lista de `shortcut:`

## Estado (2026-10-22)
- Automático OK: 16 tests EditMode (reglas del Tablero, inventario, las 5 islas resueltas en cadena, la isla 3 exige jalar),
  NavMesh en todas las celdas caminables del concepto, rutas de los clásicos, `resolver.py` de los clásicos, build Linux
  (Menu → Concepto → Sokoban) sin excepciones, capturas del menú y de las 5 islas revisadas.
- Pendiente (manual, en el editor): sensación de WASD, empujar/jalar/subir, E con hacha/pico/puente/llave, R por isla,
  crafteo desplegable con el mouse, FPS en 1080p, y aprobar el look.

## Atajos conocidos (`shortcut:`)
- `ConstructorIslas.Terreno`: sin NavMeshObstacle en pinos talables, rocas y puertas; agregarlos con los compañeros RTS.

## Ajuste tras prueba manual (2026-10-22)
- [x] H1. Equipar herramientas (regla en Tablero + carrusel con Q + herramienta en la mano) y marcadores de destructibles + indicación contextual
  - Verificar: 16 tests EditMode en verde; captura en la isla 2 frente al pino talable, sin y con hacha (marcador blanco → verde, "E: talar el pino")
