# FUNADOS 0.8.6: arreglo de los puñetazos

- **Síntoma:** no salía ningún puñetazo con el clic izquierdo.
- **Causa:** el 09/12/2026 una reasignación de «Esquivar» capturó el clic izquierdo, seguramente el segundo clic de un doble clic sobre la fila. Por el conflicto, «Básico» se intercambió a Shift izquierdo y se guardó así en `funados-options.json`.
- **Arreglo en el código:** durante los 0,4 s siguientes a abrir una reasignación, la captura ignora los botones del ratón (`BrawlMatch.RemapMouseGrace`, `BrawlBindings.CapturePressed(allowMouse)`). Las teclas y el mando se capturan igual que antes.
- **Arreglo de los datos del usuario:** se restauró Básico = clic izquierdo y Esquivar = Shift izquierdo. La copia anterior quedó en `funados-options.json.antes-arreglo-punos`.
- Build 0.8.6 compilada sin errores; no se ha jugado.
