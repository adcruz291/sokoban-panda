# Plan — Nivel concepto

Fuente: `SPEC-concepto.md` (aprobada el 2026-10-21).

## Arquitectura

```
Menu.unity ──(Seleccion.Escena / Seleccion.NivelClasico)──┬─→ Concepto.unity : JuegoConcepto (WASD)
  Menu.cs + Menu.uxml/uss (UI Toolkit)                     └─→ Sokoban.unity  : JuegoSokoban (RTS, clásicos; sin cambios salvo Esc y nivel inicial)

JuegoConcepto ── usa ──→ Tablero (reglas, C# puro) ←── usan ── TableroTests + Solver (EditMode)
     │                       └─ Inventario (recetas de herramientas)
     ├─ ControlPanda (CharacterController, WASD, Shift, E, I/Tab, R)
     ├─ ConstructorIslas (terreno con alturas, rampas, cañones, suelos, decoración: Bioma + Esquinas)
     ├─ Cinematicas (puente / pico; extraídas de JuegoSokoban para que las usen los dos juegos)
     ├─ CamaraRTS (seguimiento + Enfocar; solo cambia el ángulo)
     └─ Hud.uxml/uss (UI Toolkit: inventario, crafteo desplegable, avisos)
```

**Principio:** la vista es una función del estado del `Tablero`. Reiniciar la isla con R consiste en restaurar una copia del `Tablero` guardada al entrar a la isla y volver a dibujar lo dinámico (cajas, barreras, recogibles).

## Decisiones técnicas

| Tema | Decisión | Por qué |
|---|---|---|
| Reglas | `Tablero` en `Sokoban.Logica` (sin UnityEngine; coordenadas `(int x, int y)`) | Una sola fuente de verdad, que se puede probar y que usa el solver |
| Mapa del nivel concepto | **Una sola** cuadrícula de texto con todas las islas, más una cuadrícula paralela de alturas. Las islas son las regiones que separan los cañones `~` | Menos formato que cajas por isla; el editor de texto sigue sirviendo |
| Unidad de altura | 1 m por nivel; las cajas miden 1 m | La caja sobre suelo de altura h queda al ras de una cornisa h+1, y eso hace de escalón |
| Subir a una caja | Salto corto animado (se apaga el `CharacterController`, se hace un arco de 0.25 s y se vuelve a encender). `Tablero.PuedeSubir` lo autoriza | El `CharacterController` no sube 1 m solo; así el salto es una regla explícita |
| Bajar de un borde | La gravedad del `CharacterController` | Gratis |
| Empujar / jalar | `ControlPanda` detecta la caja en la celda de enfrente y le pregunta a `Tablero`. La caja se anima de celda a celda; al jalar, el panda retrocede con ella | Las reglas se quedan en `Tablero` |
| Caja por un borde | Se desliza y cae al suelo de abajo. En `~` o en el vacío cae y desaparece | Regla de la spec |
| Herramientas | Hacha: celda `t` → madera. Pico: `o` y `%` → piedra. Puente: hilera de `~` (se reutiliza la cinemática) | El crafteo de herramientas da sentido a la recolección |
| Rampas `/` | Malla inclinada entre la altura h y h+1, orientada hacia el vecino más alto | La misma regla en el NavMesh y en el `CharacterController` |
| Bordes estilo AC | Columnas de terreno con la punta redondeada donde el vecino es más bajo (`Esquinas`), y laderas bajo cada isla | Reutiliza lo que ya funciona |
| Cueva `C` | Suelo oscuro, paredes de roca, estalagmitas y 2–3 farolillos (luz puntual); **sin techo**, para que la cámara cenital vea | Lectura clara, como en el Zelda de Game Boy |
| Shader toon | `ToonSuave.shader` en URP: luz principal + sombras + rampa de 2–3 tonos + ambiente; se aplica también al pack de flora | El look AC sin depender de paquetes |
| Interfaz | UI Toolkit: `PanelSettings` compartido; `Menu.uxml` y `Hud.uxml` con USS redondeado de paleta pastel | Decisión 3 de la spec |
| Selección de nivel | Clase estática `Seleccion` (escena y nivel clásico). `JuegoSokoban.Start` lee el nivel clásico | Sin singletons ni guardado en disco |
| Validación | `CrearEscena` genera las 3 escenas, valida mapas y rutas de NavMesh del concepto, y pone Menu en el índice 0 de Build Settings | Ya existe; se amplía |

## Riesgos

| Riesgo | Mitigación |
|---|---|
| La física del `CharacterController` permite algo que `Tablero` no (o al revés) | Geometría estricta: cornisas verticales de 1 m, `stepOffset` 0.3 y rampas a ~45° con `slopeLimit` 50. Prueba manual en cada isla |
| Un shader toon propio rompe las sombras o el pack | Se prueba primero en una escena de muestra (tarea E1). Si algo falla, se vuelve a URP/Lit con la paleta pastel |
| El solver BFS es lento con cajas y alturas | Se resuelve **por isla** (cada isla es independiente) y la región del panda se normaliza |
| Romper los Clásicos al extraer las cinemáticas | Los Clásicos se validan con `CrearEscena` y `resolver.py` como hasta ahora |

## Puntos de verificación

1. Tras `reglas-tablero`: los tests de reglas están en verde.
2. Tras `control-wasd` + `mundo-islas`: hay una isla de prueba jugable y compila. Tú pruebas el manejo.
3. Tras `estilo-ac`: captura del look para que la apruebes.
4. Tras `nivel-concepto`: el solver resuelve las 5 islas y la validación de rutas pasa.
5. Tras `menu-inicio`: la build abre el menú y lleva al concepto y a los clásicos sin excepciones.
