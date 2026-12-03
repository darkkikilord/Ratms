# Plan de la macro actualización 0.50

Pedido de Lucy (3 dic 2026), trabajado en bloques. Cada bloque: compila, prueba automática, commit a `Main`.
Al final: versión 0.50 (etiqueta `v0.50`, .exe en Ratms Versiones, publicar en itch lo hace Lucy).
Marca `[x]` lo terminado y apunta notas para seguir si se corta la sesión.

## B1 — Armas sencillas
- [x] Cambiazo (intercambia posición con una rata, clic)
- [x] Globo atado (rata enemiga sube flotando con el viento; si lo pinchas cae)
- [x] Géiser de cloaca (chorro desde el suelo que lanza hacia arriba)
- [x] Ruleta rusa (revólver enorme; 1/6 te sale por la culata)
- [x] Promesa electoral (anuncia el mayor ataque… y casi nunca pasa nada)
- [x] Recorte de presupuesto (al rival le desaparece la munición de un arma al azar)
- [x] Fuegos artificiales (sube en zigzag, estalla en estrellas de colores que caen)
- [x] Bumerán (va, golpea y vuelve; puede golpear dos veces o al que lo lanza)

## B2 — Armas con efectos
- [x] Ventilador (cono que empuja ratas, granadas, globos, gas y trozos)
- [x] Imán (atrae minas, granadas y ratas con metal)
- [x] Espuma expansiva (bola de tierra que crece donde cae)
- [x] Lanzapegamento (rata pegada: su próximo turno no anda ni salta; el agua la despega)
- [x] Avispero (enjambre persigue a la rata más cercana, picotazos; el agua lo ahuyenta)
- [x] Rayo encogedor/agrandador SIN LÍMITE (diminuta → se la lleva el viento; enorme → rompe terreno al andar)

## B3 — Armas gordas
- [x] Cañón de rata (te disparas a ti misma; daño al caer encima de otra)
- [x] Carrito de supermercado (bajas cuesta abajo arrollando)
- [x] Desatascador con correa: un extremo a una rata y el otro a otra rata / terreno / estructura. Correa de ~1 m que limita el movimiento. Si se destruye el anclaje del suelo, se rompe. Dos ratas unidas hasta que una muera.
- [x] Lapa: se pega a una rata y explota en un turno AL AZAR (máx. ~4 turnos), sin aviso de cuándo; se puede pasar tocando a otra rata
- [x] Mystery box: ruleta visual rápida y TODAS las ratas disparan la misma arma a la vez. Solo en cajas (como la bomba bíblica)

## B4 — Climas
- [x] Lluvia ácida (daño a las ratas a cielo abierto al acabar el turno)
- [x] Ola de calor (fuego ×2 y se extiende; el agua se evapora)
- [x] Helada (el mar se congela, se anda resbalando; las explosiones rompen el hielo)
- [x] Granizo (piedras que rebotan y hacen 1-3)
- [x] Tornado (remolino que cruza el mapa y lleva ratas/objetos)
- [x] Noche cerrada (oscuro; luz de explosiones, fuego y lámpara de minero)

## B5 — Terreno
- [x] Barriles explosivos (ya existen: revisar que se vean y salgan)
- [x] Roca dura / metal (no se rompe con explosiones)
- [x] Lava (quema)
- [x] Arenas movedizas (te hundes si te paras)
- [x] Barro (lento, salto corto)
- [x] Géiseres naturales (cada pocos turnos lanzan hacia arriba)
- [x] Mareas (el mar sube y baja)
- [x] Terreno que se desploma — CUIDADO: las islas flotantes de por sí NO caen. Distinguir "suelo" (conectado al fondo/bordes del mapa) de islas flotantes generadas; solo cae lo que se queda colgando por explosiones.

## B6 — Ambientes nuevos (currados, nada cutre)
- [x] Cocina gigante
- [x] Vertedero
- [x] Ártico
- [x] Desierto
- [x] Cementerio
- [x] Fábrica
- [x] Hemiciclo satírico (genérico, sin personas reales)

## B7 — Formas de mapa
- [x] Alcantarilla inundada (agua alta, tuberías que cruzan)
- [x] Barco pirata (se va hundiendo)
- [x] Rascacielos (pisos, huecos de ventana)
- [x] Pirámide (escalonada, cámaras y pasadizos)

## B8 — Gore
- [x] Decapitación: SOLO si el golpe/disparo a la cabeza la mata (cuerpo da pasos sin cabeza con surtidor)
- [x] Partir por la mitad: SOLO si el golpe la mata
- [x] Charcos de sangre que crecen / reguero de la rata malherida
- [x] Tripas colgando con poca vida
- [x] Cuerpo quemado (esqueleto carbonizado que humea)
- [x] Cuerpo ahogado (flota hinchado boca arriba)
- [x] Cuerpo electrocutado (rayos X)
- [x] Lápida con epitafio según cómo murió

## B9 — Ratas
- [x] Más tipos de rata (cuerpos/pelajes/piezas)
- [x] Más emotes
- [x] Customización: pintar con colores y patrones
- [x] Editor de píxeles para crear tu rata a mano (viaja por red a los demás)

## B10 — Gráficos de objetos
- [x] Revisar objetos que se ven mal o no se entienden (cajas, barriles, proyectiles, iconos del TAB...) y rehacerlos

## Notas para retomar
- B1-B6 hechos y probados (-Role fun: 20 armas + 6 climas + terreno; -Role biomes: 9 ambientes). Regla nueva "Ambiente" y "Derrumbes".
- B7 (4 formas, -Role shapes) y B8 (gore, -Role gore) hechos.
- B9 hecho: 2 cuerpos, 2 pelajes, 5 sombreros, color/patrón (Mi equipo), 4 emotes, editor de píxeles (CustomRatArt, viaja por red). Galería R05.

## B11 — Menú principal (pedido a mitad de noche)
- [x] Rehacer el fondo/menú del inicio donde sale RATMS: que convenza

## B12 — Ayudas para novatos
- [x] Ayudas claras de cómo apuntar y disparar cada tipo de arma (los amigos de Lucy no lo entienden)

## B13 — Frases y voces nuevas
- [x] Memes actuales (67, Meimei el gatito leopardo, "anotopat"…) y sátira política de actualidad (elecciones: PSOE, Vox, PP…). Sátira para todos, sin afirmar como hechos cosas que no se puedan comprobar.

## Hecho al final
- B10: iconos del TAB más grandes y propios (cambiar rata, lluvia de minas, estampida, pasarela), popups sin códigos raros.
- B11: `MenuScene050` (trinchera al atardecer pixel-art: luna de queso, reflectores, biplano, pueblo en ruinas, bandera, pavesas, logo RATMS con plantilla).
- B12: `ShootingCoach` (pasos con teclas grandes junto a la rata, flecha de apuntado, barra de fuerza, aro en armas de clic; cada tipo se deja de explicar a los 3 usos).
- B13: +47 frases (6-7, gatito leopardo, aura, brainrot, elecciones/pactos/recuentos para todos) y 4 voces (locutor, pato, mafioso, helio). "anotop at" metido después (11 frases, lapsus de Feijóo en el Congreso).
