# FUNADOS 0.8.7: modelos de Don Promesio y Don Monopolio, y más calidad visual

## Modelos (`BrawlRoster`)
- **Don Promesio** (ID interno Don Decreto) usa ahora el modelo del joven de traje azul: `Smirking_Tycoon`.
- **Don Monopolio** usa ahora el modelo del viejo canoso de traje negro: `The_Dapper_Tycoon`.
- **Cripto King** se queda con el modelo de Meshy que antes llevaba Don Monopolio (`Don_Monopolio`: chistera y bigote). Es provisional: puede generarse uno propio con Meshy, unos 15 créditos.
- Los kits, voces, IDs y GUID no cambian.

## Calidad
- **Texturas de los luchadores:**
  - compresión de alta calidad (BC7) en lugar de la normal;
  - filtrado trilineal con anisotropía 8;
  - `CharacterArtSetup` lo aplica en cada importación.
- **Retratos (selección y tarjetas de combate):**
  - 512 px en lugar de 256;
  - MSAA 8 y mipmaps;
  - iluminación de tres puntos: principal, relleno frío y contraluz.

La build 0.8.7 compila sin errores (CHARACTER_ART_READY 13). No se ha jugado ni revisado a ojo.
