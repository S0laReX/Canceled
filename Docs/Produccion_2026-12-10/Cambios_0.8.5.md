# FUNADOS 0.8.5: efectos de sonido de ElevenLabs

- 30 efectos grabados con ElevenLabs Sound Effects v2 (vía MCP), en `Assets/Resources/FunadosAudio/`:
  - **Golpes:** `swing` para el básico y `swing-heavy` para el fuerte. Antes todos los ataques sonaban igual.
  - **Saltos:** `jump` desde el suelo y `jump-air` para el doble salto.
  - **Especiales:** `special@0`…`special@12`, uno por personaje. Sustituyen a los antiguos `swing` y `trap` compartidos. Decreto exprés, Ola de hate y Token rebote, que antes no sonaban, ahora suenan.
  - **Súper:** `super@0`…`super@12`, uno por personaje, en lugar del tono sintetizado. La frase del personaje sigue sonando encima.
- Código:
  - `BrawlAudio.HasRecorded` comprueba si existe la grabación. `BrawlAudio.Play("super", personaje, …)` elige `super@N`.
  - `BrawlFighter.SpecialSound` reproduce `special@N`; si falta el archivo, suena el efecto anterior.
- `Tools/prepare_elevenlabs_audio.py`: añade límites de duración para golpes y saltos.
- Procedencia en `Docs/Audio/ElevenLabs_Sfx_2026-12-10.md`; créditos en `Docs/Licencias/CREDITOS.md`. Plan gratuito, sin licencia comercial.
- Solo se compiló (0 errores), sin suites. Falta escuchar la mezcla en partida.
