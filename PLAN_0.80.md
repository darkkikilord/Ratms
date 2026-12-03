# Plan 0.80 — terreno de píxeles y clima que cambia

Pedido de Lucy (3-4 dic 2026). Cada bloque: compila, prueba, commit a `Main`. Al final: versión 0.80.

## T1 — Terreno "de píxeles" (DestructibleTerrain.Voxel080.cs)
- [x] Granitos: los píxeles arrancados salen volando con su color real (Fx.PixelDebris)
- [x] Escombro: 14 % de lo arrancado vuela y se amontona alrededor del cráter como tierra nueva (resbala si el escalón es de 3+)
- [x] Desmoronar: puntas de hasta 3 px de ancho y granos sueltos caen grano a grano (14 pasadas)
- [x] Grietas oscuras desde el borde del cráter
- [x] Determinista en red: la tierra nueva llega a los 0,6 s; cualquier cambio del terreno pone antes la pendiente (FlushPending)
- [x] Celdas ancladas que se quedan vacías dejan de estarlo
- [x] Materiales: roca en cascotes, hierba en briznas que planean, hielo en cristales con destellos, barro que se pega y mancha

## T2 — Red
- [x] Historial del terreno: quien entra o reconecta repite todos los cambios (NetworkDestructibleTerrain.Replay080.cs). Antes se quedaba sin los agujeros.
- [x] Huella del terreno en la prueba multijugador (host y cliente iguales)

## T3 — Clima que cambia
- [x] Opción de clima "Cambia cada minuto": el host sortea otro al acabar un turno, con aviso

## Pruebas
- `-Role pixels` (rápida): terreno de píxeles + clima que cambia. También dentro de `-Role fun`.
- `autotest-multi`: huellas del terreno por turno en host y cliente.
