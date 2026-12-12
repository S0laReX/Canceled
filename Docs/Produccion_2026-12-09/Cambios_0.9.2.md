# FUNADOS 0.9.2: predicción en línea para el cliente

En el modo en línea, quien se une a una sala ya no nota el retraso de la red al mover a su luchador. Su equipo aplica la entrada al instante y después se pone de acuerdo con el anfitrión sin tirones. El anfitrión sigue decidiendo golpes, KO y resultado. Los modos local, contra bots y de entrenamiento no cambian.

## Qué cambia al jugar
- **Respuesta inmediata del cliente.** Moverse, saltar, el doble salto, esquivar, la recuperación y empezar cualquier ataque responden en el mismo fotograma en que pulsas, como en local.
- **Golpes recibidos.** Siguen llegando del anfitrión. Mientras estás aturdido o saliendo despedido, tu luchador sigue exactamente lo que dice el anfitrión, y al recuperar el control vuelve a responder al instante.
- **El anfitrión no cambia.** Ya jugaba sin retraso.

## Cómo funciona (técnico)
- **Número de paso.** El cliente numera cada paso de simulación de su luchador (`PredictSeq`) y manda ese número con cada entrada (`NetCommand.Seq`).
- **Confirmación del anfitrión.** El anfitrión anota, por luchador, el número de la última entrada remota que ya ha simulado (`NetFighterState.AckSeq`) y lo publica con su estado.
- **Comparación en el cliente.** El cliente guarda la posición que predijo en cada paso: 128 pasos, unos 2,5 s. Cuando llega un estado del anfitrión, la compara con lo que predijo para esa misma entrada, mirando ±4 pasos alrededor. Un simple desfase de tiempo por la red no cuenta como error.
- **Reconciliación:**
  - **menos de 15 cm:** no se corrige;
  - **entre 15 cm y 1,5 m:** corrección suave. Se reparte en pocos pasos (25 % por paso) y desplaza también las posiciones guardadas, así que la misma diferencia nunca se corrige dos veces;
  - **más de 1,5 m:** salto directo al estado del anfitrión.
- **Lo que decide el anfitrión.** Daño, medidor, vidas, KO, aturdimiento, reaparición y resultado. Los golpes que la copia local de la partida haría sobre tu luchador se ignoran (`HostDecidesHitsOn`): si te dan, lo dice el anfitrión.
- **Los demás luchadores** se siguen mostrando como en la 0.9.0: se ajustan a cada paso del anfitrión.
- **Rollback completo de Fusion (modo Host con resimulación): descartado.** La simulación vive fuera del estado en red de Fusion: `CharacterController`, física de Unity, proyectiles, zonas y efectos. Resimular ticks obligaría a pasar todo ese estado a `[Networked]` y a reejecutar el combate de forma determinista. Para mover al jugador local, la predicción con reconciliación da la misma sensación de respuesta inmediata.
- **Archivos tocados:**
  - `BrawlNetState.cs`
  - `BrawlFighter.Net.cs` (historial, `StepPrediction`, `ApplyNetPredicted`)
  - `BrawlMatch.Online.cs`
  - `BrawlMatch.cs` (`AfterHostTick`, cola de golpes y versión)
  - `BrawlFighter.cs` (`ReceiveHit` y `AutopilotCommand`)
  - `BrawlNetFusion.cs`
  - `BrawlNetMatch.cs`
  - `BrawlOnlineAuto.cs`
- **Nueva opción de prueba `-online-autopilot` (cliente).** La IA de práctica juega el luchador del cliente por la misma ruta de entrada que un jugador. El cliente escribe cada 5 s una línea `FUNADOS_ONLINE prediccion` con el número de correcciones suaves, el número de saltos y la mayor corrección suave.

## Prueba hecha
Dos instancias de esta build en la misma máquina:
- `-online-host QA428 -online-bots 1`
- `-online-join QA428 -online-autopilot`

Se jugó una partida completa de 300 s en la cancha 0: P1 era el anfitrión (quieto), P2 el cliente en piloto automático y P3 un bot.
- **Resultado:** el mismo en los dos equipos. P2 primero (3 vidas), P3 segundo (3 vidas, 3 KO) y P1 tercero.
- **Predicción del cliente:** 17 704 pasos predichos, 424 correcciones suaves (unas 1,4 por segundo), 0 saltos. La mayor corrección suave fue de 1,04 m.
- **Sin errores ni excepciones** en ninguno de los dos registros.

**No se ha medido con retraso real de red:** en la misma máquina el retraso es casi cero. Con retraso, las correcciones tras un golpe serán algo mayores, y las de más de 1,5 m se convierten en salto.
