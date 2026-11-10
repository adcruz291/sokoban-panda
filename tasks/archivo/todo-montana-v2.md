# Tareas — "Sube la montaña" v2

## A · reglas
- [x] A1. Cajas de color (`R A Y` → `r a y`) en `Tablero` (Cajas como diccionario) y en el solver
  - Verificar: tests (la caja roja activa la roja y no la azul; la normal activa `T`) y todos los tests anteriores
  - Archivos: `Logica/Tablero.cs`, `Tests/Editor/Solver.cs`, `Tests/Editor/TableroTests.cs`, `JuegoConcepto.cs`
- [x] A2. Durabilidad (3 objetos rotos por herramienta) y `Objeto.Tesoro` (`$`)
  - Verificar: tests (se rompe a la tercera; craftear la renueva; los tesoros no cambian la solución); `ConceptoTests` y `MontanaTests` en verde
  - Archivos: `Logica/Inventario.cs`, `Logica/Tablero.cs`, `Tests/Editor/*`

## B · sonido y crafteo
- [x] B1. `Sonidos` sintetizados + eventos en el juego
  - Archivos: `Sonidos.cs`, `JuegoConcepto.cs`, `Destructible.cs`
- [x] B2. El crafteo no se abre solo; la mochila brilla si hay algo nuevo crafteable; durabilidad en la barra; aviso "¡Se rompió el hacha!"
  - Archivos: `Hud.cs`, `Resources/Estilo.uss`, `JuegoConcepto.cs`

## C · detalle cozy y personajes
- [x] C1. Detalle de suelo con mallas combinadas; etapas de destrucción como modelos; caja con refuerzos; puente con postes
  - Archivos: `Bioma.cs`, `ConstructorIslas.cs`, `Destructible.cs`, `JuegoConcepto.cs`
- [x] C2. `Personaje` con 5 skins (no chibi) + mochila y bufanda; `Seleccion.Personaje` y tesoros en `PlayerPrefs`
  - Archivos: `Panda.cs`, `Seleccion.cs`, `JuegoSokoban.Construccion.cs`, `JuegoConcepto.cs`
- [x] C3. Menú: carrusel de personajes con bloqueo por tesoros y entrada "Tutorial: la Falda"
  - Verificar (C1–C3): capturas
  - Archivos: `Menu.cs`, `Resources/Estilo.uss`

## D · valle
- [x] D1. `Valle` + shader `Sokoban/Valle` + cordilleras en capas + ajuste del skybox; se quita el mar de niebla
  - Verificar: captura mirando al vacío; FPS
  - Archivos: `Valle.cs`, `Shaders/Valle.shader`, `Bioma.cs`, `Shaders/CieloEstilizado.shader`, `ConstructorIslas.cs`

## E · niveles
- [x] E1. Falda tutorial (4 islas + islote con tesoro) como piezas reutilizables; `Niveles.Tutorial`; la montaña empieza con la Falda
  - Verificar: `TutorialTests` (cada isla con solución; la 3 exige jalar; sin Puente o sin Pico no se pasa); `MontanaTests` en verde
  - Archivos: `Logica/Falda.cs`, `Logica/Montana.cs`, `Logica/Niveles.cs`, `Tests/Editor/TutorialTests.cs`
- [x] E2. Tesoros en las islas saltables (Grieta, Repisa, islote de la Falda) y contador en el HUD y el menú
  - Verificar: la trampa del Collado sigue; capturas
  - Archivos: `Logica/Montana.cs`, `Hud.cs`, `Menu.cs`

## F · cierre
- [x] F1. `PLAN-biomas.md` (5 biomas con mecánica y puzzles)
- [x] F2. Escenas, validación de NavMesh, build completo sin excepciones, spec actualizada, abrir el editor en el menú
