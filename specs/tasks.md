# Brinquito App — Plan de tareas (primer hito)

> Documento 3 de 3. Cómo se construye lo que piden [requirements.md](requirements.md) con el diseño de [design.md](design.md).
> Estado: v0.4 (2026-12-30): Fases 1 a 5 programadas en el PR del hito 1 (protocolo, agente, núcleo, ADB, Windows y bandeja). Falta la prueba en los equipos ([docs/probar-hito1.md](../docs/probar-hito1.md)) y proteger `main` (T0.6).
> Hito 2 (teclado): fases 7 a 10, al final de este documento (2026-12-31).
> Hito 3 (portapapeles): fases 11 a 14, después del hito 2 (propuesta, 2026-12-31).
> Hito 1: **el mouse cruza el borde de la PC y mueve un puntero en el celular de forma fluida**, con clics, rueda y una forma segura de volver.

## Cómo leer este plan

- Las fases van en orden; cada una termina con algo que se puede probar.
- Cada tarea es pequeña (de una a pocas horas) y tiene una **verificación** concreta.
- **TDD:** en cada fase, las pruebas van primero. Una tarea de código "está lista" cuando su prueba pasó de rojo a verde y el CI está en verde.
- Quién verifica:
  - **[Claude]**: se comprueba sin el celular ni Windows: código, pruebas unitarias, CI en GitHub Actions.
  - **[Mharco]**: hay que probarlo en la laptop con Windows, el POCO F5 Pro o la Galaxy Tab S10 FE.
- Cada tarea cita los requisitos que cumple (RF-x, RNF-x).
- **Riesgo primero:** la tarea T0.7 prueba en el POCO y en la tablet que el puntero UHID aparece, **antes** de escribir el protocolo y la parte de Windows ([ADR 0008](../docs/adr/0008-probar-uhid-antes-de-windows.md)). Si falla, se vuelve a design.md §3 y se elige la opción E.
- Arquitectura, decisiones y estrategia de pruebas: [docs/arquitectura.md](../docs/arquitectura.md), [docs/adr/](../docs/adr/) y [docs/estrategia-de-pruebas.md](../docs/estrategia-de-pruebas.md).

---

## Fase 0 — Base del repositorio, arquitectura y CI

Objetivo: los dos proyectos compilan, el CI corre desde el primer commit de código y lo más riesgoso (UHID) está probado en los equipos.

- [x] **T0.0** Arquitectura por capas con puertos y adaptadores, ADR 0001 a 0010, estrategia de pruebas y lista de pruebas a mano (`docs/`). **[Claude]** (PR 2)
- [x] **T0.1a** Licencia MIT (`LICENSE`), decidida por Mharco el 2026-12-30. (RNF-11)
- [x] **T0.1b** Añadir `.gitignore` (Visual Studio + Gradle), `.editorconfig` y `.gitattributes`. **[Claude]** (PR 2)
- [x] **T0.2** Crear la solución `windows/Brinquito.sln` con `Brinquito.Core` (net10.0: modelo y puertos), `Brinquito.Adb` (net10.0), `Brinquito.Windows` (net10.0-windows), `Brinquito.App` (net10.0-windows, WinForms, icono con "Salir") y las pruebas `Brinquito.Core.Tests` y `Brinquito.Adb.Tests` (xUnit v3 + coverlet, [ADR 0010](../docs/adr/0010-xunit-v3-y-microsoft-testing-platform.md)), con reglas de arquitectura como pruebas. — Verificación: `dotnet test` pasa en Linux y Windows. **[Claude]** (RNF-9, PR 2)
- [x] **T0.3** Crear `agente/` (Kotlin JVM, JUnit 5, Kover con mínimo 80 %, ktlint). **Cambio:** no compila contra `android.jar`; lo poco de Android se usa por reflexión ([ADR 0009](../docs/adr/0009-agente-sin-android-jar.md)). — Verificación: `./gradlew test koverVerify ktlintCheck` pasa. **[Claude]** (RNF-9, PR 2)
- [x] **T0.4** Tarea Gradle `agenteJar`: pasa las clases y la biblioteca de Kotlin por `d8` (de las build-tools del Android SDK) y genera `brinquito-agente.jar` con `classes.dex`. — Verificación: en el CI, el jar contiene `classes.dex`. **[Claude + CI]** (PR 2)
- [x] **T0.5** `.github/workflows/ci.yml` con tres jobs: agente (Ubuntu), núcleo y adaptador ADB en Linux, y app en `windows-latest` (compila, pruebas, cobertura ≥ 80 % del núcleo, publica con el agente incluido y sube `Brinquito.zip`). — Verificación: el workflow pasa en el PR 2. **[Claude + CI]** (RNF-10)
- [ ] **T0.6** Proteger `main`: exigir que el CI pase antes de fusionar (Settings → Branches → regla para `main` → *Require status checks to pass* con los tres jobs de CI). — Verificación: un PR con una prueba rota no se puede fusionar. **[Mharco]** (ajuste del repositorio en GitHub)
- [x] **T0.7** **Prueba rápida de UHID en los equipos.** ✅ **POCO F5 Pro (2026-12-30):** aparece el puntero nativo, dibuja los círculos y desaparece; 217 µs de mediana por escritura; sin activar "Depuración USB (ajustes de seguridad)". La Galaxy Tab S10 FE queda pendiente (Mharco decidió seguir con el POCO). Prototipo `PruebaUhid` y guía [docs/prototipo-uhid.md](../docs/prototipo-uhid.md) (**[Claude]**, PR 2). — Verificación: en los dos aparece el puntero nativo, dibuja los círculos con suavidad y desaparece al final; resultados en la tabla P0 de [docs/pruebas-hito1.md](../docs/pruebas-hito1.md). **[Mharco]** (RNF-6, [ADR 0008](../docs/adr/0008-probar-uhid-antes-de-windows.md))
- [ ] **T0.7b** Repetir la prueba rápida de UHID en la Galaxy Tab S10 FE cuando esté a mano y anotarla en la tabla P0. No bloquea la Fase 1. **[Mharco]** (RNF-6)

> **Punto de control:** si T0.7 falla en algún equipo, se para aquí y se decide con Mharco (ajustes del equipo o plan B, design.md §3 opción E).

## Fase 1 — Protocolo en los dos lados (TDD)

Objetivo: la PC y el agente se entienden byte a byte, probado sin dispositivo.

Pruebas primero:
- [x] **T1.1** Escribir `protocolo/vectores.json`: cada mensaje de design.md §6 con sus valores y sus bytes esperados, incluidos límites (dx = −32768 y 32767, máscara de botones 0b111, rueda −128). — **[Claude]**
- [x] **T1.2** Pruebas C# de `ProtocolWriter` y `ProtocolReader` contra los vectores: escribe los bytes exactos; lee mensajes partidos en varios trozos de TCP; lee varios mensajes pegados; un tipo desconocido da error de protocolo. — **[Claude]** (RF-4, RNF-3)
- [x] **T1.3** Las mismas pruebas en Kotlin. — **[Claude]**

Código:
- [x] **T1.4** Implementar el protocolo en C# hasta verde. — **[Claude]**
- [x] **T1.5** Implementar el protocolo en Kotlin hasta verde. — **[Claude]**

## Fase 2 — Agente: mouse virtual UHID (riesgo principal)

Objetivo: con un comando a mano desde la PC, aparece un puntero en el celular y se mueve.

Pruebas primero:
- [x] **T2.1** Pruebas de `HidMouseDescriptor` y del codificador de eventos (`UhidEvents`; hechas en el PR 2 para el prototipo):
  - `UHID_CREATE2` tiene el tamaño de la estructura del kernel, el nombre "Brinquito Mouse", el bus virtual y el descriptor en su lugar;
  - `UHID_INPUT2` con botones 0b001, dx = 5, dy = −3, rueda 0 da los 4 bytes esperados;
  - `UHID_DESTROY` es correcto.
  — **[Claude]** (RF-4, RF-5)
- [x] **T2.2** Pruebas de la partición de movimiento: `MOVER(300, −10)` da reportes de como máximo ±127 cuya suma es exactamente (300, −10); los botones se mantienen en todos. — **[Claude]** (RF-4.2)

Código:
- [x] **T2.3** Implementar `HidMouseDescriptor`, `UhidEvents` (hechos en el PR 2) y la partición hasta verde. — **[Claude]**
- [x] **T2.4** Implementar `UhidMouse` y `Main` (socket local, una conexión, `HOLA`/`LISTO`, latido, `UHID_DESTROY` al cerrar). Añadir `docs/probar-agente.md` con los comandos `adb` para lanzarlo y un pequeño script que mande movimientos en círculo por el `forward`. — Verificación: compila y pasa sus pruebas; el script corre contra un agente falso. **[Claude]** (RF-1, RNF-7) **Cambio:** en vez del script se probó con la app completa, que ya lanza el agente sola; la guía es [docs/probar-hito1.md](../docs/probar-hito1.md). La lógica del agente (`Sesion`, `Servidor`) se prueba en la JVM y el canal contra un agente falso en TCP.
- [ ] **T2.5** **Prueba del agente completo en los equipos** (la factibilidad de UHID ya se probó en T0.7): seguir [docs/probar-hito1.md](../docs/probar-hito1.md) en el POCO F5 Pro y en la Galaxy Tab S10 FE. — Verificación: aparece el puntero nativo y dibuja el círculo con suavidad; al cerrar el script, el puntero desaparece. Anotar si HyperOS pidió "Depuración USB (ajustes de seguridad)". **[Mharco]** (RNF-6)

> Si T2.5 falla donde T0.7 pasó, el problema está en el agente o en el canal, no en UHID.

## Fase 3 — Conexión desde la PC

Objetivo: la app de Windows encuentra el celular y deja el agente listo sin comandos a mano.

Pruebas primero:
- [x] **T3.1** Pruebas de `AdbLocator` (con un sistema de archivos falso): ajuste del usuario → `PATH` → carpeta del SDK; mensaje claro si no está. — **[Claude]** (RF-1.1)
- [x] **T3.2** Pruebas de `Heartbeat` con reloj falso: latido cada 250 ms; sin eco en 1 s → canal perdido; el eco calcula la latencia. — **[Claude]** (RF-7.2, RNF-3)
- [x] **T3.3** Pruebas de integración de `DeviceConnection` contra un agente falso en TCP: saludo, versión distinta → error, corte del socket → evento de canal perdido en menos de 500 ms. — **[Claude]** (RF-7.1)

Código:
- [x] **T3.4** Implementar `AdbLocator`, `Heartbeat` y `DeviceConnection` con AdvancedSharpAdbClient: listar dispositivos (modelo, versión de Android, "no autorizado"), copiar el jar solo si cambió, lanzar el agente, `CreateForward`, conectar con `NoDelay`. — Verificación: pruebas en verde. **[Claude]** (RF-1)
- [ ] **T3.5** Reconexión: al volver el dispositivo, copiar y lanzar de nuevo sin intervención. — Verificación: desconectar y volver a conectar el cable en la laptop; el icono pasa a "listo" solo. **[Mharco]** (RF-7.5)

## Fase 4 — Captura en Windows y salto al dispositivo (objetivo del hito)

Objetivo: empujar el mouse contra el borde lo lleva al celular, y se mueve con fluidez.

Pruebas primero:
- [x] **T4.1** Pruebas de `EdgeDetector`:
  - borde derecho, puntero en el último píxel, empuje de 10 + 25 px → salto;
  - empuje de 20 px y luego hacia adentro → sin salto y empuje en cero;
  - empuje de 20 px, pausa de 400 ms, 15 px más → sin salto;
  - con botón izquierdo presionado → sin salto;
  - dos monitores lado a lado: el borde entre ellos no cuenta, el exterior sí;
  - borde izquierdo, arriba y abajo, con pruebas parametrizadas.
  — **[Claude]** (RF-2, RF-3.1–3.3)
- [x] **T4.2** Pruebas de `ModeStateMachine`: todas las transiciones de design.md §4.2; al salir de `EnDispositivo` la primera orden siempre es "liberar"; al entrar se manda el pequeño `MOVER` que hace aparecer el puntero; al salir se manda `BOTONES(0)`. — **[Claude]** (RF-3, RF-6, RF-7)
- [x] **T4.3** Pruebas de `MotionCoalescer`: movimientos en la misma ventana de 4 ms se suman; con multiplicador 1,5 no se pierden fracciones en 1000 movimientos de 1 px; movimientos de más de 32767 se parten. — **[Claude]** (RF-4.2, RF-4.3)

Código:
- [x] **T4.4** Implementar `EdgeDetector`, `ModeStateMachine` y `MotionCoalescer` hasta verde. — **[Claude]**
- [x] **T4.5** Implementar `RawMouseInput`, `MouseBlocker` y `CursorHider` en `Brinquito.App`, conectados al núcleo. El callback del gancho solo lee una bandera. — Verificación: compila en CI. **[Claude]** (RF-3.4, RF-3.5)
- [ ] **T4.6** Probar el salto en la laptop con el POCO y con la tablet: el puntero pasa al dispositivo, se mueve suave, la PC no recibe clics. — Verificación: lista de `docs/pruebas-hito1.md`. **[Mharco]** (RF-3, RF-4)
- [ ] **T4.7** Clics, arrastre y rueda en el dispositivo. — Verificación: abrir una app, arrastrar un icono, bajar por una página con la rueda, clic derecho vuelve atrás. **[Mharco]** (RF-5)

## Fase 5 — Volver a la PC, seguridad y medición

Objetivo: el usuario nunca se queda sin mouse, y la fluidez se mide con números.

- [ ] **T5.1** Prueba y código de `ReturnHotkey` y de la vuelta al punto de salida. — Verificación: pruebas en verde; en la laptop, `Ctrl` derecho trae el mouse de vuelta a la misma altura. **[Claude + Mharco]** (RF-6) Código y pruebas del núcleo hechos (`ModeStateMachine`, `WindowsInput`); falta la prueba en la laptop.
- [ ] **T5.2** Seguridad: volver a Modo PC al bloquear la sesión, con `Ctrl+Alt+Supr`, al desconectar el cable y al matar Brinquito desde el Administrador de tareas. — Verificación: las cuatro pruebas de `docs/pruebas-hito1.md` pasan en la laptop. **[Mharco]** (RF-7)
- [ ] **T5.3** Medición de latencia: Brinquito guarda los ecos del latido y los intervalos entre envíos, y la ventana de ajustes muestra mediana, percentil 95 y el mayor hueco. — Verificación: números con el POCO y con la tablet anotados en `docs/pruebas-hito1.md`; cumplen RNF-1 y RNF-2 o se abre una tarea para mejorarlo. **[Claude]** implementa, **[Mharco]** mide. (RNF-1, RNF-2) Implementado: menú **Ver medición** del icono (ida y vuelta del latido e intervalos entre envíos); falta medir.

## Fase 6 — Bandeja, ajustes y documentación

- [ ] **T6.1** `TrayApp`: icono con los cuatro estados, ventana con dispositivo, borde, velocidad, tecla de regreso, Pausar y Salir; ajustes en `%APPDATA%\Brinquito\ajustes.json`. — Verificación: los ajustes sobreviven a reiniciar la app. **[Claude + Mharco]** (RF-2, RF-8) Parcial en el hito 1: icono con estados y menú con borde, velocidad, Pausar, medición, registro y Salir; los ajustes se guardan en `ajustes.json`. Falta la ventana de ajustes y elegir la tecla de regreso.
- [ ] **T6.2** README con qué es, demo en GIF, cómo instalar Platform-Tools y activar la depuración USB, diagramas de design.md y cómo contribuir. — **[Claude]**, **[Mharco]** graba el GIF. (RNF-11)
- [ ] **T6.3** Primera versión: tarea de CI que publica `Brinquito.zip` como Release cuando se crea una etiqueta `v*`. — Verificación: la etiqueta `v0.1.0` genera el Release. **[Claude + Mharco]**

---

## Después del hito 1 (sin tareas todavía)

Portapapeles (hito 3), archivos (hito 4) y varios dispositivos. **Wi-Fi al final del plan** (depuración inalámbrica de ADB): decidido por Mharco el 2026-12-30; hasta entonces, todo por USB. También: investigar si el agente puede leer la posición del puntero de Android en ≤ 20 ms y, si se puede, volver a la PC empujando el borde del dispositivo (design.md §4.4). Cada uno empieza con su propia sección en requirements.md.

---

# Hito 2: teclado

> Requisitos en [requirements.md §8](requirements.md#8-hito-2-teclado) y diseño en [design.md §11](design.md#11-hito-2-teclado). Decidido por Mharco el 2026-12-31: el teclado existe solo en Modo dispositivo (RF-13, opción A) y los atajos de Windows van al celular (RF-11.2).
> Hito 2: **lo que se escribe en el teclado de la PC sale en el celular mientras el mouse está allí, con la `ñ`, las tildes y los atajos, y nada queda pegado al volver**.

## Fase 7 — Riesgo primero: el teclado UHID en el POCO

- [ ] **T7.1** Prueba rápida: el prototipo `PruebaTeclado` (hecho, **[Claude]**) crea "Brinquito Teclado", escribe `hola ñ á @` con los códigos HID de un teclado en español y lo quita. Guía en [docs/probar-hito2.md](../docs/probar-hito2.md) §1. — **[Mharco]** prueba en el POCO: en *Ajustes → Teclado físico* aparece "Brinquito Teclado", se le puede poner *Español (Latinoamérica)* y el texto sale bien en una nota; anotar si sale algún aviso al conectarlo y si la distribución se recuerda la segunda vez. (RF-10, riesgo de §8)

> **Punto de control:** si la distribución no se puede elegir o no se recuerda, se para y se decide con Mharco antes de seguir.

## Fase 8 — Protocolo versión 2 y agente (TDD)

Pruebas primero:
- [x] **T8.1** Vectores nuevos en `protocolo/vectores.json` (versión 2): `TECLAS` vacío, con `Shift` izquierdo y A, con los 8 modificadores y 6 teclas; `TECLADO(1)` y `TECLADO(0)`. Pruebas en C# y Kotlin contra ellos. — **[Claude]** (RF-9)
- [x] **T8.2** Pruebas de `HidKeyboardDescriptor` y del `UHID_CREATE2` del teclado (nombre, números de fabricante y producto fijos), y del reporte de 8 bytes. — **[Claude]** (RF-9, RF-10.4)
- [x] **T8.3** Pruebas de la sesión del agente: `TECLAS` antes de `TECLADO(1)` se ignora; si no se puede crear el teclado, la sesión sigue con el mouse; `TECLADO(0)` y el cierre mandan `UHID_DESTROY` del teclado sin tocar el mouse. — **[Claude]** (RF-13)

Código:
- [x] **T8.4** Implementar protocolo v2, `HidKeyboardDescriptor` y `TecladoUhid` hasta verde. — **[Claude]**

## Fase 9 — Núcleo y Windows (TDD)

Pruebas primero:
- [x] **T9.1** Pruebas de `ScanCodeToHid`: todas las teclas de un teclado en español de laptop (incluida `<` `>`, `ñ`, `´`, `¿`), extendidas (flechas, `Supr`, `Inicio`, `Ctrl` y `Alt` derechos), teclado numérico, `Pausa`; desconocidas dan "sin código". — **[Claude]** (RF-10.1, RF-11.1)
- [x] **T9.2** Pruebas de `KeyRouter`: repetición de Windows no cambia el estado; 7 teclas abajo dejan 6 (la séptima entra al soltar una); `AltGr` da solo `Alt` derecho; `Ctrl` derecho nunca se manda; multimedia e `Impr Pant` se quedan en la PC; `Win`, `Alt+Tab` y `Alt+F4` van al dispositivo (RF-11.2); `Ctrl`+`Alt` reales vuelven a la PC; "soltar" de una tecla presionada en el otro modo va a quien corresponde. — **[Claude]** (RF-9, RF-10.5, RF-11, RF-12)
- [x] **T9.3** Pruebas de `ModeStateMachine`: al entrar, bloquear teclado (y `TECLADO(1)`); al salir por cualquier motivo, primero `TECLAS` vacío, luego liberar. — **[Claude]** (RF-12.2, RF-13)

Código:
- [x] **T9.4** Implementar todo lo anterior hasta verde, el gancho de teclado que bloquea y `DistribucionDeTeclado` en el menú del icono. — Verificación: compila y pasa en CI. **[Claude]** (RF-9.2, RF-10.3)

## Fase 10 — Prueba en el POCO y documentación

- [x] **T10.1** `docs/probar-hito2.md` (pasos) y `docs/pruebas-hito2.md` (tabla de resultados). — **[Claude]**
- [ ] **T10.2** Probar en la laptop con el POCO: escribir un párrafo con tildes, `ñ`, `@`, `¿?`; `Ctrl+C`/`Ctrl+V` dentro del celular; `Enter` en un chat; mantener una letra; `Alt+Tab` y `Win` llegan al celular; nada se escribe en la PC; `Ctrl` derecho vuelve y no queda nada pegado (ni en el celular ni en la PC); desconectar el cable mientras se escribe. — **[Mharco]** (RF-9 a RF-13)
- [ ] **T10.3** Medir la latencia del teclado con **Ver medición** y anotarla. — **[Mharco]** (RF-9.5)
- [ ] **T10.4** README: sección de teclado y cómo elegir la distribución en el celular. — **[Claude]**

---

# Hito 3: portapapeles

> Requisitos en [requirements.md §9](requirements.md#9-hito-3-portapapeles) y diseño en [design.md §12](design.md#12-hito-3-portapapeles). Decidido por Mharco el 2027-01-01: el portapapeles se pasa al cruzar (RF-14, opción A).
> Hito 3: **lo que se copia en la PC se pega en el celular al saltar, y lo que se copia en el celular se pega en la PC al volver**.

## Fase 11 — Riesgo primero: el portapapeles de `Shell` en el POCO

- [ ] **T11.1** Prototipo `PruebaPortapapeles` en el agente (hecho, **[Claude]**; guía en [docs/probar-hito3.md](../docs/probar-hito3.md) §1) (como `PruebaTeclado`): escribe un texto con tildes, `ñ` y un emoji en el portapapeles del celular, espera a que Mharco copie algo y lo lee; imprime cuánto tardó cada llamada y qué firma de `IClipboard` usó. — **[Claude]** lo hace, **[Mharco]** lo prueba en el POCO: el texto se puede pegar en una nota; lo que copia en el celular aparece en PowerShell; anotar los avisos de Android y si HyperOS pide algún permiso. (RF-14, RF-17.2, riesgo de §9)

> **Punto de control:** si HyperOS no deja a `Shell` leer o escribir el portapapeles, se para y se decide con Mharco antes de seguir.

## Fase 12 — Protocolo versión 3 y agente (TDD)

Pruebas primero:
- [x] **T12.1** Vectores nuevos en `protocolo/vectores.json` (versión 3): `PORTAPAPELES` con texto vacío, con tildes y emoji, con salto de línea, "sin cambios", "sensible", "muy grande"; `PEDIR_PORTAPAPELES`; inválido: largo mayor al máximo. Pruebas de lectura partida en trozos en los dos lados. — **[Claude]** (design.md §12.4)
- [x] **T12.2** Pruebas de `ArgumentosDeIClipboard` con las firmas de Android 10, 12 y 14 de `getPrimaryClip`, `setPrimaryClip` y `getPrimaryClipDescription`. — **[Claude]** (RF-14)
- [x] **T12.3** Pruebas de `SincroDelAgente` y de la `Sesion` con un portapapeles falso: lo que puso la PC no vuelve como cambio; sin cambio de marca de tiempo no se lee; sensible y sin texto no se mandan; un fallo del portapapeles no corta la sesión; cada `PEDIR` tiene una respuesta. — **[Claude]** (RF-14.3, RF-15, RF-16.2, RF-17.1)

Código:
- [x] **T12.4** Implementar protocolo v3, `ArgumentosDeIClipboard`, `SincroDelAgente` y `PortapapelesAndroid` hasta verde. — **[Claude]**

## Fase 13 — Núcleo y Windows (TDD)

Pruebas primero:
- [x] **T13.1** Pruebas de `ClipboardSync`: al saltar se manda solo si cambió desde la última vez; lo que llegó del celular no se vuelve a mandar; privado y más de 256 KiB no se mandan; `\r\n` ↔ `\n`; "sin cambios" del agente no toca Windows. — **[Claude]** (RF-14, RF-15, RF-16.1)
- [x] **T13.2** Pruebas de `ModeStateMachine`: al entrar, `PORTAPAPELES` va antes de `TECLADO(1)`; al volver con la tecla de regreso, `PEDIR_PORTAPAPELES` va después de liberar; al volver por fallo no se pide; con **Compartir portapapeles** apagado no se manda ni se pide nada. — **[Claude]** (RF-14.1, RF-14.2, RF-14.4, RF-16.4)

Código:
- [x] **T13.3** Implementar `ClipboardSync`, `WindowsClipboard` (escucha, formatos de privacidad, escritura con reintentos sin dispararse a sí mismo) y el menú **Compartir portapapeles** con su frase de estado. — Verificación: compila y pasa en CI. **[Claude]** (RF-14 a RF-17)

## Fase 14 — Prueba en el POCO y documentación

- [x] **T14.1** `docs/probar-hito3.md` (pasos) y `docs/pruebas-hito3.md` (tabla de resultados). — **[Claude]**
- [ ] **T14.2** Probar en la laptop con el POCO: copiar en la PC y pegar en un chat del celular; copiar en el celular y pegar en la PC; texto con emoji y varias líneas; texto de más de 256 KiB; una contraseña copiada desde un administrador de contraseñas no llega; volver sin copiar nada no cambia el portapapeles de la PC; apagar **Compartir portapapeles**; desconectar el cable con un texto grande. — **[Mharco]** (RF-14 a RF-17)
- [x] **T14.3** README: sección de portapapeles y qué avisos de Android pueden salir. — **[Claude]**
