namespace Ratms.UI
{
    /// <summary>1.0 — Traducciones de fantasmas, motes, bandera, frases, periódico y postal.</summary>
    public static partial class Loc
    {
        private static System.Collections.Generic.IEnumerable<(string es, string en)> English100() => new (string, string)[]
        {
            ("¡Cof, cof!", "Cough, cough!"),
            ("Bandera y frases", "Flag and lines"), ("Al morir", "On dying"), ("Al ganar", "On winning"), ("Al fallar", "On missing"),
            ("Decidle a mi queso que lo quería", "Tell my cheese I loved it"), ("Era un disparo de aviso", "That was a warning shot"), ("¡Ni un queso atrás!", "No cheese left behind!"),
            ("Ya hechas", "Ready-made"), ("El primer color es el de tu equipo en cada partida.", "The first colour is your team's colour in each match."), ("Qué dicen tus ratas", "What your rats say"),
            ("Veteranas: cicatrices, medallas y motes", "Veterans: scars, medals and nicknames"), ("Partidas que llevan vivas:", "Matches survived:"),
            ("La que acaba la partida viva guarda sus marcas. La que muere, empieza de cero.", "Rats that survive the match keep their marks. Those that die start from scratch."),
            ("Rata {0}", "Rat {0}"),
            ("¡FUUUUU!", "WHOOOOSH!"), ("¡BUUU!", "BOOO!"), ("¡QUÉ SUSTO!", "WHAT A FRIGHT!"), ("Calor", "Heat"), ("Lluvia", "Rain"), ("Nieve", "Snow"), ("Fantasmas", "Ghosts"),
            ("Muerta, pero no callada", "Dead, but not quiet"), ("Clic: soplar un proyectil o dar un susto", "Click: blow a projectile or give a fright"),
            ("Ya has hecho tu faena. Otra, en la ronda siguiente", "You've had your fun. More next round"), ("¿Qué cae en la próxima ronda?", "What falls next round?"),
            ("LAS MUERTAS HAN VOTADO\n{0}", "THE DEAD HAVE VOTED\n{0}"), ("Desde hoy, {0}", "From now on, {0}"),
            ("la Manca", "One-Arm"), ("la Coja", "Hopalong"), ("la Tuerta", "One-Eye"), ("la Rabona", "No-Tail"), ("Autogol", "Own-Goal"), ("Tres Vidas", "Three-Lives"),
            ("la Carnicera", "the Butcher"), ("la Traidora", "the Traitor"), ("la Chamuscada", "the Crispy"), ("la Batacazos", "the Faceplant"), ("Sin Patas", "No-Legs"),
            ("El Queso Diario", "The Daily Cheese"), ("EL QUESO DIARIO", "THE DAILY CHEESE"), ("Postal de la victoria", "Victory postcard"), ("VICTORIA", "VICTORY"),
            ("¡Guardada!", "Saved!"), ("No se ha podido", "Couldn't save"), ("Guardar la foto", "Save the picture"), ("Documentos › Ratms › Recuerdos", "Documents › Ratms › Recuerdos"),
            ("Edición de trinchera", "Trench edition"), ("Hoy, 1 muerta", "Today: 1 dead"), ("Hoy, {0} muertas", "Today: {0} dead"), ("Gratis y ni por esas", "Free, and still nobody reads it"),
            ("Hoy no se ha muerto nadie", "Nobody died today"), ("La redacción, muy decepcionada.", "The newsroom is very disappointed."), ("(el fotógrafo ha salido corriendo)", "(the photographer ran away)"),
            ("{0}, momentos antes de dejar de estarlo.", "{0}, moments before no longer being."), ("{0} rondas", "{0} rounds"),
            ("{0} recuerda tarde que no sabe nadar", "{0} remembers too late: can't swim"), ("{0} se va a por tabaco y se cae al mar", "{0} pops out for milk, falls in the sea"),
            ("El mar no ha querido hacer declaraciones.", "The sea declined to comment."), ("Deja los calcetines secos.", "Leaves behind one pair of dry socks."),
            ("{1} invita a {0} a la playa", "{1} takes {0} to the beach"), ("{1} tira a {0} al agua «para que espabile»", "{1} throws {0} in the water “to wake up”"), ("Eran del mismo equipo. Eran.", "They were teammates. Were."),
            ("{0} se da un baño del que no vuelve", "{0} takes a bath and never comes back"), ("{0} aprende a nadar: suspende", "{0} takes swimming test: fails"), ("El agua está bien.", "The water is fine."), ("Los peces, encantados.", "The fish are delighted."),
            ("{0} pierde un duelo contra el suelo", "{0} loses duel against the ground"), ("El suelo está bien.", "The ground is fine."),
            ("{0} se enciende sola y pide un aplauso", "{0} sets self on fire, asks for applause"), ("Lo tuvo. Fue corto.", "Got it. It was brief."),
            ("{0} elimina a su peor enemiga: {0}", "{0} eliminates worst enemy: {0}"), ("{0} se gana a sí misma por goleada", "{0} beats self in a landslide"),
            ("La culpa, dicen, es del viento.", "The wind is to blame, they say."), ("«Apuntaba a otra cosa», asegura un trozo.", "“I was aiming elsewhere”, says a piece."),
            ("{1} confunde a {0} con el enemigo", "{1} mistakes {0} for the enemy"), ("{1} hace limpieza en su propio equipo", "{1} does some team cleaning"), ("«De espaldas son iguales», declara.", "“They look the same from behind.”"), ("La cena de equipo se cancela.", "The team dinner is cancelled."),
            ("{0} comprueba la gravedad: funciona", "{0} tests gravity: it works"), ("La ciencia le da las gracias.", "Science is grateful."), ("{0}, al punto", "{0}, medium rare"), ("{0} entra en calor para siempre", "{0} warms up for good"), ("Se ruega no traer pan.", "Please do not bring bread."),
            ("{0} no se encontraba bien y ya no se encuentra", "{0} felt unwell, no longer feels"), ("El médico llegó, miró y se fue.", "The doctor came, looked and left."),
            ("{0} recibe un golpe de atención", "{0} gets a wake-up hit"), ("{1} le quita a {0} las tonterías. Y lo demás", "{1} knocks the nonsense out of {0}. And the rest"), ("El golpe se oyó en el pueblo de al lado.", "It was heard in the next village."),
            ("{0} se queda con el plomo", "{0} gets to keep the lead"), ("{0}, más ventilada que nunca", "{0}, better ventilated than ever"), ("Ahora silba cuando sopla el viento.", "Now whistles when the wind blows."),
            ("{0} atrae todas las miradas y un rayo", "{0} attracts every eye and one lightning bolt"), ("Sigue dando la luz de la escalera.", "Still powering the stairwell light."), ("Se busca a {0}. Traer cubo", "Looking for {0}. Bring a bucket"), ("Es más bien un charco.", "It's more of a puddle."),
            ("{0} está en todas partes", "{0} is everywhere"), ("{0} deja huella en todo el vecindario", "{0} leaves a mark on the whole neighbourhood"), ("Hay trozos para todos.", "There are pieces for everyone."), ("Se recoge por turnos.", "Cleaning is done in shifts."),
            ("{0} sale perdiendo y además sale volando", "{0} loses badly and flies off too"), ("A {0} se le acaba el día antes de tiempo", "{0}'s day ends early"), ("Nadie vio nada. Todos se rieron.", "Nobody saw anything. Everybody laughed."),
            ("SE VENDE pata trasera. Poco uso.", "FOR SALE: hind leg. Barely used."), ("PERDIDO ojo izquierdo. Si te mira, es ese.", "LOST: left eye. If it looks at you, that's it."), ("SE ALQUILA cráter con vistas.", "TO LET: crater with a view."),
            ("Dibuja tu mapa", "Draw your map"), ("Deshacer", "Undo"), ("Vaciar", "Clear"), ("Dibuja el tuyo", "Draw your own"), ("El tuyo", "Yours"), ("El que has dibujado tú. Si sale mal, ya sabes a quién reclamar.", "The one you drew. If it turns out badly, you know who to blame."),
            ("Jugar en este mapa", "Play on this map"), ("Falta suelo donde poner las ratas", "There's not enough ground for the rats"), ("Tierra", "Earth"), ("Rellenar", "Fill"), ("Fino", "Thin"), ("Medio", "Medium"), ("Gordo", "Thick"),
            ("Empezar desde…", "Start from…"), ("Calavera", "Skull"), ("Copiar código", "Copy code"), ("Pegar código", "Paste code"), ("Copiado: pégaselo a quien quieras", "Copied: paste it to anyone you like"), ("¡Mapa pegado!", "Map pasted!"), ("Lo que has copiado no es un mapa", "What you copied isn't a map"),
            ("Clic: pintar. Clic derecho: borrar. Lo que dejes flotando se queda flotando, y donde no haya nada, mar.", "Click: paint. Right click: erase. Whatever floats stays floating, and where there's nothing, sea."),
            ("Entrada en paracaídas", "Parachute entry"), ("ESPACIO: suelta a {0}", "SPACE: drop {0}"), ("¡Todas abajo!", "All out!"), ("A y D la guían · S: más deprisa", "A and D steer · S: faster"), ("Elige bien el sitio: luego la guías con A y D", "Pick your spot: then steer with A and D"), ("¡Ahí no!", "Not there!"), ("¡Paracaidistas al aire!", "Paratroopers away!"),
            ("CLASES de natación. Plazas libres, siempre.", "SWIMMING lessons. Places available, always."), ("COMPRO dientes. No pregunto.", "BUYING teeth. No questions asked."), ("SE REGALA cuñado. Entero, de momento.", "FREE brother-in-law. In one piece, for now."),
            ("SEGUROS DE VIDA. Cerrado por defunción.", "LIFE INSURANCE. Closed due to death."), ("CAMBIO medalla por queso.", "WILL SWAP medal for cheese."),
            ("Calma", "Calm"), ("Le toca a {0}", "{0} up next"), ("¡Prepárate, te toca!", "Get ready, you're up!"),
            ("ESPACIO: abre la lona", "SPACE: open the chute"),
            ("Daño", "Damage"), ("Zona", "Area"), ("Empuje", "Push"), ("le afecta el viento", "affected by wind"),
            ("¡CATACLONC!", "KER-CLONK!"), ("¡BZZZZT!", "BZZZZT!"),   // 0.99.21
            ("¡BOLSAZO!", "HANDBAG!"), ("¡QUITA, NIÑA!", "OUT OF MY WAY!"), ("¡ÑAC!", "CHOMP!"),
            ("ESPACIO la suelta: olfatea a la rata más cercana, le muerde y va a por la siguiente. Cuatro bocados y revienta (o ESPACIO).", "SPACE releases it: it sniffs out the nearest rat, bites it and goes for the next. Four bites and it pops (or SPACE)."),
            ("ESPACIO la suelta: anda despacito, atraviesa la tierra y aparta a bolsazos a quien estorbe. A los 7 segundos, bombazo.", "SPACE releases her: she walks slowly, straight through the ground, swatting anyone in her way. After 7 seconds, a big blast."),
            ("ESPACIO la suelta: no explota. Corre dejando un reguero de gas venenoso por todo el camino.", "SPACE releases it: it doesn't explode. It runs leaving a trail of poison gas all the way."),
            ("ESPACIO suelta nueve ratas en tromba: pisan poco, pero se llevan a la gente por delante. Ideal cerca del agua.", "SPACE lets out nine rats at full speed: they barely hurt, but they sweep people away. Great near water."),
            // 0.99.22
            // 0.99.24
            ("ENTIERRO AQUÍ", "BURIAL HERE"), ("RESERVA DE NICHO", "PLOT RESERVED"), ("QUE AVISEN A SU MADRE", "SOMEONE TELL HER MOTHER"), ("ESA ES DE LAS NUESTRAS", "THAT ONE'S OURS"), ("FUEGO AMIGO, DICE", "FRIENDLY FIRE, SHE SAYS"),
            ("CASI, GENERAL", "CLOSE, GENERAL"), ("SUSTO GARANTIZADO", "SCARE GUARANTEED"), ("ESTO ES SUICIDIO", "THIS IS SUICIDE"), ("ADIÓS, MUNDO CRUEL", "GOODBYE, CRUEL WORLD"), ("CORTO, COMO SIEMPRE", "SHORT, AS USUAL"), ("MÁS BRÍO, SOLDADO", "PUT YOUR BACK INTO IT"),
            ("MATA A UNA VACA", "KILLS A COW"), ("SE HA PASADO TRES PUEBLOS", "THREE VILLAGES TOO FAR"), ("A DAR DE COMER A LOS PECES", "FEEDING THE FISH"), ("TOCADO Y HUNDIDO, PERO TÚ", "HIT AND SUNK, BUT YOU"), ("ESO YA ES OTRO PAÍS", "THAT'S ANOTHER COUNTRY"), ("CORREO INTERNACIONAL", "INTERNATIONAL MAIL"),
            ("AQUÍ NO HAY NADIE", "NOBODY HERE"), ("GUERRA A LAS PIEDRAS", "WAR ON ROCKS"), ("clic", "click"),
            ("W/S apunta. Mantén ESPACIO para lanzarla. Se pega a una rata y lleva la cuenta de los turnos que le quedan. ¡Pásasela a otra tocándola!", "W/S to aim. Hold SPACE to throw it. It sticks to a rat and counts down the turns left. Pass it on by touching someone!"),
            ("¡CLAVADA!", "PINNED!"), ("¡Ñññg!", "Nnngh!"), ("¡Casi, casi!", "Almost!"), ("¡Suelta!", "Let go!"), ("¡POR LA ESPALDA!", "BACKSTAB!"),
            ("¡Crac!", "Crack!"),   // 0.99.25
            // 0.99.26
            ("¡PLOP!", "POP!"), ("¿Eh?", "Huh?"), ("¡ÑIIIC!", "CREEEAK!"), ("¡COSCORRÓN!", "BONK!"), ("¡BRAVO!", "BRAVO!"), ("¡BUUU!", "BOOO!"),
            ("¡Era brooomaaa!", "I was jokiiing!"), ("¡Mamáááá!", "Mommyyyy!"), ("¡Esto no estaba en el contratooo!", "This wasn't in the contraaact!"), ("¡Apuntad bien, ineptos!", "Aim properly, you fools!"), ("¡Pista, que voy sin frenos!", "Coming through, no brakes!"),
            // 0.99.27
            ("¡FUMP!", "FOOMP!"), ("Currú.", "Coo."), ("¡TRRRRRRRR!", "BRRRRRRRT!"), ("¡AAAAAAAAH!", "AAAAAAAAH!"), ("¡QUITAAAAOS!", "MOOOOOVE!"), ("¡Decidle a mi madre que no fui yooo!", "Tell my mum it wasn't meee!"), ("¡ABRAZO GRUPAAAL!", "GROUP HUUUG!"),
            ("¡Corre hacia ellas!  ·  {0}: reventar ya", "Run at them!  ·  {0}: blow up now"), ("← →: ¡corre hacia ellas!  ·  ESPACIO: reventar ya", "← →: run at them!  ·  SPACE: blow up now"),
            // 0.99.28
            ("Burp.", "Burp."), ("Dame lo mío…", "Give me what's mine…"), ("¿Quién me ha enterrado?", "Who buried me?"), ("Aún me debes queso…", "You still owe me cheese…"),
        };
    }
}
