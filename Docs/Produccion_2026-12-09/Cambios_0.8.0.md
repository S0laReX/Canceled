# FUNADOS 0.8.0: un modelo por personaje, jugabilidad de plataformas, poderes, música e interfaz

Sin suites: por decisión del usuario (09/12/2026), las pruebas se corren al final, cuando todo lo pendiente esté implementado. Esta versión solo se compiló.

## Personajes (12, uno por modelo)

Ya no hay atuendos alternativos: cada modelo subido es un personaje con su combo, su especial, su super, su voz y su tono de sonido.

| Ranura | Personaje (GDD) | Modelo | Combo | Especial | Super |
|---|---|---|---|---|---|
| 0 | Don Decreto (CH01) | The_Dapper_Tycoon | 3 golpes, pesado | Decreto exprés (proyectil) | Mayoría absoluta (abanico) |
| 1 | Lola Loop (CH02) | Pink_Pop_Princess | 4 golpes, rápido | Ola de hate (3 etiquetas) | Viralización masiva (zona) |
| 2 | Coach Tóxico (CH08) | Turbo_Max | 3 golpes, cierre fuerte | Serie al fallo (embestida) | Preentreno nuclear (onda) |
| 3 | Cripto King (CH03) | Smirking_Tycoon | 2 golpes | Token rebote | Burbuja especulativa |
| 4 | Tío Antena (CH07) | Tin_Foil_Fred | 3 golpes, lanza arriba | Interferencia (emisor) | La señal definitiva |
| 5 | Vera Cláusula (CH04) | Victoria_Vexley | 3 golpes | Periodo de prueba | Salida por acuerdo |
| 6 | Rolo Directo (CH11) | Rolo_Directo (0.8.1) | 2 golpes | Última hora (tarjetas) | Debate amañado |
| 7 | Gloria Bis (CH05) | Ruby_Starlight | 3 golpes lentos | Nota sostenida (cono corto) | Ovación obligatoria (anillo bajo que se expande en 3 pasos; se esquiva con altura) |
| 8 | El Moderador (CH06) | Commander_Vex | 2 golpes pesados | Área restringida (zona pequeña que pulsa una vez; una activa) | Archivo definitivo (corredor frontal barrido una vez) |
| 9 | Gala Causa (CH09) | Neon_Rebel | 4 golpes rápidos | Foto de archivo (recorte destructible que para proyectiles; un destello al primer rival) | Presencia total (3 flashes en orden con huecos) |
| 10 | Don Íñigo del Ayer (CH12) | The_Regal_Duelist | 3 golpes de largo alcance | Paso de salón (avance y corte) | Cuestión de linaje (estocada baja y larga; se salta o se rodea) |
| 11 | Null (CH13) | Neon_Mischief | 4 golpes muy rápidos | Punto de restauración (marca y vuelve dentro de 6 s si hay sitio) | Reinicio del relato (esfera pequeña que estalla) |

- La pantalla de selección muestra 12 tarjetas en dos filas de seis, en el orden del GDD (CH01→CH13); Rolo va al final por no tener modelo.
- Los rivales se eligen en ese mismo orden (← → o clic derecho para retroceder).
- 0.8.1: **Don Monopolio (CH10)**, ranura 12, modelo Don_Monopolio. Combo de 2 golpes muy pesados; especial *Oferta irrechazable* (moneda pesada en arco corto, una activa); super *Compra del entorno* (sector frontal ancho con aviso largo de 1,2 s; detrás de él es seguro); recuperación lenta con planeo (paraguas); resistencia 1,28. Rolo Directo recibe su modelo. Son 13 personajes, todos con modelo.
- Modelos de Rolo y Don Monopolio generados en Meshy desde texto (meshy-t2.5, 30 créditos). Están de pie y en pose T para el esqueleto del juego; el asiento móvil de Don Monopolio del GDD no se incluyó para no romper el esqueleto.

## Jugabilidad de plataformas de lucha

- **Borde:** al caer junto al borde del escenario principal (o del foso) el luchador se agarra solo. Invulnerable 0,45 s; recupera el doble salto y la recuperación. Desde el borde: arriba o hacia el escenario sube, salto salta, abajo o hacia fuera suelta, golpe sube atacando. Un luchador por borde; 4 s máximo. Mantener abajo deja caer sin agarrarse.
- **Caída indefensa:** tras la recuperación no se puede atacar, saltar ni esquivar hasta aterrizar o agarrar el borde.
- **Influencia direccional:** mantener una dirección al ser lanzado desvía el lanzamiento hasta 13°.
- **Pausa de impacto** proporcional al daño (0,035 a 0,13 s) y temblor de cámara en lanzamientos fuertes.
- **Esquiva:** sin dirección en el suelo esquiva en el sitio; con dirección rueda; en el aire, esquiva aérea.
- **Aterrizaje:** un ataque aéreo que toca el suelo se corta con 0,1 s (básico) o 0,2 s (fuerte) de retraso.
- **Combos calibrados:** cada personaje tiene su combo básico (2 a 4 golpes, velocidad y daño propios, el último lanza). Un golpe que conecta se encadena con el siguiente, con el fuerte o con el especial en cuanto termina su parte activa.

## Sprites de poderes

Íconos originales dibujados por código (`BrawlPowerSprites`), con borde oscuro y brillo del color del jugador: decreto, etiqueta, token, tarjeta, nota musical, prohibido, flash, estocada, panel censurado, foto, formularios, restaurar, burbuja, señal, sello y pesa. Se usan en proyectiles (sustituyen a los cubos), trampas, zonas, supers y el punto de restauración. Con «reducir destellos» salen menos y giran menos.

## Música

- Cada pista tiene ahora 16 compases con dos secciones (la B cambia acordes, papel del solo y batería).
- Ocho temas alternativos de arena (uno más por arena), elegidos al azar en cada ronda.
- Tema propio para la pantalla de resultados («Podio»).
- Total: 18 pistas generadas por código.

## Interfaz

- Selección rediseñada (retratos grandes, ficha del personaje con su combo).
- Resultados con el ganador destacado (retrato grande y su frase de victoria) y retrato en cada fila.
- Tarjetas de combate con estados «EN EL BORDE» y «SIN RECUPERACIÓN»; la barra de super parpadea cuando está lista.

## Sonido por personaje

Golpes al aire, saltos, esquivas y recuperaciones suenan con el tono de cada personaje; cada uno tiene voz sintetizada propia y frases de KO y victoria.

## Pendiente

- Suites (al final, cuando el usuario lo indique). Las comprobaciones que esperaban 7 personajes o los atuendos pueden necesitar ajuste entonces.
- Calibración con personas.
