# Audio de ElevenLabs: 10/12/2026 (0.8.4)

Con este lote se graba todo lo que quedaba pendiente de la 0.8 (`Pendiente_ElevenLabs_0.8.md`). Lo generó Claude con el MCP de ElevenLabs Creative Studio, con una toma por archivo. Ya no queda audio sintetizado en las voces ni en la música; la síntesis solo sigue de respaldo por si falta un archivo.

## Voces: 24 frases (personajes 5 a 12)

Se usó el modelo `eleven_v4` con voces de catálogo de la biblioteca. No se clonó ni se imitó a nadie. Flujo: https://elevenlabs.io/app/flows/giAj9nC1B0Wk5lM4dZGI.

| Personaje | Voz de catálogo | KO / super / victoria |
| --- | --- | --- |
| 5 Vera Cláusula | Luisa | «¡Esto quedará en tu expediente!» / «¡Salida por acuerdo!» / «Gracias por su colaboración.» |
| 6 Rolo Directo | Anselmo - Blustery and Comic | «¡Volvemos después de la pausa!» / «¡Debate amañado!» / «Y eso es todo por hoy.» |
| 7 Gloria Bis | Engracia - Sassy and Theatrical | «¡Nadie aplaude mi salida!» / «¡Ovación obligatoria!» / «Otra más, que el público lo pide.» |
| 8 El Moderador | Jack - Deep Voice | «¡Contenido no disponible!» / «¡Archivo definitivo!» / «Debate cerrado.» |
| 9 Gala Causa | Maite - Bubbly and Impish | «¡Esto no era para la foto!» / «¡Presencia total!» / «Ya lo subí con su etiqueta.» |
| 10 Don Íñigo del Ayer | Ezequiel - Magical, Wise & Mysterious | «¡Qué vulgaridad, la gravedad!» / «¡Cuestión de linaje!» / «Satisfacción obtenida.» |
| 11 Null | Alan | «¡Error cuatrocientos cuatro!» / «¡Reinicio del relato!» / «Sistema restaurado.» |
| 12 Don Monopolio | Gaspar - Raspy, Grumpy Spanish Man | «¡Llamen a mis abogados!» / «¡Compra del entorno!» / «Esta arena ya es mía.» |

Cada frase lleva una etiqueta de interpretación de v4 (por ejemplo `[annoyed]` o `[haughty]`). Las etiquetas no se leen en voz alta. Los WAV son mono PCM a 44,1 kHz, con pico 0,8, el silencio inicial recortado y un fundido de entrada de 3 ms. Duran entre 1,4 y 2,9 s.

## Música: 9 pistas instrumentales

Se usó ElevenLabs Music v2 en modo instrumental, con una duración fijada en cada pista: 16 compases al tempo pedido más unos 4 s de cola. Flujo: https://elevenlabs.io/app/flows/mWCkCTe6xTUzBvC8y3wh.

| Archivo | Nombre | Uso | Dirección | Tempo |
| --- | --- | --- | --- | --- |
| music-9 | Filtro brillante | Azotea Influencer (alternativa) | Hyperpop electrónico | 128 BPM |
| music-10 | Junta extraordinaria | Torre Corporativa (alt.) | Big band funk | 110 BPM |
| music-11 | Réplica en directo | Estudio de Debate (alt.) | Rock garage | 156 BPM |
| music-12 | Cumbia del bloque | Plaza Colonial (alt.) | Cumbia electrónica | 100 BPM |
| music-13 | Escaparate de neón | Mall del Ego (alt.) | City pop | 116 BPM |
| music-14 | Liquidez infinita | Cumbre de la Liquidez (alt.) | Drum and bass | 172 BPM |
| music-15 | Gala del linaje | Palacio del Privilegio (alt.) | Clavecín y cuerdas épicas | 96 BPM |
| music-16 | Trámite en bossa | Centro de Cumplimiento (alt.) | Bossa nova | 90 BPM |
| music-17 | Podio | Resultados | Fanfarria orquestal cómica | 120 BPM |

`Tools/prepare_elevenlabs_music.py` corta cada pista a 16 compases y funde la cola sobre el inicio. Las deja en WAV mono a 22.050 Hz, con RMS 0,17 y pico máximo 0,9, igual que music-0…8. Las uniones del bucle quedaron en 0,00000. El tempo indicado es el que se pidió; no se midió el tempo real de cada pista.

## Repetir la preparación

```
python Tools/prepare_elevenlabs_audio.py Evidence/ElevenLabs-2026-12-10/voices.json Evidence/ElevenLabs-2026-12-10
python Tools/prepare_elevenlabs_music.py Evidence/ElevenLabs-2026-12-10/music.json Evidence/ElevenLabs-2026-12-10
```

Los dos scripts aceptan ahora un segundo argumento opcional: la carpeta de evidencias que contiene `originals/`. Si se omite, usan la del 01/12/2026. Los MP3 originales y los informes `audio-report.json` y `music-report.json` están en `Evidence/ElevenLabs-2026-12-10`.

## Coste y licencia

El lote consumió unos 5.800 créditos de una cuenta de ElevenLabs con plan gratuito: 4.965 la música y 819 las voces. Ese plan no incluye licencia comercial del audio; antes de publicar el juego hay que regenerarlo o licenciarlo con un plan de pago. Este registro documenta la procedencia y no asigna ninguna licencia.

Solo se compiló, sin suites, por decisión del usuario. La escucha de mezcla durante la partida sigue pendiente.
