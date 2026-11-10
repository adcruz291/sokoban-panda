# Tareas — Iteración 2

## Fase A · empuje-sostenido
- [x] A1. Mantener clic = empuje en cadena
  - Aceptación: el clic corto empuja 1 celda. Mantener el clic sigue empujando hasta soltar, hasta que el bloque choque o hasta que caiga sobre una placa
  - Verificar: compila (batch); prueba manual en el nivel 1
  - Archivos: `JuegoSokoban.cs`

## Fase B · laberinto-amplio
- [x] B1. Mallas de cuarto de círculo y detección de esquinas cóncavas y convexas
  - Aceptación: las esquinas de los pasillos de 2 o más celdas se ven redondeadas y el NavMesh las rodea
  - Verificar: compila; chequeo de rutas (B3)
  - Archivos: `JuegoSokoban.cs` (o `Esquinas.cs` si pasa de unas 60 líneas)
- [x] B2. Cámara dinámica: tecla V alterna Seguir ↔ Vista general, rueda = zoom con límites
  - Aceptación: alternar no da saltos bruscos (interpola). El zoom respeta sus límites
  - Verificar: prueba manual
  - Archivos: `CamaraRTS.cs` (nuevo), `JuegoSokoban.cs` (quitar el encuadre fijo), `CrearEscena.cs`
- [x] B3. Chequeo de rutas en el editor: `NavMesh.CalculatePath` desde P hacia los puntos clave de cada nivel, con obstáculos abiertos
  - Aceptación: falla con un mensaje claro si algún punto queda inalcanzable
  - Verificar: corre dentro de `CrearEscena.Crear` en modo batch
  - Archivos: `CrearEscena.cs`

## Fase C · crafteo
- [x] C1. `Inventario` (materiales, recetas Puente y Pico, llave) con asmdef y tests EditMode
  - Aceptación: recoger suma 1; no se puede craftear si falta algo; craftear descuenta los materiales; usar un objeto lo gasta
  - Verificar: `-runTests -testPlatform EditMode`, todo en verde
  - Archivos: `Logica/Inventario.cs`, `Logica/Sokoban.Logica.asmdef`, `Tests/Editor/InventarioTests.cs`, `Tests/Editor/Sokoban.Tests.asmdef`
- [x] C2. Elementos del mapa `w s c ~ % K L`: recoger materiales y la llave al pasar; usar objetos haciendo clic en el obstáculo
  - Aceptación: el panda camina junto al obstáculo y lo usa si tiene el objeto; si no, aparece el aviso "Necesitas …". La llave flota y gira
  - Verificar: compila; build headless sin excepciones
  - Archivos: `JuegoSokoban.cs`, `Niveles.cs`
- [x] C3. Bloque empujado a un abismo: cae y aparece la alerta "Es necesario reiniciar el nivel (R)"
  - Aceptación: el bloque cae y desaparece; el abismo sigue abierto; la alerta se queda en pantalla hasta pulsar R
  - Verificar: prueba manual
  - Archivos: `JuegoSokoban.cs`
- [x] C4. UI IMGUI: inventario arriba a la derecha, panel de crafteo con la tecla C y alertas
  - Aceptación: los botones de receta se desactivan si faltan materiales; los textos de ayuda se actualizan
  - Verificar: prueba manual
  - Archivos: `JuegoSokoban.cs`

## Fase D · niveles
- [x] D1. Pasar el resolver al repo (`Tools/resolver.py`) y extenderlo a materiales, objetos, abismo, llave y cerradura
  - Aceptación: confirma el número de empujes de los niveles actuales; detecta un nivel sin solución de prueba
  - Verificar: `python3 Tools/resolver.py`
  - Archivos: `Tools/resolver.py`
- [x] D2. Rediseñar los 3 niveles (amplios, con curvas, crafteo, llave y sin bloques de sobra)
  - Aceptación: el resolver da OK, el chequeo de rutas da OK y la validación de `CrearEscena` pasa
  - Verificar: resolver + `CrearEscena.Crear` en batch + build headless
  - Archivos: `Niveles.cs`

## Cierre
- [x] E1. Actualizar `SPEC.md` si algo cambió y entregar el resumen y la checklist de pruebas manuales

## Estado (2026-10-14)
- Automático OK: resolver (8 / 10 / 17 acciones), chequeo de rutas del NavMesh en los 3 niveles, tests EditMode 4/4, build Linux headless sin excepciones.
- Pendiente (manual, en el editor): empuje sostenido, cámara V / zoom, panel de crafteo, uso de puente / pico / llave, caída del bloque al abismo.
