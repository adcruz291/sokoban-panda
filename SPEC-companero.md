# Spec: Compañero (dirigir al otro personaje) — 2026-10-29

Fuente: tu pedido del 2026-10-29. Va **antes** de `PLAN-biomas.md`.

## Objetivo

Aprovechar el RTS con una mecánica de órdenes al estilo *Brothers in Arms* o *Republic Commando*. Un segundo personaje te acompaña en los niveles de islas:

- Le das una orden apuntando a algo y él la cumple.
- Mientras no lo diriges, te sigue con naturalidad.

## Mapa de capacidades

| Módulo | Responsabilidad |
|---|---|
| `seguir` | El compañero camina detrás de ti (NavMesh) y se detiene cerca. Si te alejas mucho, corre. Si se queda atrás sin camino (por ejemplo, cuando te subes a una caja), te alcanza con un saltito |
| `ordenes` | Mantienes **clic derecho** (o **Q**) y apuntas: un anillo marca la celda y la indicación dice qué hará. Al soltar, da la orden. **F**: "sígueme" |
| `acciones` | **Recoger** un material. **Empujar** una caja desde la cara que apuntas. **Talar o romper**: si falta la herramienta y alcanza el material, **la craftea** él primero. **Ayudar a subir** a una cornisa. **Ir aquí**: espera ahí hasta nueva orden |
| `aupar` | Cornisa `v`: una celda 1 o 2 más alta que solo se sube con ayuda. El compañero se agacha, tú subes en su espalda y desde arriba lo jalas. Regla en `Tablero` con test; el solver la usa |
| `contenido` | La isla zen enseña a subir con ayuda. En el tutorial, la bandera está sobre una cornisa; en la montaña, la salida hacia la Ladera es una cornisa en lugar de la rampa |

## Decisiones (supuestos; corrígeme o sigo con ellos)

1. **El compañero es otro animalito del mismo estilo:**
   - Si juegas con el Panda, te acompaña el Zorro.
   - Con cualquier otra skin, te acompaña el Panda.
   - Está en el nivel concepto, el tutorial y la montaña. Los Clásicos ya son RTS de clics y no lo llevan.
2. **Inventario compartido.** Lo que recoge o craftea va a tu mochila, y la durabilidad de las herramientas es la misma para los dos.
3. **Una orden, una acción.** Por ejemplo, un solo empuje; para seguir empujando, le das otra orden. Después de cumplirla, vuelve a seguirte; "ir aquí" lo deja esperando.
4. **Por ahora, las órdenes no abren puzzles nuevos, salvo las cornisas.** Recoger, empujar y romper son cosas que también puedes hacer tú; con él ganas tiempo y estrategia, pero los niveles ya verificados no cambian.
5. **Fase 2 (fuera de esta spec): puzzles de dos.**
   - Placas que necesitan a alguien encima: él sostiene la puerta mientras tú pasas.
   - Requiere que el solver lleve la posición del compañero. La propongo cuando esto esté probado.

## Criterios de éxito

- **Tests:**
  - `Aupar`: sube a una cornisa 1–2 más alta y no a una pared normal.
  - El tutorial y la montaña siguen con solución, ahora usando las cornisas.
  - Empujar, recoger y golpear "desde otra celda" respetan las mismas reglas que el panda.
- **Juego:**
  - El compañero te sigue por puentes (también los que construyes) y no atraviesa cajas, rocas ni puertas cerradas.
  - Las órdenes muestran qué hará antes de soltarlas.
  - Si no puede llegar, lo dice.
- **Build sin excepciones y capturas.**

## Archivos

- `Logica/Tablero.cs`: cornisa `v`, `Aupar`, y empujar, recoger y usar desde otra celda.
- `Tests/Editor/TableroTests.cs`.
- `Logica/Falda.cs`: isla zen con cornisa.
- `Companero.cs` (nuevo): seguir y caminar a un punto.
- `JuegoConcepto.Companero.cs` (nuevo): órdenes, acciones y la animación de aupar.
- `Panda.cs`: agacharse.
- `ConstructorIslas.cs`: enredaderas en las cornisas.
- `JuegoConcepto.cs`: obstáculos de NavMesh y enlaces en los puentes.
- `Hud.cs`: ayuda.
- `Sonidos.cs`: silbido de orden.
