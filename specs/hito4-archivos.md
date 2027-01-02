# Brinquito App — Hito 4: archivos (propuesta)

> Estado: **v0.3 (2027-01-02)**. Mharco eligió las cinco opciones recomendadas de §1.9. La prueba rápida (fase A0) salió bien en la tablet y el POCO ([docs/pruebas-hito4.md](../docs/pruebas-hito4.md)) y Mharco dijo que se programe ("Sí, arranca"). Fases A1 a A3 programadas; falta la prueba en los equipos (A4, [docs/probar-hito4.md](../docs/probar-hito4.md) §2).
> Este archivo junta requisitos, diseño y tareas del hito 4 en un solo lugar para no chocar con los cambios del hito 3 en [requirements.md](requirements.md), [design.md](design.md) y [tasks.md](tasks.md). Cuando el hito 3 esté en `main` cada parte pasa a su documento (requisitos a requirements.md, diseño a design.md, tareas a tasks.md) y las decisiones a ADR con el número que toque.
> Mientras tanto, los identificadores llevan la letra **A** (de *archivos*) para no pisar números del hito 3: requisitos `RF-A1…`, fases `A0…A4`, tareas `TA0.1…`.

**Objetivo del hito:** agarrar uno o varios archivos en la PC, arrastrarlos hasta el borde donde está el celular, soltarlos y que lleguen al celular en pocos segundos, visibles en *Archivos* y en la *Galería*, sin instalar nada en el celular y sin dejar de usar el mouse y el teclado mientras se copian.

---

## 1. Requisitos

### 1.1 Casos de uso

| ID | Caso de uso | Ejemplo |
|----|-------------|---------|
| CU-A1 | Mandar un archivo al celular sin buscar el cable ni abrir otro programa | Un PDF de la PC que hay que firmar o mandar por WhatsApp desde el celular |
| CU-A2 | Pasar varias fotos o un video | Las capturas de una práctica, o un video para subirlo a una historia |
| CU-A3 | Pasar una carpeta | Una carpeta con material de clase para leerlo en la tablet |

### 1.2 RF-A1 Soltar archivos en el borde — MVP

*Como usuario, quiero arrastrar archivos hasta el borde donde está el celular y soltarlos allí.*

1. Cuando el usuario arrastre algo con el botón izquierdo presionado y empuje contra el borde de salto la misma distancia que usa el salto (RF-3.1, 30 px por defecto), el sistema debe mostrar en ese borde una **zona de soltar**: una tarjeta con el nombre del dispositivo (por ejemplo, "Soltar aquí para mandar al POCO F5 Pro").
2. Cuando lo arrastrado sean archivos o carpetas reales (del Explorador, el escritorio o cualquier programa que arrastre archivos del disco), la tarjeta debe aceptar el arrastre y decir cuántos son ("Soltar para mandar 3 archivos").
3. Cuando el usuario suelte sobre la tarjeta, el sistema debe empezar a copiarlos al dispositivo (RF-A3) y esconder la tarjeta.
4. Si el usuario se aleja del borde o suelta en otro lugar, la tarjeta debe esconderse sin hacer nada.
5. Si lo arrastrado no son archivos (texto, una imagen de una página web, una pestaña) o son archivos que no existen en el disco (un archivo de dentro de un `.zip` abierto en el Explorador, un adjunto de Outlook), la tarjeta debe decir "Esto no se puede mandar todavía" y no aceptarlo.
6. Si no hay dispositivo conectado o Brinquito está en pausa, la tarjeta debe decir por qué ("Conecta el celular" o "Brinquito está en pausa") y no aceptarlo.
7. Mientras se arrastra, el puntero no debe brincar al dispositivo (RF-3.3 sigue igual).

### 1.3 RF-A2 Elegir archivos desde el menú del icono — MVP (decidido, pregunta 4)

1. El menú del icono debe tener **Mandar archivos…**, que abre el selector de archivos de Windows (con selección múltiple) y los manda igual que RF-A1.
2. Sirve cuando el arrastre no es cómodo (por ejemplo, con el touchpad de la laptop) o la ventana de origen está maximizada en otro monitor.

### 1.4 RF-A3 Dónde quedan los archivos — MVP

1. Los archivos deben quedar en **`Descargas/Brinquito`** del almacenamiento interno (`/sdcard/Download/Brinquito/`) (decidido, pregunta 1). Si la carpeta no existe, el sistema la crea.
2. Cada archivo debe aparecer en la app *Archivos* y, si es foto o video, en la *Galería*, a más tardar **5 s** después de terminar de copiarse.
3. El archivo copiado debe conservar su **fecha de modificación** de la PC, para que la Galería lo ordene bien.
4. Si ya existe un archivo con el mismo nombre, el nuevo debe guardarse como `nombre (1).ext`, `nombre (2).ext`, etc. (decidido, pregunta 2).
5. Una carpeta soltada debe llegar como carpeta, con sus subcarpetas y archivos (decidido, pregunta 3). Las carpetas vacías también se crean.
6. Un archivo a medio copiar nunca debe verse con su nombre final: se copia con un nombre temporal oculto y se renombra al terminar.

### 1.5 RF-A4 Progreso, cancelar y aviso al terminar — MVP

1. Mientras se copia, el sistema debe mostrar una ventana pequeña, cerca del icono, con: archivo actual, avance total (por ejemplo, "2 de 5 · 340 de 820 MB"), velocidad, tiempo que falta y un botón **Cancelar**.
2. Si la copia dura menos de 1 s, la ventana no aparece; solo sale el aviso de RF-A4.4.
3. Cuando el usuario cancele, el sistema debe detener la copia en menos de 1 s y borrar del dispositivo el archivo que estaba a medias. Los que ya llegaron completos se quedan.
4. Al terminar, el sistema debe mostrar un aviso de Windows: "Llegaron 5 archivos a Descargas/Brinquito en el POCO F5 Pro" (o "Llegó foto.jpg…" si es uno).
5. Si algún archivo falló, el aviso debe decir cuántos llegaron, cuáles no y por qué, en una frase ("No llegó video.mp4: se desconectó el cable").

### 1.6 RF-A5 Tamaño y espacio — MVP

1. No hay un tamaño máximo fijo. Archivos de **más de 4 GB** deben funcionar.
2. Antes de empezar, el sistema debe comparar el tamaño total con el espacio libre del dispositivo. Si no alcanza (dejando 200 MB de margen), debe decirlo ("Faltan 1,2 GB de espacio en el POCO") y no copiar nada.

### 1.7 RF-A6 Seguir trabajando mientras se copia — MVP

1. Mientras se copia, el salto al dispositivo, el mouse y el teclado deben seguir funcionando.
2. Si el usuario suelta más archivos mientras otra copia está en curso, los nuevos deben ponerse **en cola** y copiarse después, en el mismo orden.

### 1.8 RF-A7 Fallos — MVP

1. Si se pierde la conexión con el dispositivo durante la copia (cable, celular reiniciado), el sistema debe detener la copia, intentar borrar el archivo a medias cuando vuelva la conexión y avisar como dice RF-A4.5.
2. Si un archivo de la PC no se puede leer (en uso por otro programa, sin permiso), el sistema debe saltarlo, seguir con los demás y avisarlo al final.
3. Brinquito no debe reintentar solo una copia fallida: el usuario la vuelve a soltar.

### 1.9 Decisiones de Mharco

**Decidido (Mharco, 2026-12-31): las cinco opciones recomendadas** ("Sí, las cinco"). Se dejan las otras opciones como registro.

| # | Pregunta | Elegida ✅ | Otras opciones |
|---|----------|-------------|----------------|
| 1 | ¿A qué carpeta del celular van los archivos? | **`Descargas/Brinquito`**: todo junto y fácil de encontrar; las fotos y videos igual salen en la Galería. | `Descargas` directamente (se mezcla con lo que baja el navegador). Fotos y videos a `Imágenes/Brinquito` y `Películas/Brinquito`, el resto a `Descargas/Brinquito` (más ordenado, pero el usuario tiene que saber dónde buscar cada cosa). |
| 2 | Si ya hay un archivo con el mismo nombre, ¿qué hace? | **Guardar el nuevo como `nombre (1).ext`**: nunca se pierde nada, igual que Windows al descargar. | Reemplazar el viejo (se pierde sin aviso). Preguntar cada vez (interrumpe, y la pregunta sale en la PC mientras uno mira el celular). |
| 3 | ¿Se pueden soltar carpetas? | **Sí, con sus subcarpetas**: no cuesta mucho más y cubre CU-A3. | Solo archivos sueltos; una carpeta se rechaza con un aviso. |
| 4 | ¿Además del arrastre, ponemos **Mandar archivos…** en el menú del icono? | **Sí**: es poco trabajo y sirve con el touchpad o cuando arrastrar es incómodo. | Solo arrastrar. También se podría agregar después *Enviar a → Brinquito* en el clic derecho del Explorador. |
| 5 | ¿Pasar archivos del **celular a la PC** entra en este hito? | **No, después**: el celular no tiene desde dónde "arrastrar" sin instalar una app (Brinquito hoy no instala nada), así que haría falta otro diseño (una ventana en la PC que liste las fotos recientes del celular, o una app chica para *Compartir → Brinquito*). | Sí, pero solo como **Traer últimas fotos y capturas** en el menú del icono (copia a la carpeta Descargas de la PC lo nuevo de la cámara y las capturas). Agrega casi la mitad del trabajo del hito. |

### 1.10 Requisitos no funcionales

| ID | Requisito | Cómo se verifica |
|----|-----------|------------------|
| RNF-A1 | **Velocidad:** copiar con Brinquito no debe ser más de 10 % más lento que `adb push` desde la consola, con el mismo archivo, la misma PC y el mismo cable. | TA4.3: un archivo de 1 GB por las dos vías. |
| RNF-A2 | **Mouse durante la copia:** con una copia grande en curso, el mouse en el dispositivo debe seguir cumpliendo RNF-1 (mediana ≤ 8 ms, p95 ≤ 16 ms) y RNF-2 (sin huecos de más de 20 ms). Si no se cumple, se anota cuánto sube y se decide con Mharco (riesgo R-A2). | TA0.3 y TA4.3 con **Ver medición**. |
| RNF-A3 | **Privacidad:** Brinquito no lee el contenido de los archivos más allá de copiarlos y no manda nada a internet. El registro guarda cantidad, tamaños, tiempos y errores. | Revisión de código. |
| RNF-A4 | **Seguridad:** los archivos quedan en el almacenamiento compartido del celular, donde cualquier app con permiso de archivos los puede leer. Se dice en la guía. Brinquito sigue sin abrir puertos de red (RNF-7). | Revisión y guía. |
| RNF-A5 | **Pruebas:** el plan de copia (nombres, carpetas, colisiones), el avance y los comandos que se mandan al celular (con nombres raros: espacios, comillas, `ñ`, emojis) se desarrollan con TDD. Cobertura ≥ 80 % como siempre. | CI. |

### 1.11 Fuera del hito 4

- **Celular → PC** (decidido, pregunta 5): queda para un hito posterior.
- **Soltar dentro de una app del celular** (por ejemplo, directo en un chat de WhatsApp): Android no recibe un arrastre que venga de un mouse virtual; haría falta una app instalada.
- **Copiar un archivo con `Ctrl+C` en la PC y pegarlo en el celular:** se cruza con el portapapeles del hito 3. Se puede hacer después reutilizando la copia de este hito.
- Archivos que no están en el disco (dentro de un `.zip`, adjuntos de correo).
- Abrir el archivo en el celular al llegar, o un aviso en el celular (se investiga en TA0.5, pero no entra al MVP).
- Copia por Wi-Fi (al final del plan, como todo lo demás).

---

## 2. Diseño

### 2.1 Decisiones (pasan a ADR al fusionar)

| Decisión | Elección | Por qué | Descartado |
|----------|----------|---------|------------|
| Cómo se entera Brinquito de que se arrastran archivos | **Zona de soltar que aparece en el borde** cuando el gancho de mouse ve el botón izquierdo presionado y un empuje contra el borde de salto (§2.3). La zona es una ventana WinForms registrada como destino de arrastre (`AllowDrop`, por debajo `RegisterDragDrop`). | Windows no avisa a otros programas cuando empieza un arrastre (no hay API documentada); el gancho y el detector de borde ya existen; y la ventana solo existe mientras hace falta, así que no estorba la barra de desplazamiento de una ventana maximizada. Es lo mismo que recomienda Microsoft para "zonas de soltar" fuera de la ventana propia. | Una ventana transparente fija en el borde (taparía clics y barras de desplazamiento; una ventana que deja pasar los clics tampoco recibe el arrastre). Vigilar la ventana `SysDragImage` con UI Automation (no está documentado y no todas las apps la crean). |
| Qué pasa con el puntero al llegar al borde arrastrando | **No brinca**; se queda en la PC y aparece la zona. | Android no puede recibir un "soltar" desde un mouse virtual, así que brincar con el archivo agarrado no llevaría a nada. RF-3.3 se queda como está. | Brincar al celular con el archivo y soltarlo allí (necesita una app en el celular). |
| Por dónde viaja el archivo | **Servicio de sincronización de ADB** (`SyncService.PushAsync` de AdvancedSharpAdbClient, lo mismo que `adb push`), en una conexión aparte del canal del agente. | Es la forma más rápida y probada de copiar por ADB, ya se usa para copiar el agente (§5.1 de design.md), reporta avance y no exige cambiar el agente ni el protocolo. En una conexión aparte, un archivo de 2 GB no frena los mensajes del mouse (por el socket del agente quedarían en fila detrás del archivo). | Mandarlo por el socket del agente con mensajes propios (frena el mouse y el teclado, obliga a escribir control de flujo y no gana nada). Lanzar `adb.exe push` (no se puede leer el avance de forma fiable y es otro proceso). |
| Comandos en el celular | `mkdir -p`, `df`, `ls`, `mv`, `rm -f` por `ExecuteRemoteCommandAsync`, con los nombres siempre entre comillas simples escapadas por una función probada con TDD. | Nombres con espacios, comillas, `ñ` o emojis no deben romper el comando ni ejecutar nada. | — |
| Que aparezca en la Galería | Desde Android 11, el almacenamiento compartido pasa por MediaProvider, que registra los archivos que se crean o renombran allí. Se copia con nombre oculto y se renombra al final (RF-A3.6), así la Galería registra el archivo ya completo. **En la Galaxy Tab S10 FE no apareció solo (2027-01-01, PA0.2).** Por eso, después de renombrar, `AdbArchivos` pide a MediaStore que registre cada archivo, con el primero de estos que funcione en el equipo: (1) `content call --uri content://media --method scan_file --arg <ruta>`, (2) `am broadcast -a android.intent.action.MEDIA_SCANNER_SCAN_FILE --receiver-include-background -d file://<ruta>`, (3) `content call --uri content://media --method scan_volume --arg external_primary` una vez al final del lote. Rutas siempre como `/storage/emulated/0/...`, no `/sdcard/...`. En la Galaxy Tab S10 FE funcionó el (1); en el POCO la foto salió sola, sin pedir nada (2027-01-01). Se pide **siempre**, porque no estorba donde no hace falta y no hay forma barata de saber de antemano si el equipo registra solo. Todas las rutas del celular (copia, `mv`, `scan_file`) usan `/storage/emulated/0/...`. | Sin app instalada no se puede llamar a `MediaScannerConnection`. | — |
| Cambios en el agente o el protocolo | **Ninguno.** | El hito 4 no toca el agente ni `protocolo/vectores.json`, así no choca con el hito 3 (que probablemente suba la versión del protocolo). | — |

### 2.2 Componentes nuevos

| Componente | Proyecto | Responsabilidad | Requisitos |
|------------|----------|-----------------|------------|
| `PlanDeCopia` | Core | Dada la lista de rutas soltadas (archivos y carpetas, con tamaños) y los nombres que ya hay en el destino, arma la lista de copias: ruta local → ruta remota final y temporal (`.nombre.ext.brinquito`), carpetas a crear, colisiones resueltas con `(1)`, `(2)`, total de bytes. Lógica pura. | RF-A3.4, RF-A3.5, RF-A3.6, RF-A5.2 |
| `AvanceDeCopia` | Core | Junta el avance de cada archivo en un avance total; calcula velocidad (promedio móvil de 3 s) y tiempo restante. Reloj inyectable. | RF-A4.1 |
| `ColaDeCopias` | Core | Una copia a la vez; las nuevas esperan en orden; cancelar detiene la actual y descarta su archivo temporal. | RF-A4.3, RF-A6.2 |
| `FrenoDeCopia` | Core | Decide cuántos bytes puede mandar la copia en cada tramo de 10 ms. Arranque suave: los primeros 2 s sube de a poco hasta la velocidad completa. Mientras el mouse está en el dispositivo, si el latido (RNF-3) pasa de 8 ms, baja el ritmo a la mitad y lo vuelve a subir cuando el latido se normaliza; con el mouse en la PC, copia a toda velocidad. Lógica pura, con reloj falso y latidos falsos. | RNF-A1, RNF-A2 |
| `ComandoRemoto` | Core | Arma los comandos de shell con nombres escapados (`'` → `'\''`) y lee la salida de `df` y `ls`. | RNF-A5 |
| `TextosDeZona` | Core | Los textos de la tarjeta: invitación, "Soltar para mandar 3 archivos al POCO F5 Pro", "Esto no se puede mandar todavía", sin equipo y en pausa. Los estados de §2.4 los lleva la ventana. | RF-A1 |
| `IArchivosDelDispositivo` | Core (puerto) | Espacio libre, nombres en una carpeta, crear carpeta, copiar con avance y cancelación, renombrar, borrar, pedir revisión de medios. | RF-A3, RF-A5 |
| `AdbArchivos` | Adb | Implementa el puerto con `SyncService.PushAsync` (leyendo el archivo a través de un `Stream` que consulta a `FrenoDeCopia` antes de entregar cada bloque) (avance por `Action<SyncProgressChangedEventArgs>`, fecha de modificación del archivo local como `timestamp`) y comandos de shell. | RF-A3, RF-A4 |
| `VentanaZonaDeSoltar` | Windows | Ventana sin borde, siempre encima, que no roba el foco (`WS_EX_NOACTIVATE`), con `AllowDrop`. En `DragEnter` mira si trae `DataFormats.FileDrop`; en `DragDrop` entrega las rutas. | RF-A1 |
| `VigiaDeArrastre` | Core | Cada 30 ms recibe la posición del puntero y el botón principal; con el botón abajo y el puntero quieto 300 ms en el borde de salto (el mismo `EdgeDetector.EnBorde`), dice que aparezca la tarjeta, una vez por cada vez que se presiona el botón. Como el prototipo que funcionó (PA0.7). | RF-A1.1, RF-A1.7 |
| `VentanaDeCopia` | App | Avance, Cancelar y avisos de Windows al terminar. **Mandar archivos…** en el menú (RF-A2). | RF-A2, RF-A4 |

### 2.3 Flujo de un arrastre

```mermaid
sequenceDiagram
    participant U as Usuario
    participant EX as Explorador
    participant VA as VigiaDeArrastre
    participant ZS as VentanaZonaDeSoltar
    participant CO as ColaDeCopias
    participant AD as AdbArchivos
    participant AN as Android

    U->>EX: agarra 3 fotos
    U->>VA: empuja contra el borde con el botón abajo (≥ 30 px)
    VA->>ZS: mostrar en el borde, bajo el puntero
    EX->>ZS: DragEnter (trae FileDrop)
    ZS-->>U: "Soltar para mandar 3 archivos al POCO F5 Pro"
    U->>ZS: suelta
    ZS->>CO: rutas
    CO->>AD: espacio libre, nombres existentes
    CO->>AD: copiar .foto1.jpg.brinquito (avance)
    AD->>AN: sync SEND / DATA / DONE
    CO->>AD: mv .foto1.jpg.brinquito → foto1.jpg
    AN-->>AN: aparece en Archivos y Galería
    CO-->>U: aviso "Llegaron 3 archivos…"
```

Detalles:

- **Dónde aparece la tarjeta:** pegada al borde de salto, a la altura del puntero, unos 260 × 120 px, de modo que el puntero quede dentro. Se esconde 300 ms después de `DragLeave` o al soltar el botón.
- **Que el Explorador "vea" la tarjeta:** el bucle de arrastre de Windows revisa qué ventana hay bajo el puntero cuando el puntero se mueve, pero en el borde el puntero no puede moverse más. Al mostrar la tarjeta, Brinquito llama a `SetCursorPos` con la misma posición, lo que genera un movimiento y hace que el Explorador mande `DragEnter`. **Se verifica en TA0.4.**
- **Brinquito como administrador:** si Brinquito corre como administrador y el Explorador no, Windows bloquea el arrastre entre los dos. Se documenta: Brinquito debe correr como usuario normal (riesgo del hito 2 relacionado).
- **Copia en cola:** la copia corre en un hilo aparte del de la interfaz y del gancho; nunca toca el canal del agente.

### 2.4 Estados de la zona de soltar

```mermaid
stateDiagram-v2
    [*] --> Oculta
    Oculta --> Visible: botón izquierdo abajo + empuje en el borde ≥ 30 px
    Visible --> Acepta: DragEnter con archivos y dispositivo listo
    Visible --> Rechaza: DragEnter sin archivos / sin dispositivo / en pausa
    Visible --> Oculta: botón suelto sin DragEnter (no era un arrastre de Windows)
    Acepta --> Soltado: DragDrop
    Acepta --> Oculta: DragLeave + 300 ms
    Rechaza --> Oculta: DragLeave + 300 ms / botón suelto
    Soltado --> Oculta: rutas entregadas a la cola
```

### 2.5 Pruebas

| Nivel | Qué cubre |
|-------|-----------|
| Unitarias C# (TDD) | `PlanDeCopia` (colisiones con y sin extensión, `(1)` ya ocupado, carpetas anidadas y vacías, nombres con `ñ`, espacios, comillas y emojis, total de bytes, archivos de más de 4 GB como tamaño), `AvanceDeCopia` con reloj falso, `ColaDeCopias` con un puerto falso (orden, cancelar, fallo a la mitad, archivo ilegible saltado), `ComandoRemoto` (escape y lectura de `df`/`ls` de Android 10 a 15), `ZonaDeSoltar`. |
| Integración C# | `AdbArchivos` contra un servidor ADB falso no se hace (el protocolo de ADB es grande); se cubre con la prueba en el POCO. |
| Reglas de arquitectura | Las mismas: el núcleo no usa Windows ni ADB. |
| En los equipos | TA0 y TA4, con Mharco. |

### 2.6 Riesgos

| ID | Riesgo | Impacto | Qué se hace |
|----|--------|---------|-------------|
| R-A1 | La Galería no muestra lo que llega por `adb push` (**confirmado en la tablet Samsung, 2027-01-01**) | Las fotos no aparecen en la Galería | Pedir el registro en MediaStore después de cada archivo (§2.1). En Samsung hace falta `scan_file` y funciona; en HyperOS salió sola (PA0.2 y PA0.2b, 2027-01-01). Se pide siempre. |
| R-A2 | La copia ocupa el USB y el mouse se siente trabado (**en parte confirmado en el POCO, 2027-01-01**: con `adb push` de 1 GB el mouse se trabó al inicio de la copia y luego fue bien; p95 de los envíos subió de 18 a 28 ms) | Se rompe "Fluido o nada" al empezar cada copia | `FrenoDeCopia`: arranque suave en los primeros 2 s y ritmo más bajo mientras el mouse esté en el celular y el latido suba. Con eso la copia tarda algo más solo cuando se usa el mouse en el celular. Se vuelve a medir en TA4.3. |
| R-A3 | El Explorador no manda `DragEnter` a una ventana que aparece debajo del puntero quieto | La tarjeta no acepta nada | TA0.4 prueba el `SetCursorPos`. Plan B: la tarjeta aparece un poco antes del borde (a 40 px) para que el puntero entre moviéndose. |
| R-A4 | Archivos de más de 4 GB fallan en la biblioteca de ADB | No se pueden pasar videos largos | TA4.2 prueba un archivo de 5 GB. El protocolo de sincronización de ADB no manda el tamaño, así que no debería haber límite. |

### 2.7 Fuentes

1. Microsoft, arrastrar y soltar objetos del Shell: <https://learn.microsoft.com/en-au/windows/win32/shell/dragdrop>
2. Microsoft Q&A, cómo detectar un arrastre fuera de la ventana propia (no hay API; se recomienda una ventana de destino que aparezca a pedido): <https://learn.microsoft.com/en-us/answers/a/2020151>
3. AdvancedSharpAdbClient, `ISyncService.Push` con `Action<SyncProgressChangedEventArgs>`: <https://github.com/SharpAdb/AdvancedSharpAdbClient>
4. Android, acceso a archivos de medios en el almacenamiento compartido (MediaStore): <https://developer.android.com/training/data-storage/shared/media>
5. Android, módulo MediaProvider: <https://source.android.com/docs/core/media/media-provider>
6. Pedir a MediaStore que revise todo el almacenamiento con `content call … scan_volume` desde ADB (probado en un emulador reciente): <https://qiita.com/st_n/items/c8586bb952d32c53e107>
7. ADB Explorer: el aviso `MEDIA_SCANNER_SCAN_FILE` funcionó desde ADB en Android 11 con rutas `/storage/emulated/0/...` y no con `/sdcard/...`: <https://github.com/Alex4SSB/ADB-Explorer/issues/234>
8. scrcpy: fotos copiadas por ADB que no salen en la galería del fabricante: <https://github.com/Genymobile/scrcpy/issues/6200>

---

## 3. Tareas

> Mismas reglas que [tasks.md](tasks.md): pruebas primero, **[Claude]** se verifica con CI, **[Mharco]** en la laptop y el POCO. Riesgo primero: la fase A0 se hace a mano, sin programar nada, antes de escribir código.

### Fase A0 — Riesgo primero, con comandos a mano

- [x] **TA0.1** Guía [docs/probar-hito4.md](../docs/probar-hito4.md) §1 con los comandos para la prueba rápida. — **[Claude]**
- [x] **TA0.2** Copiar una foto y un video al POCO con `adb push` a `/sdcard/Download/Brinquito/` (con nombre oculto y luego `adb shell mv` al nombre final) y mirar si aparecen en *Archivos* y en la *Galería* de HyperOS, y cuánto tardan. — **[Mharco]** (RF-A3.2, R-A1). Resultados en [docs/pruebas-hito4.md](../docs/pruebas-hito4.md); 2027-01-01 en la tablet: llega a Archivos con su fecha, falta Galería y POCO.
- [x] **TA0.3** Con Brinquito conectado y el mouse en el celular, copiar un archivo de 1 GB con `adb push` y mover el mouse; anotar **Ver medición** y si se siente trabado. Anotar también la velocidad que da `adb push`. — **[Mharco]** (RNF-A1, RNF-A2, R-A2)
- [x] **TA0.4** Prototipo de la zona de soltar (hecho, **[Claude]**: [`docs/prototipos/zona-de-soltar.ps1`](../docs/prototipos/zona-de-soltar.ps1), se corre con PowerShell sin compilar nada): arrastrar un archivo del Explorador al borde derecho y ver si la tarjeta lo acepta sin mover el mouse hacia adentro. — **[Mharco]** prueba en la laptop. (RF-A1, R-A3)
- [ ] **TA0.5** (opcional) Ver si `adb shell cmd notification post` muestra un aviso en el POCO, para un "llegó" en el celular más adelante. — **[Mharco]**

> **Punto de control:** si TA0.2 o TA0.4 fallan, se para y se decide con Mharco antes de seguir.

### Fase A1 — Núcleo (TDD)

Pruebas primero:
- [x] **TA1.1** Pruebas de `PlanDeCopia` y `ComandoRemoto` (lista de §2.5). — **[Claude]** (RF-A3, RNF-A5)
- [x] **TA1.2** Pruebas de `AvanceDeCopia`, `ColaDeCopias` y `FrenoDeCopia` con reloj, latidos y puerto falsos. — **[Claude]** (RF-A4, RF-A6, RF-A7)
- [x] **TA1.3** Pruebas de `ZonaDeSoltar`. — **[Claude]** (RF-A1)

Código:
- [x] **TA1.4** Implementar hasta verde. — **[Claude]**

### Fase A2 — ADB

- [x] **TA2.1** `AdbArchivos` con `SyncService.PushAsync`, avance, cancelación, fecha de modificación, `df`, `ls`, `mkdir -p`, `mv`, `rm -f`. — Verificación: compila y pasa en CI; se prueba de verdad en A4. **[Claude]** (RF-A3, RF-A5)

### Fase A3 — Windows

- [x] **TA3.1** `VigiaDeArrastre` sobre el gancho existente y `EdgeDetector` en modo arrastre (sin saltar). — **[Claude]** (RF-A1.1, RF-A1.7)
- [x] **TA3.2** `VentanaZonaDeSoltar` (lo que funcione en TA0.4). — **[Claude]** (RF-A1)
- [x] **TA3.3** `VentanaDeCopia`, avisos de Windows y **Mandar archivos…** en el menú. — **[Claude]** (RF-A2, RF-A4)

### Fase A4 — Prueba en el POCO y documentación

- [x] **TA4.1** `docs/probar-hito4.md` completo y `docs/pruebas-hito4.md` (tabla de resultados). — **[Claude]**
- [ ] **TA4.2** Probar en la laptop con el POCO: una foto, 20 fotos, un video de más de 4 GB, una carpeta con subcarpetas, un nombre repetido, un nombre con `ñ` y emojis, cancelar a la mitad, desconectar el cable a la mitad, sin espacio suficiente, arrastrar texto (debe rechazarse), soltar más archivos mientras otra copia sigue. — **[Mharco]** (RF-A1 a RF-A7)
- [ ] **TA4.3** Medir velocidad contra `adb push` y el mouse durante la copia. — **[Mharco]** (RNF-A1, RNF-A2)
- [ ] **TA4.4** README: sección de archivos. Pasar este documento a requirements/design/tasks y las decisiones de §2.1 a ADR. — **[Claude]**
