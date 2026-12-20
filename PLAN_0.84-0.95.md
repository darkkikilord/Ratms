# Plan 0.84 → 0.95 (confirmado por Lucy el 20 dic 2026)

Lucy NO quiere ver nada hasta que esté TODO terminado. Prioridad máxima: los ESCENARIOS
("que tengan vida, que se sienta bien jugar en ellos"; ahora se ven cutres, y el terreno a veces también).
Tutorial guiado: descartado. Crossplay: aparcado. Sin IA.

## 0.84 — Caos, tornado y jetpack
- [ ] Modo Caos: empieza con 2 modificadores y cambia uno por ronda, con cartel; cada uno se activa/quita en las reglas
  - Armas: granadas de goma · pólvora de más · triple ración · puntería borracha · retroceso bestia · todo es racimo
  - Ratas: gravedad lunar · ratas de goma · cafeína · controles al revés · a tomar viento · tallas al azar · vampiras · ratas de cristal · karma · patata caliente
  - Mapa/turnos: lluvia de cajas · huracán · bombardeo · marea loca · turnos de 10 s · cambiazo general
  - (Descartados por Lucy: arma sorpresa y munición caducada)
- [ ] Tornado al fondo: no choca con nada, de arriba abajo, arrastra a todas por igual (hoyos y cuevas incluidos)
- [ ] Jetpack: ESPACIO mantenido, combustible limitado, NO gasta turno
- [ ] Salir de cráteres / tirones en terreno irregular
- [ ] Casillas de reglas (commit 4cea34e) entran en esta versión

## 0.90 — Escenarios (lo gordo)
- [ ] Sistema de fondo nuevo: más capas, luz, sombras, cosas que se mueven, primer plano
- [ ] Terreno propio por ambiente (nada de las mismas piedras redondas en todos)
- [ ] Rehacer los 9: pradera, alcantarilla, cocina, vertedero, ártico, desierto, cementerio, fábrica, hemiciclo
- [ ] Nuevo: Almacén del bar (cajas de botellas, barriles, estanterías, sofá tirado; neones, tragaperras, bombilla que parpadea)
- [ ] Nuevo: Feria abandonada (noria que gira, coches de choque, carpa rota, peluches siniestros)
- [ ] Clima que encaje con cada ambiente

## 0.95 — Online robusto
- [ ] Que no se pierda la partida si se va el host (mirar hasta dónde se puede y contárselo)
- [ ] Detectar y corregir mapas distintos
- [ ] Avisar si alguien tiene otra versión
- [ ] Botón para reportar fallos

## Al terminar las tres versiones — limpieza (lo pidió Lucy el 20 dic 2026)
- [ ] 1ª pasada: analizar TODO el código, arreglar errores, borrar lo viejo que no sirva (legacy: Player/, Weapons ( armas )/, turns (turnos)/, componentes Health/Playermovement del prefab, warnings), optimizar y mejorar lo que hay
- [ ] 2ª pasada: volver a analizarlo entero por si algo ha fallado en la primera, y repetir todas las pruebas

## Notas para retomar
