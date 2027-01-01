# Brinquito App — Diseño técnico

> Documento 2 de 3. Responde *cómo* se cumplen los requisitos de [requirements.md](requirements.md).
> Las tareas para construirlo están en [tasks.md](tasks.md).
> Estado: v0.5 (2026-12-30): hito 1 programado. Decididos el mecanismo del puntero (UHID) y la vuelta a la PC (tecla de regreso); capas, reglas y decisiones en [docs/arquitectura.md](../docs/arquitectura.md) y [docs/adr/](../docs/adr/). Alcance: hito 1 (programado), §11 hito 2 (teclado, programado) y §12, propuesta del hito 3 (portapapeles, 2026-12-31).

## 1. Decisiones principales

| Decisión | Elección | Por qué |
|----------|----------|---------|
| Cómo aparece el puntero en Android | **Mouse virtual por UHID** (`/dev/uhid`), creado por un agente que corre con permisos de ADB | Android lo trata como un mouse USB real: dibuja su puntero nativo, con hover, clic derecho y rueda. No hay que instalar una app ni activar accesibilidad. Ver §3. |
| Agente en el dispositivo | **Kotlin**, compilado a un `.jar` con `d8` y ejecutado con `app_process` como usuario `shell` | Es la forma estándar de correr código con permisos de ADB sin instalar nada. Kotlin, como en Manito. Sin compilar contra `android.jar` ([ADR 0009](../docs/adr/0009-agente-sin-android-jar.md)). |
| Canal PC ↔ agente | Socket local abstracto de Android (`localabstract:brinquito`) + `adb forward` a un puerto TCP de `127.0.0.1` en la PC | Un solo proceso `adb` abierto, sin abrir puertos de red en el celular (RNF-7). El costo por mensaje es el de un socket, no el de lanzar un comando. |
| Protocolo | Binario propio, mensajes de tamaño fijo (§6) | Mínima latencia y fácil de probar byte a byte en los dos lados. |
| App de Windows | **C# / .NET 10** (LTS), interfaz **WinForms** con icono en el área de notificación | WinForms ya lo conoce Mharco y basta para una ventana chica de ajustes; la lógica no depende de la interfaz (se puede cambiar a WPF sin tocar el núcleo). |
| Hablar con ADB desde C# | **AdvancedSharpAdbClient** (NuGet, Apache-2.0): listar dispositivos, copiar el agente, ejecutar comandos y `CreateForward` | Habla el protocolo del servidor ADB directamente, sin lanzar `adb.exe` en cada paso. Necesita que exista `adb.exe` para arrancar el servidor ADB. |
| Captura del mouse en Windows | **Raw Input** (`WM_INPUT`) para leer el movimiento + **gancho de bajo nivel** (`WH_MOUSE_LL`) para bloquearlo en Modo dispositivo | Raw Input da el movimiento crudo del mouse, sin la aceleración de Windows, y sigue llegando aunque el puntero esté quieto. El gancho impide que la PC reciba clics mientras el mouse está en el celular. Windows quita el gancho solo si la app muere (RF-7.3). |
| Lógica | Biblioteca **`Brinquito.Core`** (net10.0, sin Windows ni ADB), desarrollada con **TDD** | Detección de borde, máquina de estados y protocolo se prueban en milisegundos, en cualquier sistema (RNF-9). |
| Pruebas | xUnit v3 sobre Microsoft.Testing.Platform + coverlet (C#); JUnit 5 + Kover (Kotlin) | Las de siempre en cada ecosistema; Kover ya se usa en Manito ([ADR 0010](../docs/adr/0010-xunit-v3-y-microsoft-testing-platform.md)). |

Versiones exactas: se fijan al crear los proyectos (Fase 0), tomando la versión estable más reciente de cada paquete.

## 2. Vista general

```mermaid
flowchart LR
    subgraph PC["PC con Windows — Brinquito App"]
        RI[RawMouseInput<br/>WM_INPUT]
        HK[MouseBlocker<br/>WH_MOUSE_LL]
        subgraph Core["Brinquito.Core (TDD)"]
            ED[EdgeDetector]
            SM[ModeStateMachine<br/>Modo PC / Modo dispositivo]
            CO[MotionCoalescer<br/>ventana de 4 ms]
            PR[ProtocolWriter / Reader]
        end
        CN[DeviceConnection<br/>AdvancedSharpAdbClient]
        TR[TrayIcon + Ajustes<br/>WinForms]
    end

    subgraph Dev["Celular o tablet Android"]
        AG[Agente<br/>app_process, usuario shell]
        UH[UhidMouse<br/>/dev/uhid]
        AN[Android<br/>puntero nativo]
    end

    RI --> ED --> SM
    SM -->|"bloquear / liberar"| HK
    RI --> CO --> PR --> CN
    CN ==>|"adb forward<br/>TCP 127.0.0.1 ⇄ localabstract:brinquito"| AG
    AG --> UH --> AN
    SM --> TR
```

Dos programas, dos repositorios de pruebas, un protocolo en medio:

- **PC:** lee el mouse, decide si el puntero está en la PC o en el dispositivo y, en Modo dispositivo, manda el movimiento.
- **Agente:** recibe mensajes y los convierte en reportes de un mouse HID virtual. No sabe nada de bordes ni de Windows.

## 3. Investigación: ¿cómo mover un puntero en Android desde la PC?

Lo primero era saber si basta con ADB o si hace falta algo en el celular. Se compararon seis caminos.

| Opción | Cómo funciona | Latencia | ¿Se ve un puntero? | Qué pide al usuario | Veredicto |
|--------|---------------|----------|--------------------|---------------------|-----------|
| **A. `adb shell input`** | Un comando por evento (`input tap`, `input swipe`, `input motionevent`) | Cada comando lanza un proceso y una máquina virtual de Java en el teléfono: del orden de 100–200 ms de sobrecosto, y 300–1000 ms por toque con herramientas comunes [1] | No | Nada | **Descartado.** A 100 ms por evento no hay fluidez posible, y no dibuja puntero. |
| **B. `sendevent`** | Escribe eventos crudos en `/dev/input/eventN` | También un proceso por evento | No: solo puede imitar dispositivos que ya existen (la pantalla táctil), y no hay ningún mouse | Nada | **Descartado.** |
| **C. Agente con `InputManager.injectInputEvent`** | Un servidor propio con permisos de ADB inyecta `MotionEvent` de tipo mouse por un socket | Muy baja (un mensaje por socket) | **No.** Android solo dibuja el puntero para un mouse físico; los eventos inyectados no lo muestran. Sirve cuando se espeja la pantalla, que no es este caso. En Xiaomi además pide "Depuración USB (ajustes de seguridad)" [2] | Depuración USB | **Descartado** para el hito 1 (sin puntero visible, el usuario no sabe dónde está). |
| **D. Agente con mouse virtual UHID** ✅ | El mismo servidor abre `/dev/uhid` y registra un **mouse HID virtual**; luego le manda reportes de movimiento, botones y rueda | Muy baja (un mensaje por socket + una escritura en el kernel) | **Sí, el puntero nativo**: "el puntero desaparece de la computadora y aparece en el dispositivo Android" [3] | Depuración USB | **Elegido** (Mharco, 2026-12-30). |
| **E. App con servicio de accesibilidad + overlay** | Una app instalada dibuja una flecha en una ventana superpuesta y hace los clics con `dispatchGesture` (así lo hace Project Gameface [4], y Manito) | Movimiento muy fluido (solo se mueve una vista); los clics tardan lo que dura el gesto | Sí, pero dibujado por la app | Instalar un APK y activar Accesibilidad (con "ajustes restringidos" en Android 13+) | **Alternativa.** Sin hover ni rueda real; arrastrar es difícil (Gameface tuvo que inventar su propio arrastre [4]). |
| **F. AOA (Android Open Accessory) por USB** | La PC se hace pasar por un mouse USB a nivel de cable | Muy baja | Sí | Nada, pero solo por USB | **Descartado.** En Windows no convive con ADB usando el mismo cable [3], y pide controladores USB especiales. |

### Por qué D

**Decisión (2026-12-30):** Mharco eligió la opción D, el mouse virtual UHID.

1. **Es un mouse de verdad para Android.** Hover, clic derecho como "Atrás", rueda, arrastrar y la velocidad del puntero de los Ajustes de Android funcionan sin código extra.
2. **No hay nada que instalar ni permisos que activar** aparte de la depuración USB, que ya hace falta para ADB.
3. **El mismo agente sirve para los hitos siguientes:** un teclado también se puede crear por UHID.
4. **La parte delicada es pequeña:** abrir `/dev/uhid`, mandar un evento `UHID_CREATE2` con el descriptor HID de un mouse, y luego eventos `UHID_INPUT2` de 4 bytes (botones, X, Y, rueda).

Límites conocidos:

- **Versión mínima de Android.** En Android 6 `/dev/uhid` da "Permission denied" para el usuario `shell`; funciona en Android 10 y 11 [5]. No se confirmó 7, 8 ni 9, así que el mínimo queda en **Android 10** (RNF-6). El POCO F5 Pro y la Galaxy Tab S10 FE tienen versiones mucho más nuevas.
- **HyperOS.** No hay reportes claros de que UHID necesite el ajuste extra de Xiaomi (ese ajuste es para inyectar eventos, opción C). Se comprueba en el POCO en la tarea **T2.5**, antes de construir la parte de Windows. Si fallara, se activa "Depuración USB (ajustes de seguridad)" y se reinicia el celular [2].
- **El agente vive mientras viva ADB.** Si se desconecta el cable o se reinicia el celular, hay que volver a lanzarlo. La PC lo hace sola (RF-7.5).
- **Coincidencia con scrcpy.** scrcpy también ofrece un modo UHID [3]. Brinquito no toma su código ni su diseño: UHID es una función del kernel de Linux que cualquier programa con permisos puede usar, y se programa desde cero con la documentación del kernel. Brinquito, además, no espeja la pantalla.

### Plan B: opción E

Si la prueba de la tarea T2.5 muestra que UHID no funciona en sus equipos, se pasa a la app con accesibilidad. Cambian §5 y §7: el agente pasa a ser una app Android con un `AccessibilityService`, el puntero se dibuja en una ventana `TYPE_ACCESSIBILITY_OVERLAY` y los clics se convierten en gestos. El lado de Windows (§4) queda igual.

## 4. App de Windows

### 4.1 Componentes

| Componente | Proyecto | Responsabilidad | Requisitos |
|------------|----------|-----------------|------------|
| `EdgeDetector` | Core | Dado el rectángulo del escritorio, el borde de salto, la posición del puntero y el movimiento crudo, acumula el empuje hacia afuera y avisa cuándo saltar. | RF-2, RF-3.1, RF-3.2 |
| `ModeStateMachine` | Core | Estados `SinDispositivo`, `Listo`, `EnDispositivo`, `Pausado`; transiciones por borde, tecla de regreso, canal perdido, sesión bloqueada. Emite órdenes: bloquear, liberar, posicionar puntero. | RF-3, RF-6, RF-7 |
| `MotionCoalescer` | Core | Suma el movimiento que llega en una ventana de 4 ms y lo entrega como un solo mensaje, guardando el resto si no cabe en 16 bits. Aplica el multiplicador de velocidad sin perder fracciones. | RF-4.2, RF-4.3 |
| `ProtocolWriter`, `ProtocolReader` | Core | Serializan y leen los mensajes de §6. | RF-4, RNF-3 |
| `Heartbeat` | Core | Manda latido cada 250 ms y declara el canal perdido si no hay respuesta en 1 s. Reloj inyectable para probarlo. | RF-7.2, RNF-3 |
| `RawMouseInput` | App | Registra el mouse con Raw Input (`RIDEV_INPUTSINK`, para recibirlo también sin foco) y publica movimientos, botones y rueda. | RF-3, RF-4, RF-5 |
| `MouseBlocker` | App | Gancho `WH_MOUSE_LL` que, solo en Modo dispositivo, descarta los eventos del mouse para que no lleguen a Windows. El callback solo lee una bandera y devuelve: nunca bloquea ni espera. | RF-3.5 |
| `CursorHider` | App | En Modo dispositivo, una ventana transparente de 1×1, siempre encima y sin cursor, colocada bajo el puntero quieto. Si la app muere, la ventana desaparece con ella. | RF-3.4, RF-7.3 |
| `ReturnHotkey` | App | Detecta la tecla de regreso (por defecto `Ctrl` derecho) con un gancho de teclado de bajo nivel. | RF-6.1 |
| `DeviceConnection` | App | Busca `adb.exe`, arranca el servidor ADB, lista dispositivos, copia y lanza el agente, crea el `forward`, abre el socket y reconecta. | RF-1, RF-7.5 |
| `TrayApp` | App | Icono, menú y ventana de ajustes; guarda ajustes en `%APPDATA%\Brinquito\ajustes.json`. | RF-8 |

Nada de esto usa `SetSystemCursor` ni `ClipCursor`, porque ambos dejan el cambio puesto si la app se cae, y eso rompería RF-7.3.

### 4.2 Estados

```mermaid
stateDiagram-v2
    [*] --> SinDispositivo
    SinDispositivo --> Listo: agente conectado
    Listo --> SinDispositivo: canal perdido
    Listo --> EnDispositivo: empuje en el borde ≥ 30 px
    EnDispositivo --> Listo: tecla de regreso
    EnDispositivo --> Listo: canal perdido / sesión bloqueada / Ctrl+Alt+Supr
    Listo --> Pausado: Pausar
    Pausado --> Listo: Reanudar
    Pausado --> SinDispositivo: canal perdido
```

Al pasar de `EnDispositivo` a cualquier otro estado, primero se **libera** el mouse (bandera del gancho en falso, se quita la ventana de `CursorHider`) y después se hace lo demás. Así, aunque lo que sigue falle, el usuario ya tiene su mouse.

### 4.3 Cruce del borde

```mermaid
sequenceDiagram
    participant M as Mouse
    participant RI as RawMouseInput
    participant ED as EdgeDetector
    participant SM as ModeStateMachine
    participant HK as MouseBlocker
    participant AG as Agente

    M->>RI: movimiento (+12, 0)
    RI->>ED: puntero en x = borde, dx = +12
    ED-->>ED: empuje acumulado 12 px
    M->>RI: movimiento (+20, -1)
    RI->>ED: dx = +20
    ED->>SM: saltar (empuje 32 px ≥ 30)
    SM->>HK: bloquear
    SM->>SM: guardar punto de salida, ocultar puntero
    M->>RI: movimiento (+5, +3)
    RI->>AG: MOVER(+5, +3)
    AG-->>AG: UHID_INPUT2
```

Reglas del `EdgeDetector`:

- El empuje solo cuenta si el puntero ya está en el último píxel del borde de salto y el movimiento apunta hacia afuera.
- Un movimiento hacia adentro o una pausa de más de 300 ms reinicia el empuje.
- Con un botón presionado no se acumula empuje (RF-3.3).
- El borde es el del rectángulo virtual de todos los monitores, pero solo en los tramos donde no hay otro monitor al lado.

### 4.4 Volver a la PC

**Decisión (Mharco, 2026-12-30): opción 1, tecla de regreso (`Ctrl` derecho), para el primer hito.** La opción 2 se prueba después del hito en sus equipos.

El problema: con un mouse relativo, la PC manda "muévete +5, +3", pero no sabe dónde terminó el puntero en el dispositivo (Android aplica su propia velocidad y aceleración). Por eso no se puede saber, desde la PC, cuándo el puntero toca el borde del celular.

| Opción | Cómo se siente | Costo |
|--------|----------------|-------|
| **1. Tecla de regreso** ✅ (elegida para el hito 1) | Se presiona `Ctrl` derecho y el mouse vuelve | Simple y fiable. |
| **2. Borde contrario, con posición leída en el dispositivo** | Como en una segunda pantalla: se empuja el puntero hacia la PC y vuelve | El agente tendría que conocer la posición del puntero de Android. Se investigará después del hito (por ejemplo, con la información de `dumpsys input` o una API interna). Solo sirve si hay una forma rápida (≤ 20 ms) en los dos equipos. |
| **3. Borde contrario, con posición estimada en la PC** | Igual que la 2, pero a veces vuelve antes o después de tocar el borde | La PC suma el movimiento y lo limita al tamaño de la pantalla del dispositivo. Falla cuando Android acelera el puntero. No se recomienda. |

## 5. Agente Android

### 5.1 Arranque

La PC ejecuta, en este orden:

1. `pkill -f 'dev.brinquito.agente.[M]ain'`, por si quedó un agente viejo escuchando en el socket.
2. `adb push brinquito-agente.jar /data/local/tmp/` solo si cambió: se compara el SHA-256 del jar incluido en la app con `sha256sum` en el dispositivo.
3. `adb shell CLASSPATH=/data/local/tmp/brinquito-agente.jar app_process / dev.brinquito.agente.Main <versión>`, que queda abierto mientras dure la conexión. El agente escribe `brinquito: escuchando` cuando ya puede aceptar la conexión.
4. `adb forward tcp:0 localabstract:brinquito` (puerto libre elegido por ADB) y conexión TCP a `127.0.0.1:<puerto>`.
5. `HOLA` → `LISTO` en menos de 3 s (RF-1.4).

El agente comprueba que la versión que le pasa la PC (argumento y `HOLA`) coincide con la suya; si no, responde un error y se cierra, para que la PC copie el jar correcto. En el hito 1, `LISTO` lleva el tamaño de pantalla en 0 (la PC todavía no lo usa; servirá para volver por el borde, §4.4).

### 5.2 Componentes

| Componente | Responsabilidad | Requisitos |
|------------|-----------------|------------|
| `Main` | Lee argumentos, abre el socket local `brinquito` (`LocalServerSocket`), acepta **una** conexión y se cierra cuando esa conexión termina. | RF-1, RNF-7 |
| `ProtocolReader`, `ProtocolWriter` | Lado Kotlin del protocolo de §6, probado con los mismos vectores de bytes que el lado C#. | RF-4 |
| `HidMouseDescriptor` | Descriptor de reporte HID de un mouse de 3 botones con X, Y y rueda relativos (8 bits con signo cada uno). | RF-4, RF-5 |
| `UhidEventEncoder` | Construye en bytes los eventos `UHID_CREATE2` (nombre "Brinquito Mouse", bus virtual, descriptor) e `UHID_INPUT2` (reporte de 4 bytes), y `UHID_DESTROY`. Lógica pura, con TDD. | RF-4, RF-5 |
| `UhidMouse` | Abre `/dev/uhid`, escribe los eventos y lee (y descarta) los que manda el kernel para que su cola no se llene. Parte un `MOVER` de más de ±127 en varios reportes. | RF-4 |
| `Heartbeat` | Responde los latidos con eco de la marca de tiempo (sirve para medir la latencia, T5.3). | RNF-1, RNF-3 |

Al cerrarse (fin de la conexión, error o señal), el agente manda `UHID_DESTROY` para que el puntero desaparezca del dispositivo.

### 5.3 Flujo dentro del agente

```mermaid
sequenceDiagram
    participant PC as Brinquito (PC)
    participant AG as Agente
    participant K as Kernel (/dev/uhid)
    participant A as Android

    PC->>AG: HOLA(versión)
    AG->>K: UHID_CREATE2 (descriptor de mouse)
    K->>A: nuevo dispositivo "Brinquito Mouse"
    AG-->>PC: LISTO
    loop Modo dispositivo
        PC->>AG: MOVER(dx, dy)
        AG->>K: UHID_INPUT2 [botones, dx, dy, 0]
        K->>A: el puntero nativo se mueve
    end
    PC->>AG: CHAU (o se corta el socket)
    AG->>K: UHID_DESTROY
```

Detalle: Android oculta el puntero de un mouse que lleva unos segundos quieto, y un `MOVER(0, 0)` no cuenta como movimiento. Por eso, al entrar en Modo dispositivo, la PC manda `MOVER(+1, 0)` y enseguida `MOVER(-1, 0)`: el puntero aparece sin desplazarse.

## 6. Protocolo

Todos los números en *little-endian*. Cada mensaje empieza con un byte de tipo y tiene tamaño fijo según el tipo, así no hacen falta separadores.

| Tipo | Nombre | Sentido | Carga | Tamaño total |
|------|--------|---------|-------|--------------|
| `0x01` | `HOLA` | PC → agente | versión del protocolo (u16) | 3 |
| `0x02` | `LISTO` | agente → PC | versión de Android (u8), ancho y alto de la pantalla (u16, u16) | 6 |
| `0x03` | `ERROR` | agente → PC | código (u8) | 2 |
| `0x10` | `MOVER` | PC → agente | dx (i16), dy (i16) | 5 |
| `0x11` | `BOTONES` | PC → agente | máscara: bit 0 izquierdo, 1 derecho, 2 central (u8) | 2 |
| `0x12` | `RUEDA` | PC → agente | pasos verticales (i8) | 2 |
| `0x13` | `TECLAS` | PC → agente | **hito 2:** modificadores (u8) + 6 códigos de tecla HID (u8 cada uno, 0 = vacío) | 8 |
| `0x14` | `TECLADO` | PC → agente | **hito 2:** 1 = crear el teclado, 0 = quitarlo (u8), RF-13 | 2 |
| `0x20` | `LATIDO` | ambos | marca de tiempo de la PC en µs (u64) | 9 |
| `0x21` | `ECO` | agente → PC | la marca recibida (u64) + cuándo se escribió en UHID, en µs del agente (u64) | 17 |
| `0x7F` | `CHAU` | PC → agente | — | 1 |

Reglas:

- Un tipo desconocido es un error de protocolo: el agente responde `ERROR` y cierra. Así un desfase de versiones nunca mueve el puntero a lo loco.
- `MOVER` lleva el movimiento **ya multiplicado** por la velocidad; el agente no tiene ajustes.
- Los botones se mandan como estado completo, no como "presionar/soltar", para que un mensaje perdido no deje un botón pegado. Al salir de Modo dispositivo la PC manda `BOTONES(0)`.
- El socket TCP lleva `NoDelay = true` para que Windows no retenga mensajes pequeños.

## 7. Estructura del repositorio

Detalle de cada capa y sus reglas en [docs/arquitectura.md](../docs/arquitectura.md) ([ADR 0004](../docs/adr/0004-capas-con-puertos-y-adaptadores.md)).

```
brinquito-app/
├─ specs/                     ← esta especificación
├─ docs/                      ← arquitectura, ADR, estrategia de pruebas, pruebas a mano, prototipo UHID
├─ windows/
│  ├─ Brinquito.sln
│  ├─ src/Brinquito.Core/      ← net10.0, sin dependencias: modelo, puertos y lógica (TDD)
│  ├─ src/Brinquito.Adb/       ← net10.0, adaptador ADB (AdvancedSharpAdbClient)
│  ├─ src/Brinquito.Windows/   ← net10.0-windows, Raw Input, ganchos, puntero oculto
│  ├─ src/Brinquito.App/       ← net10.0-windows, WinForms, raíz de composición
│  └─ tests/Brinquito.Core.Tests/, tests/Brinquito.Adb.Tests/
├─ agente/                    ← Kotlin (JVM) + tarea Gradle que genera el .jar con d8
│  ├─ src/main/kotlin/dev/brinquito/agente/
│  └─ src/test/kotlin/...
├─ protocolo/vectores.json    ← mensajes de ejemplo en bytes, usados por las pruebas de los dos lados (Fase 1)
└─ .github/workflows/ci.yml
```

El jar del agente se incluye como recurso en `Brinquito.App` al compilar, así el usuario descarga un solo programa.

## 8. Pruebas (TDD)

Cada tarea de código empieza por su prueba en rojo (ver [tasks.md](tasks.md)). Estrategia completa, con la matriz requisito → prueba: [docs/estrategia-de-pruebas.md](../docs/estrategia-de-pruebas.md).

| Nivel | Qué cubre | Dónde corre |
|-------|-----------|-------------|
| Unitarias C# | `EdgeDetector`, `ModeStateMachine`, `MotionCoalescer`, protocolo, `Heartbeat` con reloj falso | CI (Linux y Windows) y el entorno de Claude |
| Unitarias Kotlin | `UhidEventEncoder` (bytes exactos de `UHID_CREATE2` e `UHID_INPUT2`), `HidMouseDescriptor`, protocolo, partición de movimientos grandes | CI y el entorno de Claude |
| Contrato | Los dos lados leen y escriben `protocolo/vectores.json` y deben dar los mismos bytes | CI |
| Integración PC | `DeviceConnection` contra un agente falso en TCP (sin ADB) | CI |
| Reglas de arquitectura | El núcleo no usa Windows, red ni ADB; cada adaptador solo depende del núcleo | CI (Linux y Windows) |
| En los equipos | Puntero visible, fluidez, latencia, desconexiones | Mharco, con la laptop, el POCO y la tablet (lista en `docs/pruebas-hito1.md`) |

## 9. CI con GitHub Actions

`.github/workflows/ci.yml`, en cada pull request y en cada push a `main`:

```mermaid
flowchart LR
    P[push a main / PR] --> A[Job agente<br/>ubuntu-latest]
    P --> L[Job nucleo-linux<br/>ubuntu-latest]
    A -->|"artefacto brinquito-agente.jar"| W[Job windows<br/>windows-latest]
    A --> A1[gradle test + ktlint + koverVerify ≥ 80 %]
    A1 --> A2[gradle agenteJar con d8]
    L --> L1[dotnet test Core y Adb en Linux]
    W --> W1[dotnet build + test, cobertura ≥ 80 % en Core]
    W1 --> W2[dotnet publish Brinquito.App<br/>con el jar incluido]
    W2 --> W3[subir Brinquito.zip]
```

Solo compila y prueba: no publica versiones. Las versiones (Releases de GitHub) se planean al final del hito, como en Manito.

## 10. Fuentes

1. Artículo sobre el costo de automatizar Android con ADB (NeuralBridge, HackerNoon): <https://hackernoon.com/i-built-a-100x-faster-android-automation-tool-because-ai-agents-deserve-better>
2. Nota de scrcpy sobre el permiso `INJECT_EVENTS` en Xiaomi: <https://git.blob42.xyz/Archives/scrcpy/commit/992b4922fe32fd5bf96d0df204300f7c35f120fe>
3. Documentación de modos de mouse de scrcpy (SDK, UHID, AOA): <https://github.com/Genymobile/scrcpy/blob/master/doc/mouse.md>
4. Project Gameface en Android (cursor con servicio de accesibilidad): <https://developers.googleblog.com/en/project-gameface-launches-on-android/>
5. Pull request de UHID en scrcpy, con pruebas en Android 6, 10 y 11: <https://github.com/Genymobile/scrcpy/pull/4473>
6. AdvancedSharpAdbClient (NuGet 3.7.17, Apache-2.0): <https://www.nuget.org/packages/AdvancedSharpAdbClient>
7. USB HID Usage Tables, página 0x07 (teclado), para los códigos de tecla del hito 2: <https://usb.org/document-library/hid-usage-tables-15>
8. Android: cómo trata los teclados físicos (archivos de distribución y de caracteres): <https://source.android.com/docs/core/interaction/input/keyboard-devices>

## 11. Hito 2: teclado

Responde a requirements.md §8 (v0.3: decisiones de Mharco del 2026-12-31 incluidas). Sigue el mismo camino que el mouse: la PC lee la tecla, el núcleo decide si va al dispositivo y el agente la escribe en un **teclado virtual UHID** ([ADR 0011](../docs/adr/0011-teclado-virtual-uhid-por-posicion.md)).

### 11.1 Decisiones

| Decisión | Elección | Por qué |
|----------|----------|---------|
| Cómo llega la tecla a Android | Un segundo dispositivo UHID, **"Brinquito Teclado"**, con el descriptor estándar de un teclado (reporte de 8 bytes: modificadores, un byte reservado y 6 teclas) | Android lo trata como un teclado USB: repetición, distribución, `Bloq Mayús` y atajos los hace él. Es el mismo mecanismo que ya funciona con el mouse en el POCO. |
| Qué manda la PC | La **posición** de la tecla (código de uso HID de la página 0x07), no el carácter | Un teclado USB no manda letras. Con la posición, la `ñ`, las tildes y `AltGr` salen bien si en Android se elige la misma distribución que en Windows (RF-10). Traducir a texto en la PC no sirve: UHID no tiene forma de mandar texto, y los atajos (`Ctrl+C`) necesitan teclas. |
| Dispositivo aparte o compuesto | **Aparte** del mouse (otro `open` de `/dev/uhid`) | El mouse del hito 1 no se toca; cada uno se crea y se quita por su cuenta (necesario para la opción A de RF-13). |
| Captura en Windows | El **gancho de teclado de bajo nivel** que ya existe (`WH_KEYBOARD_LL`), ahora también para bloquear | Ya está instalado para la tecla de regreso. Da el código de exploración (*scan code*) y si la tecla es extendida, que es lo que hace falta para saber la posición. Raw Input de teclado no hace falta. |
| Mensaje | `TECLAS` con el **estado completo** (modificadores + hasta 6 teclas), como `BOTONES` | Un mensaje perdido no deja una tecla pegada; al salir se manda `TECLAS` vacío. |
| Versión del protocolo | Sube a **2** | Un agente viejo responde `ERROR` por versión y la PC copia el jar nuevo (§5.1). |

### 11.2 Componentes nuevos

| Componente | Lado | Responsabilidad | Requisitos |
|------------|------|-----------------|------------|
| `ScanCodeToHid` | Core | Tabla pura: (código de exploración, extendida) de Windows → código HID. Incluye las teclas de los teclados ISO en español (la tecla `<` `>` es 0x64), el teclado numérico, `Pausa` y las flechas extendidas. Una tecla sin código conocido se ignora. | RF-10.1, RF-11.1 |
| `KeyRouter` (estado) | Core | Además lleva qué teclas están abajo **en el dispositivo**: ignora las repeticiones de Windows, arma el mensaje `TECLAS` (modificadores en bits, hasta 6 teclas en orden de llegada; una séptima entra cuando se suelta alguna) y sabe qué "soltar" le toca a Windows (RF-12.3, RF-12.4). | RF-9.3, RF-9.4, RF-12 |
| `KeyRouter` | Core | Lo llama el gancho de teclado en su hilo, con un candado corto que nunca espera E/S. Decide para cada tecla: va al dispositivo, se queda en Windows (multimedia e `Impr Pant`; los atajos de Windows van al dispositivo, RF-11.2) o es la tecla de regreso. Filtra el `Ctrl` izquierdo falso de `AltGr`. | RF-9.2, RF-10.5, RF-11, RF-12.1 |
| `ModeStateMachine` (cambia) | Core | Al entrar en Modo dispositivo: `bloquear teclado` y `TECLADO(1)`. Al salir: primero `liberar` (mouse y teclado, para que el usuario los tenga de vuelta aunque falle lo demás), después `BOTONES(0)`, `TECLAS` vacío y `TECLADO(0)`. El agente también suelta todas las teclas antes de quitar el teclado. | RF-12.2, RF-13 |
| `LowLevelHooks` (cambia) | Windows | El callback de teclado pasa código de exploración, banderas y tecla virtual, y devuelve 1 (descartar) cuando el núcleo dejó la bandera de bloqueo de esa tecla en verdadero. Sigue sin esperar nada. | RF-9.2 |
| `DistribucionDeTeclado` | Windows | Nombre de la distribución activa (`GetKeyboardLayoutName`), en el menú del icono. | RF-10.3 |
| `HidKeyboardDescriptor` | Agente | Descriptor HID de teclado de arranque: 8 modificadores, 1 byte reservado, 6 teclas (0x00–0xE7) y reporte de salida de 5 luces (Bloq Num, Bloq Mayús…). | RF-9 |
| `TecladoUhid` | Agente | Abre su propio `/dev/uhid`, manda `UHID_CREATE2` con nombre "Brinquito Teclado", **bus USB** (Android solo deja elegir la distribución de los teclados que considera externos, y uno en el bus virtual cuenta como interno) y números de fabricante y producto fijos (0 y 0, RF-10.4); convierte `TECLAS` en un `UHID_INPUT2` de 8 bytes; lee y descarta lo que manda el kernel (las luces). `UHID_DESTROY` al quitarlo o al cerrar. | RF-9, RF-13 |

El gancho le pasa cada tecla a `KeyRouter` y descarta la que este marca para el dispositivo. `KeyRouter` es lógica pura (tablas y conjuntos en memoria): no manda nada ni espera; el envío al agente lo hace el controlador, que solo pone el mensaje en la cola.

### 11.3 Flujo de una tecla

```mermaid
sequenceDiagram
    participant T as Teclado de la PC
    participant HK as Gancho WH_KEYBOARD_LL
    participant KR as KeyRouter
    participant AG as Agente
    participant K as Kernel (/dev/uhid)

    T->>HK: Shift izq. baja (scan 0x2A)
    HK->>KR: bajó 0x2A
    KR-->>HK: descartar (Modo dispositivo)
    KR->>AG: TECLAS(mod=Shift izq., [])
    T->>HK: tecla A baja (scan 0x1E)
    KR->>AG: TECLAS(mod=Shift izq., [0x04])
    AG->>K: UHID_INPUT2 [02 00 04 00 00 00 00 00]
    Note over K: Android escribe "A"
    T->>HK: Ctrl derecho baja
    KR->>AG: TECLAS(0, [])
    KR->>KR: volver a Modo PC (liberar)
```

### 11.4 Cuándo existe el teclado (RF-13)

Con la opción A (elegida por Mharco el 2026-12-31), el agente crea "Brinquito Teclado" al recibir `TECLADO(1)` y lo quita con `TECLADO(0)`; el mouse sigue creado todo el tiempo, como en el hito 1. La decisión queda en [ADR 0012](../docs/adr/0012-cuando-existe-el-teclado.md).

### 11.5 Atajos de Windows (RF-11.2)

El gancho de bajo nivel puede descartar `Win`, `Alt+Tab`, `Alt+F4`, `Ctrl+Esc` y `Alt+Esc`, así que se pueden mandar al celular. No puede con `Ctrl+Alt+Supr` ni con `Win+L`: para esos se mantiene lo del hito 1 (al ver `Ctrl` y `Alt` reales abajo a la vez, o un cambio de sesión, se vuelve a Modo PC). El `Ctrl` falso que Windows agrega con `AltGr` se reconoce porque su código de exploración trae la marca 0x200 y llega justo antes del `Alt` derecho.

### 11.6 Pruebas

| Nivel | Qué se prueba |
|-------|---------------|
| Unitarias C# | `ScanCodeToHid` (letras, números, ISO en español, extendidas, numérico, desconocidas), `KeyRouter` (repeticiones, 7 teclas, modificadores, "soltar" que le toca a Windows, `AltGr`, tecla de regreso, multimedia, atajos al dispositivo), nuevas transiciones de `ModeStateMachine`. |
| Unitarias Kotlin | `HidKeyboardDescriptor`, bytes exactos de `UHID_CREATE2` del teclado y del reporte de 8 bytes. |
| Contrato | Vectores nuevos de `TECLAS` y `TECLADO` en `protocolo/vectores.json` (versión 2). |
| En los equipos | Lista nueva en `docs/pruebas-hito2.md`: escribir con tildes y `ñ`, `@` con `AltGr`, atajos, repetición, nada llega a la PC, nada queda pegado al volver. |

## 12. Hito 3: portapapeles

Responde a requirements.md §9. Mharco eligió la opción A de RF-14 (sincronizar al cruzar) el 2027-01-01; §12.7 queda como referencia de lo que cambiaría con la opción B.

### 12.1 Decisiones

| Decisión | Elección | Por qué |
|----------|----------|---------|
| Cuándo | **Al cruzar** (RF-14, opción A, elegida por Mharco; [ADR 0013](../docs/adr/0013-portapapeles-al-cruzar.md)) | El usuario solo pega en el lado donde está el mouse, así que basta con pasar el texto en el momento del salto. No hay que escuchar el portapapeles del celular todo el tiempo. |
| Quién lee el portapapeles de Android | El **agente**, con el servicio del sistema `clipboard` (interfaz interna `IClipboard`) por reflexión, como paquete `com.android.shell` | El agente ya corre como usuario `shell` (uid 2000), y Android deja a `Shell` leer el portapapeles sin tener una ventana al frente, que es lo que Android 10+ exige a las apps normales (hasta donde se sabe, por el permiso `READ_CLIPBOARD_IN_BACKGROUND` que `Shell` tiene para pruebas; se confirma en el POCO en T11.1). Así lo hacen otras herramientas que corren con permisos de ADB (en Android normal sale el aviso "Shell pegó desde tu portapapeles" [9]). No hace falta instalar nada. |
| Cómo se lee en Windows | `AddClipboardFormatListener` en una ventana solo de mensajes, que recibe `WM_CLIPBOARDUPDATE`; el texto se lee con `CF_UNICODETEXT` en ese momento y se guarda | Leer al copiar (y no al saltar) deja el salto rápido: si otro programa tiene el portapapeles abierto, el salto no espera. |
| Mensaje | Uno nuevo de **largo variable**, `PORTAPAPELES`, con cabecera fija y el texto en UTF-8 ([ADR 0014](../docs/adr/0014-mensajes-de-largo-variable.md), amplía el 0006) | Un texto no cabe en un mensaje de tamaño fijo. La cabecera dice cuánto mide, así el lector sigue sabiendo dónde termina cada mensaje. |
| Versión del protocolo | Sube a **3** | Un agente viejo responde `ERROR` por versión y la PC copia el jar nuevo (§5.1). |
| Solo texto | Sí (RF-15) | Una imagen en Android es una dirección `content://` de una app; para servirla desde la PC haría falta una app con un `ContentProvider`. |

### 12.2 El portapapeles de Android desde el agente

El agente no compila contra `android.jar` ([ADR 0009](../docs/adr/0009-agente-sin-android-jar.md)), así que todo va por reflexión:

1. `android.os.ServiceManager.getService("clipboard")` → el `IBinder` del servicio.
2. `android.content.IClipboard$Stub.asInterface(binder)` → el objeto con `getPrimaryClip`, `setPrimaryClip` y `getPrimaryClipDescription`.
3. Los parámetros de esos métodos cambiaron entre versiones (en Android 10 y 11 es `(paquete, usuario)`; después se agregó una etiqueta de atribución y, en Android 14, el número de dispositivo virtual). El agente no tiene una tabla por versión: busca el método por nombre y arma los argumentos **por su tipo**, en orden: el primer `String` es `"com.android.shell"`, los demás `String` van en `null`, el primer `int` es el usuario 0 y el segundo, el dispositivo 0 (`ArgumentosDeIClipboard`, lógica pura con TDD). Si hay varias versiones del método, prueba de la más larga a la más corta.
4. Escribir: `android.content.ClipData.newPlainText("Brinquito", texto)` y `setPrimaryClip(clip, …)`.
5. Leer: `getPrimaryClip(…)`; si tiene al menos un elemento, se toma `getItemAt(0).getText()`. Si no hay texto (una imagen, por ejemplo), se responde "sin texto". Si la descripción trae `android.content.extra.IS_SENSITIVE` en verdadero, se responde "sensible" (RF-16.2).

**Lo que hace el agente para no avisar de más:** guarda el texto que él mismo puso y el último que mandó a la PC. Antes de leer, pide `getPrimaryClipDescription` (no muestra aviso) y compara su marca de tiempo (`getTimestamp`, Android 8+) con la de la última vez: si no cambió, contesta "sin cambios" sin llamar a `getPrimaryClip`, que es la llamada que hace salir el aviso de Android 12+.

Esto corre en el mismo hilo que lee el socket: así el texto queda puesto antes de que se procese cualquier `TECLAS` que llegue detrás (RF-14.1). Una llamada al servicio del portapapeles toma unos pocos milisegundos; se mide en T11.1.

**Lo que no se sabe todavía (se prueba en T11.1, en el POCO):** si HyperOS agrega su propio control del portapapeles para `Shell`, y cuánto tarda cada llamada en Android 15.

### 12.3 Componentes nuevos

| Componente | Lado | Responsabilidad | Requisitos |
|------------|------|-----------------|------------|
| `ArgumentosDeIClipboard` | Agente | Lógica pura: dada la lista de tipos de parámetros de un método de `IClipboard`, arma los argumentos (§12.2, paso 3). | RF-14 |
| `PortapapelesAndroid` | Agente (solo en el equipo) | Implementa `Portapapeles` (`leer()`, `escribir(texto)`) con la reflexión de §12.2. Fuera de la cobertura, como `UhidDevice` (ADR 0009). | RF-14, RF-15 |
| `SincroDelAgente` | Agente | Lógica pura: recuerda lo puesto y lo mandado, decide entre "texto", "sin cambios", "sin texto", "sensible" y "muy grande"; convierte saltos de línea. | RF-14.3, RF-15, RF-16.2 |
| `Sesion` (cambia) | Agente | `PORTAPAPELES` de la PC → escribir; `PEDIR_PORTAPAPELES` → contestar con `PORTAPAPELES`. Un fallo del portapapeles nunca corta la sesión (RF-17.1). | RF-14, RF-17 |
| `ClipboardSync` | Core | Lógica pura: guarda el último texto copiado en la PC (con su número de secuencia) y el último sincronizado en cada sentido; al saltar, dice si hay que mandar; al recibir del agente, dice si hay que escribir en Windows. Aplica los límites de RF-15. | RF-14, RF-15 |
| `ModeStateMachine` (cambia) | Core | Al entrar en Modo dispositivo, la orden `MandarPortapapelesAlCelular` va **antes** de `TECLADO(1)`. Al salir por la tecla de regreso, después de liberar, la orden `TraerPortapapelesDelCelular`. Al salir por fallo, no se pide nada. | RF-14.1, RF-14.2, RF-14.4 |
| `ILocalClipboard` | Core (puerto) | `TextoCambiado` (evento con texto y si es privado), `Escribir(texto)`. | RF-14, RF-16.1 |
| `WindowsClipboard` | Windows | Ventana solo de mensajes con `AddClipboardFormatListener`; en `WM_CLIPBOARDUPDATE` lee `CF_UNICODETEXT` y mira los formatos de privacidad de RF-16.1; escribe con `OpenClipboard`/`SetClipboardData` en el hilo de la interfaz, con reintentos cortos si otro programa lo tiene abierto. No se dispara a sí mismo: ignora el aviso que causa su propia escritura (compara `GetClipboardSequenceNumber`). | RF-14, RF-16.1, RF-17.1 |
| `TrayApp` (cambia) | App | Menú **Compartir portapapeles** y la última frase de estado del portapapeles (por ejemplo, "El texto copiado es muy grande para el celular"). | RF-15.3, RF-16.4, RF-17 |

### 12.4 Mensajes nuevos (protocolo v3)

| Tipo | Nombre | Sentido | Carga | Tamaño total |
|------|--------|---------|-------|--------------|
| `0x30` | `PORTAPAPELES` | ambos | estado (u8: 0 texto, 1 sin cambios, 2 sin texto, 3 sensible, 4 muy grande, 5 no se pudo) + largo (u32) + texto en UTF-8 (`largo` bytes) | 6 + largo |
| `0x31` | `PEDIR_PORTAPAPELES` | PC → agente | — | 1 |

Reglas:

- El largo máximo es 262 144 bytes (256 KiB). Un `PORTAPAPELES` con un largo mayor es un error de protocolo: el lector no espera esos bytes.
- La PC solo manda el estado 0 (texto). El agente contesta cada `PEDIR_PORTAPAPELES` con exactamente un `PORTAPAPELES`, con el estado que corresponda; si no es 0, el largo es 0.
- Los saltos de línea viajan como `\n`; la PC los convierte a `\r\n` al escribir en Windows.

### 12.5 Flujo

```mermaid
sequenceDiagram
    participant W as Windows (portapapeles)
    participant PC as Brinquito (PC)
    participant AG as Agente
    participant A as Android (portapapeles)

    W->>PC: WM_CLIPBOARDUPDATE (el usuario copió)
    PC->>PC: guarda el texto
    Note over PC: el mouse empuja el borde
    PC->>AG: PORTAPAPELES(texto)
    AG->>A: setPrimaryClip
    PC->>AG: TECLADO(1)
    Note over A: Ctrl+V pega lo de la PC
    Note over A: el usuario copia algo en el celular
    Note over PC: Ctrl derecho
    PC->>PC: liberar mouse y teclado
    PC->>AG: PEDIR_PORTAPAPELES
    AG->>A: getPrimaryClipDescription (¿cambió?)
    AG->>A: getPrimaryClip
    AG-->>PC: PORTAPAPELES(texto)
    PC->>W: SetClipboardData
```

### 12.6 Pruebas

| Nivel | Qué se prueba |
|-------|---------------|
| Unitarias C# | `ClipboardSync` (mandar solo si cambió, no rebotar lo que vino del celular, límites, privado no se manda, saltos de línea), orden de las órdenes en `ModeStateMachine` (portapapeles antes de `TECLADO(1)`; pedir solo al volver con la tecla), lectura de `PORTAPAPELES` partido en varios trozos y con largo inválido. |
| Unitarias Kotlin | `ArgumentosDeIClipboard` con las firmas de Android 10, 12 y 14; `SincroDelAgente` (todos los estados); la `Sesion` con un portapapeles falso (un fallo no corta la sesión; `PEDIR` siempre tiene respuesta). |
| Contrato | Vectores nuevos en `protocolo/vectores.json` (versión 3): texto vacío, con tildes y emoji, sin cambios, sensible, `PEDIR_PORTAPAPELES`, y un largo inválido. |
| En los equipos | `docs/pruebas-hito3.md`: PC → celular, celular → PC, texto con emoji y saltos de línea, texto grande, contraseña desde un administrador de contraseñas, avisos de Android, desconectar en medio. |

### 12.7 Si se elige la opción B (siempre)

- La PC manda `PORTAPAPELES` en cada `WM_CLIPBOARDUPDATE`, esté donde esté el mouse.
- El agente se suscribe a los cambios con `addPrimaryClipChangedListener`. Esa llamada pide un objeto `IOnPrimaryClipChangedListener`, que es una clase de Android: hay que agregar al agente una clase "de mentira" solo para compilar (no va en el jar) y heredar de ella. Es un cambio al ADR 0009.
- El agente manda `PORTAPAPELES` por su cuenta, así que el socket necesita un candado para escribir desde dos hilos.
- Cada copia en el celular hace salir el aviso de Android 12+.

### Fuentes del hito 3

9. Usuarios de scrcpy en Android normal ven "Shell pasted from your clipboard" al copiar, es decir, `Shell` sí puede leer el portapapeles: <https://discuss.grapheneos.org/d/14510-scrcpy-and-copy-paste>
10. Cómo Android 10+ limita el portapapeles a la app con foco y al teclado activo: <https://xckevin.github.io/en/blog/android-clipboardmanager-coordinator/>
11. Avisos del portapapeles en Android 12 y 13: <https://developer.android.com/guide/topics/text/copy-paste>
12. `AddClipboardFormatListener` y `WM_CLIPBOARDUPDATE` (Win32): <https://learn.microsoft.com/windows/win32/dataxchg/using-the-clipboard>
13. Formatos para que un contenido no se comparta con otros dispositivos ni quede en el historial (`ExcludeClipboardContentFromMonitorProcessing`, `CanUploadToCloudClipboard`, `CanIncludeInClipboardHistory`): <https://learn.microsoft.com/windows/win32/dataxchg/clipboard-formats>
