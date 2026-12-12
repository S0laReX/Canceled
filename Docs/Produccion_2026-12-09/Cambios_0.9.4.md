# FUNADOS 0.9.4: arreglos tras las 23 suites de la 0.9.3

Las 23 suites se pasaron sobre la 0.9.3 la noche del 12/12/2026. Pasaron 19; fallaron Moves, Kits, Side y SoakShort. Esta versión corrige los cuatro casos.

## Juego: el arrastre de lanzamiento ya no es todo o nada
En la 0.9.3, cualquier golpe que lanzaba dando vueltas (fuerza ≥ 40 % del máximo) recibía el arrastre completo: `empuje × 0,04` s de vuelo con poco rozamiento y sin poder actuar. Esto tenía dos efectos no deseados:
- **D03 (hitstun en combo).** El aturdimiento mínimo que impone el arrastre no bajaba con los golpes repetidos, así que el segundo golpe de un combo aturdía igual que el primero.
- **Supers de dos golpes.** El super de Vera Cláusula (*Salida por acuerdo*, dos ráfagas) sacaba al rival de la cancha desde el 0 %.

Ahora el arrastre:
- **Entra de forma gradual.** Va de cero en el umbral de vueltas (fuerza 0,40) a completo con fuerza 0,75, que es la de un fuerte de empuje 21 a mucho daño.
- **Baja con la escala de combo D03**, igual que el aturdimiento: ×0,8 en el segundo golpe, ×0,64 en el tercero…

Los golpes fuertes a mucho daño, que eran el motivo de la 0.9.3, siguen recibiendo el arrastre completo.

## Pruebas
- **Kits / Side: super de Rolo Directo.** *Debate amañado* (dos oleadas) empuja al muñeco de prueba fuera del borde con un 22 % de daño. El muñeco no intenta volver, así que cae, y el laboratorio lo reaparece con el daño a cero antes de que la prueba lo leyera. Ahora las pruebas de «acierto» y «pausa» guardan el daño más alto que alcanza el rival durante la espera; la prueba de plataforma ya lo hacía.
- **SoakShort.** La sesión corta (2 min) convertía el ruido del recolector de basura en una pendiente de memoria: +1,3 MB de memoria gestionada se leían como +6,3 MB/10 min, mientras el proceso perdía 5 MB. Ahora la pendiente solo cuenta cuando la memoria gestionada ha crecido al menos 3 MB.
- **Registro.** En las pruebas automáticas, cada caída del muñeco en el laboratorio deja una línea `FUNADOS_LAB_RINGOUT`.

## Resultado
Se repitieron las suites afectadas sobre la 0.9.4:

| Suite | Resultado |
|---|---|
| Power | 68 comprobaciones, sin fallos |
| Moves | 21 comprobaciones, sin fallos |
| Kits | 230 comprobaciones, sin fallos |
| Recovery | 16 comprobaciones, sin fallos |
| Side | 645 comprobaciones, sin fallos |
| SoakShort | 6 comprobaciones, sin fallos |

Las otras 17 suites ya pasaban en la 0.9.3, y estos cambios no las afectan.
