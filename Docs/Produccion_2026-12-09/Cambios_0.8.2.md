# FUNADOS 0.8.2: animaciones para los 13 personajes

## Qué cambia
- Todos los personajes se animan con clips de Mixamo sobre un esqueleto Humanoid. Antes ninguno de los 13 los usaba en esta línea: el trabajo de clips de Mixamo (D01) se había quedado en la rama sin fusionar `claude/project-progress-check-7e75cd`.
- 14 clips compartidos: reposo, correr, frenar, girar, saltar, caer, aterrizar, golpe, ascendente, fuerte, aéreo, esquiva, recibir y lanzado.
- Cada especial elige el clip según lo que hace:
  - Embestida: el golpe fuerte.
  - Lanzamientos (plato, token, tarjeta, moneda): un golpe de lanzamiento.
  - Objetos que se colocan (emisor, foto, zona, formularios): agacharse.
  - Nota y etiquetas: brazos arriba.
  - Restaurar: un giro.
- Supers: los frontales usan el golpe fuerte, las ondas de suelo se agachan y las de área levantan los brazos.
- Nuevos estados animados:
  - Colgado del borde: los brazos apuntan al borde sobre el clip.
  - Caída indefensa: clip de lanzado a cámara lenta. También tienen pose propia en el auto-rig de respaldo.

## Rigs
| Personaje | Rig | Origen |
|---|---|---|
| Don Decreto | The_Dapper_Tycoon | Mixamo, clips propios (rama D01) |
| Lola Loop | Pink_Pop_Princess | rig de Meshy con plantilla Mixamo (rama D01) |
| Coach Tóxico | Turbo_Max | Mixamo (rama D01) |
| Cripto King | Smirking_Tycoon | rig de Meshy con plantilla Mixamo (rama D01) |
| Tío Antena | Tin_Foil_Fred | Mixamo (rama D01) |
| Vera Cláusula | Victoria_Vexley | Mixamo (rama D01) |
| Gloria Bis, El Moderador, Gala Causa, Don Íñigo, Null, Rolo, Don Monopolio | Ruby_Starlight, Commander_Vex, Neon_Rebel, The_Regal_Duelist, Neon_Mischief, Rolo_Directo, Don_Monopolio | `Tools/rig_automatico.py` en Blender (0.8.2), sin coste |

## Herramienta nueva
`Tools/rig_automatico.py` hace esto:
- Estima las articulaciones por la silueta, en pose A o en pose T.
- Crea la armadura con nombres de Mixamo.
- Aplica los pesos automáticos de Blender. Si fallan, usa pesos suaves por distancia; eso pasó con Don Íñigo, que tiene piezas sueltas.
- Después, `limpiar_rig_mixamo.py` lo deja a 1,78 m con un máximo de 4 pesos por vértice y renderiza poses extremas para revisarlo.

## Límites
- **Clips compartidos:** todos se mueven con los mismos clips. Animaciones propias por personaje y por poder piden clips nuevos de Mixamo.
- **Rigs automáticos:** los rigs de Blender no tienen dedos, y las prendas largas (abrigo de Monopolio, estoque de Íñigo) se estiran algo en posturas extremas.
- **Sin probar:** solo se compiló. No se corrieron suites; `-anim-smoke` se escribió para el auto-rig y puede requerir ajustes.
