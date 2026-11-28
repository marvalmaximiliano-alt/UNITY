# Proyecto final — Star Rush (versión final)

**Fechas clave**
- **Lunes 30 de noviembre de 2026:** un representante del equipo entrega el producto final al profesor (máximo ese día).
- **Viernes 4 de diciembre de 2026:** exposición con público y votación.
- Producto: **build para PC (.exe)** (es un juego). Si no pueden asistir a la exposición, piden un video explicando idea, proceso y dificultades.

## Qué se añadió para cubrir la rúbrica (20 puntos)

| Aspecto | Puntos | Qué tiene Star Rush |
|---|---|---|
| **Gráfico** | 6 | Iluminación (luz principal + luz ambiente + luz del motor de la nave), **materiales con brillo (emisión)**, **post-procesado** (Bloom, viñeta, ajuste de color con un Volume de URP), **shader propio** `StarRush/Nebulosa` (nebulosa animada con ruido fractal), planetas con anillo y estrellas con parallax, explosiones y escudo hechos con primitivos |
| **Didáctico** | 6 | Elementos interactivos con finalidad lúdica: **3 poderes** (escudo, disparo triple, bomba), **enemigos que disparan** (Cazadores), **combo** que multiplica puntos (hasta x4), vidas extra por estrellas, niveles con dificultad creciente, récord guardado |
| **Explicativo** | 4 | Guion de exposición abajo |
| **Tecnológico** | 4 | **Menú principal con Canvas** (Jugar, Opciones, Cómo jugar, Ver intro, Salir), **Opciones** (volumen de música y efectos que se guarda, pantalla completa), pausa, game over, **dos escenas** (juego + cinemática de intro) con cambio de escena, **música y 7 efectos de sonido**, entrada con el Input System, build para PC |

## Paso 1 — Importar y reconstruir (5 min)
1. Abre tu proyecto de Star Rush en Unity.
2. **Assets → Import Package → Custom Package…** → `StarRush_Final.unitypackage` → **Import** (todo marcado). Si pregunta por reemplazar archivos, acepta.
3. Espera a que compile y revisa la **Console**: no debe haber errores rojos.
4. Si no existe la escena de la cinemática (`Assets/StarRush/Escenas/Cinematica`), primero usa **Arcade → Construir cinematica**.
5. **Arcade → Construir juego completo** (si pregunta por guardar: *Don't Save*). Esto regenera la escena con todo lo nuevo y deja las 2 escenas en el Build.
6. **Pon los nombres del equipo:** en la Hierarchy → `Canvas → PanelMenu → Equipo` → en el Inspector cambia el texto. Y en la escena de la cinemática: objeto `Cinematica` → `Creditos`.
7. **Cmd + S** para guardar.

## Paso 2 — Probar (10 min) — lista de comprobación
Pulsa **▶ Play** y comprueba:
- [ ] Se ve el menú con la nebulosa de fondo moviéndose, planetas y estrellas.
- [ ] **JUGAR** (o Enter) empieza la partida; A/D mueven, Espacio dispara.
- [ ] Los asteroides explotan y suena la música y los efectos.
- [ ] Desde el nivel 2 aparecen **Cazadores** (naves rojas) que disparan.
- [ ] Caen poderes de colores: azul (escudo, aparece un anillo azul), verde (disparo triple), naranja (bomba).
- [ ] Sale **COMBO x2…x4** al encadenar eliminaciones.
- [ ] **OPCIONES** cambia el volumen; **CÓMO JUGAR** muestra las instrucciones.
- [ ] **VER INTRO** reproduce la cinemática y **vuelve al menú** al terminar (Escape la salta).
- [ ] P pausa; al perder sale Game Over con puntos, nivel y récord.

Si algo falla, mándame una captura de la **Console** y/o de la pantalla.

## Paso 3 — Build para PC (.exe)
1. **File → Build Profiles** → perfil **Windows** → comprueba en **Scene List** que estén `StarRush` (primera) y `Cinematica`.
2. **Build** → carpeta nueva (por ejemplo `StarRush_Final_Build`).
3. En Mac no puedes ejecutar el `.exe`: pide a un compañero con Windows que lo abra y juegue 2 minutos para comprobar que los colores, el menú y el sonido salen bien (si algo sale en rosa, avísame).

## Paso 4 — Entrega al profesor (antes del 30 de noviembre)
Un representante sube/envía un `.zip` con:
- `Build/` (todo el contenido del build `.exe`),
- `Scripts/` (carpeta `Assets/Scripts` con todos los `.cs`),
- `integrantes.txt` con los nombres de todos,
- (recomendado) un video corto de gameplay grabado con el Recorder como respaldo.

## Exposición (4 de diciembre) — guion de ~7 min para 5 personas

| Quién | Tiempo | Qué dice y muestra | Rúbrica |
|---|---|---|---|
| **1** | 1 min | Idea: Star Rush, un arcade espacial. Presenta el equipo y pon la **cinemática de intro** (o 30 s). | Explicativo |
| **2** | 1.5 min | **Gráfico**: luces, materiales con emisión, bloom/viñeta (Volume), el shader propio de nebulosa (muestra `Nebulosa.shader` y cómo se anima con `_Time`). | Gráfico |
| **3** | 1.5 min | **Mecánicas**: mover, disparar, asteroides, Cazadores que disparan, poderes y combo (demo en vivo). | Didáctico |
| **4** | 1.5 min | **Tecnología**: menú Canvas, opciones y volumen guardado, dos escenas, audio (música + efectos), Input System, scripts clave (`GameManager`, `Jugador`, `Cazador`). | Tecnológico |
| **5** | 1 min | **Proceso y dificultades** (Input System nuevo vs. antiguo, shaders en el build, fisica con triggers) y cierre. Invita al público a jugar. | Explicativo |

**Preguntas probables y respuestas cortas**
- *¿Cómo detectan las colisiones?* Colliders en modo *trigger* con un Rigidbody sin gravedad; los scripts usan `OnTriggerEnter`.
- *¿Cómo funciona el combo?* `GameManager.RegistrarEliminacion` suma 1 al combo y multiplica los puntos por `1 + combo/5` (máximo 4); se reinicia al perder una vida.
- *¿Qué es el post-procesado?* Un Volume global de URP creado por código (`PostProceso.cs`) con Bloom, Vignette y Color Adjustments.
- *¿Cómo hicieron el shader?* En HLSL (URP): ruido de valor + fBm (suma de octavas) y `_Time.y` para animarlo; mezcla tres colores.
- *¿Cómo guardan el récord y el volumen?* Con `PlayerPrefs`.
- *¿Cómo cambian de escena?* `SceneManager.LoadScene("Cinematica")` desde el botón VER INTRO; al terminar vuelve a `StarRush`.

## Si algo falla
- **El menú no se ve o los botones no responden:** usa Enter para jugar y mándame la Console.
- **Objetos rosas en el build:** avísame (se arregla incluyendo shaders en *Always Included Shaders*; el constructor ya lo intenta).
- **Muy oscuro / muy brillante:** puedes ajustar `Bloom` en el objeto `PostProceso` (Inspector) o la intensidad de `Directional Light`.
