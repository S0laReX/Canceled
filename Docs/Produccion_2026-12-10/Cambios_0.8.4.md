# FUNADOS 0.8.4: audio de ElevenLabs completo

- Se grabó con ElevenLabs (vía MCP) todo el audio que seguía sintetizado:
  - **24 frases de voz:** KO, super y victoria de los personajes 5 a 12, con voces de catálogo y sin clonación.
  - **9 músicas instrumentales:** las versiones alternativas de las ocho arenas (`music-9`…`music-16`) y el podio de resultados (`music-17`).
- Los archivos están en `Assets/Resources/FunadosAudio/`, en el mismo formato que los existentes. `BrawlAudio` y `BrawlMusic` los cargan sin cambios de código; la síntesis queda solo de respaldo.
- `Tools/prepare_elevenlabs_audio.py` y `Tools/prepare_elevenlabs_music.py` aceptan ahora la carpeta de evidencias como segundo argumento.
- Procedencia: `Docs/Audio/ElevenLabs_2026-12-10.md` (y los dos JSON). Originales e informes en `Evidence/ElevenLabs-2026-12-10`. Créditos en `Docs/Licencias/CREDITOS.md`.
- Se generó con un plan gratuito de ElevenLabs, que no da licencia comercial. Antes de publicar hay que regenerarlo o licenciarlo.
- Solo se compiló, sin suites, por decisión del usuario. Falta escuchar la mezcla en partida.
