# Contexto del Proyecto — Insedious (ProyectoModular)

Documento de referencia para mantener continuidad entre sesiones de desarrollo.

## 1. Resumen del Juego
- **Motor:** Unity 6 (`6000.6.1f1`) con Universal Render Pipeline (URP) y Unity Input System.
- **Género / Perspectiva:** Juego de acción y plataformas 2.5D (gráficos 3D con movimiento restringido al plano 2D: eje X horizontal y eje Y vertical; eje Z bloqueado en `0.5`).
- **Control de versiones:** Git / GitKraken (rama activa: `Milestone3`).

## 2. Estructura de Escenas y Progresión
El juego tiene **8 capítulos**: 1 Recordar, 2 Escape, 3 Raíces, 4 Marea, 5 Olvido, 6 Latido, 7 Despertar y 8 El último huevo. El capítulo 1 son `Nivel1`, `Nivel2` y `Nivel3` (apartado 2a), el 2 las cuatro escenas `Cap2_*` (2b), el 3 las `Cap3_*` (2c) y del 4 al 8 las `Cap4_*` a `Cap8_*` (2d). Entre capítulos hay escenas mudas `Historia_*` (2e).

Orden en `ProjectSettings/EditorBuildSettings.asset`:
0. **`IntroEstudio`** (`Assets/Scenes/IntroEstudio.unity`) — La animación de indierocadevs (`IntroEstudio.cs`, vídeo en `Texturas/Marca/IntroEstudio.webm`). Va la primera: sale una sola vez, al abrir el juego, después del logo de Unity, y da paso a `MenuPrincipal`. Se salta con cualquier tecla, clic o botón. En el Editor solo se ve dando a Play con esta escena abierta.
1. **`MenuPrincipal`** (`Assets/Scenes/MenuPrincipal.unity`) — Menú inicial con `MenuPrincipalController` y textos nativos `UI.Text`. `Iniciar juego > Jugar solo` enseña el título del capítulo 1 y carga `Nivel1`; si hay partida guardada, abre antes el panel **JUGAR** (Continuar y los capítulos a los que ya se ha llegado). Empezar el capítulo 1 reinicia el progreso de huevos.
2. **`Nivel1`, el jardín** → 3. **`Nivel2`, el desierto** (jefe: Golem) → 4. **`Nivel3`, la cueva** (jefe: Planta) → final del capítulo 1 (`FinalDemo`) → título del capítulo 2.
   - `FinalDemo`: corte a negro, Oru camina sobre el agua y una boca de dientes se lo traga (13 s, `Escape` lo salta). Se monta por código con `OruFinal.fbx` y `AguaFinal.shader`. Para verlo sin jugar: en Play, `Herramientas > Probar final de la demo`.

5. **`Cap2_Garganta`** (rojizo) → 6. **`Cap2_Estomago`** (verdoso) → 7. **`Cap2_Nido`** (violeta y ámbar) → 8. **`Cap2_Corazon`** (pelea con El Gusano y huida) → título del capítulo 3.

9. **`Cap3_Raices`** (verde agua) → 10. **`Cap3_Tronco`** (ámbar) → 11. **`Cap3_Profundo`** (violeta) → 12. **`Cap3_Arbol`** (verde oro) → capítulos 4 a 8 (apartado 2d) → final (`FinalHuevo`) → `MenuPrincipal`. Al final de la lista están las siete `Historia_*`, que se cargan por nombre.

## 2a. Capítulo 1: Recordar
Los tres niveles se rehicieron el 27 de diciembre de 2026 para igualarlos con el resto. **Las escenas de antes están en `Assets/Scenes/Anteriores/`** (no se incluyen en el juego). Se conservan los fondos, los enemigos, los jefes, las cajas y las banderas del equipo, con sus mismos valores.
Scripts en `Assets/Scripts/Capitulo1/`, prefabs en `Assets/Prefabs/Capitulo1/`, piezas en `Modelos 3D/Capitulo1/PiezasInicio.asset` y materiales en `Materials/Capitulo1/`.
- **El jardín** (`Nivel1`): hojas que se doblan (`BloqueTemblor` con `blando`), setas que rebotan (`SetaSalto`) y las tres cajas de huevos arriba de setas altas.
- **El desierto** (`Nivel2`): matojos que empuja el viento (`LanzaMatojos`, `Matojo`), losas que se hunden (`BloqueTemblor`) y viento de cara (`VientoZona`). Al final, `BossGolem`.
- **La cueva** (`Nivel3`): un golpe a un `CristalDormido` enciende unos segundos los `PuenteCristal` de su `grupo`. Estalactitas, murciélagos y, al final, `BossPlanta`.
- **Recuerdos** (`EcoRecuerdo`, seis, dos por nivel): al acercarse Oru, el sitio se ve como era antes. El 5 y el 6 adelantan la historia de El Penúltimo. Verlos todos da un logro.
- **Fosos (todo el juego):** quitan una vida y devuelven a Oru al último suelo firme (`VuelveAlBorde`). Ninguno reinicia el nivel. No cuentan como suelo firme los puentes y plataformas que aparecen y desaparecen; si se hace otro mecanismo así, añadirlo en `VaYViene`. `ZonaMuerteCaida` ya no se usa en ningún nivel.
- Estas tres escenas **no llevan `NivelCapitulo`**: su ambiente lo pone `AmbienteNivel` por el nombre de la escena. El suelo que se pisa tiene que estar en y = 0 en las salas de los jefes.

## 2b. Capítulo 2: Escape (dentro del gusano)
Scripts en `Assets/Scripts/Capitulo2/`, prefabs en `Assets/Prefabs/Capitulo2/`. Cada nivel tiene tres etapas y termina en una **sala de jefe** (prefabs `Capitulo2/Jefes/Sala*`).
- **`NivelCapitulo`** (uno por escena) es la ficha del nivel: nombre, habilidades permitidas, música, sonido de pasos, ambiente y color del polvo. Los demás scripts preguntan a `NivelCapitulo.Actual`; un nivel nuevo no obliga a tocar código.
- **Partida guardada (`Progreso`)**: se guarda sola al entrar en cada nivel (PlayerPrefs `Oru_Partida_*`, `Oru_Capitulo_*`). No hay puntos de control: al morir se repite el nivel entero.
- **Títulos (`TarjetaCapitulo`)**: `TarjetaCapitulo.Mostrar(3, "RAÍCES", "EscenaNueva")` enseña el título y carga la escena.
- **Habilidades** (las añade `NivelCapitulo` a Oru): `ClavarEspada` (se cuelga de paredes con `Superficie.esCarne`; en hueso no). Para usarlo fuera del capítulo 2 está el prefab `Comun/ParedBlanda`: un muro que solo se pasa trepando, con venas que brillan. `tamano` cambia su medida y `cuelga` lo hace bajar del techo. Hay en `Cap3_Tronco`, `Cap5_Pradera`, `Cap6_Venas`, `Cap6_Pulmones` y `Cap7_Temblor` y `GolpePicado` (rebota en enemigos y en todo lo que implemente `IRebotable`).
- **La garganta**: `LenguaGusano` + `TramoLengua` (ola), `DientesTrituradores`, `AnilloGarganta` (se cierran en oleada con `desfase`), `Sanguijuela`.
- **El estómago**: `Acido` (marea, o persecución con `persigue`), `RestoFlotante`, `Burbuja`, `Babosa` (`VidaEnemigo.soloConPicado`).
- **El nido robado**: `LatidoCorazon` marca el ritmo y enciende la cáscara, `PlataformaLatido` (grupo 0 en todos los latidos; 1 y 2 se turnan), `HuevoDormido`, `Polilla` (apaga la luz).
- **Jefes** (`Scripts/Capitulo2/Jefes/`): `SalaJefe` cierra las puertas, encuadra la cámara y abre la `SalidaNivel` al acabar; `JefeSala` es la base de todos (vida, barra, destello, `AbrirGuardia()`, `Harto`). Cada jefe escribe su pelea en `Pelear()` y su final en `Caer()`. Solo recibe daño mientras `Vulnerable`, y como mucho `maximoPorDescuido` de su vida de una vez.
  - **La Lamprea** (garganta): sale de los agujeros de la carne. **El Indigesto** (estómago): se le arrancan los trozos con el golpe en picado. **El Penúltimo** (nido): pelea con los mismos golpes que Oru y se escapa.
  - **El Gusano** (`Cap2_Corazon`, `CorazonGusano`): tres arterias, una por habilidad (clavarse, picado y latido). Al cortar la última empieza la huida (`MuroGarganta`) hasta `BocaGusano`, que da paso al capítulo 3. El gusano sobrevive.
- **Hacer otro jefe**: heredar de `JefeSala`, copiar un prefab de sala, cambiar `jefe`, `minimo` y `maximo`, y marcar `esperaJefe` en la salida del nivel.
- **Terreno**: el dibujo está en `Terreno/trozo_*` (mallas de `Modelos 3D/Capitulo2`) y lo que se pisa en `Solidos/` (cajas invisibles con el mismo contorno). Para ampliar a mano, usar los prefabs `BloqueCarne` y `BloqueHueso` con el material del nivel (`Materials/Capitulo2`).
- **Aspecto**: `Oru/Carne` (los materiales `...Movil` llevan la textura pegada a la pieza), `Oru/Acido` y `Oru/Burbuja`. Partículas y color de cada nivel, en `AmbienteCapitulo2.cs`. `_OruLatido` es una variable global de shader: el latido enciende las venas.

## 2c. Capítulo 3: Raíces (el bosque enterrado)
Scripts en `Assets/Scripts/Capitulo3/`, prefabs en `Assets/Prefabs/Capitulo3/`. Oru controla la cáscara: **la luz es la herramienta y también lo que se gasta**.
- **`LuzCascara`** (la añade `NivelCapitulo` con `luzCascara`): mantener `E` o `Mayúsculas` la enciende (5,5 s llena, se recupera en 2,6 s). Con `destello`, `Q` suelta un golpe de luz que gasta el 40 %. Energía en `BarraLuzHUD`, debajo de la vida.
- **`FocoLuz`** es cualquier cosa que alumbra (Oru, los capullos). Los mecanismos preguntan `FocoLuz.En(punto, margen)` o `FocoLuz.EnTramo(a, b, margen)`.
- **Mecanismos**: `RaizLuz` (puente que crece con luz y aguanta 1,15 s a oscuras), `SetaNoche` (solo aguanta a oscuras), `SetaSalto` (rebota con el picado), `ZarzaLuz` (se aparta con luz), `Capullo` (lo abre un destello), `PuertaRaiz` (se abre con todos sus capullos despiertos), `PlataformaLuz` (tronco que viaja mientras le da la luz y vuelve a oscuras).
- **Enemigos**: `Umbria` (la espada solo le entra con la luz encima), `Candil` (avispa), `Astilla` (insecto palo que parece una rama).
- **Jefes** (`Capitulo3/Jefes/`):
  - **La Tejedora** (bosque): la luz en los ojos 1,35 s la ciega y enseña la panza.
  - **El Penúltimo, la revancha** (raíces profundas): su apagón deja a Oru sin luz 3,6 s; un destello mientras lo carga lo deslumbra. Los reflejos se deshacen con luz.
  - **El Primer Árbol** (`Cap3_Arbol`): no se le mata. Tres nudos (luz, destello y las dos cosas) y al final Oru le llena el corazón de luz durante 5 s.
- **Aspecto**: fondos en `Texturas/Fondos/Capitulo3`, terreno en `Modelos 3D/Capitulo3/Terreno*.asset`, musgo y venas en `Oru/Carne` (`_Musgo*`), ambiente en `AmbienteCapitulo3.cs`. `_OruFaro` es una variable global de shader: ilumina las venas alrededor de Oru. `Penumbra` oscurece la escena durante las peleas.
- **Sonido**: reutiliza los clips del capítulo 2, que están apagados en `Herramientas > Sonidos del juego`.

## 2d. Capítulos 4 a 8
Los ocho capítulos están encadenados: el último jefe de cada uno llama a `TarjetaCapitulo.Mostrar(n, Progreso.NombreDe(n), Progreso.EscenaDe(n))`. La tabla de capítulos (nombre y primera escena) está en `Progreso.capitulos`, y de ahí salen el botón CONTINUAR y el panel JUGAR.

| Capítulo | Escenas | Mecánica nueva | Jefes |
|---|---|---|---|
| 4, Marea | `Cap4_Playa`, `Cap4_Arrecife`, `Cap4_Fosa`, `Cap4_Fondo` | Nadar (`Nadar`), mareas (`Marea`: quieta, sola, con la cáscara o mandada por un jefe), aire (`Aire`) | El Ermitaño, La Medusa Madre, La Serpiente |
| 5, Olvido | `Cap5_Pradera`, `Cap5_Pueblo`, `Cap5_Papel`, `Cap5_Olvido` | Mundo sin color (`EfectoPantalla.gris`), recordar con la cáscara (`Memoria`, `Recuerdo`), lo que no se mira desaparece (`SueloMirado`), página en blanco (`Pintura`), habilidades que se olvidan (`OlvidoHabilidad`) | La Estatua, El Borrador, El Olvido |
| 6, Latido | `Cap6_Venas`, `Cap6_Pulmones`, `Cap6_Corazon` | El latido (`PulsoMadre`) mueve glóbulos, válvulas y alvéolos. El Penúltimo acompaña (`Aliado`) | El Coágulo |
| 7, Despertar | `Cap7_Temblor`, `Cap7_Espalda`, `Cap7_Nubes`, `Cap7_Gusano` | Terreno que se rompe (`BloqueTemblor`, `Terremoto`), balanceo (`Balanceo`), nubes y viento | El Gusano entero |
| 8, El último huevo | `Cap8_Camino`, `Cap8_Nido` | El camino de vuelta por tramos (`Camino`), la luz se va apagando. Final en `FinalHuevo` | Ninguno |

**Cómo se vence a cada jefe**
- **El Ermitaño**: con la marea alta flota panza arriba. Con la baja pega con las pinzas y rueda.
- **La Medusa Madre**: hay que llamar a la marea para que baje a nadar y soltarla de golpe para dejarla varada.
- **La Serpiente**: con el agua alta se le pasa por encima; con el agua baja se le quedan los colmillos clavados al morder.
- **La Estatua**: solo se mueve si se le da la espalda. Hay que girarse a medio zarpazo.
- **El Borrador**: borra el suelo que aplasta y al tercer salto se marea.
- **El Olvido**: ataca con formas grises de otros jefes. Al devolverles el color se dobla y enseña el corazón. Después hay que recordar a El Penúltimo.
- **El Coágulo**: cada latido (encender la cáscara) le abre el ojo; un latido justo antes del latigazo lo deja vendido.
- **El Gusano**: se queda clavado tras el picado, y si se aguanta la aspiración, El Penúltimo le sujeta la boca.

**Jefes quitados** (27 de diciembre de 2026): El Rey Hongo (`Cap3_Tronco`), El Farol (`Cap4_Fosa`) y El Golem Roto (`Cap5_Pradera`). Esos niveles acaban ahora con un tramo de trepar o de enemigos. Sus scripts, prefabs de sala y piezas siguen en el proyecto sin usarse. Para recuperar uno: poner su sala en la escena y marcar `esperaJefe` en la salida.

**Cómo están hechos**
- Los jefes de estos capítulos no llevan huesos: son piezas sueltas (`Modelos 3D/CapituloN/PiezasJefesN.asset`) que se mueven por código. Heredan de `JefePiezas`, que hereda de `JefeSala`. `Cadena` hace que el cuerpo de la serpiente y del gusano siga a la cabeza, y `Proyectil` sirve para todo lo que lanzan.
- Shader `Oru/Criatura`: color en los vértices, textura proyectada y las propiedades `_Golpe`, `_Brillo`, `_Gris`, `_Disuelve` y `_Oscurecer`.
- Las salas están guardadas como prefabs en `Prefabs/CapituloN/Jefes`. Vida, daño máximo por descuido y medidas de la sala se cambian en el inspector.
- Los `.blend` de todos los jefes nuevos están en la carpeta `Blender/`, montados en una pose, con luces y cámara. Son para mirarlos o retocarlos; Unity no los lee.
- **Música:** cada capítulo tiene la suya (`Sounds/CapituloN/Musica`), y otra para su jefe final. Todas llevan dentro la melodía de `nana.ogg`. Se asignan en `NivelCapitulo.musica`.
- Los efectos de sonido nuevos siguen apagados en `Herramientas > Sonidos del juego`. La música está encendida.

## 2e. Escenas mudas entre capítulos
`Historia_1`, `Historia_3`, `Historia_4`, `Historia_5`, `Historia_6`, `Historia_7` y `Historia_8`. Duran unos 20 segundos y no llevan texto. Al capítulo 2 le da paso `FinalDemo`.
- **`EscenaHistoria`** monta la cámara, las bandas negras, la música y el final. **`EscenaHistoriaActos.cs`** tiene un método por escena con todo lo que pasa en ella. Los nombres entre comillas son objetos de la escena.
- `TarjetaCapitulo.Mostrar(n, ...)` busca `Historia_n` en Build Settings. Si existe, la cuenta antes del título. Desde el menú solo se cuenta la del capítulo 1.
- `Pausa` la salta. Cualquier otra tecla enseña el aviso.
- Lo que cuentan: 1, Oru sale del huevo y no hay nadie. 3, El Penúltimo sale solo del gusano y sigue la luz de Oru. 4, había dos huevos: el primero en salir guardó el otro hasta que se lo llevó el gusano. 5, El Olvido le borra ese recuerdo. 6, Oru y él juntan sus trozos de cáscara. 7, la Gran Madre abre un ojo y el gusano despierta. 8, amanece y se ve el último huevo.

## 2f. Opciones, idiomas y registro de pruebas
- **Ajustes** (`PanelAjustes`, el mismo en el menú y en la pausa): idioma, volumen general, música, efectos, brillo, pantalla completa, calidad (baja, media, alta), vibración y controles. Se guardan en `GestorAjustes`. La calidad se aplica sobre una copia del asset de URP, así que no ensucia el proyecto.
- **Instrucciones** (`TextoInstrucciones`, `Habilidades`): están en el menú principal y en la pausa, y solo cuentan lo que Oru ya sabe hacer. Una habilidad se aprende la primera vez que sale su letrero (`PistaHabilidad`): el letrero lo dice y el botón INSTRUCCIONES lleva la etiqueta NUEVA hasta que se abre. Una habilidad nueva se añade en `Habilidades.Todas`, con el mismo título que su letrero, y su texto en `Textos.txt`.
- **Idiomas** (`Textos`, `TextoVivo`): la tabla es `Assets/Idiomas/Resources/Textos.txt` (original, español e inglés separados por tabuladores). `=` significa igual que el original y `{Saltar}` escribe la tecla o el botón que haya puesto el jugador. Un texto nuevo del juego se añade ahí.
- **Registro de pruebas** (`RegistroPruebas`, apagado de fábrica): apunta en `pruebas_oru.csv`, en el propio ordenador, cuánto se tarda en cada nivel y jefe, qué quita vida y dónde se muere. No manda nada a ningún sitio. Mientras está encendido, el menú deja elegir cualquier capítulo. Se enciende con `F9` en el menú principal o en `Herramientas > Registro de pruebas`, donde también está el resumen. La guía para quien prueba está en `GUIA_PRUEBAS.md`.

## 3. Mecánica de Huevos de Dinosaurio y Mejora de Daño
Sistema persistente entre escenas gestionado desde `Assets/Scripts/Sistema/`:
- **`GestorHuevosMejora.cs`:** Singleton persistente (`DontDestroyOnLoad`) con `SceneManager.sceneLoaded`.
  - Mantiene `HuevosRecogidos` (por defecto `maxHuevos = 3`) y un `HashSet<string>` (`idsRecogidos`) anti-farmeo para evitar que cajas ya recogidas en `Nivel2`/`Nivel3` reaparezcan al morir y recargar escena.
  - Dibuja el HUD de huevos en la **esquina superior derecha** (extremo opuesto a `BarraVidaHUD`, con ancho dinámico si `maxHuevos > 3`) y lo oculta automáticamente en `MenuPrincipal`.
  - Aplica **`+1` de daño solo con el nido completo (los tres huevos)** a `AtaqueJugador.danioRapido` (base `2`) y a `AtaqueJugador.danioCarga` (base `4`), al recoger el tercero y al cargar cada escena. Los enemigos pequeños tienen 3 de vida: caen de dos golpes sin el nido y de uno con él.
  - **Reglas de persistencia y reinicio:**
    - `Nivel1` → `Nivel2` → `Nivel3`: conserva todos los huevos y reaplica `+BonusDanio`.
    - Muerte en `Nivel2` o `Nivel3` (`ColisionJugador`): conserva los huevos obtenidos hasta ese punto y evita re-farmear cajas ya abiertas.
    - Volver a `MenuPrincipal`, pulsar **Iniciar Juego** (`MenuPrincipalController`), o reiniciar `Nivel1`: reinicia `HuevosRecogidos = 0` y limpia `idsRecogidos`.
    - Pruebas directas de `Nivel2` o `Nivel3` en el Editor: `ColisionJugador.Start()` llama a `GestorHuevosMejora.AsegurarInstancia()` para que el HUD y el gestor existan siempre desde el primer frame.
- **Capítulos 2 a 8 (`Huevos`, `HuevoEscondido`):** tres huevos por capítulo, guardados para siempre. Al completar un trío: capítulos 2, 4 y 7, una marca de vida más; 3, 5 y 6, la cáscara aguanta un 20 % más. Los rescatados salen en el nido del final (`FinalHuevo`).
- **`CajaRompibleHuevo.cs`:** Caja rompible con la espada (`IDaniable`) con luz azul pista; al destruirse genera fragmentos y suelta un `HuevoDinosaurio` con su `idUnico`.
- **`HuevoDinosaurio.cs`:** Huevo ovoide con aura y luz puntual azul suave; al tocarlo llama a `GestorHuevosMejora.AsegurarInstancia().RecogerHuevo(idUnico)`.

## 4. Organización de Carpetas y Scripts (`Assets/Scripts/`)
```text
Assets/
├── Animaciones/        # JugadorAnimator.controller, Running, Standing Melee Attack 360 High, Combo Ver. 3
│                       # Running, Happy Idle y Falling To Landing usan Rig_Oru (el mismo esqueleto que los ataques), no el auto-rig de Mixamo
├── Editor/
│   └── ConfigurarNivelesBase.cs   # Menú Herramientas > Configurar / Aplicar Modelos / Fondos / Correcciones
├── Materials/          # Pradera, Desierto, CuevaSuelo, IrisMaterial, MallaEstalactita, MallaBandera, etc.
├── Modelos 3D/         # blublu_personaje, Armas/blublu_espada.fbx, BossGolem/, BossPlanta/, Enemigos/, Decorado/ (piezas sueltas de vegetación, rocas y cristales)
├── Prefabs/            # Jugador, Enemigo_Basico_1, InsectoVolador, Comun/ (HuevoEscondido), Capitulo1/ a Capitulo8/ (mecanismos, enemigos y salas de jefe)
├── Scenes/             # IntroEstudio, MenuPrincipal, Nivel1, Nivel2, Nivel3, Cap2_Garganta, Cap2_Estomago, Cap2_Nido, Cap2_Corazon, Cap3_Raices, Cap3_Tronco, Cap3_Profundo, Cap3_Arbol las de los capítulos 4 a 8 (apartado 2d), Historia_* (2e) y Anteriores/ (capítulo 1 de antes)
├── Scripts/
│   ├── Capitulo1/                 # Ver apartado 2a
│   ├── Capitulo2/                 # Ver apartado 2b
│   ├── Capitulo3/                 # Ver apartado 2c
│   ├── Capitulo4/ ... Capitulo8/  # Ver apartado 2d
│   ├── Jugador/
│   │   ├── MovimientoJugador.cs   # Movimiento físico en X, rotación visual, parámetro Corriendo y knockback
│   │   ├── SaltoJugador.cs        # Doble salto consistente + EstaEnSuelo; perdona pulsaciones tempranas y tardías y baja algo más rápido
│   │   ├── AtaqueJugador.cs       # Combate basado en la punta real de blublu_espada (OverlapCapsule)
│   │   ├── AnimacionPersonaje.cs  # Envoltorio seguro de triggers del Animator
│   │   └── ColisionJugador.cs     # Vida de 5 marcas, curación, invulnerabilidad, parpadeo y enlace HUDs
│   ├── Enemigos/
│   │   ├── IDaniable.cs           # Interfaz común para recibir daño (enemigos, bosses y cajas)
│   │   ├── VidaEnemigo.cs         # Vida, parpadeo 1 golpe y drop 1/2 de OrbeCuracion
│   │   ├── EnemyCrawler.cs        # Hormiga: patrulla, persecución, retroceso y detección de agujeros
│   │   └── MovimientoInsecto.cs   # Murciélago: acecho, separación, placaje por turnos y retroceso
│   ├── Bosses/
│   │   ├── BossGolemAI.cs         # IA del Golem (3 ataques, empuje, patrulla anti-agujeros, parpadeo)
│   │   ├── BossPlantaAI.cs        # IA de la Planta Carnívora (3 ataques, rotación, parpadeo)
│   │   └── ProyectilPlanta.cs     # Proyectil ácido de la Planta Carnívora
│   └── Sistema/
│       ├── BarraVidaHUD.cs        # HUD de 5 marcas de vida (esquina superior izquierda)
│       ├── GestorHuevosMejora.cs  # Huevos del capítulo 1 (+1 de daño con los tres) y HUD superior derecho
│       ├── CajaRompibleHuevo.cs   # Caja rompible con espada que suelta HuevoDinosaurio
│       ├── HuevoDinosaurio.cs     # Coleccionable de mejora de daño con luz azul suave
│       ├── OrbeCuracion.cs        # Esfera roja dropeada cada 2 enemigos básicos (+1 vida)
│       ├── Estalactita.cs         # Peligro de techo en Nivel 3 (caída lenta aleatoria, -1 vida)
│       ├── ZonaMuerteCaida.cs     # Trigger de muerte de los agujeros (sin usar: ahora es VuelveAlBorde)
│       ├── ParallaxLayer.cs       # Fondo parallax horizontal sin costura en 3 capas (repetido en espejo por arriba y por abajo)
│       ├── AmbienteCapitulo2.cs   # (en Capitulo2/) la parte de AmbienteNivel de los niveles del gusano
│       ├── AmbienteNivel.cs       # Viste cada nivel al cargarlo: decorado, partículas, luces de la cueva y fondo de los agujeros
│       ├── Efectos.cs             # Polvo, chispas, pausa mínima al golpear, enemigos despedidos y temblores (llamadas estáticas)
│       ├── AvisoDanio.cs          # Bordes rojos al recibir daño y latido cuando queda una vida
│       ├── ConfiguracionCapas.cs  # Colisiones entre capas al iniciar el juego
│       ├── CameraFollow.cs        # Seguimiento suave con límites en X, se adelanta hacia donde corre Oru y tiembla (Efectos.Sacudir)
│       ├── CambioNivel.cs         # Bandera low-poly de checkpoint (bloqueada si hay Boss vivo)
│       ├── IrisTransicion.cs      # Apertura y cierre de iris entre escenas
│       ├── FinalDemo.cs           # Animación del final del capítulo 1, da paso al capítulo 2 (la lanza CambioNivel en la última bandera)
│       ├── Entrada.cs             # Teclado, ratón y mando. Los demás scripts preguntan Entrada.Pulsada(Accion.Saltar)
│       ├── IntroEstudio.cs        # Animación de indierocadevs al abrir el juego, antes del menú
│       ├── EscenaHistoria.cs      # Escenas mudas entre capítulos (apartado 2e), con EscenaHistoriaActos.cs
│       ├── PanelAjustes.cs        # Ajustes y controles, compartidos por el menú y la pausa
│       ├── RegistroPruebas.cs     # Apuntes de las pruebas (apagado de fábrica)
│       ├── MenuPausa.cs           # Pausa con Escape en los niveles (continuar, reiniciar, instrucciones, ajustes, menú)
│       ├── Habilidades.cs         # Lo que Oru ha aprendido y lo que falta por leer en INSTRUCCIONES
│       ├── TextoInstrucciones.cs  # Texto de INSTRUCCIONES, el mismo en el menú y en la pausa
│       ├── MarcaNueva.cs          # Etiqueta NUEVA sobre el botón INSTRUCCIONES
│       ├── ParedBlanda.cs         # Muro donde se clava la espada (prefab Comun/ParedBlanda)
│       ├── Logros.cs              # Lista de logros, guardado (PlayerPrefs) y reglas; los demás scripts solo avisan (Logros.GolpeRecibido()...)
│       ├── GestorLogros.cs        # Aviso con dibujo y sonido al conseguir un logro (se inicializa solo)
│       ├── PanelLogros.cs         # Pantalla LOGROS del menú principal
│       └── MenuPrincipalController.cs # Navegación y reinicio de progreso. Logros, ajustes, instrucciones y salir son iconos (Texturas/Resources/Menu)
├── Sounds/             # SFX de combate, movimiento, interfaz y Golem
│                       # Todos pasan por Sonidos.cs. Se escuchan y se encienden o apagan en Herramientas > Sonidos del juego (ListaSonidos.asset)
├── Shaders/Resources/  # SueloMundo (suelos y plataformas), Decorado (plantas con viento), Particula y AguaFinal
└── Texturas/           # Suelos/ (texturas actuales de suelo y piedra) y Fondos/ (Nivel1_Pradera, Nivel2_Desierto, Nivel3_Sabana)
```

### Aspecto de los niveles
- **Suelos y plataformas:** `Pradera`, `Desierto`, `CuevaSuelo`, `BanderaPiedra` y `Resources/PlataformaPiedra` usan `Oru/SueloMundo`, que coloca la textura según la posición en el mundo. Se puede escalar un cubo sin que se estire. Tamaño y tinte se cambian en el material (`Arriba` y `Lados`).
- **Decorado:** no está en las escenas, lo reparte `AmbienteNivel` al empezar (por eso solo se ve en Play). Para poner más o menos de algo se cambian las líneas `new Siembra("pieza", cantidad por metro, zMin, zMax, escalaMin, escalaMax)`. Sin colisiones, siempre con la misma semilla y sin tapar bloques, cajas ni agujeros.
- **Efectos desde otros scripts:** `Efectos.Impacto(punto, direccion, fuerte)`, `Efectos.GolpeSuelo(pie, ancho)`, `Efectos.Rotura(punto, tamano)`, `Efectos.Sacudir(0..1)`. La pausa del golpe usa `Time.timeScale` y respeta `MenuPausa` y `FinalDemo`.
- **Imagen:** antialiasing MSAA 4x en `PC_RPAsset` y sincronización vertical activada en la calidad `PC`.

## 5. Controles y Combate del Jugador
Todos pasan por **`Entrada`** (`Accion`). Se pueden cambiar en Ajustes > Controles, por separado para teclado y mando.

| Acción | Teclado y ratón | Mando |
|---|---|---|
| Moverse | `A` / `D` o flechas | Palanca izquierda o cruceta |
| Saltar (dos veces) | `Espacio` | A / Cruz |
| Atacar | `J` o botón izquierdo | X / Cuadrado |
| Ataque cargado | `K` o botón derecho | Y / Triángulo |
| Encender la cáscara (mantener) | `E` o `Mayúsculas` | Gatillo derecho |
| Destello | `Q` o botón central | RB / R1 |
| Pausa | `Escape` | Start |

- `Retroceso`, `Enter` y `Mayúsculas derecha` siguen funcionando como antes. El ataque cargado ya sale con una sola pulsación.
- **Salto:** si se pulsa hasta 0,12 s antes de caer, sale al tocar el suelo; al salirse de un borde se cuenta como en el suelo 0,1 s más. Si se suelta el botón pronto, el salto es más corto (`corteAlSoltar`): de 1,1 m con un toque a 2,8 m mantenido. El ataque también se guarda 0,18 s.
- **Pausa:** congela el juego con `Time.timeScale = 0`; quien lea controles debe comprobar `MenuPausa.BloqueaEntradaJugador`.
- **Ataque rápido:** solo en el suelo, `2` de daño, y `3` con los tres huevos del capítulo 1. **Cargado:** `4`, y `5` con los tres huevos; espera de `3.2s`.
- **Clavar la espada (capítulo 2):** saltar contra una pared de carne o una pared blanda sin soltar la dirección. Saltar sale desde la pared y Abajo suelta. A los 0,6 s empieza a resbalar.
- **Golpe en picado (desde el estómago):** atacar en el aire.
- **Nadar (capítulo 4):** Saltar da una brazada, Abajo bucea, Arriba sube y Atacar lanza una estocada. Desde la superficie, Saltar sale fuera.
- **La cáscara (`E`) según el capítulo:** 4 llama a la marea, 5 recuerda cómo era el sitio y 6 da los latidos.
- **Logros:** 33, uno de ellos oculto (el platino sale con `???` hasta conseguirlo). La lista está en `Logros.Todos`, los dibujos en `Texturas/Resources/Logros` (uno por `id`) y los sonidos en `Sounds/Logros`. Para probarlos: `Herramientas > Logros`.
- **Jefes de los capítulos 2 a 8:** al llegar a media vida, y al entrar en la sala con poca vida, cae una curación (`JefeSala.SoltarOrbe`).
- **Vida:** 5 marcas (`BarraVidaHUD`, esquina superior izquierda). Enemigos básicos y ataques normales de boss quitan `1`; ataques fuertes de boss quitan `2`. Cada 2 enemigos básicos derrotados sueltan un `OrbeCuracion` (`+1` vida).

## 6. Tags y Capas (Layers)
Definidos en `ProjectSettings/TagManager.asset` y aplicados en `ConfiguracionCapas.cs`:
- **Tags:** `Player`, `Enemigo`, `Suelo`
- **Layers:**
  - `6: Jugador`
  - `7: Boss` — **Ignora colisión física con `Jugador`** para poder atravesar a ambos bosses y atacarlos por izquierda o derecha.
  - `8: Enemigo` — **Colisiona físicamente con `Jugador`** (bloquean el paso).
  - `9: Proyectil` — Solo impacta con `Jugador` y `Suelo`.

## 7. Buenas Prácticas con GitKraken
- `UserSettings/` y `.DS_Store` están en `.gitignore` para evitar conflictos de layouts del editor.
- Antes de hacer commit en GitKraken, guardar todas las escenas en Unity (`Ctrl + S`).
- Convención de ramas: crear rama `T<num>` desde `Milestone3`, hacer commit, merge `--no-ff` en `Milestone3` y `Push`.
