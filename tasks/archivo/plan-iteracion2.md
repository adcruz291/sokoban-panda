# Plan de implementación — Iteración 2

Fuente: `SPEC.md` (aprobada el 2026-10-14). Orden: empuje sostenido → laberinto amplio → crafteo → niveles.

## Componentes y dependencias

```
Inventario (C# puro, asmdef propio) ──┐
                                      ├─→ JuegoSokoban (materiales, objetos, llave, abismo) ─→ Niveles nuevos
Esquinas redondeadas (mallas) ────────┤                                                        ▲
CamaraRTS (Seguir / Vista general) ───┘                                     Tools/resolver.py ─┘ (verifica)
Empuje sostenido (JuegoSokoban) ── independiente
```

## Decisiones técnicas

| Tema | Decisión | Por qué |
|---|---|---|
| Empuje sostenido | Al terminar cada empuje, si el botón sigue presionado, la siguiente celda está libre y el bloque no quedó sobre una placa, se empuja otra vez en la misma dirección | El panda ya está detrás del bloque: no hace falta otra ruta. Son unas 10 líneas en `Update` / `Empujar` |
| Esquinas redondeadas | **Esquina cóncava** (celda de piso con muros en dos lados adyacentes): se agrega un relleno curvo (cuarto de tubo), hijo de `Piso`, para que el NavMesh recorte esa zona. **Esquina convexa** (punta de muro): un cuarto de cilindro en lugar del cubo, con piso debajo | No hacen falta símbolos nuevos en el mapa. El NavMesh ya hornea desde colliders, así que la curva se respeta sola |
| Mallas curvas | Se generan por código: un prisma de cuarto de círculo, 8 segmentos (aspecto low-poly), con `MeshCollider` | Unity no trae un cuarto de cilindro entre sus primitivas, y el arte sigue siendo low-poly |
| Abismo `~`, muro agrietado `%`, cerradura `L` | Mismo patrón que la puerta actual: una celda con piso y un `NavMeshObstacle` con Carve que se desactiva al usar el objeto | Reutiliza código que ya funciona y no obliga a re-hornear el NavMesh |
| Bloque en abismo | `LibreParaBloque` acepta `~`. Si el destino es abismo, el bloque cae (animación), se destruye y aparece la alerta | Es la regla pedida. Como ningún nivel tiene bloques de sobra, la alerta siempre es cierta |
| Inventario | Clase C# pura en `Assets/Scripts/Logica/` con su propio asmdef (`Sokoban.Logica`) | Assembly-CSharp referencia los asmdef automáticamente, y así los tests EditMode pueden probarla |
| Cámara | `CamaraRTS.cs`: modo Seguir (interpolación suave hacia el panda) y modo Vista general (encuadre actual). Tecla V alterna, la rueda hace zoom | Sale del código de encuadre que ya existe en `Cargar` |
| UI | IMGUI (`OnGUI`): inventario arriba a la derecha, panel de crafteo con C, alertas al centro | Sin dependencias nuevas, igual que ahora |
| Resolver | `Tools/resolver.py`: búsqueda en anchura (BFS) cuyo estado incluye empujes, materiales recogidos, objetos, obstáculos abiertos y la llave | Garantiza que cada nivel tiene solución antes de entregarlo |

## Riesgos y mitigación

| Riesgo | Mitigación |
|---|---|
| Los rellenos curvos estrechan un pasillo de 1 celda y lo bloquean | Solo se redondean las esquinas de pasillos de 2 o más celdas de ancho. Además, un chequeo de rutas en el editor (`NavMesh.CalculatePath`) va de P a cada material, la llave y la salida |
| El empuje sostenido "se pasa" de la placa | Se detiene al llegar a una placa (criterio de la spec) |
| Mapas grandes con 2–3 bloques hacen lento el resolver | Los bloques quedan dentro de salas de acertijo pequeñas, y el resolver agrupa las posiciones del panda por región |
| Al usar un objeto el panda llega a una celda que no es vecina del obstáculo | Igual que con el empuje: va a la celda vecina transitable más cercana y lo usa al llegar (distancia menor a 0.1) |

## Puntos de verificación

1. Tras el empuje sostenido: compila, y el nivel 1 actual se prueba manualmente (clic sostenido hasta la placa).
2. Tras las curvas y la cámara: compila, y el chequeo de rutas pasa con los 3 niveles actuales.
3. Tras el crafteo: los tests EditMode de Inventario pasan.
4. Al final: el resolver da OK en los 3 niveles nuevos, el chequeo de rutas pasa, el build headless no muestra excepciones y tú haces la prueba manual.
