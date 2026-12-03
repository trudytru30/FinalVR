# SIIN – Práctica final VR (base / blockout)

Base jugable para Unity 6 + XR Interaction Toolkit 3.3 (Starter Assets).
Paredes, suelos, columnas, vigas y antorchas usan el pack **RPG Dungeon Pack Sample**; todo lo demás
(presas, plataformas, monstruo, armas, objetos...) sigue con cubos hasta que tengáis sus assets.
Nuestro código está en `Assets/Scripts/` y `Assets/Editor/`; la escena en `Assets/Scene/`.

## Cómo generar la escena

1. Abrid el proyecto en Unity y esperad a que compile.
2. Menú **SIIN → Construir escena prototipo**.
3. Se crea `Assets/Scene/SIIN_Prototype.unity` (también se añade a Build Settings) con todo montado.
4. Play. Sale la **pantalla de inicio**: apunta con el rayo del mando a **JUGAR** y pulsa el gatillo (o Enter / B).

> Se puede regenerar la escena las veces que queráis, pero **se sobrescribe** (os pide confirmación).
> Cuando empecéis a editarla a mano, dejad de usar el generador o cambiad `ScenePath` en `PrototypeSceneBuilder.cs`.
> Si falta el pack de mazmorra, la escena se genera entera con cubos.

## Probar con las Meta Quest 2 (Meta Horizon Link)

1. Abrid **Meta Horizon Link** en el PC, conectad las gafas (cable o Air Link) y entrad en Link desde las gafas.
2. En el PC, Meta Horizon Link → *Ajustes → General* → activad **Orígenes desconocidos** y poned Meta Horizon Link
   como **runtime OpenXR activo**.
3. En Unity: *Project Settings → XR Plug-in Management → pestaña PC (Standalone)* → **OpenXR** marcado,
   con el perfil **Oculus Touch Controller Profile**.
4. Play en Unity con las gafas puestas.

La escena lleva el **XR Interaction Simulator**, pero el script `SimulatorAutoDisable` lo apaga solo si detecta
unas gafas reales al empezar (en la consola sale qué se usa).

## Probar sin gafas: XR Interaction Simulator

| Acción | Teclas |
|---|---|
| Moverse (cabeza/cuerpo) | WASD, Q/E bajar/subir (la cabeza queda limitada entre 0,4 y 2,1 m sobre los pies); ratón o flechas para mirar (clic derecho activa el ratón) |
| Elegir qué se manipula | **Tab** cicla; **[** / **]** mando izq./dcho. (en teclado español: las dos teclas a la derecha de la P); **H** sólo cabeza |
| Agarrar (grip) | **G** (mantener) |
| Gatillo (disparar) | **T** |
| Botón A/X · B/Y | **1** · **2** |
| Clic del joystick (sprint con el mando izq.) | **3** |
| Joystick del mando | I J K L |
| Resetear posiciones | **R** |

- **Escalar con el simulador**: selecciona el mando (Tab / `]`), acércalo a una presa naranja, **mantén G** y baja el mando con **Q**: el cuerpo sube.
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
| Muro | z = 40 | **Escalar**: agarrar (grip) las presas naranjas (`ClimbInteractable`) |
| Nivel superior | 40 → 62 | Obstáculo para saltar |
| Abismo | 62 → 93 | **Tirolina** (hasta 9 m/s): el asa tiene **dos pinzas** (una por mano, selección múltiple). Puedes ir con una o con las dos; sólo caes si sueltas **ambas** |
| Pasillo final | 90 → 104 | Puerta de la arena |
| **Arena** | 104 → 134 | Fase 2 |

- La **baliza** de luz (columna dorada sobre la arena) se ve desde el principio e indica el destino.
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
   - **Disparar**: pistola del pedestal izquierdo, gatillo para disparar. Recarga acercándola a una caja verde.
   - **Golpear**: maza del pedestal derecho (el daño depende de la velocidad del golpe).
   - **Coger/lanzar**: piedras, jarrones y bustos del entorno.
   - Las piedras del monstruo se pueden destruir disparándolas.

## Decisiones tomadas a partir del temario

- **Interfaz** (Tema 4, evitar texto pegado a la cabeza): el estado (fase, vida, puntos, reliquias, munición,
  vida del monstruo) va en un **reloj en la muñeca izquierda**; los avisos grandes aparecen **fijos en el mundo**
  delante del jugador en el momento del aviso y desaparecen solos.
- **Mareo**: andar a 3 m/s (sprint 4,8); **viñeta de confort** (TunnelingVignette de XRI) al moverse con el joystick y,
  más cerrada, en la tirolina (movimiento que el jugador no controla).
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
  Phase1_Parkour/  MonsterChaser, MonsterAppearance, Zipline, Collectible, Checkpoint, KillZone, GoalBeacon, ArenaEntryTrigger
  Phase2_Combat/   MonsterCombatAI, MonsterProjectile, ArenaDoor, VRBlaster, MeleeWeapon, Throwable, AmmoCrate
  Player/HandVisual   guantes que sustituyen a los mandos (dedos con grip y gatillo)
  UI/        GameHUD (reloj de muñeca + avisos fijos en el mundo), GameScreens (inicio / victoria / derrota), ScreenFader
Editor/      PrototypeSceneBuilder (+ .Dungeon: piezas del pack), AssetMeasureTool, PlaytestTools (menú SIIN → Pruebas)
```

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
  y antorchas 0,7 m más altas para no darse con los arcos.
- **Manos / guantes** (`HandVisual`, paso `AddHands` del generador): el asset *Free VR Hands* (PolyOne) con material de
  cuero marrón (más acorde con el templo que la piel desnuda) sustituye al modelo del mando. El **grip** cierra corazón,
  anular, meñique y pulgar; el **gatillo** cierra el índice; mientras se agarra algo la mano queda cerrada. La pose de
  reposo y el eje de flexión se miden al arrancar, así que no depende de cómo venga orientado el modelo. Si el asset no
  está, el generador deja los mandos como antes.
- **Control en el aire** al 100 % (`ContinuousMoveProvider.inAirControlModifier` = 1): con el 0,5 por defecto el segundo
  hueco (2,5 m) era casi imposible de saltar.
- **Tirolina**: al engancharse se conserva la separación horizontal entre la cabeza y el asa (máx. 1 m,
  `ZiplineProvider.maxHorizontalOffset`). Antes la cabeza se colocaba justo debajo, las manos quedaban por delante del asa
  y la segunda mano ya no llegaba a agarrarla.
- **Cajas de munición**: la zona de recarga mide 1,8 m reales (el collider compensa la escala 0,8 de la caja).
- **`HeadGuard`** (en el XR Origin): impide meter la cabeza en las paredes (empuja el rig hacia atrás) y limita la altura
  de la cabeza (no se puede "volar" con E ni bajar del suelo con Q).

## Ajustes rápidos (en el Inspector)

- Dificultad de la persecución: `Monster → MonsterChaser` (`speed`, `catchUpSpeed`, `startDelay`).
- Dificultad del combate: `Monster → Health` (300) y `MonsterCombatAI` (daños, cooldowns).
- Vida del jugador: `XR Origin → Health` (100).
- Velocidad al andar / sprint: `XR Origin → Locomotion → Move` (`Move Speed`, 3) y `SprintController.sprintMultiplier` (1,6).
- Altura mínima/máxima de la cabeza y radio contra paredes: `XR Origin → HeadGuard`.
- Velocidad de la tirolina: `Level/Section3_Zipline/Zipline`.
- Altura de salto: `XR Origin → Locomotion → Jump → Jump Height`.

## Pendiente / ideas siguientes

- Sustituir el resto de cubos por modelos low-poly (presas, plataformas, monstruo, armas, antigüedades).
- Animaciones del monstruo, sonido, partículas, feedback de daño (viñeta roja).
- Que el teletransporte no permita saltarse el muro de escalada (ahora se puede teletransportar arriba).
- Tabla de récords.

## Pruebas rápidas en Play (menú SIIN → Pruebas)

Atajos sólo para probar: teletransportes (muro, tirolina, arena, pasillo), mirar al monstruo, pulsar JUGAR,
agarre en modo Toggle, colocar las manos en la presa/asa, agarrar la tirolina con las dos manos y soltar cada mano,
matar al monstruo (espera al combate), morir, y **Volcar estado** (escribe fase, alturas, tirolina, escalada,
pantallas, etc. en la consola y en `Temp/siin_playtest.txt`). También vuelca qué toca cada mano (`toca=[...]`), qué
objetivos puede agarrar (`objetivosValidos=[...]`) y el estado de cada guante (grip, gatillo, distancia punta-muñeca de cada dedo).
**Volcar estado dentro de 2 s** sirve para leerlo mientras se mantiene una tecla.

## Partida completa de prueba (2026-12-03)

Jugada entera con el simulador, sin atajos, desde el menú hasta la victoria: carrera y dos saltos, escalada mano a mano
con los guantes, obstáculo, tirolina, coger la pistola, dos recargas y combate. Resultado: parkour 41,3 s, combate 18,7 s,
precisión 100 %, 1 caída (reaparición en el checkpoint), 2388 puntos. Capturas en `Pruebas_partida/` (fuera de Assets).

> Copia de la escena anterior a regenerarla: `SceneBackups/SIIN_Prototype_antes_2359.unity` (fuera de Assets).
