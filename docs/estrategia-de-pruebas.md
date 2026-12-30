# Estrategia de pruebas

> Cómo se asegura que Brinquito hace lo que dicen los [requisitos](../specs/requirements.md) **sin sorpresas**.
> Complementa [specs/design.md §8](../specs/design.md) y [arquitectura.md](arquitectura.md).

## 1. Principios

1. **TDD donde está la lógica.** En el núcleo (C#) y en la lógica del agente (Kotlin), cada comportamiento empieza
   con una prueba en rojo. Sin prueba, no hay código.
2. **El hardware se usa lo menos posible, pero se usa.** Lo que se puede probar sin celular se prueba sin celular;
   lo que necesita el equipo de verdad tiene su lista en [pruebas-hito1.md](pruebas-hito1.md).
3. **Lo riesgoso primero.** La prueba rápida de UHID va antes que todo lo demás ([ADR 0008](adr/0008-probar-uhid-antes-de-windows.md)).
4. **El CI es el árbitro.** Un PR se fusiona solo con el CI en verde (tarea T0.6: proteger `main`).
5. **Cada requisito tiene su prueba.** La matriz de §6 dice cuál.

## 2. Pirámide

```mermaid
flowchart TB
    M["<b>A mano en los equipos</b><br/>pocas, lentas, imprescindibles<br/>pruebas-hito1.md"]
    I["<b>Integración y contrato</b><br/>adaptador ADB contra agente falso en TCP<br/>vectores del protocolo en C# y Kotlin"]
    U["<b>Unitarias (TDD)</b><br/>muchas, en milisegundos<br/>núcleo C# y lógica del agente"]
    A["<b>Reglas de arquitectura</b><br/>dependencias permitidas entre proyectos"]
    M --- I --- U --- A
    style M fill:#f9d6a5,stroke:#b07a2a
    style I fill:#cfe3f7,stroke:#3d6fa3
    style U fill:#cdeccd,stroke:#3c8a3c
    style A fill:#e6e6e6,stroke:#888
```

| Nivel | Herramientas | Dónde corre | Cuándo |
|-------|--------------|-------------|--------|
| Reglas de arquitectura | xUnit (reflexión y lectura de `.csproj`) | CI Linux y Windows | Siempre (ya existen) |
| Unitarias C# | xUnit v3, `FakeTimeProvider`, dobles a mano | CI Linux y Windows, la computadora de Mharco | Desde la Fase 1 |
| Unitarias Kotlin | JUnit 5, AssertJ | CI, cualquier computadora con Java 17 | Ya existen para UHID |
| Contrato | `protocolo/vectores.json` leído por los dos lados; `ContratoConElAgenteTests` | CI | Ya existe la de constantes; vectores en T1.1 |
| Integración PC | `DeviceConnection` contra `AgenteFalso` (servidor TCP en la prueba) | CI | Fase 3 |
| A mano | [pruebas-hito1.md](pruebas-hito1.md) | Laptop + POCO + tablet | Al cerrar cada fase |

## 3. Cómo se escribe una prueba

- **Nombre en español que se lea como una regla:** `ElEmpujeSeReiniciaConUnMovimientoHaciaAdentro`,
  `` `input2 con botón izquierdo, dx 5 y dy -3 da los bytes esperados` ``.
- **Arrange / Act / Assert**, una sola acción por prueba.
- **Los números vienen de la especificación:** si una prueba usa 30 px, 300 ms o 4 ms, el comentario cita el
  requisito (RF-3.1, RF-3.2, RF-4.2).
- **Casos límite siempre:** −32768 y 32767 en `MOVER`, ±127 en los reportes HID, empuje de exactamente 30 px,
  mensajes partidos en trozos de 1 byte.
- **Nada de esperas reales.** El tiempo se simula con `FakeTimeProvider`; ninguna prueba usa `Thread.Sleep`.
- **Dobles hechos a mano** para los puertos, en `tests/` (por ejemplo `CanalEnMemoria`, `MouseLocalGrabador`).
  Graban lo que reciben para comprobar el orden (por ejemplo: "lo primero al salir es `Release`").

Ejemplo del ciclo (Fase 4, `EdgeDetector`):

```csharp
[Fact]
public void SaltaCuandoElEmpujeAcumuladoLlegaA30Px() // RF-3.1
{
    var detector = new EdgeDetector(Escritorio1920x1080, JumpEdge.Right, distanciaMinima: 30, tiempo);

    detector.Mover(new MouseMove(Dx: 10, Dy: 0, CursorX: 1919, CursorY: 500, Timestamp: 0));
    var salto = detector.Mover(new MouseMove(Dx: 25, Dy: 0, CursorX: 1919, CursorY: 500, Timestamp: 1));

    Assert.True(salto);
}
```

Primero falla porque `EdgeDetector` no existe; después se escribe lo mínimo para que pase; después se limpia.

## 4. Lo que **no** se prueba automáticamente, y por qué

| Qué | Por qué no | Cómo se cubre |
|-----|------------|---------------|
| `Brinquito.Windows` (Raw Input, ganchos, ventana de 1×1) | Necesita un escritorio de Windows con mouse real | Se mantiene delgado (solo traduce); el CI lo compila; P2 y P3 de la lista a mano |
| `Brinquito.App` (bandeja y ajustes) | Interfaz gráfica | Pequeño a propósito; T6.1 a mano |
| `UhidDevice`, `PruebaUhid`, `Main` del agente | Necesitan `/dev/uhid` de un Android | P0 de la lista a mano; los bytes que escriben sí están probados (`UhidEventsTest`) |
| Latencia y fluidez reales | Dependen del cable, el equipo y la carga | T5.3 mide con los ecos del latido; P4 de la lista |

Por eso Kover excluye esas tres clases del agente, y la cobertura de C# se mide solo en `Brinquito.Core`.

## 5. Cobertura y calidad en el CI

| Comprobación | Herramienta | Mínimo | Dónde |
|--------------|-------------|--------|-------|
| Cobertura de líneas del núcleo C# | coverlet (`--coverlet-threshold 80`) | 80 % (RNF-9) | job `windows` |
| Cobertura de líneas del agente | Kover (`koverVerify`) | 80 % (RNF-9) | job `agente` |
| Estilo Kotlin | ktlint | sin errores | job `agente` |
| Advertencias del compilador | `TreatWarningsAsErrors`, `allWarningsAsErrors` | cero | todos |
| Núcleo sin Windows | pruebas en `ubuntu-latest` | pasan | job `nucleo-linux` |
| Agente dentro del ejecutable | lectura de recursos de `Brinquito.dll` | presente | job `windows` |

La cobertura es una alarma, no una meta: una prueba sin aserciones sube el número sin probar nada. La revisión del PR
mira que cada prueba compruebe un comportamiento.

## 6. Matriz requisito → prueba

| Requisito | Unitaria / contrato | Integración | A mano |
|-----------|---------------------|-------------|--------|
| RF-1 Encontrar el dispositivo y preparar el agente | `AdbLocator` (T3.1) | `DeviceConnection` con agente falso (T3.3) | P1.1, P1.2 |
| RF-2 Borde de salto | `EdgeDetector` (T4.1), incluido multimonitor | — | P2.9 |
| RF-3 Brincar al dispositivo | `EdgeDetector`, `ModeStateMachine` (T4.1, T4.2) | — | P2.1 a P2.3, P2.5 |
| RF-4 Mover el puntero | `MotionCoalescer` (T4.3), protocolo (T1.2, T1.3), partición de movimientos (T2.2) | — | P0, P2.4 |
| RF-5 Clics y rueda | protocolo `BOTONES`/`RUEDA`, `UhidEvents.reporteMouse` | — | P2.6 a P2.8 |
| RF-6 Volver a la PC | `ModeStateMachine` (T4.2, T5.1) | — | P3.1 |
| RF-7 Fallos sin atrapar el mouse | `ModeStateMachine` ("liberar primero"), `Heartbeat` (T3.2) | corte del socket (T3.3) | P3.2 a P3.6 |
| RF-8 Estado a la vista | — | — | T6.1 |
| RNF-1, RNF-2 Latencia y fluidez | `Heartbeat` calcula la latencia (T3.2) | — | P0.5, P4 |
| RNF-3 Latido | `Heartbeat` (T3.2) | — | — |
| RNF-7 Seguridad | `ContratoConElAgenteTests` (socket local) | — | P1.4 |
| RNF-9 TDD y cobertura | — | — | CI |
| RNF-10 CI | — | — | CI en cada PR |

## 7. Comandos

```bash
# C# (desde windows/)
dotnet test --solution Brinquito.sln
dotnet test --project tests/Brinquito.Core.Tests --coverlet --coverlet-include "[Brinquito.Core]*" --coverlet-threshold 80

# Kotlin (desde agente/; en Windows: gradlew.bat)
./gradlew test ktlintCheck koverVerify
./gradlew koverHtmlReport   # reporte en build/reports/kover/html/index.html
./gradlew agenteJar         # necesita el Android SDK (ANDROID_HOME)
```
