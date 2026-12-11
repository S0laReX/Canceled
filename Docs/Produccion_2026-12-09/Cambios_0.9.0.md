# FUNADOS 0.9.0: multijugador en línea (Photon Fusion 2)

Ahora se puede jugar por Internet con hasta 4 personas, cada una en su equipo. Los modos local, contra bots y de entrenamiento siguen exactamente igual.

## Cómo se juega
1. En el menú principal, pulsa **EN LÍNEA**.
2. Elige una de las dos opciones:
   - **CREAR SALA:** el juego genera un código de 5 caracteres, sin I, L, O, 0 ni 1, para que no se confundan. Compártelo con tus amigos.
   - **UNIRSE:** escribe el código de un amigo y pulsa UNIRSE (o Enter).
3. En la sala hay 5 casillas: hasta 4 personas, en orden de llegada, y el resto son rivales IA.
   - Cada jugador elige su luchador (◀ ▶) y su aspecto.
   - El anfitrión elige la cancha y cuántos rivales IA hay, y pulsa **¡EMPEZAR!** Hacen falta al menos 2 luchadores.
4. **Durante la partida:**
   - Cada jugador usa su teclado y ratón o su mando.
   - No hay pausa: pulsa **Esc dos veces** para salir de la sala.
5. **Al terminar:** el anfitrión elige **¡REVANCHA!** o **VOLVER A LA SALA**. Los demás pueden salir.
6. **Si alguien se desconecta:**
   - Si un jugador se va durante la partida, la IA toma su luchador.
   - Si se va el anfitrión, los demás vuelven al menú con un aviso.

## Cómo funciona (técnico)
- **Modo Host de Fusion.** El equipo del anfitrión ejecuta la misma simulación que el modo local: paso fijo, cola de golpes y `FlushHits`. Él decide golpes, KO y resultado.
- **Entrada.** Los clientes envían su `BrawlCommand` como `NetCommand`:
  - sticks en un byte;
  - cada pulsación invierte un bit, así que un paquete perdido o repetido nunca dispara dos veces.
- **Estado del host.** Cada tick publica el estado de cada luchador (`NetFighterState`) en un único `BrawlNetMatch` con `[Networked]`: posición, velocidad, orientación, daño, vidas, medidor, ataque en curso y su progreso, aturdimiento, protección, borde, etc.
- **Cliente.** Ejecuta una copia «espejo» de la partida con los sticks de todos y, en cada paso nuevo del host, ajusta los luchadores a su estado. Así golpes, proyectiles, zonas, sonidos y efectos aparecen solos en el cliente, sin replicarlos uno a uno. Los KO, el daño final y el resultado vienen siempre del host.
- **Sin predicción ni rollback.** La entrada del cliente se ve con el retraso de la red: va bien en la misma región, unos 30–60 ms.
- **Archivos nuevos en `Runtime/`:**
  - `BrawlNetState.cs`
  - `BrawlFighter.Net.cs`
  - `BrawlMatch.Online.cs`
  - `BrawlOnline.cs`
  - `BrawlOnlineAuto.cs`
  - `BrawlHud.Online.cs`
  - `BrawlNetMatch.cs`
  - `BrawlNetFusion.cs`
  - `FusionCallbacks.cs`
- **Editor y recursos:** `Editor/FunadosOnlineSetup.cs` y `Resources/Online/BrawlNetMatch.prefab`.
- **Cambios pequeños en `BrawlMatch`:**
  - sin pausa ni pausa por mando desconectado en línea;
  - los bots de una sala salen de la sala, no de la configuración local;
  - el texto de KO pasa a `AnnounceKo`.
- **Cambio pequeño en `BrawlFighter`:** contador `AttackSerial` y clase `partial`.

## Photon Fusion 2 (SDK 2.1.4) y el repositorio público
- **Sin SDK no hay modo en línea.** El SDK (`Assets/Photon/`) y el App ID (`PhotonAppSettings.asset`) **no se suben a git**, porque el repositorio es público. Cada copia del proyecto que quiera el modo en línea tiene que importar `photon-fusion-2.1.4-stable-2500.unitypackage`.
- **Al importarlo,** `FunadosOnlineSetup` escribe `-define:FUNADOS_ONLINE` en `Assets/csc.rsp` (también ignorado por git) y crea y hornea el prefab de red.
- **Sin el SDK,** el proyecto compila solo con el modo local: el botón EN LÍNEA avisa de que falta Fusion.
- **Requisitos:**
  - Unity añadió `com.unity.nuget.mono-cecil`, que es una dependencia de Fusion.
  - El App ID es el de la aplicación Fusion 2 del usuario (plan gratuito, 20 jugadores conectados a la vez).

## Prueba hecha
Dos instancias de esta build en la misma máquina, usando las opciones de arranque de `BrawlOnlineAuto`:
- `-online-host QA994 -online-bots 1`
- `-online-join QA994`

Se jugó una partida completa (2 humanos quietos y 1 bot, cancha 0). Host y cliente terminaron con el mismo resultado: P3 primero (3 vidas, 6 KO), P2 segundo y P1 tercero.

Durante la partida, las vidas y el daño coincidieron en cada control. Las posiciones difirieron como mucho en 0,4 m.

Aún no se ha probado entre dos equipos distintos ni con personas jugando en línea, y no se ha comprobado que el modo local siga funcionando: solo se ha compilado.

Build 0.9.0 compilada sin errores con `FunadosProjectBuilder.BuildWindows`.
