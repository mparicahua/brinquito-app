# Brinquito App — Arquitectura

> Complementa [specs/design.md](../specs/design.md): el diseño dice **qué** hace cada pieza; este documento dice
> **cómo se organizan** y qué reglas protegen esa organización. Las decisiones, con su porqué, están en
> [docs/adr/](adr/). Estado: v1 (2026-12-30), antes de escribir la lógica.

## 1. Idea en una frase

Un **núcleo** en C# puro decide todo (cuándo brincar, qué mandar, cuándo volver) y no sabe nada de Windows ni de
ADB. Alrededor, **adaptadores** delgados traducen el mundo real a ese núcleo: el mouse de Windows, el celular por
ADB y la ventana de la bandeja. Así casi toda la lógica se prueba en milisegundos, sin celular y sin Windows
([ADR 0004](adr/0004-capas-con-puertos-y-adaptadores.md)).

## 2. Capas

```mermaid
flowchart TB
    subgraph PC["PC con Windows"]
        direction TB
        APP["<b>Brinquito.App</b><br/>net10.0-windows · WinForms<br/>raíz de composición: icono, ajustes,<br/>crea los adaptadores y el núcleo"]
        subgraph ADAPT["Adaptadores"]
            direction LR
            WIN["<b>Brinquito.Windows</b><br/>net10.0-windows<br/>Raw Input, gancho WH_MOUSE_LL,<br/>puntero oculto, tecla de regreso,<br/>monitores, sesión"]
            ADB["<b>Brinquito.Adb</b><br/>net10.0<br/>AdvancedSharpAdbClient:<br/>dispositivos, copiar y lanzar<br/>el agente, adb forward, socket"]
        end
        CORE["<b>Brinquito.Core</b><br/>net10.0 · sin paquetes<br/>modelo, puertos, protocolo,<br/>EdgeDetector, ModeStateMachine,<br/>MotionCoalescer, Heartbeat"]
    end
    subgraph DEV["Celular o tablet Android"]
        AG["<b>agente/</b> (Kotlin → dex)<br/>app_process como usuario shell<br/>protocolo + mouse virtual UHID"]
    end

    APP --> WIN
    APP --> ADB
    APP --> CORE
    WIN --> CORE
    ADB --> CORE
    ADB == "socket TCP ⇄ adb forward ⇄ localabstract:brinquito" ==> AG
```

Las flechas son "depende de". **Todas apuntan hacia el núcleo**; el núcleo no apunta a nadie.

| Capa | Proyecto | Qué contiene | Qué no puede contener | Cómo se prueba |
|------|----------|--------------|------------------------|----------------|
| Núcleo | `windows/src/Brinquito.Core` | Modelo (`JumpEdge`, `MouseButtons`, `PixelRect`…), puertos (interfaces), protocolo, detección de borde, máquina de estados, agrupación de movimiento, latido | Windows, red, ADB, archivos, hilos propios, paquetes NuGet | TDD con xUnit, cobertura ≥ 80 % en el CI |
| Adaptador ADB | `windows/src/Brinquito.Adb` | Implementa `IDeviceManager` e `IDeviceChannel` | Windows, interfaz gráfica, lógica de bordes o estados | Integración con un agente falso en TCP (sin celular) |
| Adaptador Windows | `windows/src/Brinquito.Windows` | Implementa `IInputEvents`, `ILocalMouse`, `IDesktopLayout` con la API de Windows | ADB, decisiones (solo traduce) | Compila en el CI; se prueba a mano con [pruebas-hito1.md](pruebas-hito1.md) |
| App | `windows/src/Brinquito.App` | `Program`, icono, ventana de ajustes, guardar ajustes; conecta todo | Lógica de negocio | A mano (es pequeña a propósito) |
| Agente | `agente/` | Protocolo (lado Kotlin), codificador UHID, acceso a `/dev/uhid`, `Main` | Bordes, ajustes, Windows | JUnit 5 + Kover ≥ 80 %; el acceso a `/dev/uhid` en los equipos |

## 3. Puertos

Un **puerto** es una interfaz que el núcleo define para hablar con el mundo. Los adaptadores la implementan; en las
pruebas se usan dobles (falsos) hechos a mano.

```mermaid
classDiagram
    direction LR
    class IInputEvents {
        <<puerto de entrada>>
        +MouseMoved : MouseMove
        +ButtonsChanged : MouseButtons
        +WheelTurned : int
        +ReturnKeyPressed
        +SessionLocked
    }
    class ILocalMouse {
        <<puerto de salida>>
        +Capture()
        +Release()
        +MoveCursorTo(x, y)
    }
    class IDesktopLayout {
        <<puerto de salida>>
        +Monitors : PixelRect[]
    }
    class IDeviceManager {
        <<puerto de salida>>
        +ListDevicesAsync()
        +StartAgentAsync(serial) IDeviceChannel
    }
    class IDeviceChannel {
        <<puerto de salida>>
        +SendAsync(bytes)
        +ReceiveAsync(buffer) int
    }
    class TimeProvider {
        <<de .NET>>
        +GetTimestamp()
        +CreateTimer()
    }
    Core ..> IInputEvents : escucha
    Core ..> ILocalMouse : ordena
    Core ..> IDesktopLayout : consulta
    Core ..> IDeviceManager : usa
    Core ..> IDeviceChannel : manda y lee bytes
    Core ..> TimeProvider : mide el tiempo
    WindowsAdapter ..|> IInputEvents
    WindowsAdapter ..|> ILocalMouse
    WindowsAdapter ..|> IDesktopLayout
    AdbAdapter ..|> IDeviceManager
    AdbAdapter ..|> IDeviceChannel
```

| Puerto | Lo implementa | Doble para pruebas | Requisitos |
|--------|---------------|--------------------|------------|
| `IInputEvents` | `Brinquito.Windows` (`RawMouseInput`, `ReturnHotkey`, aviso de sesión) | Clase que dispara los eventos a mano | RF-3 a RF-7 |
| `ILocalMouse` | `Brinquito.Windows` (`MouseBlocker` + `CursorHider`) | Graba las órdenes en una lista para comprobar su orden | RF-3.4, RF-3.5, RF-6, RF-7 |
| `IDesktopLayout` | `Brinquito.Windows` (`Screen.AllScreens`) | Lista de rectángulos fija | RF-2.2 |
| `IDeviceManager` | `Brinquito.Adb` | Devuelve dispositivos inventados y un canal en memoria | RF-1 |
| `IDeviceChannel` | `Brinquito.Adb` (socket TCP con `NoDelay`) | Canal en memoria (dos colas de bytes) | RF-4, RF-7, RNF-3 |
| `TimeProvider` | .NET (`TimeProvider.System`) | `FakeTimeProvider` (`Microsoft.Extensions.TimeProvider.Testing`) | RF-3.2 (pausa de 300 ms), RF-4.2 (4 ms), RF-7.2 (1 s) |

Los puertos ya están en el código (`windows/src/Brinquito.Core/Puertos/`), con comentarios que citan los requisitos.
Se pueden ajustar mientras se escriben sus pruebas, pero siempre en el núcleo.

> El canal es **de bytes**, no de mensajes, a propósito: así el protocolo completo (mensajes partidos, pegados,
> tipos desconocidos) vive en el núcleo y se prueba sin red.

## 4. Reglas que protegen la arquitectura

Estas reglas están escritas como **pruebas automáticas**, así que el CI falla si alguien las rompe sin darse cuenta:

| Regla | Dónde se comprueba |
|-------|--------------------|
| `Brinquito.Core` solo usa ensamblados de la biblioteca base de .NET (nada de `System.Windows`, `System.Net`, `Microsoft.Win32`, ADB…) | `Brinquito.Core.Tests/ReglasDeArquitecturaTests` |
| `Brinquito.Core.csproj` no tiene paquetes NuGet ni referencias a otros proyectos, y apunta a `net10.0` sin Windows | ídem |
| `Brinquito.Adb` solo referencia al núcleo y no usa Windows | `Brinquito.Adb.Tests/ReglasDeArquitecturaTests` |
| `Brinquito.Windows` solo referencia al núcleo (no a ADB) | ídem |
| El socket, la ruta del jar y la versión mínima de Android son los mismos en C# y en Kotlin | `Brinquito.Adb.Tests/ContratoConElAgenteTests` |
| El núcleo y el adaptador ADB compilan y pasan sus pruebas **en Linux** | job `nucleo-linux` del CI |
| Ninguna advertencia del compilador pasa (C# y Kotlin) | `TreatWarningsAsErrors` y `allWarningsAsErrors` |
| Las versiones de NuGet están en un solo archivo | `windows/Directory.Packages.props` (gestión central) |

## 5. Hilos y tiempo real

El mouse no puede trabarse nunca. Por eso cada parte tiene un trabajo y un hilo claros:

```mermaid
flowchart LR
    subgraph H1["Hilo de mensajes de Windows (la app)"]
        RI["WM_INPUT<br/>Raw Input"] --> NU["Núcleo<br/>(decide, en µs)"]
        HK["Gancho WH_MOUSE_LL<br/>solo lee una bandera"]
    end
    subgraph H2["Hilo de envío"]
        CO["MotionCoalescer<br/>cada 4 ms"] --> TX["IDeviceChannel.SendAsync"]
    end
    subgraph H3["Hilo de lectura"]
        RX["IDeviceChannel.ReceiveAsync"] --> HB["Heartbeat / ECO"]
    end
    NU -- "movimiento acumulado" --> CO
    HB -- "canal perdido" --> NU
    NU -- "Capture / Release" --> HK
```

Reglas:

1. **El gancho del mouse no espera nada.** Windows lo quita si tarda (unos 300 ms a 1 s); por eso solo lee una
   bandera `volatile` y devuelve. Nunca llama a la red ni al núcleo.
2. **El núcleo no hace E/S.** Recibe eventos, decide y devuelve órdenes. No bloquea.
3. **La red va en su propio hilo.** Un `SendAsync` lento nunca frena la lectura del mouse; si el canal se traba, el
   latido lo detecta y el núcleo libera el mouse (RF-7.2).
4. **Liberar primero.** Al salir del Modo dispositivo, lo primero es `ILocalMouse.Release()`, que nunca lanza
   excepciones (design.md §4.2).

## 6. Manejo de errores

| Situación | Quién la detecta | Qué pasa |
|-----------|------------------|----------|
| Cable desconectado, agente cerrado | `ReceiveAsync` devuelve 0 o falla | El núcleo pasa a `NoDevice` y libera el mouse en < 500 ms (RF-7.1) |
| Agente trabado | `Heartbeat` (sin `ECO` en 1 s) | Igual que el anterior (RF-7.2) |
| Versión del agente distinta | Respuesta `ERROR` al `HOLA` | El adaptador ADB copia el jar correcto y reintenta |
| Mensaje con tipo desconocido | `ProtocolReader` | Error de protocolo: se cierra el canal (design.md §6) |
| La app se cae | Windows | Quita el gancho y la ventana de 1×1 solos: el mouse vuelve (RF-7.3, [ADR 0007](adr/0007-captura-con-raw-input-y-gancho.md)) |
| Sesión bloqueada, `Ctrl+Alt+Supr` | `IInputEvents.SessionLocked` | Vuelve a Modo PC (RF-7.4) |

Las excepciones no cruzan capas: cada adaptador las convierte en un evento o un resultado que el núcleo entiende.

## 7. Estructura del repositorio

```
brinquito-app/
├─ specs/                         requisitos, diseño y tareas (SDD)
├─ docs/
│  ├─ arquitectura.md             este documento
│  ├─ estrategia-de-pruebas.md    cómo se prueba cada capa
│  ├─ pruebas-hito1.md            lista de pruebas a mano en los equipos
│  ├─ prototipo-uhid.md           paso a paso de la prueba rápida de UHID
│  └─ adr/                        registro de decisiones
├─ windows/
│  ├─ Brinquito.sln
│  ├─ global.json                 versión del SDK y ejecutor de pruebas
│  ├─ Directory.Build.props       ajustes comunes (advertencias = errores…)
│  ├─ Directory.Packages.props    versiones de NuGet
│  ├─ src/Brinquito.Core/         Modelo/ y Puertos/
│  ├─ src/Brinquito.Adb/
│  ├─ src/Brinquito.Windows/
│  ├─ src/Brinquito.App/
│  └─ tests/                      Brinquito.Core.Tests, Brinquito.Adb.Tests, Compartido/
├─ agente/                        Gradle (Kotlin/JVM), wrapper 9.6
│  └─ src/main/kotlin/dev/brinquito/agente/
│     ├─ Contrato.kt  Main.kt
│     ├─ protocolo/               Mensaje, EscritorProtocolo, LectorProtocolo
│     ├─ servidor/                Sesion, Servidor, MouseUhid, SocketLocal
│     ├─ uhid/                    HidMouseDescriptor, UhidEvents, UhidDevice, Particion
│     └─ prototipo/               PruebaUhid, Circulo
├─ protocolo/vectores.json        mensajes de ejemplo en bytes (C# y Kotlin)
└─ .github/workflows/ci.yml
```

`protocolo/vectores.json` tiene los bytes de ejemplo que comparten las pruebas de C# y Kotlin.

### Qué hay en cada capa (hito 1)

| Capa | Clases | Pruebas |
|------|--------|---------|
| Núcleo `Protocolo/` | `Mensaje` y sus tipos, `ProtocolWriter`, `ProtocolReader`, `ProtocolVersion` | Vectores, mensajes partidos y pegados |
| Núcleo `Logica/` | `EdgeDetector`, `ModeStateMachine` (+ `Orden`), `MotionCoalescer`, `Heartbeat`, `LatencyStats`, `BrinquitoController` | TDD con `FakeTimeProvider` y dobles |
| Núcleo `Sesion/` | `AgentSession` (saludo, cola de envío, lectura, latido), `ConnectionSupervisor` (buscar, conectar, reconectar) | Agente en memoria |
| Adaptador ADB | `AdbLocator`, `AdbDeviceManager`, `TcpDeviceChannel` | Sistema de archivos falso; agente falso en TCP |
| Adaptador Windows | `RawMouseInput`, `LowLevelHooks`, `CursorHider`, `WindowsInput`, `WindowsMouse`, `WindowsDesktop` | A mano ([probar-hito1.md](probar-hito1.md)); una regla prohíbe cambios globales del puntero |
| App | `TrayApp`, `Ajustes`, `Registro`, `Iconos`, `Program` | A mano |
| Agente | `protocolo/` (`EscritorProtocolo`, `LectorProtocolo`), `servidor/` (`Sesion`, `Servidor`, `MouseUhid`, `SocketLocal`), `uhid/` (`Particion`, `UhidEvents`…), `Main` | JUnit 5 en la JVM; `MouseUhid`, `SocketLocal` y `Main` en el equipo |

Un detalle de hilos: el adaptador de Windows bloquea el mouse **al instante** con la bandera del gancho, desde
cualquier hilo, pero manda el trabajo con ventanas (ocultar el puntero, colocarlo) al hilo de la interfaz sin
esperar. Así, cuando se corta el cable y el aviso llega desde el hilo de la conexión, nunca se traba con el hilo del
mouse (§5).

## 8. Qué se puede cambiar sin miedo

- **La interfaz** (WinForms → WPF o WinUI): solo cambia `Brinquito.App`.
- **La forma de hablar con ADB** (AdvancedSharpAdbClient → `adb.exe`): solo cambia `Brinquito.Adb`.
- **El mecanismo del puntero** (UHID → accesibilidad, plan B de design.md §3): cambia el agente; la PC sigue igual
  porque el protocolo no depende del mecanismo.
- **Varios dispositivos o Wi-Fi** (después del hito): nuevos adaptadores detrás de los mismos puertos.
