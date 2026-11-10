# Plan — Nivel "Sube la montaña"

Fuente: `SPEC-montana.md` (aprobada el 2026-10-28).

## Arquitectura

```
Menu ──(Seleccion.NivelIslas: 0 = concepto, 1 = montaña)──→ escena Concepto : JuegoConcepto (una sola, parametrizada)
                                                                  │
NivelIslas (C# puro: nombre, mapa, alturas, tramos) ──→ Tablero ──┤ reglas: + daño por golpes, + usar lo que está en la mano
       ├─ Niveles.Concepto (las 5 islas actuales)                 ├─ ConstructorIslas (+ nieve/pedregal por altitud, bordes suaves)
       └─ Niveles.Montana  (faldas → ladera → cumbre)             ├─ Destructible (grietas en sprite, astillas/hojas, caída del pino)
                                                                  ├─ Iconos (fotos de los modelos 3D) ──→ Hud: barra rápida + crafteo v2
                                                                  └─ Panda (animaciones nuevas)
Tests: TableroTests (+ daño, + mano) · ConceptoTests · MontanaTests (por tramo, con metas de dificultad)
```

**Principio:** el nivel concepto y la montaña usan el mismo juego. Todo lo nuevo (barra rápida, golpes, estilo, crafteo) le llega también al concepto, que sigue siendo donde se definen las mecánicas.

## Decisiones técnicas

| Tema | Decisión | Por qué |
|---|---|---|
| Datos de nivel | Clase `NivelIslas` (nombre, mapa, alturas, tramos por altitud). `Niveles.Concepto` y `Niveles.Montana` son instancias. El compositor estampa cada isla en un lienzo con **posición (x, y) y altitud base** | Permite conectar islas en las 4 direcciones y a cualquier altura |
| Alturas altas | Se codifican como el carácter `'0' + h` (h hasta ~20; ya lo lee `Tablero`) | Sin cambiar el parser |
| Avance y R | La copia para reiniciar se toma al **entrar a una isla distinta** (antes era "isla con número mayor") | Con islas al norte o al sur, la numeración de oeste a este ya no es el orden de avance |
| Títulos | El tramo se deduce de la altitud del panda ("Faldas · Ladera · Cumbre") | Sin listas de nombres frágiles |
| Romper | `Tablero.Golpear(dir)`: +1 daño a la celda de enfrente; a los 3 se rompe (talar/picar). Requiere la herramienta en la mano. `ControlPanda`: mientras E esté presionada y haya algo golpeable enfrente, un golpe cada ~0.45 s (el panda no camina mientras golpea) | Regla en un solo lugar y con test; es "mantener E" |
| E en la mano | Hacha, Pico, Puente y Llave **deben estar elegidos** en la barra para usarse (`Tablero.DeMano` = los 4). Un consumible que se acaba deja la mano vacía | Una sola regla: E usa lo que tienes en la mano |
| Barra rápida | Casillas fijas: 1 Hacha · 2 Pico · 3 Puente · 4 Llave (5–9 libres para futuras herramientas); en gris si no las tienes | Predecible y sin estado extra; las teclas siempre significan lo mismo |
| Iconos | `Iconos`: cámara oculta + `RenderTexture` de 128 px fotografía el modelo de cada `Objeto` (los de `Bioma.Recogible` y `Cinematicas.Herramienta`) sobre fondo transparente, sin posprocesado | Sin imágenes externas y con el mismo estilo que el mundo |
| Grietas | 3 texturas de grietas dibujadas por código (caminos aleatorios), en un quad orientado a la cámara frente al objeto, con material transparente propio (`Resources/Grietas.mat`, shader `Sokoban/Sprite`) | Es el "sprite de daño" tipo Minecraft; el material en `Resources` asegura que el shader entre al build |
| Astillas y hojas | Trocitos de malla con física (como los fragmentos actuales), sin sistema de partículas | Reutiliza lo que ya funciona y no necesita otro shader |
| Pino talable / roca rompible | Modelos propios: pino bajo y gordito con tocón visible y cinta; roca cálida con veta brillante. Al romperse, el pino **cae** girando y deja un tocón que se puede pisar | Se distinguen de la decoración sin depender del marcador |
| Estilo cozy | Mallas suaves generadas: cono redondeado (pinos en capas), guijarro deformado, caja con bordes redondeados. Laderas con 8 segmentos y normales suavizadas. `ToonSuave` v2: rampa más suave, sombras tintadas en frío y patrón procedural en los suelos (`_Patron`: hierba, florecitas, piedritas por tipo de suelo). Posprocesado con un `Volume`: bloom suave, color cálido y viñeta | Cozy sin assets; todo pasa por `Bioma.Mat`, así que también los Clásicos cambian de look |
| Crafteo v2 | Tarjetas en UI Toolkit con iconos. Navegación propia con Input System (←/→ y Enter); C/I/Tab para abrir. Animación: el icono vuela a su casilla de la barra | La navegación nativa de UI Toolkit con Input System no es confiable sin EventSystem |
| Animaciones del panda | `Panda`: golpe (anticipación, impacto y retroceso, con un leve aplastamiento), empujar inclinado, saltito al recoger, celebración al craftear (salto y giro) | Todo procedural en el rig de primitivas actual |
| Dificultad | `Solver.Resolver` devuelve también el número de acciones. `MontanaTests` comprueba: rangos de acciones por tramo, al menos un callejón sin salida en la Ladera y, en la Cumbre, al menos un puente construido primero que deja el nivel sin solución | Las metas de la spec se vuelven pruebas automáticas |
| Zona del solver | Por tramo: solo celdas con altitud ≥ el mínimo del tramo | Evita que el solver vuelva a mover las cajas de tramos anteriores |

## Riesgos

| Riesgo | Mitigación |
|---|---|
| El solver tarda demasiado en la cumbre (3+ cajas y varias islas) | Recursos justos (pocos puentes); diseñar con el arnés .NET; si hace falta, poda de esquinas muertas en el solver (con test) |
| Normales suaves en las laderas sombrean raro en las esquinas rectas | Suavizar solo entre caras con ángulo menor a 60° |
| Iconos con fondo o niebla | La cámara de iconos va sin posprocesado y muy cerca del modelo; fondo con alfa 0 |
| La barra rápida obliga a elegir el Puente y la Llave (más pasos) | La indicación contextual dice qué tecla pulsar ("3: elige el Puente") |
| Cambio de look en los Clásicos | Es deseado (estilo único); se revisa con capturas |

## Puntos de verificación

1. Reglas (daño, mano, alturas altas): tests en verde.
2. Estilo cozy y destructibles: capturas del concepto antes y después, para que las apruebes.
3. Barra rápida y crafteo v2: capturas, y tú pruebas las teclas.
4. Montaña: el solver resuelve cada tramo dentro de las metas; NavMesh OK; build headless sin excepciones; capturas de los 3 tramos.
