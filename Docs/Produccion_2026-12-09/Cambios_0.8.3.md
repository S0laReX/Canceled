# FUNADOS 0.8.3: interfaz arcade en main

- La interfaz arcade de Codex (commit c1c3eec de `codex/arcade-elevenlabs`) pasa a `main` sobre la 0.8.2:
  - Menús, selección, HUD de combate, cuenta atrás y resultados.
  - Fuentes Bangers y Barlow Condensed (OFL).
  - Colores de jugador rojo/azul.
- Audio de ElevenLabs incluido en el mismo commit:
  - 9 músicas: menú y arenas originales.
  - 7 efectos de combate.
  - Las frases de KO, super y victoria de los 5 personajes originales.
  - Lo que no tiene grabación (músicas alternativas, podio y voces de los 8 personajes nuevos) sigue sintetizado.
- Adaptaciones a la 0.8.x:
  - **Selección:** 13 tarjetas en dos filas (7 + 6), en el orden del GDD. Sin atuendos: el contador de aspecto desaparece y volver a pulsar un personaje ya no cambia de aspecto.
  - **Rivales:** clic para el siguiente; clic derecho o ← → para el anterior o el siguiente.
  - **Ficha del elegido:** nombre, rol, fortaleza, número de golpes del combo, fuerte, especial y super.
  - **Tarjeta de combate:** muestra EN EL BORDE y SIN RECUPERACIÓN, y la barra de super pulsa cuando está lista.
  - **Resultados:** el ganador lleva su frase de victoria.
  - **Efectos grabados:** se reproducen con el tono propio de cada personaje.
- Solo compilado, sin suites por decisión del usuario. Las comprobaciones de HUD de la rama arcade pueden necesitar ajuste para 13 personajes.
