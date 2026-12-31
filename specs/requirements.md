# Brinquito App — Requisitos

> Documento 1 de 3 de la especificación (Spec Driven Development).
> Orden de lectura: **requirements.md** → [design.md](design.md) → [tasks.md](tasks.md).
> Estado: v0.2 (2026-12-31). Alcance: **hito 1** (§4, programado) y **hito 2, teclado** (§8, propuesta). Cualquier cambio de alcance se hace primero aquí.

## 1. Visión

Brinquito App es una app para **Windows** que deja usar el **mouse (y más adelante el teclado) de la PC en un celular o tablet Android**, sin espejar la pantalla. El celular se queda en la mesa, al lado del monitor, y se mira directamente. Cuando el puntero de la PC llega al borde de la pantalla, "brinca" al celular y aparece allí como un puntero de mouse normal de Android.

Principios:

1. **No se espeja la pantalla.** Brinquito solo manda entradas (movimiento, clics, rueda). No captura ni transmite imágenes del celular.
2. **Fluido o nada.** El puntero en el celular tiene que sentirse como un mouse conectado, sin saltos ni retraso que se note.
3. **Nunca atrapar el mouse del usuario.** Si algo falla (cable, celular bloqueado, error), el mouse vuelve a la PC al instante.
4. **Sin root y sin cuentas.** Basta con la depuración USB activada.

## 2. Usuarios y casos de uso

**Usuario principal:** una persona que trabaja en su PC con Windows y tiene su celular o tablet Android al lado (por ejemplo, Mharco con su laptop Lenovo IdeaPad, su POCO F5 Pro y su Galaxy Tab S10 FE).

| ID | Caso de uso | Ejemplo |
|----|-------------|---------|
| CU-1 | Usar una app del celular sin soltar el mouse | Responder un chat que solo está en el celular, o tocar un botón en una app de banco |
| CU-2 | Navegar en la tablet como segunda pantalla | Bajar por un PDF o un video en la tablet con la rueda del mouse |
| CU-3 | Volver a la PC sin pensarlo | Terminar en el celular y seguir trabajando en la PC |

## 3. Glosario

- **PC:** la computadora con Windows donde corre Brinquito App.
- **Dispositivo:** el celular o la tablet Android conectado por ADB.
- **Agente:** programa pequeño de Brinquito que la PC copia al dispositivo y ejecuta con los permisos de ADB (usuario `shell`). No es una app instalada.
- **Borde de salto:** el borde de la pantalla de la PC por donde el puntero pasa al dispositivo (por defecto, el derecho).
- **Modo PC / Modo dispositivo:** dónde está el mouse en este momento.
- **Puntero nativo:** la flecha que Android dibuja cuando se conecta un mouse de verdad.

## 4. Requisitos funcionales (primer hito)

Formato: historia de usuario + criterios de aceptación en **EARS** (*Cuando… el sistema debe…*). Prioridad: **MVP** (entra en el primer hito) o **Después**.

### RF-1 Encontrar el dispositivo y preparar el agente — MVP

*Como usuario, quiero conectar el celular por USB y que Brinquito lo prepare solo.*

1. Cuando Brinquito arranque, el sistema debe buscar `adb.exe` (ajuste del usuario, luego `PATH`, luego la carpeta típica de Android SDK) y, si no lo encuentra, explicar en una frase cómo instalar *Android SDK Platform-Tools*.
2. Cuando haya un dispositivo autorizado conectado, el sistema debe mostrar su modelo y su versión de Android.
3. Si el dispositivo aparece como "no autorizado", entonces el sistema debe decir que acepte el aviso de depuración USB en el celular.
4. Cuando el usuario elija un dispositivo, el sistema debe copiar el agente, iniciarlo y abrir el canal de datos en menos de 3 s.
5. Si la versión de Android es menor que la mínima (RNF-6), entonces el sistema debe decirlo y no intentar iniciar el agente.
6. Si hay varios dispositivos conectados, el sistema debe dejar elegir uno; en el primer hito se usa **uno a la vez**.

### RF-2 Configurar el borde de salto — MVP

*Como usuario, quiero decir de qué lado de la pantalla está el celular.*

1. El sistema debe permitir elegir el borde de salto: derecho (por defecto), izquierdo, arriba o abajo.
2. Con varios monitores, el borde de salto es el del **escritorio completo** (el borde exterior del conjunto de monitores), no el de un monitor suelto.
3. El sistema debe recordar el borde elegido por dispositivo.

### RF-3 Brincar al dispositivo — MVP

*Como usuario, quiero que el mouse pase al celular solo con empujarlo contra el borde.*

1. Cuando el puntero de la PC esté en el borde de salto y el usuario lo siga empujando hacia afuera una distancia mínima (por defecto 30 px de movimiento acumulado), el sistema debe pasar a Modo dispositivo.
2. Si el empuje se detiene o cambia de dirección antes de la distancia mínima, entonces el sistema no debe saltar (evita saltos al apuntar a la barra de desplazamiento de una ventana maximizada).
3. Mientras una app de la PC esté en pantalla completa exclusiva o el usuario esté arrastrando algo con el botón presionado, el sistema no debe saltar.
4. Cuando pase a Modo dispositivo, el sistema debe ocultar el puntero de la PC y dejarlo quieto, y el puntero nativo debe aparecer en el dispositivo.
5. Mientras esté en Modo dispositivo, ningún movimiento, clic ni giro de rueda debe llegar a las ventanas de la PC.

### RF-4 Mover el puntero en el dispositivo — MVP (objetivo del hito)

*Como usuario, quiero mover el puntero en el celular con la misma suavidad que en la PC.*

1. Mientras esté en Modo dispositivo, el sistema debe mandar el movimiento del mouse al dispositivo y el puntero nativo debe moverse en la misma dirección.
2. El sistema debe mandar el movimiento a la frecuencia del mouse, agrupando lo que llegue en una misma ventana de 4 ms (hasta 250 envíos por segundo), sin perder movimiento al agruparlo.
3. El sistema debe permitir un ajuste de velocidad del puntero en el dispositivo (multiplicador de 0,25 a 4, por defecto 1).
4. La latencia y la fluidez se miden como dice RNF-1 y RNF-2.

### RF-5 Clics y rueda — MVP

*Como usuario, quiero tocar cosas y desplazarme con el mouse, porque un puntero que no hace clic no sirve.*

1. Mientras esté en Modo dispositivo, el clic izquierdo debe funcionar como un toque en el punto del puntero, incluido mantener presionado y arrastrar.
2. El clic derecho y el botón central deben llegar como lo que son; Android decide qué hacen (normalmente, el derecho es "Atrás").
3. El giro de la rueda debe desplazar el contenido bajo el puntero, en la misma dirección que en la PC.

### RF-6 Volver a la PC — MVP

*Como usuario, quiero que el mouse vuelva a la PC de forma predecible.*

1. Cuando el usuario presione la **tecla de regreso** (por defecto, `Ctrl` derecho), el sistema debe volver a Modo PC.
2. Cuando vuelva a Modo PC, el puntero de la PC debe reaparecer en el borde de salto, a la misma altura (o posición) por donde salió.
3. **Decidido (Mharco, 2026-12-30):** en el primer hito se vuelve solo con la tecla de regreso. Volver empujando el puntero contra el borde contrario del dispositivo queda para después, cuando se pruebe en sus equipos (design.md §4.4).

### RF-7 Fallos sin atrapar el mouse — MVP

*Como usuario, quiero que nunca me quede sin mouse en la PC.*

1. Si se pierde el canal con el agente (cable desconectado, celular reiniciado, agente cerrado), entonces el sistema debe volver a Modo PC en menos de 500 ms.
2. Si el agente no responde al latido (RNF-3) durante 1 s, entonces el sistema debe tratarlo como canal perdido.
3. Si Brinquito App se cierra o falla estando en Modo dispositivo, entonces Windows debe recuperar el mouse normal (el diseño no puede dejar el puntero oculto ni encerrado).
4. Cuando el usuario presione `Ctrl+Alt+Supr` o bloquee la sesión de Windows, el sistema debe volver a Modo PC.
5. Cuando el canal se recupere, el sistema debe reconectar solo, sin saltar al dispositivo hasta que el usuario vuelva a empujar el borde.

### RF-8 Estado a la vista — MVP

*Como usuario, quiero saber si Brinquito está listo sin abrir ninguna ventana.*

1. El sistema debe vivir en el área de notificación de Windows con un icono que muestre el estado: sin dispositivo, conectado y listo, en Modo dispositivo, error.
2. Al abrir el icono, el sistema debe mostrar una ventana pequeña con: dispositivo, borde de salto, velocidad, tecla de regreso, botón Pausar (desactiva el salto) y Salir.
3. Cuando haya un error, el sistema debe explicar en una frase qué pasó y qué hacer.

## 5. Requisitos no funcionales

| ID | Requisito | Cómo se verifica |
|----|-----------|------------------|
| RNF-1 | **Latencia:** desde que el mouse se mueve en la PC hasta que el agente escribe el evento en el dispositivo, mediana ≤ 8 ms y percentil 95 ≤ 16 ms por USB. | Medición con marcas de tiempo y eco del agente (T5.3), en la laptop con el POCO y con la tablet. |
| RNF-2 | **Fluidez:** con el mouse en movimiento continuo, ningún hueco entre envíos mayor a 20 ms (salvo pausas reales del usuario). | Misma medición, histograma de intervalos. |
| RNF-3 | **Latido:** la PC y el agente se mandan un latido cada 250 ms. | Pruebas del protocolo. |
| RNF-4 | **Consumo:** Brinquito en reposo usa menos de 1 % de CPU y menos de 80 MB de RAM en la PC; el agente no mantiene el CPU del dispositivo despierto sin datos. | Administrador de tareas y `adb shell top`. |
| RNF-5 | **Plataforma PC:** Windows 10 (22H2) y Windows 11, x64. | CI en `windows-latest` y prueba en la laptop. |
| RNF-6 | **Plataforma dispositivo:** Android 10 o superior (requisito del puntero nativo, ver design.md §3). Probado en POCO F5 Pro y Galaxy Tab S10 FE. | Prueba en los dos equipos. |
| RNF-7 | **Seguridad:** el agente solo escucha en un socket local de Android al que se llega por ADB; no abre puertos de red. Brinquito no pide root ni instala apps. | Revisión de código y `adb shell ss -l`. |
| RNF-8 | **Privacidad:** Brinquito no captura la pantalla, no guarda lo que se escribe y no manda datos a internet. | Revisión de código. |
| RNF-9 | **Pruebas:** la lógica (detección de borde, protocolo, reportes HID) se desarrolla con **TDD**, sin necesitar el celular. Cobertura de líneas ≥ 80 % en `Brinquito.Core` y en la lógica del agente. | Reporte de cobertura en CI. |
| RNF-10 | **CI:** cada push y pull request compila la app de Windows y el agente, y corre todas las pruebas, en GitHub Actions. | Workflow `ci.yml` en verde. |
| RNF-11 | **Código abierto:** repositorio público, licencia **MIT** (decidida el 2026-12-30, como Manito). Documentación en español. | README y LICENSE. |

## 6. Fuera del primer hito (alcance futuro)

Se mencionan para que el diseño no los cierre, pero **no** se diseñan ni se construyen ahora:

- **Teclado** de la PC en el dispositivo: ahora es el hito 2, especificado en §8.
- **Portapapeles** compartido en ambos sentidos (hito 3).
- **Archivos:** arrastrar un archivo de la PC al dispositivo (hito 4).
- Conexión por **Wi-Fi** (depuración inalámbrica de Android 11+): al final del plan, después de los demás hitos (Mharco, 2026-12-30). Hasta entonces, todo por USB.
- **Varios dispositivos** a la vez (por ejemplo, el celular a la derecha y la tablet a la izquierda).
- **Volver a la PC empujando el borde** del dispositivo (ver design.md §4.4).
- Gestos de touchpad de la laptop traducidos a gestos de Android.

## 7. Supuestos y riesgos

| Riesgo | Impacto | Qué se hace |
|--------|---------|-------------|
| HyperOS (POCO) bloquea algo que en otros Android funciona | El hito no sirve en el celular principal | La tarea T2.5 lo prueba en el POCO antes de construir la parte de Windows. Si hace falta, se activa "Depuración USB (ajustes de seguridad)". |
| La PC no sabe dónde está el puntero en el dispositivo | No se puede volver empujando el borde | Tecla de regreso en el MVP (decidido); el borde se prueba después del hito. |
| La aceleración del puntero de Android hace que el movimiento se sienta distinto | Menos natural | Ajuste de velocidad (RF-4.3); se revisa en la prueba en los equipos. |
| El agente se cierra al desconectar el cable o al reiniciar el celular | Hay que relanzarlo | La PC lo vuelve a copiar e iniciar sola al reconectar (RF-7.5). |

## 8. Hito 2: teclado

> Propuesta del 2026-12-31. Las dos decisiones marcadas **⚑ Pendiente de Mharco** cambian lo que se ve en el celular; el resto sigue el mismo camino del mouse.

**Objetivo del hito:** mientras el mouse está en el celular, lo que se escribe en el teclado de la PC llega al celular como si fuera un teclado físico conectado, con la misma distribución de teclas, y nada de eso llega a las ventanas de la PC.

Casos de uso nuevos:

| ID | Caso de uso | Ejemplo |
|----|-------------|---------|
| CU-4 | Escribir en el celular con el teclado de la PC | Contestar un chat largo del celular sin usar el teclado de la pantalla |
| CU-5 | Usar atajos de teclado en el celular | `Ctrl+C` y `Ctrl+V` dentro del celular, `Enter` para enviar, flechas para moverse en un texto |

### RF-9 Escribir en el dispositivo — MVP del hito 2

*Como usuario, quiero escribir en el celular con el teclado de la PC cuando el mouse está allí.*

1. Mientras esté en Modo dispositivo, cada tecla que se presione o suelte en la PC debe llegar al dispositivo como una tecla de un **teclado físico** ("Brinquito Teclado"), no como texto suelto.
2. Mientras esté en Modo dispositivo, ninguna tecla debe llegar a las ventanas de la PC (salvo las de RF-11.3 y RF-11.4).
3. Mantener una tecla presionada debe repetirla en el dispositivo como en un teclado de verdad (la repetición la hace Android, no la PC).
4. Se deben poder presionar a la vez al menos 6 teclas comunes más los modificadores (`Ctrl`, `Shift`, `Alt`, `Win`/Meta, izquierdos y derechos).
5. La latencia de una tecla debe cumplir lo mismo que el movimiento (RNF-1): mediana ≤ 8 ms y p95 ≤ 16 ms por USB.

### RF-10 Distribución del teclado — MVP del hito 2

*Como usuario, quiero que la `ñ`, las tildes y los símbolos salgan en el celular donde están en mi teclado.*

1. La PC debe mandar la **posición** de cada tecla (código HID), no la letra. Así el dispositivo se comporta como con cualquier teclado USB.
2. La distribución la elige el usuario una sola vez en el dispositivo (*Ajustes → Teclado físico → Brinquito Teclado*), igual que la de Windows (por ejemplo, *Español (Latinoamérica)*).
3. El menú del icono debe mostrar qué distribución usa Windows y recordar, en una frase, que se elige la misma en el celular.
4. "Brinquito Teclado" debe identificarse siempre igual ante Android (mismo nombre y mismos números de fabricante y producto), para que el dispositivo recuerde la distribución elegida.
5. `AltGr` debe llegar como `Alt` derecho y nada más (Windows agrega un `Ctrl` izquierdo falso al presionar `AltGr`; ese no se manda).
6. Las teclas muertas (tildes, diéresis) y la `ñ` las resuelve Android con la distribución elegida.

### RF-11 Teclas especiales y atajos — MVP del hito 2

*Como usuario, quiero saber qué teclas van al celular y cuáles se quedan en la PC.*

1. Letras, números, signos, `Enter`, `Retroceso`, `Supr`, `Tab`, `Esc`, flechas, `Inicio`, `Fin`, `RePág`, `AvPág`, `Insert`, `F1`–`F12`, teclado numérico y `Bloq Mayús` van al dispositivo. Android decide qué hace cada una (por ejemplo, `Esc` suele ser "Atrás").
2. **⚑ Pendiente de Mharco (atajos de Windows).** Propuesta: en Modo dispositivo, la tecla `Win`, `Alt+Tab`, `Alt+F4`, `Ctrl+Esc` y `Alt+Esc` **van al celular** (Android decide qué hacen; por ejemplo, `Alt+Tab` suele mostrar las apps recientes) y la PC no reacciona. Alternativa: que se queden en la PC.
3. `Ctrl+Alt+Supr` y `Win+L` siempre son de Windows (ningún programa puede quitárselos): el mouse y el teclado vuelven a Modo PC (RF-7.4). Por eso, en Modo dispositivo, presionar `Ctrl` y `Alt` reales a la vez devuelve el mouse a la PC, como en el hito 1, y esa combinación no llega al celular. `AltGr` no cuenta como `Ctrl+Alt` (RF-10.5).
4. Las teclas multimedia del teclado de la laptop (volumen, brillo, reproducir, micrófono) **se quedan en la PC** en este hito. Mandarlas al celular queda para después.
5. `Impr Pant` se queda en la PC en este hito.

### RF-12 Convivir con la tecla de regreso — MVP del hito 2

*Como usuario, quiero volver a la PC con `Ctrl` derecho sin que el celular ni la PC se queden con teclas pegadas.*

1. La tecla de regreso (`Ctrl` derecho) nunca se manda al dispositivo; los atajos con `Ctrl` se hacen con el `Ctrl` izquierdo.
2. Al salir de Modo dispositivo por cualquier motivo (tecla de regreso, canal perdido, sesión bloqueada), la PC debe mandar "ninguna tecla presionada" antes de liberar el teclado, para que nada quede pegado en el dispositivo.
3. Si una tecla se presionó en Modo dispositivo y se suelta ya en Modo PC, ese "soltar" no debe llegar a Windows.
4. Si una tecla se presionó en Modo PC y se suelta en Modo dispositivo (por ejemplo, el usuario tenía `Shift` abajo al saltar), ese "soltar" debe llegar a Windows y no al dispositivo.
5. El estado de `Bloq Mayús` y `Bloq Num` del dispositivo es independiente del de la PC.

### RF-13 Cuándo existe el teclado en el dispositivo — MVP del hito 2

**⚑ Pendiente de Mharco.** Cuando Android ve un teclado físico, esconde el teclado de la pantalla. Hay dos formas:

| Opción | Qué ve Mharco | Costo |
|--------|---------------|-------|
| **A. Solo en Modo dispositivo** (propuesta) | El teclado aparece al saltar al celular y se quita al volver a la PC. Cuando el mouse está en la PC y se toca el celular con el dedo, el teclado de la pantalla sale normal. | El agente crea y quita el teclado en cada salto (unos milisegundos). Puede salir un aviso corto de Android al conectarlo; se revisa en la prueba. |
| B. Todo el tiempo conectado | El teclado está conectado mientras Brinquito esté conectado. | Más simple, pero al tocar el celular con el dedo el teclado de la pantalla no sale, salvo que se active *Usar teclado en pantalla* en los ajustes de Android. |

### Requisitos no funcionales que cambian

- **RNF-8 (privacidad):** el registro de Brinquito y la medición nunca guardan qué teclas se presionaron; solo cuentan mensajes y tiempos.
- **RNF-9 (pruebas):** la tabla de códigos de teclas de Windows a HID, el estado del teclado y el reporte HID se desarrollan con TDD, con la misma cobertura mínima.

### Fuera del hito 2

- Escribir texto de un tirón (pegar en el celular lo copiado en la PC): es el hito 3, portapapeles.
- Teclas multimedia en el celular y elegir otra tecla de regreso.
- Cambiar la distribución del celular desde Brinquito.

### Riesgos del hito 2

| Riesgo | Impacto | Qué se hace |
|--------|---------|-------------|
| HyperOS no deja elegir la distribución de un teclado virtual, o no la recuerda | Las teclas `ñ`, tildes o símbolos salen cambiados | Se prueba primero en el POCO con el prototipo (T7.1) antes de construir la parte de Windows, como se hizo con el mouse. |
| Una ventana de Windows abierta como administrador está al frente al saltar | El gancho de teclado de un programa normal no ve las teclas que van a esa ventana | Se documenta; se prueba en T9.4. Si molesta, se ve después ejecutar Brinquito como administrador. |
| Android muestra un aviso cada vez que se conecta el teclado (opción A) | Ruido en cada salto | Se mide en la prueba; si molesta, se cambia a la opción B. |
