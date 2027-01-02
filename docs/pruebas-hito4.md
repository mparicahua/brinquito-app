# Pruebas a mano del hito 4 (archivos)

Lo que solo se puede probar con los equipos de verdad. Paso a paso en [probar-hito4.md](probar-hito4.md).
Resultado: ✅ pasa, ❌ falla (con nota), ➖ no aplica, en blanco = falta.

## PA0. Prueba rápida, antes de programar (fase A0)

| # | Prueba | Riesgo / requisito | Tablet (Galaxy Tab S10 FE) | POCO (HyperOS) |
|---|--------|--------------------|----------------------------|----------------|
| PA0.1 | Foto copiada con nombre oculto y renombrada aparece en *Archivos* → *Download/Brinquito* | RF-A3.1, RF-A3.6 | ✅ 2027-01-01 | ✅ 2027-01-01 |
| PA0.2 | La foto aparece en la *Galería* y cuánto tarda | R-A1, RF-A3.2 | ❌ 2027-01-01 (ver nota) | ✅ 2027-01-01, sin `scan_file` |
| PA0.2b | Pedir a Android que registre la foto (§1b de la guía): cuál comando la hace salir en la *Galería* | R-A1 | ✅ 2027-01-01, comando A (`scan_file`) | ➖ no hizo falta |
| PA0.3 | La foto conserva su fecha de modificación | RF-A3.3 | ✅ 2027-01-01 | ✅ 2027-01-01 |
| PA0.4 | Video grande: aparece en la *Galería* y no se ve nada a medias mientras se copia | R-A1, RF-A3.6 | | |
| PA0.5 | Velocidad de `adb push` con un archivo de 1 GB al azar (MB/s) | RNF-A1 | | ✅ 2027-01-01: 29.7 y 29.3 MB/s (unos 35 s) |
| PA0.6 | **Ver medición** con el mouse en el celular, sin copia y con copia de 1 GB; ¿se siente trabado? | R-A2, RNF-A2 | | ⚠️ 2027-01-01: con copia, se trabó al inicio y luego fue bien (ver nota) |
| PA0.7 | La tarjeta del borde acepta archivos sin mover el mouse (con `SetCursorPos`) | R-A3, RF-A1 | ➖ (no usa el celular) | ✅ 2027-01-01: aparece y dice "Recibido: 1 archivo(s)"; falta saber si hubo que mover el mouse |
| PA0.8 | Lo mismo sin `SetCursorPos` | R-A3 | ➖ | |
| PA0.9 | La tarjeta rechaza texto y archivos de dentro de un `.zip` | RF-A1.5 | ➖ | Texto ✅ 2027-01-01 ("Esto no se puede mandar todavía"); `.zip` falta |
| PA0.10 | (opcional) Aviso en el celular con `cmd notification post` | idea para después | | |

PA0.7 a PA0.9 son de la laptop sola; se anotan en la columna del POCO.

## PA1. Brinquito con los archivos (fase A4, TA4.2 y TA4.3)

| # | Prueba | Requisito | POCO | Tablet |
|---|--------|-----------|------|--------|
| PA1.1 | Una foto arrastrada al borde llega a Descargas/Brinquito, con su fecha, y sale en la Galería | RF-A1, RF-A3 | | |
| PA1.2 | 20 fotos a la vez | RF-A1.2 | | |
| PA1.3 | Una carpeta con subcarpetas llega igual | RF-A3.5 | | |
| PA1.4 | Un nombre repetido llega como `nombre (1)` | RF-A3.4 | | |
| PA1.5 | Un nombre con `ñ`, emoji y comilla | RNF-A5 | | |
| PA1.6 | Texto arrastrado: "Esto no se puede mandar todavía" | RF-A1.5 | | ➖ |
| PA1.7 | Video grande: ventana de avance, velocidad (MB/s) | RF-A4.1, RNF-A1 | | |
| PA1.8 | Mouse en el celular durante la copia: **Ver medición** y si se siente trabado | RNF-A2 | | |
| PA1.9 | Cancelar a la mitad no deja nada a medias | RF-A4.3 | | |
| PA1.10 | Desconectar el cable a la mitad: aviso claro; el parcial se borra en la siguiente copia | RF-A7.1 | | |
| PA1.11 | Soltar otra foto mientras copia: espera su turno | RF-A6.2 | | |
| PA1.12 | **Mandar archivos…** del menú | RF-A2 | | |
| PA1.13 | En pausa y sin equipo, la tarjeta lo dice y no acepta | RF-A1.6 | | |

### Notas

**2027-01-01, tablet (Galaxy Tab S10 FE), prueba 1 con una foto PNG de 369 KB.** `adb push` al nombre oculto,
`mv` al nombre final y la foto apareció en *Archivos* → *Almacenamiento interno/Download/Brinquito/prueba-foto.png*.
La fecha quedó igual a la de la PC (`stat` en el celular: 2026-08-16 21:08:43 −05:00; `LastWriteTime` en la PC:
16 de agosto de 2026 21:08:43), así que `adb push` ya conserva la fecha sin hacer nada más. `adb` dijo 46.4 MB/s, pero con un
archivo tan chico (8 ms) ese número no sirve para medir velocidad; para eso está PA0.5. **La foto no salió en la *Galería*** de la tablet, aunque sí está en el dispositivo (Mharco, 2027-01-01). Se confirma
el riesgo R-A1 también en Samsung: lo que copia `adb push` no siempre queda registrado en MediaStore, que es la lista
que leen las galerías. Siguiente paso: probar a mano los comandos que piden a Android registrar un archivo (§1b de la
guía, PA0.2b). Falta repetir todo en el POCO.

En la laptop, `adb` no está en el `PATH` y aparece una conexión vieja `127.0.0.1:5037` sin uso; por eso la guía usa
la ruta completa de `adb.exe` y `-s` con la serie del equipo.

**2027-01-01, tablet, §1b.** El comando A (`content call --uri content://media --method scan_file --arg
/storage/emulated/0/Download/Brinquito/prueba-foto.png`) respondió `Result: Bundle[{android.intent.extra.STREAM=…}]`
y la foto salió en la *Galería* de Samsung, con su fecha original (16 de agosto de 2026, 21:08), su tamaño y su
carpeta *Download/Brinquito*. B y C no hicieron falta. No se hizo la prueba de control (foto con nombre final sin
pedir el registro), así que no se sabe si el nombre oculto influye; con el comando A da igual. Falta repetir en el POCO.

**2027-01-01, POCO (HyperOS, Android 15), prueba 1 con la misma foto PNG.** Esta vez todas las rutas (también en
`mkdir`, `push` y `mv`) fueron `/storage/emulated/0/...` en vez de `/sdcard/...`. La foto llegó, conservó su fecha
(2026-08-16 21:08:43 −05:00) y **salió en la *Galería* sin correr `scan_file`**. En la tablet sí hizo falta.

Lo más probable es que cada fabricante registre distinto lo que llega por ADB (HyperOS lo registró solo; Samsung no).
No se puede descartar del todo que influya la ruta, porque en la tablet se usó `/sdcard` para copiar: repetir en la
tablet con `/storage/emulated/0` en el `push` y el `mv`, sin `scan_file`, lo aclararía. Para el diseño no cambia nada:
Brinquito pide `scan_file` siempre (en el POCO no estorba y en la tablet hace falta) y usa `/storage/emulated/0` en
todas las rutas.

**2027-01-01, POCO, prueba 2.** `adb push` de un archivo de 1 GB con datos al azar a `/storage/emulated/0/Download/`:
29.7 MB/s (34.47 s) y 29.3 MB/s (34.89 s). Esa es la velocidad contra la que se compara Brinquito (RNF-A1: no más de
10 % más lento, o sea unos 26 MB/s como mínimo).

Lectura de **Ver medición** tomada **con la copia en curso** (Mharco: "con la copia iba bien pero se trabó al inicio
pero luego fue bien"):

| | Latido (ida y vuelta) | Tiempo entre envíos |
|--|--|--|
| Esta lectura (1099 y 2000 muestras) | mediana 3.2 ms, p95 11.2, máx 24.3 | mediana 8.0 ms, p95 27.5, mayor hueco 99.0 |
| Hito 1 sin copia (2026-12-30, referencia) | mediana 3 ms, p95 6, máx 16.2 | mediana 8 ms, p95 18.4, mayor hueco 96 |

Con la copia, la mediana no cambia, pero los casos lentos suben (p95 del latido casi al doble y p95 de los envíos de
18 a 28 ms), y la traba se notó al empezar. RNF-A2 no se cumple del todo con `adb push` a toda velocidad. El diseño
agrega `FrenoDeCopia` (arranque suave y menos ritmo mientras el mouse está en el celular). Parte de la traba del
inicio puede venir también de cambiar entre PowerShell y el celular para lanzar el comando; con Brinquito no hará falta
cambiar de ventana, así que la medición de TA4.3 lo aclarará.

**2027-01-01, laptop, prueba 3.** El prototipo `zona-de-soltar.ps1` compiló y corrió en Windows PowerShell 5.1.
Al arrastrar un archivo del escritorio al borde derecho, la tarjeta apareció pegada al borde y, al soltar, dijo
"Recibido: 1 archivo(s)". Al arrastrar texto, la tarjeta dijo "Esto no se puede mandar todavía". Con eso, la idea de
la zona de soltar funciona (R-A3 en buena parte despejado). Falta: la salida de la consola (tiempo hasta `DragEnter`),
si hubo que mover el mouse hacia adentro, tres archivos y una carpeta, un archivo de dentro de un `.zip`, y la prueba
sin `SetCursorPos`.
