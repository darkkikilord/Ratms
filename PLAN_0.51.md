# Plan 0.51 — cuevas, sensación de juego y sala

Pedido de Lucy (3 dic 2026). Cada bloque: compila, prueba, commit a `Main`. Al final: versión 0.51.

## C1 — Cuevas
- [x] Derrumbe de cueva al acabar turno si hay techo (hecho, commit 5770188)
- [x] Las islas flotantes y lo construido (sacos, espuma) NO cuentan como techo
- [x] Visual del derrumbe: grietas/polvo/piedrecitas antes, la tierra cae del techo (sprite), golpe al llegar

## C2 — Sensación de juego (feedback de lo que haces)
- [x] Sonido de carga que sube de tono + aviso al máximo (bazuca, granada, arsenal de trinchera)
- [x] Al cambiar de arma: icono + nombre que salta sobre la rata (lo ven todos) + sonido
- [x] Arsenal: tic al pasar el ratón, casilla que crece, zumbido si no se puede (sin munición)
- [x] Barra rápida: la ranura elegida late
- [x] Golpe a un rival: "ding" de acierto para el que dispara + golpe de cámara según el daño
- [x] Al disparar: pequeño golpe de cámara; aterrizajes fuertes: polvo + golpe sordo

## C3 — Menús
- [x] Botones TrenchGUI: sonido al pasar y al pulsar, se iluminan/crecen

## C4 — Sala multijugador
- [x] Cada jugador puede abrir "Mi equipo" desde la sala
- [x] Icono de jugador dibujado a mano (editor de píxeles pequeño), viaja por red y sale en la sala

## C5 — Fuegos artificiales (pedido a mitad)
- [x] Batería de 3 cohetes en abanico, mechas distintas, muchos más trocitos y purpurina (estrellas de 8 de daño)

## Notas
- GameFeel.cs (cliente, sin red): carga, cartel de arma, retroceso, acierto, aterrizajes. CameraFollow.Punch/Kick.
- PlayerIcon + IconEditor; viaja en LobbySync (hello/roster, ReliableFragmentedSequenced). Prueba: autotest-multi (M00, M00b).
- Botones: TrenchGUI.Button (tic/destello) y ButtonFeel (uGUI, MainMenuLook.StylePlankButton).
