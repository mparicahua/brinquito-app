# Brinquito App — Hito E: elegir equipo y compartir localhost (propuesta)

> Estado: **v0.2 (2027-01-01)**. Va **antes** del hito 4 (archivos). Mharco eligió el 2027-01-01 "el 1 ahora, el 2 luego": en este hito hay **un equipo activo a la vez**, elegido desde el menú del icono; tener dos equipos en uso al mismo tiempo (cada uno en su borde) queda para un hito posterior (§1.9).
> Mharco tomó las dos decisiones de §1.8 el 2027-01-01 ("las dos como sugieres"). Fases E1 y E2 programadas con TDD (2027-01-01); la prueba con los equipos (E0 y E3) está en [docs/probar-hito-equipos.md](../docs/probar-hito-equipos.md).
> **Por qué "hito E" y no "hito 4":** el hito 4 (archivos) ya está especificado en [hito4-archivos.md](hito4-archivos.md), con su guía [docs/probar-hito4.md](../docs/probar-hito4.md) y sus identificadores `RF-A…`. Para no renumerar nada de eso, este hito usa la letra **E** (de *equipos*): requisitos `RF-E1…`, fases `E0…E3`, tareas `TE0.1…`. El orden de construcción es: hitos 1 a 3 (listos) → **hito E** → hito 4 (archivos) → dos equipos a la vez → Wi-Fi.

**Objetivo del hito:** con el POCO y la tablet conectados por USB al mismo tiempo, elegir desde el menú del icono en cuál trabaja el mouse y el teclado, ver cuál está activo y cuáles están conectados, y abrir en los equipos una página que corre en la PC (`http://localhost:5500`) sin escribir comandos de `adb`.

---

## 1. Requisitos

### 1.1 Casos de uso

| ID | Caso de uso | Ejemplo |
|----|-------------|---------|
| CU-E1 | Tener el celular y la tablet enchufados y pasar de uno a otro sin desconectar cables | Responder un mensaje en el POCO y después seguir leyendo un PDF en la tablet |
| CU-E2 | Saber de un vistazo qué equipo está usando Brinquito y cuáles ve | Después de conectar la tablet, confirmar que el mouse sigue yendo al POCO |
| CU-E3 | Probar en el celular una página que se está programando en la PC | Live Server de VS Code en `localhost:5500` abierto en el Chrome del POCO, con recarga al guardar |
| CU-E4 | Lo mismo en la tablet, al mismo tiempo, para ver la versión de pantalla grande | La misma página en el POCO y en la tablet mientras se ajusta el CSS |

### 1.2 Lo que ya se sabe de la PC de Mharco (2027-01-01)

- `adb devices` mostró `35c3c100 device` (el POCO; `23013PC75G` es su modelo) y `127.0.0.1:5037 offline`, una entrada **fantasma** que deja alguna herramienta. Con las dos, `adb reverse` sin `-s` falló con *more than one device/emulator*.
- `adb -s 35c3c100 reverse tcp:5500 tcp:5500` funcionó: la página de la PC en el puerto 5500 cargó en el Chrome del POCO con `http://localhost:5500`.
- Hoy Brinquito usa **el primer equipo compatible** que encuentra (RF-1.6 del hito 1) y no deja elegir.

### 1.3 RF-E1 Ver los equipos conectados — MVP

*Como usuario, quiero ver en el menú del icono qué equipos están conectados y cuál usa Brinquito.*

1. El menú del icono debe tener un submenú **Equipos** con una línea por cada equipo que ve ADB, en el orden en que se conectaron.
2. Cada línea debe mostrar un **nombre legible** ("POCO F5 Pro", "Galaxy Tab S10 FE") y, en gris, la versión de Android ("Android 15"). El nombre se toma del nombre del equipo en sus ajustes; si no hay, del nombre comercial; si tampoco, del modelo (§2.4).
3. El equipo activo debe llevar un **check**.
4. Un equipo **no autorizado** debe aparecer deshabilitado con "acepta el aviso de depuración USB". Uno con Android menor al mínimo (RNF-6) debe aparecer deshabilitado con "necesita Android 10".
5. Las entradas **offline** (como `127.0.0.1:5037 offline`) **no** deben aparecer ni contarse.
6. Si no hay ningún equipo, el submenú debe decir "Ningún equipo conectado" (deshabilitado).
7. La línea de estado de arriba del menú debe nombrar el equipo activo ("Listo: POCO F5 Pro", como hoy) y, si hay más de uno conectado, cuántos más ("y 1 equipo más").
8. La lista debe actualizarse sola en menos de 2 s cuando se enchufa o desenchufa un equipo, aunque el menú esté abierto.

### 1.4 RF-E2 Elegir el equipo activo — MVP

*Como usuario, quiero elegir con un clic a qué equipo van el mouse y el teclado.*

1. Cuando el usuario haga clic en un equipo del submenú, el sistema debe cerrar la conexión con el equipo activo (el agente se cierra allí y desaparecen su puntero y "Brinquito Teclado") y conectarse con el elegido en menos de 3 s (como RF-1.4).
2. Hacer clic en el equipo que ya está activo no debe hacer nada.
3. El sistema debe **recordar** el último equipo elegido a mano (por su número de serie) aunque se cierre Brinquito o se reinicie la PC.
4. Al arrancar, o cuando vuelve a aparecer el equipo recordado, el sistema debe usarlo si está conectado y es compatible.
5. Si el equipo recordado **no** está conectado y hay otro compatible, el sistema debe usar el otro y decirlo en la línea de estado ("POCO F5 Pro no está conectado; usando Galaxy Tab S10 FE"), sin cambiar el recordado. Cuando el recordado vuelve, **no** le quita el mouse al otro: pasa a él la próxima vez que se corte la conexión o cuando el usuario lo elija (decidido, pregunta 2).
6. Si hay varios equipos, ninguno recordado todavía, el sistema debe usar el primero que se conectó y mostrar un aviso de Windows una sola vez: "Usando POCO F5 Pro. Puedes cambiar en Equipos".
7. Cambiar de equipo nunca debe dejar el mouse atrapado: si el cambio pasa estando en Modo dispositivo (por ejemplo, por una desconexión), primero se libera el mouse (RF-7) y después se conecta el otro.
8. Mientras se conecta el nuevo equipo, el salto por el borde no debe llevar a ninguno de los dos.

### 1.5 RF-E3 Borde de salto de cada equipo — MVP

1. El borde de salto se debe guardar **por equipo**, como ya pedía RF-2.3 del hito 1 y hoy no se cumple (hoy hay un solo borde para todos).
2. Al cambiar de equipo, el sistema debe usar el borde guardado de ese equipo; un equipo nuevo empieza con el borde que esté puesto en ese momento.
3. El submenú **Borde de salto** debe decir de qué equipo es ("Borde de salto (POCO F5 Pro)").
4. Esto prepara el hito de dos equipos a la vez, donde cada equipo tendrá su propio borde activo al mismo tiempo.

### 1.6 RF-E4 Compartir localhost — MVP

*Como usuario, quiero abrir en el celular una página que corre en mi PC escribiendo `localhost` y el mismo puerto.*

1. El menú del icono debe tener un submenú **Compartir localhost** con:
   - una línea por cada puerto guardado, con check si está compartido, por ejemplo "localhost:5500";
   - **Agregar puerto…**, que pide un número de 1 a 65535 en una ventanita;
   - **Quitar puerto**, con un submenú de los puertos guardados.
2. Cuando un puerto esté compartido, el sistema debe crear en **todos los equipos conectados y autorizados** (decidido, pregunta 1), no solo en el activo, el equivalente de `adb reverse tcp:P tcp:P`, de modo que `http://localhost:P` en el navegador del equipo abra lo que escucha en el puerto P de la PC.
3. Hacer clic en un puerto debe compartirlo o dejar de compartirlo, sin borrarlo de la lista.
4. El sistema debe **reponer** los puertos solo, en menos de 5 s, cuando un equipo se vuelve a conectar (cable, reinicio del celular, reinicio del servidor ADB por otra herramienta). No hace falta que el agente esté corriendo: compartir localhost funciona aunque el mouse no esté en uso o Brinquito esté en pausa.
5. Brinquito solo debe tocar los puertos de **su** lista. Si en el equipo ya hay un `reverse` de ese puerto que apunta a otro lado (por ejemplo, el 8081 de React Native hacia otro puerto), no debe cambiarlo; la línea debe decir "5500: ya lo usa otra herramienta en el POCO F5 Pro". Si ya existe igual (`tcp:P` → `tcp:P`, hecho a mano), lo toma como compartido y no lo duplica.
6. Al quitar o dejar de compartir un puerto, y al **Salir** de Brinquito, el sistema debe quitar de los equipos los `reverse` que creó él (los de otras herramientas no).
7. Si en la PC no hay nada escuchando en ese puerto, el puerto igual se comparte, pero la línea debe avisar "5500 · nada escucha en la PC" para que el usuario sepa por qué la página no carga. Se revisa cada vez que se abre el menú.
8. Si crear el `reverse` falla en un equipo, la línea debe decir por qué en una frase ("3000: el POCO no dejó abrir el puerto") y reintentarlo en la siguiente revisión, sin tumbar la conexión del mouse.
9. La lista de puertos y cuáles están compartidos se guardan en los ajustes.

### 1.7 Requisitos no funcionales

| ID | Requisito | Cómo se verifica |
|----|-----------|------------------|
| RNF-E1 | **Sin cambios en el agente ni en el protocolo.** Todo el hito vive en la PC y en ADB. | El PR no toca `agente/` ni `protocolo/vectores.json`. |
| RNF-E2 | **Consumo:** revisar los equipos y los puertos no debe subir RNF-4 (menos de 1 % de CPU en reposo). La lista de equipos ya se pide cada 1 s; los `reverse` se revisan cada 5 s, con una sola llamada por equipo. | Administrador de tareas con dos equipos y tres puertos. |
| RNF-E3 | **Seguridad:** un `reverse` solo lo puede usar el propio equipo (escucha en su `localhost`); Brinquito sigue sin abrir puertos de red en la PC ni en el equipo (RNF-7). Se dice en la guía que cualquier app del celular puede abrir ese `localhost`, igual que con `adb reverse` a mano. | Revisión y guía. |
| RNF-E4 | **Pruebas:** la elección del equipo (§2.2), la comparación de puertos deseados contra los que hay en cada equipo (§2.3), el nombre legible y los ajustes por equipo se desarrollan con TDD en `Brinquito.Core`, sin equipos. Cobertura ≥ 80 % como siempre. | CI. |
| RNF-E5 | **El mouse no se frena:** revisar equipos y puertos va por conexiones ADB aparte del canal del agente; con dos equipos conectados y tres puertos, el mouse debe seguir cumpliendo RNF-1 y RNF-2. | **Ver medición** con dos equipos (TE3.2). |

### 1.8 Decisiones de Mharco

**Decidido (Mharco, 2027-01-01): las dos recomendadas** ("Las dos como sugieres"). Se dejan las otras opciones como registro.

| # | Pregunta | Elegida ✅ | Otras opciones |
|---|----------|-------------|----------------|
| 1 | Los puertos de **Compartir localhost**, ¿van a **todos** los equipos conectados o solo al activo? | **A todos los conectados y autorizados.** No cuesta nada (no pasa por el agente) y deja ver la misma página en el POCO y en la tablet a la vez (CU-E4), aunque el mouse esté en uno solo. | **Solo al activo:** se mueven al cambiar de equipo. Más "ordenado", pero para ver la página en el otro equipo hay que cambiar el activo. |
| 2 | Si el equipo recordado **no** está conectado y hay otro, ¿qué hace Brinquito? | **Usar el otro** y decirlo en la línea de estado ("POCO F5 Pro no está conectado; usando Galaxy Tab S10 FE"). No cambia lo recordado. Cuando vuelve el recordado, **no** le quita el mouse al otro a mitad de uso: pasa a él la próxima vez que se corte la conexión o se elija a mano. | **Esperar al recordado** y mostrar "Conecta el POCO F5 Pro o elige otro en Equipos". Más predecible, pero si solo trajiste la tablet hay que abrir el menú cada vez. |

### 1.9 Fuera del hito E

- **Dos equipos en uso a la vez**, cada uno en su borde (el POCO a la derecha y la tablet a la izquierda), brincando a cualquiera sin tocar el menú. Mharco lo dejó para después ("el 2 luego"). Necesita dos agentes conectados a la vez, un detector de borde por equipo y que dos equipos no compartan borde. Queda como hito propio, después del hito 4. RF-E3 ya deja el borde guardado por equipo para eso.
- **Elegir equipo con un atajo de teclado** (por ejemplo, `Ctrl` derecho dos veces para pasar al siguiente). Se puede agregar después si el menú resulta lento.
- **Equipos por Wi-Fi** (depuración inalámbrica). Sigue al final del plan. Un equipo por Wi-Fi que ya esté conectado a ADB podría aparecer en la lista, pero no se prueba en este hito.
- **Abrir la página en el celular desde la PC** (mandar la dirección al Chrome del equipo). Se puede hacer después con `am start`.
- Compartir en el otro sentido (`adb forward`, abrir en la PC algo que corre en el celular).
- Elegir un puerto distinto en el equipo que en la PC (`tcp:8080` → `tcp:5500`). En este hito siempre es el mismo número en los dos lados.

---

## 2. Diseño

### 2.1 Decisiones

| Decisión | Elección | Por qué | Descartado |
|----------|----------|---------|------------|
| Cuántos equipos en uso | **Uno activo a la vez**, elegido en el menú ([ADR 0015](../docs/adr/0015-un-equipo-activo-a-la-vez.md), elegido por Mharco) | Cubre CU-E1 y CU-E2 con cambios chicos: el supervisor ya maneja una sesión; solo hay que decirle cuál. | Dos agentes a la vez (hito posterior). |
| Quién decide el equipo | Una función pura `EquipoElegido.Elegir(lista, recordado, actual)` en el núcleo, probada con TDD (§2.2). El `ConnectionSupervisor` la usa en vez de "el primero compatible". | Todas las reglas de RF-E2 (recordado, fantasma, no autorizado, no quitar el mouse a mitad de uso) se prueban sin equipos. | Decidirlo en la bandeja (no se podría probar). |
| Cómo se cambia | `ConnectionSupervisor.CambiarEquipo(serie)`: guarda la elección, cancela la sesión actual con su propio `CancellationToken` (libera el mouse como cualquier canal perdido) y el ciclo conecta el nuevo de inmediato, sin esperar el segundo de pausa. | Reutiliza el camino de desconexión que ya está probado (RF-7). | Una segunda sesión en paralelo (es el hito de dos equipos). |
| Localhost | **`adb reverse`** con `CreateReverseForwardAsync(equipo, "tcp:P", "tcp:P", allowRebind: false)` de AdvancedSharpAdbClient, y `ListReverseForwardAsync` para ver los que hay ([ADR 0016](../docs/adr/0016-compartir-localhost-con-adb-reverse.md)) | Es lo que Mharco ya probó a mano; no pasa por el agente ni por el protocolo; el equipo lo ve como su propio `localhost`, así que las páginas que exigen `localhost` (cámara, *service workers*) funcionan. | Abrir la página por la IP de la PC en la red (necesita la misma Wi-Fi, abrir el firewall y no es `localhost`). Pasarlo por el socket del agente (un proxy propio, mucho trabajo para lo mismo). |
| Reponer los puertos | Un **reconciliador** puro `PuertosCompartidos.Comparar(deseados, existentes)` que devuelve qué crear y qué quitar; corre cada 5 s y cuando aparece un equipo (§2.3) | ADB pierde los `reverse` al desconectar el cable o reiniciar el servidor; comparar "lo que debería haber" con "lo que hay" los repone sin tener que adivinar qué pasó. | Crearlos solo al conectar (no se enteraría si otra herramienta reinicia el servidor ADB). |
| No pisar otras herramientas | `allowRebind: false` y Brinquito solo quita los `reverse` de su lista que creó él en esta sesión o que son exactamente `tcp:P` → `tcp:P` | React Native, Flutter y otras usan `adb reverse`; Brinquito no debe romperlas. | Quitar todos los `reverse` al salir (`RemoveAllReverseForwardsAsync`). |
| Nombre legible | `settings get global device_name`; si sale vacío o `null`, `getprop ro.product.marketname`; si no, `getprop ro.product.model`; se guarda en memoria por serie (§2.4) | Es el nombre que el usuario ve en *Acerca del teléfono* y puede cambiar. Hay que confirmarlo en los dos equipos (TE0.1). | Mostrar la serie o el modelo (`23013PC75G` no le dice nada a nadie). |
| Ajustes | `EquipoRecordado` (serie), `BordePorEquipo` (serie → borde), `Puertos` (lista de número + compartido). El `Borde` de hoy pasa a ser el borde por defecto de un equipo nuevo. | Un archivo de ajustes viejo se sigue leyendo: los campos nuevos empiezan vacíos. | — |

### 2.2 Cómo se elige el equipo

`EquipoElegido.Elegir(lista, recordado, actual)` recibe la lista de ADB (ya sin las entradas offline), la serie recordada y la serie con la que hay sesión ahora (o ninguna), y devuelve una de tres respuestas: **usar** una serie, **esperar** (con la frase para la línea de estado) o **seguir** con la actual.

```mermaid
flowchart TD
    A[Lista de ADB] --> B{¿Hay sesión con un equipo<br/>que sigue conectado?}
    B -- sí --> S[Seguir con el actual<br/>aunque vuelva el recordado]
    B -- no --> C{¿El recordado está<br/>conectado y es compatible?}
    C -- sí --> U1[Usar el recordado]
    C -- no --> D{¿Hay recordado?}
    D -- no --> E{¿Hay algún compatible?}
    E -- sí --> U2[Usar el primero que se conectó<br/>+ aviso una vez]
    E -- no --> W1[Esperar: frase de hoy<br/>no autorizado / Android viejo / sin equipo]
    D -- sí --> E2{¿Hay otro compatible?}
    E2 -- sí --> U3[Usar el otro<br/>sin cambiar el recordado]
    E2 -- no --> W1
```

Un clic en **Equipos** cambia el recordado y corta la sesión actual, así que en la siguiente vuelta gana la rama "usar el recordado".

### 2.3 Cómo se comparten los puertos

```mermaid
sequenceDiagram
    participant R as Revisión cada 5 s<br/>(o equipo nuevo)
    participant P as PuertosCompartidos (núcleo)
    participant A as AdbDeviceManager
    participant E as Equipo (adbd)
    R->>A: ListReverseForwardAsync(cada equipo destino)
    A-->>R: [tcp:8081→tcp:8081, tcp:5500→tcp:5500]
    R->>P: Comparar(deseados, existentes, creadosPorBrinquito)
    P-->>R: crear tcp:3000 en POCO; conflicto 8081; quitar 4000 en tablet
    R->>A: CreateReverseForwardAsync(POCO, tcp:3000, tcp:3000, sin pisar)
    A->>E: reverse:forward:norebind:tcp:3000;tcp:3000
    R->>A: RemoveReverseForwardAsync(tablet, tcp:4000)
```

- **Deseados:** los puertos compartidos × todos los equipos conectados y autorizados (pregunta 1).
- El resultado también trae el **estado de cada puerto** para el menú: compartido en qué equipos, en conflicto, o con error.
- "Nada escucha en la PC" (RF-E4.7) se revisa con `IPGlobalProperties.GetActiveTcpListeners()` al abrir el menú, en IPv4 e IPv6, detrás de un puerto del núcleo para poder probar la frase.
- Al **Salir**, antes de cerrar, se quitan los `reverse` que creó Brinquito (con un límite de 1 s para no trabar el cierre).

### 2.4 Nombre legible

Se pide una sola vez por serie, al verlo por primera vez autorizado, junto con la versión de Android (ya se hace así). `DeviceInfo` suma el campo `Name`; `Model` se queda para el registro. Si el usuario cambia el nombre en el celular, se ve al reconectar.

### 2.5 Componentes nuevos o que cambian

| Componente | Proyecto | Qué hace | Requisitos |
|------------|----------|----------|------------|
| `EquipoElegido` (nuevo) | Core | Regla pura de §2.2. | RF-E2 |
| `PuertosCompartidos` (nuevo) | Core | Reconciliador puro de §2.3 y estado de cada puerto para el menú; valida números de puerto. | RF-E4 |
| `IPortForwarding` (puerto nuevo) | Core | Listar, crear y quitar `reverse` en un equipo. | RF-E4 |
| `ILocalPorts` (puerto nuevo) | Core | "¿Algo escucha en el puerto P de la PC?" | RF-E4.7 |
| `ConnectionSupervisor` | Core | Usa `EquipoElegido`; publica la lista de equipos (`EquiposCambiados`); `CambiarEquipo(serie)`; aplica el borde del equipo al conectar. | RF-E1, RF-E2, RF-E3 |
| `CompartirLocalhost` (nuevo) | Core | Ciclo de revisión cada 5 s que usa `PuertosCompartidos` e `IPortForwarding`; reintenta sin tumbar nada. | RF-E4 |
| `DeviceInfo` | Core | Campo `Name` (nombre legible). | RF-E1.2 |
| `AdbDeviceManager` | Adb | Filtra offline, lee el nombre legible, implementa `IPortForwarding`. | RF-E1, RF-E4 |
| `Ajustes` | App | `EquipoRecordado`, `BordePorEquipo`, `Puertos`. | RF-E2.3, RF-E3, RF-E4.9 |
| `TrayApp` | App | Submenús **Equipos** y **Compartir localhost**, ventanita **Agregar puerto…**, borde con nombre del equipo. | RF-E1 a RF-E4 |

### 2.6 Riesgos

| Riesgo | Impacto | Qué se hace |
|--------|---------|-------------|
| R-E1: `device_name` o `ro.product.marketname` no dan un nombre bonito en HyperOS o en Samsung | Se ve el modelo (`23013PC75G`, `SM-X…`) | TE0.1 lo prueba en los dos equipos antes de programar; el orden de §2.4 se ajusta a lo que salga. |
| R-E2: un servidor de desarrollo que escucha **solo en IPv6** (`::1`) no se ve desde el equipo, si el `adb.exe` de Windows conecta el lado de la PC solo por `127.0.0.1` | La página no carga aunque el puerto esté compartido | Se prueba en TE0.3 con un servidor en `::1`. Si pasa, RF-E4.7 dice "5500 escucha solo en IPv6; arráncalo con `--host 127.0.0.1`". Live Server en 5500 ya funcionó. |
| R-E3: con dos equipos, el cambio tarda más de 3 s porque el agente del nuevo hay que copiarlo la primera vez | El primer cambio a la tablet se siente lento | Solo pasa una vez por equipo (se copia si cambió el hash); se mide en TE3.2. |
| R-E4: una herramienta (Android Studio, el `adb` de otra versión) reinicia el servidor ADB | Se caen el agente y los `reverse` | Ya se reconecta solo (RF-7.5); el reconciliador repone los puertos en menos de 5 s (RF-E4.4). |

### 2.7 Fuentes

- `adb reverse` y el servicio `reverse:forward` de ADB: documentación de Android Debug Bridge (developer.android.com/tools/adb) y `SERVICES.TXT` del código de ADB.
- AdvancedSharpAdbClient 3.7.17, interfaz `IAdbClient`: `CreateReverseForwardAsync`, `ListReverseForwardAsync`, `RemoveReverseForwardAsync`, `RemoveAllReverseForwardsAsync` (revisado en el código del paquete el 2027-01-01).
- Pruebas a mano de Mharco en su PC y el POCO (2027-01-01), §1.2.

---

## 3. Tareas

Mismo método que los hitos anteriores: riesgo primero, pruebas antes que el código, CI en verde. **[Claude]** = se comprueba sin equipos; **[Mharco]** = en la laptop con el POCO y la tablet.

### Fase E0 — Riesgo primero, con comandos a mano (unos minutos)

- [ ] **TE0.1** Nombre legible. Con cada equipo conectado, en PowerShell: `adb -s SERIE shell settings get global device_name` y `adb -s SERIE shell getprop ro.product.marketname`. Anotar qué sale en el POCO y en la tablet. — **[Mharco]** (RF-E1.2, R-E1)
- [ ] **TE0.2** Dos equipos a la vez: POCO y tablet enchufados, `adb devices` (anotar series y si sale la fantasma), y `adb -s SERIE reverse tcp:5500 tcp:5500` en cada uno; abrir `http://localhost:5500` en los dos. — **[Mharco]** (RF-E4.2)
- [ ] **TE0.3** (Opcional) IPv6: arrancar un servidor solo en `::1` (por ejemplo, `python -m http.server 5600 --bind ::1`), compartirlo con `adb reverse` y ver si carga en el celular. — **[Mharco]** (R-E2)

> Si TE0.2 falla con la tablet, se para y se revisa antes de programar.

### Fase E1 — Núcleo (TDD)

Pruebas primero:
- [x] **TE1.1** `EquipoElegido`: recordado conectado; recordado ausente con otro compatible (se usa el otro y no cambia el recordado); sin recordado con varios (el primero que se conectó y el aviso una sola vez); no autorizado y Android viejo no se eligen; la sesión actual no se corta cuando vuelve el recordado; lista vacía. — **[Claude]** (RF-E2)
- [x] **TE1.2** `PuertosCompartidos`: crear lo que falta; no duplicar lo que ya está igual; conflicto cuando el puerto apunta a otro lado; quitar solo lo propio; todos los equipos autorizados son destino (pregunta 1); validación de números (0, 65536, texto); estado por puerto para el menú. — **[Claude]** (RF-E4)
- [x] **TE1.3** `ConnectionSupervisor` con dobles: `CambiarEquipo` libera el mouse y conecta el nuevo sin esperar; publica la lista sin offline; aplica el borde del equipo; el salto no va a ninguno mientras conecta. — **[Claude]** (RF-E1, RF-E2, RF-E3)
- [x] **TE1.4** `CompartirLocalhost` con un doble de `IPortForwarding`: repone tras "reconexión"; un error en un equipo no para a los demás; al cerrar quita lo propio. — **[Claude]** (RF-E4.4, RF-E4.6, RF-E4.8)

Código:
- [x] **TE1.5** Implementar hasta verde. — **[Claude]**

### Fase E2 — ADB y Windows

- [x] **TE2.1** `AdbDeviceManager`: filtrar offline, nombre legible (orden de §2.4 según TE0.1), `IPortForwarding` con AdvancedSharpAdbClient. Prueba de contrato con un servidor ADB falso donde se pueda. — **[Claude]**
- [x] **TE2.2** `Ajustes` con los campos nuevos; un archivo viejo se sigue leyendo porque los campos nuevos tienen valor por defecto (no hay proyecto de pruebas para `Brinquito.App`; se revisa en TE3.1, E3). — **[Claude]** (RF-E2.3, RF-E3, RF-E4.9)
- [x] **TE2.3** `TrayApp`: submenús **Equipos** y **Compartir localhost**, **Agregar puerto…**, **Quitar puerto**, línea de estado con "y N equipos más", borde con nombre del equipo, quitar los `reverse` propios al salir. — Verificación: compila y pasa en CI. **[Claude]**

### Fase E3 — Prueba con el POCO y la tablet, y documentación

- [x] **TE3.1** Guía `docs/probar-hito-equipos.md`: cambiar de equipo, recordar tras reiniciar Brinquito, borde por equipo, compartir 5500 en los dos, desenchufar y volver a enchufar, conflicto con un `reverse` hecho a mano a otro puerto, salir. — **[Claude]** la escribe, **[Mharco]** la sigue.
- [ ] **TE3.2** **Ver medición** con los dos equipos conectados y tres puertos compartidos (RNF-E5) y tiempo del primer cambio a la tablet (R-E3). — **[Mharco]**
- [x] **TE3.3** README: sección "Varios equipos y localhost". — **[Claude]**
