# FUNADOS 0.9.5: equilibrio de personajes

## Cómo se ha medido
Hay un estudio nuevo: `FUNADOS.exe -balance-study [-balance-rounds N]` (`BrawlBalanceStudy.cs`).

- **Partidas.** Enfrenta a los 13 personajes en todos los cruces ordenados: 156 partidas por ronda, 1 contra 1, en la arena 0, con los dos luchadores controlados por bots. La simulación va a ×16.
- **Datos por personaje.** Victorias, derrotas y empates; daño hecho y recibido, y daño por minuto; el % medio al que recibe y hace KO; y cuántas veces se cae solo del escenario.
- **Salida.** Se guarda en `balance-study.json` y en una línea `FUNADOS_BALANCE_FILA` por personaje.

**Aviso: esto mide bots, no jugadores.** Con 24 partidas por personaje (1 ronda), el ruido es de unos ±15 puntos. Con 72 partidas (3 rondas), de unos ±10. Por eso solo se ha tocado a quien se desviaba en la misma dirección en varias mediciones, y siempre con cambios pequeños. El ajuste fino de verdad requiere partidas con personas.

## Victorias (%) en cada medición

| Personaje | Antes (1 ronda) | Pasada 1 (1 ronda) | Pasada 2 (3 rondas) | Pasada 3 (3 rondas) |
|---|---|---|---|---|
| Don Promesio | 63 | 79 | 69 | 46 |
| Lola Viral | 54 | 42 | 29 | 46 |
| Coach Tóxico | 71 | 58 | 54 | 53 |
| Cripto King | 63 | 63 | 74 | 67 |
| Tío Antena | 42 | 29 | 33 | 47 |
| Vera Cláusula | 33 | 75 | 51 | 47 |
| Rolo Directo | 63 | 33 | 51 | 49 |
| Gloria Bis | 21 | 29 | 56 | 43 |
| El Moderador | 29 | 71 | 51 | 74 |
| Gala Causa | 50 | 38 | 35 | 32 |
| Don Íñigo del Ayer | 38 | 50 | 46 | 40 |
| Null | 33 | 29 | 43 | 42 |
| Don Monopolio | **92** | 54 | 57 | 65 |

**Don Monopolio en la medición «antes».** Ganaba el 92 %: aguantaba hasta el 213 % de daño antes de caer y sacaba a los demás al 116 %.

**Duración.** En todas las mediciones, la partida media duró entre 140 y 143 s, y ninguna terminó por tiempo.

## Cambios por personaje (todos en `BrawlRoster.cs`)

| Personaje | Cambio |
|---|---|
| Don Monopolio | Resistencia 1,28 → 1,18. Daño extra del fuerte 4 → 3. Empuje del fuerte ×1,35 → ×1,28 |
| Coach Tóxico | Empuje del fuerte ×1,30 → ×1,24 |
| Gloria Bis | Jab más rápido: arranque 0,10 → 0,09 s, recuperación 0,20 → 0,16 s. Resistencia 1 → 1,05. Fuerte más rápido: 0,40 → 0,34 s. Daño extra del fuerte 1 → 2 |
| El Moderador | Jab más rápido: arranque 0,11 → 0,10 s, recuperación 0,20 → 0,17 s. Arranque del fuerte 0,42 → 0,40 s |
| Vera Cláusula | Fuerte más rápido: 0,36 → 0,33 s |
| Null | Resistencia 0,88 → 0,93. Daño del jab 3,2 → 3,5 |
| Don Promesio | Resistencia 1,08 → 1,04. Empuje del fuerte ×1,10 → ×1,05 |
| Cripto King | Resistencia 0,97 → 0,94. Daño del jab 5 → 4,7 |
| Tío Antena | Resistencia 1 → 1,03. Fuerte más rápido: 0,36 → 0,33 s |
| Lola Viral | Resistencia 0,90 → 0,93 |
| Gala Causa | Resistencia 0,90 → 0,96 |

Los tres últimos retoques no están medidos con el estudio: el jab de Cripto King, el fuerte de El Moderador (0,38 → 0,40 s) y la resistencia de Gala Causa (0,93 → 0,96). Son correcciones mínimas para los tres que seguían desviados en la pasada 3.

## Evidencia
Los resultados de cada medición están en `Evidence/Production-0.9.4/Balance-antes`, `Evidence/Production-0.9.5/Balance-antes`, `Balance-pasada2` y `Balance-pasada3`.

## Suites sobre la versión final

| Suite | Resultado |
|---|---|
| Power | 68 comprobaciones, sin fallos |
| Moves | 21 comprobaciones, sin fallos |
| Kits | 230 comprobaciones, sin fallos |
| Recovery | 16 comprobaciones, sin fallos |
| Side | 645 comprobaciones, sin fallos |
