# Tareas — Nivel "Sube la montaña"

## A · reglas
- [x] A1. `Tablero.Golpear` (3 de daño rompe; requiere la herramienta en la mano); `DeMano` = Hacha, Pico, Puente y Llave; Usar exige lo que está en la mano; el consumible agotado vacía la mano
  - Verificar: tests EditMode (daño acumulado, golpe sin herramienta, sin elegir, consumible agotado)
  - Archivos: `Logica/Tablero.cs`, `Tests/Editor/TableroTests.cs`, `Tests/Editor/Solver.cs`
- [x] A2. `NivelIslas` + compositor con posición y altitud base; `Niveles.Concepto` migrado; `Solver` devuelve acciones
  - Verificar: `ConceptoTests` sigue en verde con el nuevo formato
  - Archivos: `Logica/NivelIslas.cs`, `Logica/Niveles.cs`, `Tests/Editor/*`

## B · juego parametrizado
- [x] B1. `JuegoConcepto` carga `Seleccion.NivelIslas`; copia para R al cambiar de isla; título por tramo; niebla/fondo por altitud; menú con "Sube la montaña"
  - Verificar: build headless del concepto sin excepciones
  - Archivos: `JuegoConcepto.cs`, `Seleccion.cs`, `Menu.cs`, `ConstructorIslas.cs`

## C · estilo-cozy
- [x] C1. `ToonSuave` v2 (rampa suave, sombras tintadas, `_Patron` en suelos) + `Volume` de posprocesado en las escenas
  - Archivos: `Shaders/ToonSuave.shader`, `Bioma.cs`, `Editor/CrearEscena.cs`
- [x] C2. Mallas suaves: pinos en capas redondeadas, guijarros, cajas redondeadas; laderas de 8 segmentos con normales suavizadas; nieve y pinos nevados en la cumbre
  - Verificar (C1+C2): capturas antes/después aprobadas; FPS
  - Archivos: `Bioma.cs`, `Esquinas.cs`, `ConstructorIslas.cs`, `JuegoConcepto.cs`

## D · destructibles y animaciones
- [x] D1. Modelos propios de pino talable y roca rompible; `Destructible` (grietas en 3 etapas con `Sokoban/Sprite`, astillas/hojas, temblor, caída del pino → tocón)
  - Archivos: `Destructible.cs`, `Shaders/Sprite.shader`, `JuegoConcepto.cs`, `Editor/CrearEscena.cs`
- [x] D2. Mantener E = golpes en ciclo; animaciones del panda (golpe, empujar, saltito al recoger, celebración al craftear)
  - Verificar (D1+D2): capturas por etapa de daño; tú pruebas la sensación
  - Archivos: `ControlPanda.cs`, `Panda.cs`, `JuegoConcepto.cs`, `Cinematicas.cs`

## E · iconos, barra rápida y crafteo
- [x] E1. `Iconos` (foto de cada objeto)
  - Archivos: `Iconos.cs`
- [x] E2. Barra rápida de 9 casillas (1–9, clic) que reemplaza al carrusel y a Q; indicación con la tecla que hay que pulsar
  - Archivos: `Hud.cs`, `Resources/Estilo.uss`, `ControlPanda.cs`, `JuegoConcepto.cs`
- [x] E3. Crafteo v2: tarjetas, ingredientes tienes/necesitas, ←/→ + Enter, el icono vuela a la barra
  - Verificar (E1–E3): capturas; tú pruebas teclado y mouse
  - Archivos: `Hud.cs`, `Resources/Estilo.uss`

## F · nivel-montana
- [x] F1. Faldas (3 islas, altitud 0–4) — solver: 8–15 acciones por isla
- [x] F2. Ladera (4 islas + rama opcional, 5–10) — solver: 20–35 por isla y al menos un callejón sin salida
- [x] F3. Cumbre (laberinto de 4–5 islas, 11–18) — solver: al menos 50 en total; algún puente construido en mal orden deja el nivel sin solución
  - Verificar (F1–F3): `MontanaTests` + validación de NavMesh + capturas por tramo
  - Archivos: `Logica/Niveles.cs` (o `Logica/Montana.cs`), `Tests/Editor/MontanaTests.cs`

## Cierre
- [x] G1. Build completo sin excepciones; spec actualizada; checklist manual; lista de `shortcut:`

## Estado (2026-10-28)
- Hecho y verificado: reglas (golpes, mano), formato de islas con altitud, estilo cozy (capturas revisadas), destructibles con grietas,
  iconos, barra rápida, crafteo v2, nivel montaña resuelto por el solver (ver tabla en SPEC-montana.md).
- Pendiente manual: sensación de mantener E, barra con 1–9, crafteo con teclado y mouse, recorrido completo de la montaña, FPS.
