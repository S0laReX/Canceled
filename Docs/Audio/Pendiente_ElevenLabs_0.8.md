# Audio de ElevenLabs pendiente tras la 0.8

**Hecho el 10/12/2026 (0.8.4):** se grabaron los 33 archivos de esta lista. Ver `ElevenLabs_2026-12-10.md`. Lo que sigue se conserva como historial.

Ya grabado (01/12/2026, Codex): música 0–8 (menú y 8 arenas), 7 efectos y las voces de los personajes 0–4.
Falta lo que se añadió en la 0.8.x. Los archivos van a `Assets/Resources/FunadosAudio/` con estos nombres exactos, y `BrawlAudio` los carga solos; lo que falte sigue sintetizado.

## Voces: 24 frases (8 personajes × KO, super y victoria)
Formato igual que las existentes: WAV mono 44,1 kHz, pico 0,8, silencio inicial recortado (`Tools/prepare_elevenlabs_audio.py`). Voces de catálogo, sin clonar ni imitar a personas reales.

| Archivo | Personaje (voz sugerida) | Frase |
|---|---|---|
| voice-ko@5 / voice-super@5 / voice-win@5 | Vera Cláusula: mujer adulta, abogada fría y precisa | «¡Esto quedará en tu expediente!» / «¡Salida por acuerdo!» / «Gracias por su colaboración.» |
| voice-ko@6 / voice-super@6 / voice-win@6 | Rolo Directo: hombre, presentador de TV enérgico | «¡Volvemos después de la pausa!» / «¡Debate amañado!» / «Y eso es todo por hoy.» |
| voice-ko@7 / voice-super@7 / voice-win@7 | Gloria Bis: mujer, diva pop teatral | «¡Nadie aplaude mi salida!» / «¡Ovación obligatoria!» / «Otra más, que el público lo pide.» |
| voice-ko@8 / voice-super@8 / voice-win@8 | El Moderador: hombre grave, autoritario y seco | «¡Contenido no disponible!» / «¡Archivo definitivo!» / «Debate cerrado.» |
| voice-ko@9 / voice-super@9 / voice-win@9 | Gala Causa: mujer joven, activista de redes, rápida | «¡Esto no era para la foto!» / «¡Presencia total!» / «Ya lo subí con su etiqueta.» |
| voice-ko@10 / voice-super@10 / voice-win@10 | Don Íñigo del Ayer: hombre maduro, aristócrata antiguo y altivo | «¡Qué vulgaridad, la gravedad!» / «¡Cuestión de linaje!» / «Satisfacción obtenida.» |
| voice-ko@11 / voice-super@11 / voice-win@11 | Null: voz andrógina, joven, irónica y digital | «¡Error cuatrocientos cuatro!» / «¡Reinicio del relato!» / «Sistema restaurado.» |
| voice-ko@12 / voice-super@12 / voice-win@12 | Don Monopolio: hombre anciano, magnate ronco y lento | «¡Llamen a mis abogados!» / «¡Compra del entorno!» / «Esta arena ya es mía.» |

La frase del super es «¡» + nombre del super + «!» (`BrawlVoices.Text`), con los nombres de `BrawlRoster` (comprobados el 09/12/2026).

## Música: 9 pistas instrumentales
Formato igual que music-0…8: WAV mono 22050 Hz, bucle de 16 compases sin cortes, RMS 0,17, pico 0,9 (`Tools/prepare_elevenlabs_music.py`). Sin voz, letra, intro ni final.

| Archivo | Uso | Dirección | Tempo |
|---|---|---|---|
| music-9 | Azotea Influencer (alternativa) | Hyperpop electrónico | 128 BPM |
| music-10 | Torre Corporativa (alt.) | Big band funk con metales | 110 BPM |
| music-11 | Estudio de Debate (alt.) | Rock garage | 156 BPM |
| music-12 | Plaza Colonial (alt.) | Cumbia electrónica | 100 BPM |
| music-13 | Mall del Ego (alt.) | City pop | 116 BPM |
| music-14 | Cumbre de la Liquidez (alt.) | Drum and bass | 172 BPM |
| music-15 | Palacio del Privilegio (alt.) | Clavecín y cuerdas épicas | 96 BPM |
| music-16 | Centro de Cumplimiento (alt.) | Bossa nova burocrática | 90 BPM |
| music-17 | Podio (resultados) | Fanfarria orquestal triunfal y cómica | 120 BPM |
