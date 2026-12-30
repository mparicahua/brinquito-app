# Brinquito App — Plan de tareas (primer hito)

> Documento 3 de 3. Cómo se construye lo que piden [requirements.md](requirements.md) con el diseño de [design.md](design.md).
> Estado: borrador v0.1 (2026-12-30).
> Hito 1: **el mouse cruza el borde de la PC y mueve un puntero en el celular de forma fluida**, con clics, rueda y una forma segura de volver.

## Cómo leer este plan

- Las fases van en orden; cada una termina con algo que se puede probar.
- Cada tarea es pequeña (de una a pocas horas) y tiene una **verificación** concreta.
- **TDD:** en cada fase, las pruebas van primero. Una tarea de código "está lista" cuando su prueba pasó de rojo a verde y el CI está en verde.
- Quién verifica:
  - **[Claude]**: se comprueba sin el celular ni Windows: código, pruebas unitarias, CI en GitHub Actions.
  - **[Mharco]**: hay que probarlo en la laptop con Windows, el POCO F5 Pro o la Galaxy Tab S10 FE.
- Cada tarea cita los requisitos que cumple (RF-x, RNF-x).
- **Riesgo primero:** la Fase 2 prueba en el POCO que el puntero UHID aparece, **antes** de escribir la parte de Windows. Si falla, se vuelve a design.md §3 y se elige la opción E.

---

## Fase 0 — Base del repositorio y CI

Objetivo: los dos proyectos compilan y el CI corre desde el primer commit de código.

- [ ] **T0.1** Decidir la licencia (propuesta: MIT) y añadir `LICENSE`, `.gitignore` (Visual Studio + Gradle) y `.editorconfig`. — Verificación: archivos en `main`. **[Mharco]** decide, **[Claude]** los añade. (RNF-11)
- [ ] **T0.2** Crear la solución `windows/Brinquito.sln` con `Brinquito.Core` (net10.0), `Brinquito.App` (net10.0-windows, WinForms, vacía) y `Brinquito.Core.Tests` (xUnit + coverlet) con una prueba trivial. — Verificación: `dotnet test` pasa. **[Claude]** (RNF-9)
- [ ] **T0.3** Crear `agente/` (Kotlin JVM, JUnit 5, Kover con mínimo 80 %, ktlint) con una prueba trivial, compilando contra `android.jar` solo en tiempo de compilación. — Verificación: `./gradlew test koverVerify` pasa. **[Claude]** (RNF-9)
- [ ] **T0.4** Tarea Gradle `agenteJar`: compila, pasa el resultado por `d8` y genera `brinquito-agente.jar` con `classes.dex`. — Verificación: el jar contiene `classes.dex`. **[Claude + CI]**
- [ ] **T0.5** `.github/workflows/ci.yml` con los dos jobs de design.md §9 (agente en Ubuntu, Windows en `windows-latest`), cobertura y artefactos. — Verificación: el workflow pasa en GitHub y `Brinquito.zip` se descarga del run. **[Claude + CI]** (RNF-10)
- [ ] **T0.6** Proteger `main`: exigir que el CI pase antes de fusionar. — Verificación: un PR con una prueba rota no se puede fusionar. **[Mharco]** (ajuste del repositorio en GitHub)

## Fase 1 — Protocolo en los dos lados (TDD)

Objetivo: la PC y el agente se entienden byte a byte, probado sin dispositivo.

Pruebas primero:
- [ ] **T1.1** Escribir `protocolo/vectores.json`: cada mensaje de design.md §6 con sus valores y sus bytes esperados, incluidos límites (dx = −32768 y 32767, máscara de botones 0b111, rueda −128). — **[Claude]**
- [ ] **T1.2** Pruebas C# de `ProtocolWriter` y `ProtocolReader` contra los vectores: escribe los bytes exactos; lee mensajes partidos en varios trozos de TCP; lee varios mensajes pegados; un tipo desconocido da error de protocolo. — **[Claude]** (RF-4, RNF-3)
- [ ] **T1.3** Las mismas pruebas en Kotlin. — **[Claude]**

Código:
- [ ] **T1.4** Implementar el protocolo en C# hasta verde. — **[Claude]**
- [ ] **T1.5** Implementar el protocolo en Kotlin hasta verde. — **[Claude]**

## Fase 2 — Agente: mouse virtual UHID (riesgo principal)

Objetivo: con un comando a mano desde la PC, aparece un puntero en el celular y se mueve.

Pruebas primero:
- [ ] **T2.1** Pruebas de `HidMouseDescriptor` y `UhidEventEncoder`:
  - `UHID_CREATE2` tiene el tamaño de la estructura del kernel, el nombre "Brinquito Mouse", el bus virtual y el descriptor en su lugar;
  - `UHID_INPUT2` con botones 0b001, dx = 5, dy = −3, rueda 0 da los 4 bytes esperados;
  - `UHID_DESTROY` es correcto.
  — **[Claude]** (RF-4, RF-5)
- [ ] **T2.2** Pruebas de la partición de movimiento: `MOVER(300, −10)` da reportes de como máximo ±127 cuya suma es exactamente (300, −10); los botones se mantienen en todos. — **[Claude]** (RF-4.2)

Código:
- [ ] **T2.3** Implementar `HidMouseDescriptor`, `UhidEventEncoder` y la partición hasta verde. — **[Claude]**
- [ ] **T2.4** Implementar `UhidMouse` y `Main` (socket local, una conexión, `HOLA`/`LISTO`, latido, `UHID_DESTROY` al cerrar). Añadir `docs/probar-agente.md` con los comandos `adb` para lanzarlo y un pequeño script que mande movimientos en círculo por el `forward`. — Verificación: compila y pasa sus pruebas; el script corre contra un agente falso. **[Claude]** (RF-1, RNF-7)
- [ ] **T2.5** **Prueba de factibilidad en los equipos:** seguir `docs/probar-agente.md` en el POCO F5 Pro y en la Galaxy Tab S10 FE. — Verificación: aparece el puntero nativo y dibuja el círculo con suavidad; al cerrar el script, el puntero desaparece. Anotar si HyperOS pidió "Depuración USB (ajustes de seguridad)". **[Mharco]** (RNF-6)
- [ ] **T2.6** **Investigación:** ¿puede el agente leer la posición del puntero de Android en ≤ 20 ms (por ejemplo, desde `dumpsys input` o una API interna)? Probar en los dos equipos y anotar el resultado en design.md §4.4. — Verificación: decisión escrita: opción 1 sola, u opciones 1 + 2. **[Claude]** prepara, **[Mharco]** prueba. (RF-6.3)

> **Punto de control:** si T2.5 falla en el POCO, se para aquí y se replantea con Mharco (design.md §3, opción E).

## Fase 3 — Conexión desde la PC

Objetivo: la app de Windows encuentra el celular y deja el agente listo sin comandos a mano.

Pruebas primero:
- [ ] **T3.1** Pruebas de `AdbLocator` (con un sistema de archivos falso): ajuste del usuario → `PATH` → carpeta del SDK; mensaje claro si no está. — **[Claude]** (RF-1.1)
- [ ] **T3.2** Pruebas de `Heartbeat` con reloj falso: latido cada 250 ms; sin eco en 1 s → canal perdido; el eco calcula la latencia. — **[Claude]** (RF-7.2, RNF-3)
- [ ] **T3.3** Pruebas de integración de `DeviceConnection` contra un agente falso en TCP: saludo, versión distinta → error, corte del socket → evento de canal perdido en menos de 500 ms. — **[Claude]** (RF-7.1)

Código:
- [ ] **T3.4** Implementar `AdbLocator`, `Heartbeat` y `DeviceConnection` con AdvancedSharpAdbClient: listar dispositivos (modelo, versión de Android, "no autorizado"), copiar el jar solo si cambió, lanzar el agente, `CreateForward`, conectar con `NoDelay`. — Verificación: pruebas en verde. **[Claude]** (RF-1)
- [ ] **T3.5** Reconexión: al volver el dispositivo, copiar y lanzar de nuevo sin intervención. — Verificación: desconectar y volver a conectar el cable en la laptop; el icono pasa a "listo" solo. **[Mharco]** (RF-7.5)

## Fase 4 — Captura en Windows y salto al dispositivo (objetivo del hito)

Objetivo: empujar el mouse contra el borde lo lleva al celular, y se mueve con fluidez.

Pruebas primero:
- [ ] **T4.1** Pruebas de `EdgeDetector`:
  - borde derecho, puntero en el último píxel, empuje de 10 + 25 px → salto;
  - empuje de 20 px y luego hacia adentro → sin salto y empuje en cero;
  - empuje de 20 px, pausa de 400 ms, 15 px más → sin salto;
  - con botón izquierdo presionado → sin salto;
  - dos monitores lado a lado: el borde entre ellos no cuenta, el exterior sí;
  - borde izquierdo, arriba y abajo, con pruebas parametrizadas.
  — **[Claude]** (RF-2, RF-3.1–3.3)
- [ ] **T4.2** Pruebas de `ModeStateMachine`: todas las transiciones de design.md §4.2; al salir de `EnDispositivo` la primera orden siempre es "liberar"; al entrar se manda el pequeño `MOVER` que hace aparecer el puntero; al salir se manda `BOTONES(0)`. — **[Claude]** (RF-3, RF-6, RF-7)
- [ ] **T4.3** Pruebas de `MotionCoalescer`: movimientos en la misma ventana de 4 ms se suman; con multiplicador 1,5 no se pierden fracciones en 1000 movimientos de 1 px; movimientos de más de 32767 se parten. — **[Claude]** (RF-4.2, RF-4.3)

Código:
- [ ] **T4.4** Implementar `EdgeDetector`, `ModeStateMachine` y `MotionCoalescer` hasta verde. — **[Claude]**
- [ ] **T4.5** Implementar `RawMouseInput`, `MouseBlocker` y `CursorHider` en `Brinquito.App`, conectados al núcleo. El callback del gancho solo lee una bandera. — Verificación: compila en CI. **[Claude]** (RF-3.4, RF-3.5)
- [ ] **T4.6** Probar el salto en la laptop con el POCO y con la tablet: el puntero pasa al dispositivo, se mueve suave, la PC no recibe clics. — Verificación: lista de `docs/pruebas-hito1.md`. **[Mharco]** (RF-3, RF-4)
- [ ] **T4.7** Clics, arrastre y rueda en el dispositivo. — Verificación: abrir una app, arrastrar un icono, bajar por una página con la rueda, clic derecho vuelve atrás. **[Mharco]** (RF-5)

## Fase 5 — Volver a la PC, seguridad y medición

Objetivo: el usuario nunca se queda sin mouse, y la fluidez se mide con números.

- [ ] **T5.1** Prueba y código de `ReturnHotkey` y de la vuelta al punto de salida. — Verificación: pruebas en verde; en la laptop, `Ctrl` derecho trae el mouse de vuelta a la misma altura. **[Claude + Mharco]** (RF-6)
- [ ] **T5.2** Seguridad: volver a Modo PC al bloquear la sesión, con `Ctrl+Alt+Supr`, al desconectar el cable y al matar Brinquito desde el Administrador de tareas. — Verificación: las cuatro pruebas de `docs/pruebas-hito1.md` pasan en la laptop. **[Mharco]** (RF-7)
- [ ] **T5.3** Medición de latencia: Brinquito guarda los ecos del latido y los intervalos entre envíos, y la ventana de ajustes muestra mediana, percentil 95 y el mayor hueco. — Verificación: números con el POCO y con la tablet anotados en `docs/pruebas-hito1.md`; cumplen RNF-1 y RNF-2 o se abre una tarea para mejorarlo. **[Claude]** implementa, **[Mharco]** mide. (RNF-1, RNF-2)
- [ ] **T5.4** Si T2.6 salió bien: volver empujando el borde contrario del dispositivo, con pruebas primero. — **[Claude + Mharco]** (RF-6.3)

## Fase 6 — Bandeja, ajustes y documentación

- [ ] **T6.1** `TrayApp`: icono con los cuatro estados, ventana con dispositivo, borde, velocidad, tecla de regreso, Pausar y Salir; ajustes en `%APPDATA%\Brinquito\ajustes.json`. — Verificación: los ajustes sobreviven a reiniciar la app. **[Claude + Mharco]** (RF-2, RF-8)
- [ ] **T6.2** README con qué es, demo en GIF, cómo instalar Platform-Tools y activar la depuración USB, diagramas de design.md y cómo contribuir. — **[Claude]**, **[Mharco]** graba el GIF. (RNF-11)
- [ ] **T6.3** Primera versión: tarea de CI que publica `Brinquito.zip` como Release cuando se crea una etiqueta `v*`. — Verificación: la etiqueta `v0.1.0` genera el Release. **[Claude + Mharco]**

---

## Después del hito 1 (sin tareas todavía)

Teclado (hito 2), portapapeles (hito 3), archivos (hito 4), Wi-Fi y varios dispositivos. Cada uno empieza con su propia sección en requirements.md.
