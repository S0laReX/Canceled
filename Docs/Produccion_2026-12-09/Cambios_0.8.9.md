# FUNADOS 0.8.9: arreglos en las mecánicas de golpe

Revisión del código de golpes: inicio de ataque, combos, cajas de golpe laterales, línea de visión, fichas de golpe, cola de impactos y proyectiles. Se encontraron y arreglaron tres fallos:

1. **Golpes al lado equivocado (vista lateral, teclado y ratón).** El lado del cursor siempre decidía hacia dónde miraba el luchador, aunque caminaras hacia el otro lado. Si caminabas hacia un rival con el ratón detrás, el golpe salía al vacío.
   - Ahora manda la dirección en la que caminas.
   - Quieto, el luchador sigue mirando hacia el ratón.
   - Cambio en `BrawlFighter.Tick`.
2. **Las plataformas finas bloqueaban los golpes cuerpo a cuerpo.** La comprobación de línea de visión chocaba con las plataformas de un solo sentido. El golpe hacia arriba no alcanzaba a quien estaba sobre la plataforma, y el aéreo hacia abajo tampoco alcanzaba a quien estaba debajo de ella.
   - Ahora solo bloquea el escenario sólido.
   - Nuevos `BrawlFighter.SightBlocked` y `BrawlArena.IsOneWay`.
3. **Los proyectiles morían contra las plataformas finas.** Les pasaba, por ejemplo, a las etiquetas en abanico de Lola o a la moneda de Monopolio.
   - Ahora atraviesan esas plataformas, igual que los luchadores al saltar.
   - Las paredes y los suelos sólidos siguen parándolos o haciéndolos rebotar.
   - Cambio en `BrawlProjectile`.

Sin cambios: el daño, el retroceso, los combos, el tiempo de aturdimiento y la congelación de impacto. Los revisé y están bien.

Build 0.8.9 compilada sin errores; no se ha jugado.
