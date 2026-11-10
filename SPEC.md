# Spec: Sokoban Panda — Iteración 2 (aprobada 2026-10-14)

## Mapa de capacidades

| Módulo | Responsabilidad | Depende de |
|---|---|---|
| `empuje-sostenido` | Mantener el clic sobre un bloque = empujar en cadena | — |
| `laberinto-amplio` | Pasillos anchos, salas, curvas y rectas; más espacio para el control RTS | — |
| `crafteo` | Recolectar materiales, craftear objetos y usarlos para superar obstáculos | `laberinto-amplio` (los niveles nuevos los combinan) |

Orden de construcción: `empuje-sostenido` → `laberinto-amplio` → `crafteo` → rediseño de los 3 niveles.

## Supuestos (corrígeme ahora o sigo con ellos)

1. La lógica Sokoban **sigue en cuadrícula** (lo pide el GDD, sección 5). Lo "amplio y curvo" es diseño de nivel y apariencia, no movimiento libre de los bloques.
2. Los niveles se siguen escribiendo como texto en `Niveles.cs` (sin editor de niveles ni ProBuilder).
3. El inventario **se reinicia en cada nivel** y con la tecla R (así no te quedas sin salida entre niveles).
4. Los objetos crafteados **se gastan al usarse**.
5. La interfaz sigue siendo IMGUI (`OnGUI`), sin Canvas, y los objetos siguen hechos con primitivas.
6. Se quedan 3 niveles, rediseñados; no agrego niveles nuevos.

## 1. `empuje-sostenido`

**Objetivo:** que empujar varias celdas no requiera un clic por celda.

- **Clic corto** sobre un bloque: empuja 1 celda (igual que ahora).
- **Mantener el clic** (izquierdo o derecho) sobre un bloque: el panda va detrás del bloque y lo empuja una celda tras otra **mientras el botón siga presionado**, en la misma dirección.
- Se detiene al **soltar**, cuando el bloque choca (muro, otro bloque, puerta, salida) o cuando el bloque cae sobre una placa (para no pasarse de ella).
- Mover el cursor durante el empuje no cambia la dirección.

**Criterios de éxito**
- En el nivel 1, mantener el clic sobre el bloque lo lleva hasta la placa sin soltar y se detiene ahí.
- Al soltar a mitad del camino, termina el empuje en curso y no empieza otro.

## 2. `laberinto-amplio`

**Objetivo:** dar espacio al control RTS: rutas alternativas, salas abiertas y caminos con curvas, no solo pasillos de 1 celda.

- **Mapas más grandes** (unos 20×15 a 30×20 celdas), con pasillos de 2–3 celdas de ancho, salas abiertas y pasillos de 1 celda solo donde haya un acertijo de bloques.
- **Curvas:** las esquinas de muro se generan **redondeadas** (piezas de cuarto de cilindro) detectando su forma en la cuadrícula. Así un pasillo que dobla se ve y se recorre como una curva. Esto no requiere símbolos nuevos en el mapa.
- **Cámara dinámica con toggle (tecla V):** modo *Seguir* (seguimiento suave del panda) ↔ modo *Vista general* (encuadra todo el nivel). Rueda del mouse = zoom con límites en ambos modos.
- Los acertijos de bloques quedan en **"salas de acertijo"** dentro del laberinto, para que lo amplio no rompa el Sokoban.

**Criterios de éxito**
- El NavMesh traza rutas suaves por las curvas, sin que el panda se atore en las esquinas.
- Cada nivel tiene al menos 2 rutas distintas hacia algún punto clave.
- La cámara sigue al panda sin saltos y el zoom tiene límites.

## 3. `crafteo`

**Objetivo:** explorar el laberinto tiene recompensa: los materiales que juntas desbloquean caminos.

**Materiales** (se recogen al pasar sobre ellos, con un clic RTS normal):

| Símbolo | Material |
|---|---|
| `w` | Madera |
| `s` | Piedra |
| `c` | Cuerda |

**Recetas y obstáculos:**

| Objeto | Receta | Obstáculo que supera | Símbolo del obstáculo |
|---|---|---|---|
| Puente | 2 madera + 1 cuerda | Abismo: una celda que no se puede cruzar | `~` |
| Pico | 1 madera + 2 piedra | Muro agrietado: se puede romper | `%` |

- **Craftear:** tecla **C** abre un panel con las recetas. El botón de cada receta está activo solo si tienes los materiales.
- **Usar:** haces clic en un abismo o muro agrietado. Si tienes el objeto, el panda camina a una celda junto a él y lo usa automáticamente (estilo RTS). Si no lo tienes, aparece un aviso.
- **Interfaz:** inventario siempre visible arriba a la derecha (materiales y objetos).
- **Detalle técnico:** el abismo y el muro agrietado funcionan como la puerta actual (un `NavMeshObstacle` con Carve que se desactiva al usarlos), así que no hace falta volver a construir el NavMesh.

**Criterios de éxito**
- Recoger un material suma 1 al inventario y lo quita del mapa.
- No se puede craftear sin los materiales completos.
- Usar un objeto lo gasta y deja la celda transitable de inmediato.
- Cada nivel tiene solución y no se puede quedar sin salida por haber crafteado en el orden equivocado (o la tecla R lo resuelve).

**Abismo + bloque:** empujar un bloque hacia un abismo es válido: el bloque **cae** (animación) y desaparece, el abismo sigue abierto y sale la alerta **"Es necesario reiniciar el nivel (R)"**. Por eso ningún nivel tiene bloques de sobra: perder uno siempre obliga a reiniciar.

**Llave flotante (objetivo final de cada nivel):**

| Símbolo | Elemento |
|---|---|
| `K` | Llave: flota girando dentro de una zona cerrada por la puerta de placas `D` |
| `L` | Cerradura frente a la salida `E`; se abre al hacer clic con la llave en el inventario |

Flujo del nivel: explorar → recoger → craftear → resolver placas → `D` se abre → recoger la llave `K` → abrir `L` → salida `E`. La llave **no se craftea**: es el premio por hacer todo lo demás.

## Rediseño de niveles

1. **Introducción:** una sala abierta, un bloque (para aprender el empuje sostenido) y luego un abismo. Hay madera y cuerda a la vista para enseñar el crafteo del puente.
2. **Laberinto Básico:** pasillos curvos con callejones sin salida que esconden materiales. Requiere un pico para un atajo y un puente para la salida, además de un acertijo con 1 bloque.
3. **Acertijos Complejos:** 2 salas de acertijo (con bloques que se atoran en esquinas y un abismo junto a una ruta de empuje), sobra un material para despistar y se usan ambos objetos.

Los 3 niveles terminan con la llave flotante → cerradura → salida.

## Comandos

```
Compilar y generar escena: Unity -batchmode -quit -projectPath sokoban -executeMethod CrearEscena.Crear -logFile -
Tests EditMode:            Unity -batchmode -projectPath sokoban -runTests -testPlatform EditMode -testResults resultados.xml
Build de prueba:           Unity -batchmode -quit -projectPath sokoban -buildLinux64Player <ruta>/Sokoban.x86_64
Verificar niveles:         python3 Tools/resolver.py
```

## Estructura

```
Assets/Scripts/JuegoSokoban.cs   → construcción del nivel, input RTS, empuje (+ empuje sostenido, curvas)
Assets/Scripts/Inventario.cs     → NUEVO: materiales, recetas y crafteo (C# puro, sin MonoBehaviour, para poder probarlo)
Assets/Scripts/CamaraSeguimiento.cs → NUEVO: seguimiento suave + zoom
Assets/Scripts/Niveles.cs        → mapas con los símbolos nuevos (w s c ~ %)
Assets/Scripts/Panda.cs          → sin cambios (o una animación de "usar objeto")
Assets/Tests/Editor/             → NUEVO: tests EditMode de Inventario
Tools/resolver.py                → NUEVO: el resolver de niveles (hoy está fuera del repo), extendido a materiales/objetos
```

## Estilo de código

Se mantiene el estilo actual: nombres en español, primitivas para el arte y un MonoBehaviour principal.

```csharp
public bool PuedeCraftear(Receta r) => r.Costo.All(c => cantidad[c.Key] >= c.Value);
```

## Estrategia de pruebas

- **EditMode (Unity Test Framework, ya instalado):** `Inventario`: recoger, craftear con y sin materiales, gastar un objeto.
- **Resolver Python:** cada nivel tiene solución, contando empujes, materiales y objetos.
- **Build headless:** el juego arranca y carga los 3 niveles sin excepciones.
- **Manual (tú en el editor):** empuje sostenido, curvas, cámara y uso de objetos. No puedo hacer clics por ti.

## Límites

- **Siempre:** verificar los niveles con el resolver; compilar sin warnings nuevos.
- **Preguntar antes:** agregar paquetes (ProBuilder, Cinemachine, TextMeshPro); cambiar el estilo artístico; agregar niveles.
- **Nunca:** romper la lógica en cuadrícula del Sokoban ni permitir jalar bloques.

## Decisiones (respuestas del 2026-10-14)

1. Curvas: esquinas redondeadas sobre la cuadrícula.
2. Tercer objeto: llave flotante, accesible solo al final (no se craftea).
3. Cámara: dinámica con toggle (tecla V) Seguir ↔ Vista general.
4. Bloque en abismo: cae, no rellena; alerta "Es necesario reiniciar el nivel".
