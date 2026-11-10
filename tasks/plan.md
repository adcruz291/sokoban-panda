# Plan: compañero

Fuente: `SPEC-companero.md`. Después sigue `PLAN-biomas.md`.

| Tema | Decisión | Por qué |
|---|---|---|
| Reglas | El `Tablero` no guarda dónde está el compañero. Se agregan `Empujar(desde, d)`, `Recoger(celda)` y `Usar(celda, nivel, enMano)`: son las mismas reglas aplicadas desde otra celda. La cornisa `v` es un paso más en `Pasos`, y `Aupar` es la versión del juego | El solver no crece: el compañero siempre va contigo y las cornisas entran solas a la región |
| Movimiento | `NavMeshAgent` (ya lo usa el modo RTS de `Panda.Crear`). Cajas, rocas y puertas llevan `NavMeshObstacle` que recorta el NavMesh. Los puentes se unen con un `NavMeshLink` por tramo, que se rehace al construir uno o al reiniciar | No hace falta volver a hornear el NavMesh |
| Órdenes | Raycast del mouse a la celda; la cara de la caja da la dirección del empuje. Una corrutina por orden; una orden nueva cancela la anterior. Empujar corre aparte para no dejar la caja a medias | Simple y sin estados raros |
| Aupar | Animación con arcos (`Arco`) y la pose `Agachado` | Reusa el salto que ya existía |
