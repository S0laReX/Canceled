# FUNADOS 0.9.6: objetos 3D en las canchas 5 a 8

Mall del Ego, Cumbre de la Liquidez, Palacio del Privilegio y Centro de Cumplimiento usaban de fondo cubos de color de Unity. Ahora usan modelos 3D de Meshy, como las otras cuatro canchas.

## Objetos (Meshy 7.1, 16 modelos, 480 créditos)

| Cancha | Objetos |
|---|---|
| Mall del Ego | Fachada de tienda con letrero de neón, escalera mecánica, maniquí haciéndose un selfi, montón de bolsas de compra |
| Cumbre de la Liquidez | Cohete de cartón, torre de monedas, atril con gráfica de bolsa, globo de luna |
| Palacio del Privilegio | Reloj de pie parado, trono, tapiz con escudo de bolsa de dinero, busto de mármol |
| Centro de Cumplimiento | Ventanilla de atención, torre de carpetas, dispensador de turnos, sello gigante |

- **Archivos.** Los modelos están en `Assets/FunadosProduction/Environments/<Cancha>/Models` y siguen la misma convención que las demás canchas.
- **Peso.** Meshy entregó entre 100 000 y 3 millones de triángulos por modelo. Se reducen en local a 30 000 con Blender, lo que deja cada archivo en torno a 1 MB.
- **Prefabs.** El menú `FUNADOS/Escenarios/Armar objetos de fondo de las canchas 5-8` (`StageBatch.CatalogueProps`) crea un prefab de 1 m de alto por modelo y los registra en `BetaBalance.asset`, en el campo nuevo `sceneryProps`.

## Juego
- **Colocación.** `BrawlArena` coloca los objetos al montar la cancha. Van detrás del plano de juego, sin colisión y sin sombras.
- **Respaldo.** Si falta algún modelo de una cancha, esa cancha vuelve entera a los bloques grises.
- **Legibilidad (GDD §9).** Los objetos se oscurecen un poco para que los luchadores sigan resaltando.
  - Las figuras humanas, como el maniquí, van en los extremos, para que no se confundan con un luchador.
  - Las ventanillas se bajan y se oscurecen, para que su mostrador no parezca una repisa.
- **Sin cambios.** La forma de las canchas y sus colisiones no cambian.

## Pruebas
- Las suites Side, Arena, Camera, ArenaStress, Perf y Read pasan sobre la 0.9.6.
- Las capturas `stage-4.png` a `stage-7.png` están en `Evidence/Production-0.9.6/Side`.
- En la primera pasada, Perf dio una punta aislada de 120 ms en Plaza Colonial, una cancha que no cambia en esta versión. Al repetirla pasó.
