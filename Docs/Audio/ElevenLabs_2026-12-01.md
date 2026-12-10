# Audio de ElevenLabs — 01/12/2026

Se incorporaron 15 frases habladas en español (KO, súper y victoria para los cinco kits) y siete efectos: golpe ligero, golpe fuerte, remate descendente, esquiva, lanzamiento, recuperación y KO.

Generados mediante el MCP de ElevenLabs Creative Studio, en el flujo https://elevenlabs.io/app/flows/vRfUReN3uBB0HajkRxBq. El inventario JSON adjunto registra modelo, voz, prompt e identificador de la toma utilizada. El servicio también conserva las variantes no incorporadas.

Los WAV son mono PCM de 44,1 kHz, con picos máximos de 0,8 en voces y 0,9 en efectos. Se recortó el silencio inicial y se aplicaron fundidos cortos; los efectos tienen una duración limitada para los eventos de combate. `Tools/prepare_elevenlabs_audio.py` permite repetir la preparación desde los MP3 originales y el manifiesto de descarga guardados en `Evidence/ElevenLabs-2026-12-01`.

`BrawlAudio` carga los archivos desde Resources y mantiene copias propias en su caché. Los subtítulos, el orden de prioridad de las frases y los controles de volumen continúan por sus rutas existentes. Los combos elevan el tono por remuestreo sin modificar la fuente compartida. Si falta un archivo, se usa la síntesis de respaldo. Los archivos no necesitan red ni una clave de ElevenLabs durante la partida.

La validación del editor se ejecuta con `unity run D:\Funados --timeout 300 -- -executeMethod ElevenLabsAudioValidation.Run -nographics`. Comprueba la importación, niveles, carga real del audio y las 15 variantes de tono para combos. No sustituye una escucha y prueba de mezcla durante una partida.

Este registro documenta la procedencia; no asigna una licencia nueva ni acredita el plan comercial de la cuenta de ElevenLabs.
