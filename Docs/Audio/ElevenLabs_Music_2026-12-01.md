# Banda sonora ElevenLabs — 01/12/2026

Se generaron nueve piezas instrumentales con ElevenLabs Music v2 mediante MCP: una para el menú y una para cada arena. Flujo de origen: https://elevenlabs.io/app/flows/8LpKXCQcLl0vTEZ8zRFV.

| Pista | Destino | Dirección musical | Tempo solicitado |
| --- | --- | --- | --- |
| Sala de espera | Menú | Electro lounge | 100 BPM |
| Neón de madrugada | Azotea Influencer | Synthwave | 118 BPM |
| Rebajas del ego | Torre Corporativa | Funk | 104 BPM |
| Debate en llamas | Estudio de Debate | Punk instrumental | 150 BPM |
| Bloque génesis | Plaza Colonial | Techno con percusión latina | 126 BPM |
| Liquidación total | Mall del Ego | Disco house | 112 BPM |
| Mercado alcista | Cumbre de la Liquidez | Trance melódico | 136 BPM |
| Reloj detenido | Palacio del Privilegio | Barroco electrónico | 92 BPM |
| Ventanilla única | Centro de Cumplimiento | Jazz lounge | 86 BPM |

Los prompts pidieron ausencia de voz, letra, introducción y cierre, con espacio para diálogos y golpes. Se incorporó una toma por destino; algunas variantes adicionales no se iniciaron por el límite del plan, sin impedir completar las nueve pistas.

`Tools/prepare_elevenlabs_music.py` prepara los originales como WAV mono PCM de 22050 Hz en `Assets/Resources/FunadosAudio/music-0.wav` a `music-8.wav`. Cada bucle tiene la duración de 16 compases al tempo solicitado (aproximadamente 26–45 segundos), con mezcla de la cola al comienzo y suavizado de 2 ms en la unión. El tempo solicitado no equivale a una medición del tempo real de la interpretación generada. Se normalizó a RMS 0,17 con pico máximo 0,9, manteniendo los niveles existentes de música, voces y efectos.

`BrawlAudio` carga copias propias de las nueve pistas al iniciar. El menú y cada arena conservan su correspondencia y el control de volumen Música. La síntesis original queda como respaldo si falta un archivo. La reproducción no requiere conexión ni clave de ElevenLabs.

Validación: `unity run D:\Funados --timeout 300 -- -executeMethod ElevenLabsAudioValidation.RunMusic -nographics`. Comprueba la carga real, formato, duración, niveles, unión del bucle y asignación de las ocho arenas y el menú. Evidencia en `Evidence/ElevenLabs-Music-2026-12-01`. La escucha subjetiva y la mezcla durante una partida requieren revisión humana. Los ejecutables existentes no se regeneran con este cambio.

El inventario JSON adjunto registra prompts, identificadores de generación y modelo; documenta procedencia sin asignar una licencia nueva ni acreditar el plan comercial de la cuenta.
