# Efectos de sonido de ElevenLabs (10/12/2026, 0.8.5)

Se generaron 30 efectos con ElevenLabs Sound Effects v2 (`eleven_text_to_sound_v2`, `prompt_influence` 0,5) a través del MCP, en el flujo `S8UxjM8SyBKM3wWP3ZXo`. Cada prompt pide un efecto aislado, sin voz, música ni ambiente.

## Comunes

| Archivo | Cuándo suena | Prompt |
|---|---|---|
| `swing` | golpe básico (jab) | Quick light cartoon punch whoosh through the air, short and snappy, no impact. |
| `swing-heavy` | golpe fuerte | Heavy powerful punch swing whoosh, deep and fast, no impact. |
| `jump` | salto desde el suelo y desde el borde | Light springy cartoon jump, quick bouncy whoosh upward. |
| `jump-air` | doble salto en el aire | Mid-air double jump, airy spinning flip whoosh with a soft sparkle. |

Cada personaje los oye con su propio tono (`Kit.SoundPitch`), igual que antes.

## Por personaje

`special@N` suena al activarse el especial del personaje N y sustituye a los antiguos `swing` y `trap` compartidos. `super@N` sustituye al tono sintetizado de `super` y suena bajo la frase del personaje.

| N | Personaje | Especial | Súper |
|---|---|---|---|
| 0 | Don Decreto | Heavy official rubber stamp slam followed by a stiff cardboard sign whooshing forward. | Huge official gavel slam with an orchestral brass hit and a deep impact boom. |
| 1 | Lola Loop | Three rapid bright digital notification pops fired in quick succession with a cartoon whoosh. | Explosion of dozens of notification pings and a glittery digital burst. |
| 2 | Coach Tóxico | Heavy gym dumbbell clank and a fast forward dash whoosh with a sneaker squeak. | Massive ground pound shockwave rumble with heavy weight plates crashing. |
| 3 | Cripto King | Shiny metallic coin flick with a digital sparkle chime. | Large bubble inflating and stretching, then popping with a shower of coins. |
| 4 | Tío Antena | Radio static burst and buzzing antenna interference warble. | Rising sci-fi radar sweep and a powerful signal beam zap. |
| 5 | Vera Cláusula | Stack of paper forms slapped on a desk and an office stapler click. | Two powerful paper shredder bursts and a heavy door slam. |
| 6 | Rolo Directo | Short generic breaking-news synth sting swoosh with a card flick. | Two booming studio sound waves with a dramatic broadcast stinger and feedback whoosh. |
| 7 | Gloria Bis | Bright sustained synth note with a pop sparkle shimmer. | Resonant sonic ring boom with a cymbal swell and sparkling chimes. |
| 8 | El Moderador | Heavy electronic lock buzzer and a metal barrier clamping down. | Heavy metal filing cabinet drawer slamming shut with a reverb boom and a censor buzz. |
| 9 | Gala Causa | Camera shutter click with a flash charging whine. | Rapid burst of many camera flashes and shutter clicks. |
| 10 | Don Íñigo del Ayer | Rapier sword swish and a quick fencing lunge footstep on a wooden floor. | Powerful long rapier thrust with a sharp metallic ring and whoosh. |
| 11 | Null | Digital rewind glitch, reverse tape whoosh with computer bleeps. | Computer shutdown then reboot, glitchy digital implosion and a power-up chime. |
| 12 | Don Monopolio | Heavy gold coin flipped high with a ringing metallic spin. | Cash register cha-ching followed by a flurry of contract papers and a heavy coin cascade. |

## Preparación

```
python Tools/prepare_elevenlabs_audio.py Evidence/ElevenLabs-Sfx-2026-12-10/sfx.json Evidence/ElevenLabs-Sfx-2026-12-10
```

Salida: mono, 44,1 kHz, pico 0,9 y silencio inicial recortado. Los golpes y saltos se recortan a 0,35–0,5 s con un fundido de salida. Originales e informe en `Evidence/ElevenLabs-Sfx-2026-12-10`. Ajustes de importación iguales a `hit-light`.

## Coste y licencia

Costó unos 125 créditos (de 2 a 6 por efecto). Se usó el mismo plan gratuito, que **no incluye licencia comercial**: antes de publicar hay que regenerarlos o licenciarlos.

No se escucharon en partida: solo se compiló.
