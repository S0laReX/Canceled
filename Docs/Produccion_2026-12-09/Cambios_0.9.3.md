# FUNADOS 0.9.3: los golpes fuertes vuelven a sacar de la cancha

## El fallo
En la prueba en línea de la 0.9.2, los dos luchadores de IA pasaron del 750 % de daño sin perder ninguna vida. Solo caía el jugador quieto, que no intenta volver.

No era un fallo del modo en línea, sino de la física de los golpes en vista lateral:
- El empuje de un golpe tiene un tope (`maxKnockback` = 28). Ese tope se alcanza a mitad de partida, y desde ahí más daño ya no empuja más.
- En el aire, la velocidad horizontal se frenaba a 1,9 por segundo. Con el empuje máximo, el luchador recorría como mucho unos 14 m desde el punto del golpe.
- El límite lateral de KO está a 22 m del centro, y la elevación máxima (16, con gravedad 25) sube unos 5 m, cuando el techo está a 20.
- Sobre todo: tras un golpe fuerte el aturdimiento duraba solo 0,32 s, y la IA usaba la recuperación en cuanto terminaba. La recuperación sustituye toda la velocidad del luchador, así que cortaba el vuelo en seco. Un registro de la partida lo confirmó: los golpes fuertes que recibían (empuje 21) se quedaban en nada.

Resultado: un luchador que intentaba volver a la cancha nunca salía por los lados ni por arriba, tuviera el daño que tuviera.

## El arreglo
**Arrastre de lanzamiento** (`launchCarry` en `BrawlFighter`):
- Tras un golpe que lanza dando vueltas (fuerza ≥ 40 % del máximo, solo en vista lateral), el luchador vuela con poco rozamiento: 0,5/s en vez de 1,9/s.
- Dura `empuje × 0,04` s. Con el empuje máximo son 1,1 s.
- Durante ese tiempo el luchador sigue aturdido: no puede recuperarse, saltar ni esquivar hasta que termina el vuelo. Los golpes más débiles no cambian.
- Se corta al perder una vida o al reaparecer.

Distancia horizontal aproximada desde el punto del golpe:

| Empuje | Antes | Ahora |
|---|---|---|
| 12 | 6 m | 10 m |
| 18 | 9 m | 17 m |
| 28 (máximo) | 14 m | 32 m |

Así, con daño alto un golpe fuerte saca de la cancha desde cualquier punto, y a daño medio solo cerca del borde. Los golpes débiles (menos del 40 % del empuje máximo) y sus combos no cambian.

**En línea:** el anfitrión envía el arrastre restante en `NetFighterState.LaunchCarry`, para que el cliente vuele igual.

## Prueba
Sin suites, por decisión del usuario. Se compiló y se jugó una partida en línea con dos instancias en la misma máquina (`-online-autopilot`, 1 bot, cancha 0), igual que en la 0.9.2:
- **Antes (0.9.2):** los dos luchadores de IA acabaron con 552 % y 655 % de daño y sus 3 vidas.
- **Ahora:** caen entre unos 110 % y 230 % de daño. P2 ganó con 1 vida y 6 KO y P3 quedó segundo con 2 KO. La partida terminó a falta de unos 100 s.
- Anfitrión y cliente terminaron con el mismo resultado y sin excepciones. Predicción del cliente: 220 correcciones suaves (la mayor de 0,91 m) y 1 salto.
