# Vera Cláusula y Rolo Directo (D05, primer par)

Versión 0.7.8, 07/12/2026. Son los dos primeros de los ocho kits futuros del GDD 2.0 §8.2. Se eligieron porque reutilizan sistemas que ya existían: trampas y proyectiles rectos.

## Aviso sobre el orden de producción

El GDD 2.0 §8 pide no producir kits nuevos hasta aceptar los cinco actuales con personas. Ese paso sigue abierto en la checklist («Aceptar los cinco kits con personas»). Estos dos kits se hicieron a petición expresa del usuario (07/12/2026), sabiendo que el orden se adelanta.

Los dos son **jugables, pero provisionales**:
- **Modelo:** usan una figura de primitivas con la silueta de su ficha.
- **Arte:** no hay modelo de producción. Generarlo con Meshy consume créditos y necesita aprobar el coste antes.
- **Equilibrio:** sin calibrar con personas.

## Vera Cláusula (ranura 5), castigo y control de espacio

| Pieza | Nombre | Implementación |
|---|---|---|
| Fuerte | Reestructuración | Barrido frontal amplio y de altura limitada: alcance 3,2 m, preparación 0,36 s. |
| Especial | Periodo de prueba | Rectángulo de 2,4 m en el suelo, a 2,6 m delante (`BrawlTrap.CreateProbation`). |
| Recuperación | Promoción horizontal | Impulso diagonal. Menos altura a cambio de más distancia (horizontal 7,5; vertical 0,85). La deriva posterior es baja (0,5). |
| Super | Salida por acuerdo | Dos ráfagas a ambos lados, de 0,6 a 5,5 m (`BrawlWaves`, `SuperStyle.TwoBursts`). La segunda llega 0,6 s después de la primera. |

**Periodo de prueba:**
- **Aviso:** se ve gris mientras se arma (0,45 s) y toma el color de su dueña cuando ya está armado.
- **Disparo:** lanza una sola ráfaga lateral al primer rival que entra y desaparece.
- **Límite:** solo hay uno activo; uno nuevo sustituye al anterior.
- **Destrucción:** cualquier golpe o proyectil rival lo rompe sin activarlo.

**Salida por acuerdo:**
- La primera ráfaga va a ras de suelo: pies del rival a menos de 0,5 m.
- La segunda va a media altura: pies entre 0,6 y 3,2 m.
- **Cómo se evita:** saltar la primera y aterrizar antes de la segunda.
- Las dos zonas se anuncian desde el inicio, cada una con una barra blanca que se vacía.

## Rolo Directo (ranura 6), zoning lineal

| Pieza | Nombre | Implementación |
|---|---|---|
| Fuerte | Corte publicitario | Remate frontal: alcance 2,7 m, preparación 0,3 s. |
| Especial | Última hora | Tarjeta recta a 9,5 m/s que dura 1 s y hace poco daño. Máximo dos: la tercera sustituye a la más antigua. Choca con lo sólido. |
| Recuperación | Conexión en directo | Impulso de alcance fijo en la dirección inicial (horizontal 6, vertical 0,95). Apenas se corrige después (0,3). |
| Super | Debate amañado | Rectángulo delante, de 0,8 a 7 m y de 2,4 m de alto (`SuperStyle.DoubleWave`). Dos oleadas separadas por una pausa de 0,68 s. |

**Debate amañado:**
- La segunda oleada sigue anunciada durante la pausa, con su barra que se vacía.
- **Cómo se evita:** salir del rectángulo antes de la segunda oleada.
- Detrás de Rolo no hay peligro.

**Reglas compartidas por los dos supers:** cada rival recibe como mucho un golpe por activación. Si se interrumpe al lanzador antes de la primera ráfaga, no queda nada pendiente.

## Resto del juego

- **Selección:** siete tarjetas en dos filas de cuatro, en las mismas columnas que las arenas.
- **Voces:** cada personaje nuevo tiene su perfil y sus frases de KO y de victoria:
  - Vera Cláusula: 205 Hz.
  - Rolo Directo: 92 Hz.
- **Bots:** usan el especial de Vera solo si no tiene un rectángulo activo.

## Verificación

- **`-kits-smoke`:** las 18 situaciones del GDD 2.0 §8.1 en los siete kits (127 comprobaciones). Cubre especial, super y recuperación al acertar, al fallar, interrumpidos, en pausa, desde una plataforma y desde el borde.
- **`-power-smoke`:** contrajuego propio de los kits nuevos (`BrawlNewKitChecks`):
  - **Rectángulo de Vera:**
    - avisa antes de armarse;
    - solo hay uno;
    - dispara una sola vez;
    - un golpe lo rompe;
    - un proyectil lo rompe.
  - **Super de Vera:**
    - ataca a ambos lados;
    - saltar a tiempo lo evita;
    - quien salta tarde recibe la segunda ráfaga.
  - **Tarjetas de Rolo:** nunca más de dos; poco daño.
  - **Super de Rolo:**
    - detrás de él es seguro;
    - la segunda oleada está anunciada y golpea;
    - salir durante la pausa la evita.
- **`-anim-smoke`:** mide las poses solo en los kits con rig y nombra los dos kits pendientes de arte.

## Pendiente

- Arte de producción para los dos (Meshy: coste por aprobar).
- Calibrar con personas los tiempos de las dos ráfagas, la pausa del debate y el rectángulo.
- Los seis kits restantes, de dos en dos:
  - Gloria Bis
  - El Moderador
  - Gala Causa
  - Don Monopolio
  - Don Íñigo del Ayer
  - Null, al final, por la puerta técnica de su marcador
