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

## 0.8.8: Don Promesio seguía viéndose viejo
- **Causa:** el rig `Art/Rigs/Smirking_Tycoon` venía de la rama de Codex (0.8.2) y contenía la malla y la textura del viejo (`The_Dapper_Tycoon`). Por eso, en la 0.8.7, Don Promesio, y antes Cripto King, se veían como el viejo.
- **Arreglo:**
  - Se rehízo el rig a partir del modelo real del joven de traje azul con `Tools/rig_automatico.py`: 22 huesos y 14 116 vértices, todos con peso.
  - Se borró `Rigs/Smirking_Tycoon/Smirking_Tycoon_Albedo.png`, así que ahora usa su textura propia.
- Se revisaron los otros cuatro rigs originales (Pink_Pop_Princess, Turbo_Max, Tin_Foil_Fred, Victoria_Vexley) y están bien.
- La build 0.8.8 compila sin errores (CHARACTER_ART_READY 13).
