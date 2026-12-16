# SIIN – Práctica final VR (base / blockout)

Base jugable para Unity 6 + XR Interaction Toolkit 3.3 (Starter Assets).
Paredes, suelos, columnas, vigas y antorchas usan el pack **RPG Dungeon Pack Sample**; todo lo demás
(presas, plataformas, monstruo, armas, objetos...) sigue con cubos hasta que tengáis sus assets.
Nuestro código está en `Assets/Scripts/`; la escena en `Assets/Scene/`.

## Cómo jugar

1. Abrid el proyecto en Unity y esperad a que compile.
2. Abrid la escena `Assets/Scene/Menu.unity` (menú principal, primera escena del build).
3. Play. El menú es solo un panel sobre fondo oscuro (imagen placeholder, sin mapa; solo se puede mirar y girar). Apunta con el rayo a
   **JUGAR** y pulsa el gatillo (o Enter). Carga `SIIN_Prototype` y la partida empieza con la cuenta atrás.
   **SALIR** cierra el juego. En la pantalla final, **MENÚ** vuelve a esta escena.
   (Si se da Play directamente en `SIIN_Prototype`, la partida empieza sin menú.)

## Probar con las Meta Quest 2 (Meta Horizon Link)

1. Abrid **Meta Horizon Link** en el PC, conectad las gafas (cable o Air Link) y entrad en Link desde las gafas.
2. En el PC, Meta Horizon Link → *Ajustes → General* → activad **Orígenes desconocidos** y poned Meta Horizon Link
   como **runtime OpenXR activo**.
3. En Unity: *Project Settings → XR Plug-in Management → pestaña PC (Standalone)* → **OpenXR** marcado,
   con el perfil **Oculus Touch Controller Profile**.
4. Play en Unity con las gafas puestas.

La escena lleva el **XR Interaction Simulator**, pero el script `SimulatorAutoDisable` lo apaga solo si detecta
unas gafas reales. Lo comprueba durante toda la partida (con Link las gafas pueden tardar en aparecer o ponerse
después de darle a Play); si el simulador siguiera activo con las gafas puestas, la cámara se quedaría a ras del suelo.
En la consola sale `[SIIN] Gafas reales detectadas` cuando las reconoce.

## Probar sin gafas: XR Interaction Simulator

| Acción | Teclas |
|---|---|
| Mover lo seleccionado (cabeza o mano) | WASD; Q/E bajar/subir. Imita mover el cuerpo o el brazo de verdad: con una mano sirve para alcanzar presas y tirar de ellas al escalar; con la cabeza, agacharse o erguirse (limitada entre 0,4 y 2,1 m sobre los pies). **No es saltar** (saltar = tecla 1) |
| Mirar | ratón (con clic derecho) o flechas |
| Elegir qué se manipula | **Tab** cicla; **[** / **]** mando izq./dcho. (en teclado español: las dos teclas a la derecha de la P); **H** sólo cabeza |
| Agarrar (grip) | **G** (mantener) |
| Gatillo (disparar) | **T** |
| Botón A/X · B/Y | **1** · **2** |
| Clic del joystick (sprint con el mando izq.) | **3** |
| Joystick del mando | I J K L |
| Resetear posiciones | **R** |

- **Escalar con el simulador**: selecciona el mando (Tab / `]`), acércalo a una presa (bloque de piedra que sobresale del muro), **mantén G** y baja el mando con **Q**: el cuerpo sube.
  Las manos se mueven a 3 m/s con el teclado (`bodyTranslateMultiplier` = 15) para escalar a un ritmo parecido al de un brazo real.
- **Botones del mando izquierdo**: mantén **Shift** mientras pulsas la tecla (G, 3...). Para correr: Shift + I + 3, pulsa **0**
  (el eje pasa al joystick secundario, así I deja de mover el derecho) y suelta Shift; luego **1** salta. **9** vuelve al joystick principal.
- **Pulsar botones de las pantallas**: selecciona el mando (Tab), apunta con las flechas y pulsa **T** (gatillo).
- **Reiniciar** (en Victoria / Game Over): botón REINTENTAR, **B** del mando derecho (tecla 2 con el mando derecho) o **Enter**.
  No se usa R porque en el simulador es *Reset*.

## Recorrido (eje +Z)

| Zona | Z | Mecánica |
|---|---|---|
| Inicio | -12 → 18 | Andar (3 m/s) con joystick izq.; **sprint** (×1,6 ≈ 4,8 m/s) manteniendo el clic del joystick izq.; o teletransporte |
| Huecos | 18 → 40 | **Saltar** (botón A del mando dcho.) o teletransporte. Repisa lateral con premio |
| Muro | z = 40 | **Escalar**: agarrar (grip) las presas (`ClimbInteractable`): 35 piedras de 35 × 18 cm con el material de pared, en 10 filas cada 40 cm (alternando 4 y 3); la última, a 4,42 m, en la misma pared. Encima del muro, en el suelo de arriba, otra fila de 4 presas planas (6 cm, no hacen tropezar) para terminar de subir |
| Nivel superior | 40 → 62 | Obstáculo para saltar |
| Abismo | 62 → 93 | **Tirolina** (hasta 9 m/s): las **pinzas** están en un **atril** (`XRSocketInteractor`) junto al inicio. Cógelas por el centro de la barra (punto de agarre `Attach`) y súbelas al cable: se enganchan solas (si se caen, vuelven al atril en 3 s). Para lanzarte tienes que agarrar el asa con **las dos manos** (una en cada pinza, selección múltiple); durante el viaje sólo caes si sueltas **ambas** |
| Pasillo final | 90 → 104 | Puerta de la arena |
| **Arena** | 104 → 134 | Fase 2 |

- Al empezar sólo se avisa "¡Un monstruo te persigue! ¡HUYE!": no hay baliza que marque el camino (se quitó la columna de luz).
- **Coleccionables** (reliquias doradas): se cogen tocándolos con el cuerpo o con la mano.
- **Checkpoints**: si caes al vacío reapareces en el último (−50 puntos, −10 de vida) y el monstruo retrocede un poco.
- El monstruo persigue a 2,6 m/s (6 si se queda lejos): si te quedas quieto te alcanza en unos 15 s.
- **Aspecto del monstruo**: en el pasillo es una **masa de oscuridad** (humo) de la que sólo se ven los **ojos** rojos
  (parpadean); al cerrarse la puerta de la arena estalla el humo y aparece el **monstruo completo** (`MonsterAppearance`).

## Flujo del juego

`Menú (pantalla de inicio) → Intro → Parkour (fase 1) → Transición → Combate (fase 2) → Victoria / Derrota`

Al ganar o perder aparece un panel fijo en el mundo con el resumen y los botones **REINTENTAR** (recarga sin pasar por el menú)
y **MENÚ**. Los cambios de escena usan un fundido a negro (`ScreenFader`).

1. **Fase 1**: el monstruo sigue los waypoints de `Level/MonsterPath` (`MonsterChaser.speed`).
   Si se queda muy lejos acelera (`catchUpSpeed`). Si te alcanza → Game Over.
2. Al cruzar `ArenaEntryTrigger`, el monstruo entra en la arena, la **puerta se cierra** y empieza el combate.
3. **Fase 2** (`MonsterCombatAI`): persigue, golpea cuerpo a cuerpo (parpadea amarillo antes = aviso), lanza piedras desde lejos,
   se aturde con golpes fuertes (azul) y se enfurece por debajo del 50 %.
   - **Disparar**: pistola M1911 (Nokobot) de la **mesa** de la izquierda, colocada en su socket (se puede volver a dejar ahí), gatillo para disparar. Lleva un cargador de 12 balas.
   - **Cargadores** (montado como la escena `XR-Gun` de referencia): la pistola lleva un `XRSocketInteractor`
     ("Magazine Socket Interactor", capa de interacción **Magazine**) en la empuñadura, con su punto en
     `Magazine_Location` del modelo. Acerca un cargador a la empuñadura y el socket lo mete; **B / Y** con la pistola
     en la mano lo suelta. La pistola está en la capa física `Gun` y los cargadores en `Magazine` (no chocan entre sí).
     La mano coge la pistola por el mismo punto que en XR-Gun.
     En la **mesa** hay **3 cargadores** de pie en sus sockets (`ItemSocket` + `MagazineRack`): cada hueco vacío se
     vuelve a llenar a los 12 s (si no hay ya un cargador encima). Los vacíos tirados desaparecen a los 15 s.
   - **Disparo**: fogonazo con chispas, humo y luz breve, trazadora corta que viaja hasta el impacto y chispas/polvo
     al dar en la pared (salpicadura oscura en el monstruo). Componente `GunEffects`, materiales `Disparo_Brillo` y `Disparo_Humo`.
   - **Golpear**: maza, también en su socket de la **mesa**; se coge por el mango (punto de agarre `Attach`, eje azul
     hacia la cabeza). El daño depende de la velocidad del golpe.
   - **Coger/lanzar**: piedras, jarrones y bustos del entorno.
   - Las piedras del monstruo se pueden destruir disparándolas.

## Decisiones tomadas a partir del temario

- **Interfaz** (Tema 4, evitar texto pegado a la cabeza): el estado (fase, vida, puntos, reliquias, munición,
  vida del monstruo) va en un **reloj en la muñeca izquierda**; los avisos grandes aparecen **fijos en el mundo**
  delante del jugador en el momento del aviso y desaparecen solos.
- **Mareo**: andar a 3 m/s (sprint 4,8); **viñeta de confort** (TunnelingVignette de XRI) al moverse con el joystick y
  en la tirolina (apertura 0,85 / 0,8, suave). En la arena se quita para ver bien durante el combate.
- **Rendimiento** (≥ 72/90 FPS en Quest): luces de antorcha sin sombras, decorado estático (static batching).
- **Presencia / emoción**: persecución con miedo, vibración de los mandos (multimodal), recompensa a la exploración (reliquias).

## Puntuación (`ScoreManager`)

- Coleccionables: +100 cada uno; caídas: −50.
- Combate (sólo si ganas): 1000 + bonus de tiempo (10 pts/s por debajo de 120 s) + precisión (hasta 500) − 5 × daño recibido.
- El resumen sale al ganar.

## Scripts

```
Scripts/
  Core/      GameManager (estados), ScoreManager, Health
  Player/    PlayerRig, PlayerHitbox, SprintController, ZiplineProvider, SimulatorAutoDisable, HeadGuard
  Phase1_Parkour/  MonsterChaser, MonsterAppearance, Zipline, Collectible, Checkpoint, KillZone, ArenaEntryTrigger
                   (GoalBeacon queda sin usar: era la columna de luz)
  Phase2_Combat/   MonsterCombatAI, MonsterProjectile, ArenaDoor, VRBlaster, MeleeWeapon, Throwable, AmmoCrate, Magazine
  Player/HandVisual   guantes que sustituyen a los mandos (dedos con grip y gatillo)
  UI/        GameHUD (reloj de muñeca + avisos fijos en el mundo), GameScreens (inicio / victoria / derrota), ScreenFader
```

La escena se montó al principio con un generador (menú SIIN) que ya se ha quitado: ahora se edita a mano.
Si hiciera falta recuperarlo, está en el historial de git (carpeta `Assets/Editor`).

Notas técnicas:
- El jugador es el prefab **XR Origin (XR Rig)** de Starter Assets (movimiento, giro, teletransporte, escalada, salto y gravedad).
  Se le añaden `PlayerRig`, `Health`, `SprintController`, `ZiplineProvider` (hijo de *Locomotion*) y `PlayerHitbox`.
- Las piezas del pack de mazmorra **no traen colliders**: los cubos originales se mantienen como colisión
  (y `TeleportationArea`) con el renderer apagado. Las piezas visuales están en `Level/DungeonVisuals`.
- Presas de escalada: `ClimbInteractable` con Rigidbody **cinemático** (si no, caen al dar a Play) y distancia medida
  contra el **volumen del collider** (por defecto la mide al centro con máx. 0,1 m y la mano no llegaba a agarrar).
- Los suelos llevan `TeleportationArea` con la capa de interacción *Teleport*.
- Los triggers van en la capa *Ignore Raycast* para que no bloqueen los disparos.
- **Altura**: ojos a 1,65 m (`Camera Y Offset`, persona media). Muros, arcos, columnas y puerta escalados ×1,25 (`VScale`)
  y antorchas a la altura de la cabeza (llama a ~1,8 m del suelo), al 60 % de su tamaño. Vigas del techo a 8 m.
- **Manos / guantes** (`HandVisual`): el asset *Free VR Hands* (PolyOne) con material de
  cuero marrón (más acorde con el templo que la piel desnuda) sustituye al modelo del mando. El **grip** cierra corazón,
  anular, meñique y pulgar; el **gatillo** cierra el índice; mientras se agarra algo la mano queda cerrada. La pose de
  reposo y el eje de flexión se miden al arrancar, así que no depende de cómo venga orientado el modelo.
- **Control en el aire** al 100 % (`ContinuousMoveProvider.inAirControlModifier` = 1): con el 0,5 por defecto el segundo
  hueco (2,5 m) era casi imposible de saltar.
- **Tirolina**: al engancharse se conserva la separación horizontal entre la cabeza y el asa (máx. 1 m,
  `ZiplineProvider.maxHorizontalOffset`). Antes la cabeza se colocaba justo debajo, las manos quedaban por delante del asa
  y la segunda mano ya no llegaba a agarrarla.
- **`HeadGuard`** (en el XR Origin): impide meter la cabeza en las paredes (empuja el rig hacia atrás) y limita la altura
  de la cabeza (no se puede "volar" con E ni bajar del suelo con Q).

## Ajustes rápidos (en el Inspector)

- Dificultad de la persecución: `Monster → MonsterChaser` (`speed`, `catchUpSpeed`, `startDelay`, `catchDistance` = CatchRange = 3 m).
- Frames de invulnerabilidad del monstruo: `Monster → Health → Invulnerability After Hit` (0,2 s tras cada golpe).
- Objetos solo en *near*: todos los interactuables llevan `NearOnlyGrab` (se cogen con la mano a menos de 30 cm, no con el rayo; el rayo queda para los menús).
- Mientras llevas algo en la mano, sus colliders pasan a la capa `Held`: los rayos (teletransporte) la ignoran, así que puedes teletransportarte con un objeto cogido, y no choca con tu cuerpo.
- Dificultad del combate: `Monster → Health` (300) y `MonsterCombatAI` (daños, cooldowns).
- Vida del jugador: `XR Origin → Health` (100).
- Velocidad al andar / sprint: `XR Origin → Locomotion → Move` (`Move Speed`, 3) y `SprintController.sprintMultiplier` (1,6).
- Altura mínima/máxima de la cabeza y radio contra paredes: `XR Origin → HeadGuard`.
- Velocidad de la tirolina: `Level/Section3_Zipline/Zipline`.
- Altura de salto: `XR Origin → Locomotion → Jump → Jump Height` (1,5 m; antes 1,25).

## Pendiente / ideas siguientes

- Sustituir el resto de cubos por modelos low-poly (presas, plataformas, monstruo, armas, antigüedades).
- Animaciones del monstruo, sonido, partículas, feedback de daño (viñeta roja).
- Que el teletransporte no permita saltarse el muro de escalada (ahora se puede teletransportar arriba).
- Tabla de récords.

## Partida completa de prueba (2026-12-03)

Jugada entera con el simulador, sin atajos, desde el menú hasta la victoria: carrera y dos saltos, escalada mano a mano
con los guantes, obstáculo, tirolina, coger la pistola, dos recargas y combate. Resultado: parkour 41,3 s, combate 18,7 s,
precisión 100 %, 1 caída (reaparición en el checkpoint), 2388 puntos. (Fue antes de cambiar las presas por las de piedra.)

- Sin textos de controles: no hay mensajes de teclas/botones y el panel de controles del simulador de teclado está desactivado (`m_InteractionSimulatorUI` vacío en el prefab del simulador).
- Ya no hay cajas de munición: los cargadores están solo en la mesa.

- **Agarres** (pistola, maza, pinzas): el punto `Attach` de cada uno está colocado para que el objeto quede dentro del
  puño cerrado del guante (empuñadura de la pistola, mango de la maza como un martillo, barra de las pinzas).
  `HandedAttach` lo refleja de lado al cogerlo con la mano izquierda. El socket del atril tiene su propio `Attach`
  (eje azul) y los de la mesa coinciden con el agarre, así que los objetos descansan donde estaban.
- **Cargadores con color**: verde lleno, amarillo a medias, rojo vacío (también el texto de munición del HUD).
  Un cargador vacío que no está en una mano ni en un socket se encoge y desaparece a los 2 s.
