# Probar el hito 4 (archivos)

> Por ahora solo trae la **prueba rápida** (fase A0 de [specs/hito4-archivos.md](../specs/hito4-archivos.md)), que se hace a mano **antes** de programar, como se hizo con el puntero UHID y con el teclado. La guía completa de la app llega con la fase A4.

Lo que se quiere saber:

| Prueba | Pregunta | Riesgo que despeja |
|--------|----------|--------------------|
| 1 | ¿Lo que llega por ADB aparece en *Archivos* y en la *Galería* de HyperOS, y con su fecha original? | R-A1 |
| 2 | ¿El mouse en el celular se traba mientras se copia un archivo grande? ¿A qué velocidad copia ADB? | R-A2 |
| 3 | ¿El Explorador acepta una tarjeta "Soltar aquí" que aparece en el borde, debajo del puntero quieto? | R-A3 |
| 4 (opcional) | ¿Se puede mostrar un aviso en el celular desde ADB? | Idea para después |

Necesitas la laptop y el celular o la tablet conectado por USB con la depuración USB activada. Cada prueba toma unos minutos y se pueden hacer en cualquier orden. Los resultados se anotan en [pruebas-hito4.md](pruebas-hito4.md).

**Antes de empezar**, en cada ventana de PowerShell nueva. `adb` no está en el `PATH` de la laptop y a veces aparece una conexión vieja `127.0.0.1:5037` sin uso, así que los comandos usan la ruta completa y eligen el equipo con `-s`:

```powershell
$adb = "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe"
& $adb devices                # para ver la serie de cada equipo conectado
$equipo = "35c3c100"          # POCO F5 Pro; para la Galaxy Tab S10 FE: "R5GL605977X"
```

---

## Prueba 1: ¿aparece en la Galería?

1. Elige una **foto** de la PC que tenga varios días (para ver si se conserva la fecha). Cambia la ruta por la tuya:

   ```powershell
   $foto = "C:\Users\TU_USUARIO\Pictures\alguna-foto.jpg"
   & $adb -s $equipo shell mkdir -p /sdcard/Download/Brinquito
   & $adb -s $equipo push $foto /sdcard/Download/Brinquito/.prueba-foto.jpg.brinquito
   & $adb -s $equipo shell mv /sdcard/Download/Brinquito/.prueba-foto.jpg.brinquito /sdcard/Download/Brinquito/prueba-foto.jpg
   ```

   Así es como lo hará Brinquito: copia con un nombre oculto y lo renombra al terminar.

2. Apenas termine el `mv`, mira en el POCO:
   - *Archivos* → *Descargas* → *Brinquito*: ¿está `prueba-foto.jpg`?
   - *Galería*: ¿aparece la foto? ¿Cuánto tardó, más o menos? ¿Sale con la fecha de la foto o con la de hoy?
   - ¿Se ve en algún lado el nombre oculto `.prueba-foto.jpg.brinquito`?

3. Repite con un **video** (mejor uno de más de 100 MB, así da tiempo de mirar mientras se copia). Mientras corre el `adb push`, abre la Galería: ¿aparece algo a medias?

   ```powershell
   $video = "C:\Users\TU_USUARIO\Videos\algun-video.mp4"
   & $adb -s $equipo push $video /sdcard/Download/Brinquito/.prueba-video.mp4.brinquito
   & $adb -s $equipo shell mv /sdcard/Download/Brinquito/.prueba-video.mp4.brinquito /sdcard/Download/Brinquito/prueba-video.mp4
   ```

4. Fecha que quedó en el celular (para comparar con la de la PC):

   ```powershell
   & $adb -s $equipo shell stat -c %y /sdcard/Download/Brinquito/prueba-foto.jpg
   (Get-Item $foto).LastWriteTime
   ```

5. Limpiar:

   ```powershell
   & $adb -s $equipo shell rm -r /sdcard/Download/Brinquito
   ```

**Qué mandar:** si aparecieron en *Archivos* y en la *Galería*, cuánto tardaron, si la fecha es la original y si se vio algo a medias.

### 1b. Si la foto no sale en la Galería

Android tiene una lista de fotos y videos (MediaStore) que es lo que leen las galerías. Si la foto está en *Archivos* pero no en la *Galería*, es que no entró a esa lista. Prueba estos comandos **en este orden**, y después de cada uno abre la *Galería* (ciérrala del todo antes, desde Recientes) y mira si apareció `prueba-foto`. En cuanto uno funcione, para y anota cuál fue. Cambia la extensión si tu foto era `.png`:

```powershell
$ruta = "/storage/emulated/0/Download/Brinquito/prueba-foto.jpg"

# A. Pedir que registre solo ese archivo
& $adb -s $equipo shell content call --uri content://media --method scan_file --arg $ruta

# B. El aviso antiguo de "archivo nuevo"
& $adb -s $equipo shell am broadcast -a android.intent.action.MEDIA_SCANNER_SCAN_FILE --receiver-include-background -d "file://$ruta"

# C. Revisar todo el almacenamiento (más lento; solo si A y B no funcionaron)
& $adb -s $equipo shell content call --uri content://media --method scan_volume --arg external_primary
```

Después, una prueba de control para saber si el nombre oculto tiene que ver: copia **otra** foto directo con su nombre final, sin el paso del nombre oculto, y sin ninguno de los comandos de arriba. ¿Sale en la *Galería*?

```powershell
$foto2 = "C:\Users\TU_USUARIO\Pictures\otra-foto.jpg"
& $adb -s $equipo push $foto2 /sdcard/Download/Brinquito/control-foto.jpg
```

**Qué mandar:** cuál de A, B o C hizo aparecer la foto (o si ninguno), lo que respondió cada comando, y si `control-foto` salió sola.

---

## Prueba 2: ¿se traba el mouse durante una copia grande?

1. Crea un archivo de prueba de 1 GB con datos al azar (con ceros, ADB podría comprimirlo y la velocidad saldría falsa). Tarda unos segundos:

   ```powershell
   $archivo = "$env:TEMP\brinquito-prueba-1gb.bin"
   $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
   $buf = New-Object byte[] (1MB)
   $fs = [System.IO.File]::Create($archivo)
   for ($i = 0; $i -lt 1024; $i++) { $rng.GetBytes($buf); $fs.Write($buf, 0, $buf.Length) }
   $fs.Close()
   ```

2. **Velocidad de ADB solo:** con Brinquito cerrado,

   ```powershell
   & $adb -s $equipo push $archivo /sdcard/Download/
   ```

   Al final `adb` dice algo como `1 file pushed. 38.2 MB/s`. Anota ese número.

3. **Mouse con la copia en curso:** abre Brinquito (la versión de `main`, con el hito 2), brinca al celular y mueve el mouse en círculos unos 20 s **sin copia**. Abre **Ver medición** en el menú del icono y anota los números.

4. Ahora deja el mouse en el celular, en la PowerShell corre otra vez la copia y, mientras dura, mueve el mouse en círculos en el celular. Para escribir el comando, vuelve primero a la PC con `Ctrl` derecho; luego presiona Enter y brinca otra vez al celular enseguida.

   ```powershell
   & $adb -s $equipo push $archivo /sdcard/Download/
   ```

   Al terminar, abre **Ver medición** otra vez y anota los números. ¿Se sintió trabado?

5. Limpiar:

   ```powershell
   & $adb -s $equipo shell rm /sdcard/Download/brinquito-prueba-1gb.bin
   Remove-Item $archivo
   ```

**Qué mandar:** la velocidad del paso 2, los números de **Ver medición** sin copia y con copia, y si se sintió trabado.

---

## Prueba 3: ¿el Explorador acepta la tarjeta del borde?

[`docs/prototipos/zona-de-soltar.ps1`](prototipos/zona-de-soltar.ps1) es un programa chico que imita la tarjeta del hito 4: cuando arrastras algo y te quedas en el borde derecho con el botón presionado, aparece una tarjeta "Soltar aquí". No copia nada al celular, no instala nada y no cambia ajustes; solo escribe en la consola lo que pasa. Para este programa no hace falta el celular ni Brinquito.

1. Baja el archivo (desde la rama `specs/hito4-archivos` del repositorio, o con **Raw → Guardar como** en GitHub, cuidando que el nombre termine en `.ps1` y no en `.txt`) y, en PowerShell, desde la carpeta donde lo guardaste:

   ```powershell
   powershell -STA -ExecutionPolicy Bypass -File .\zona-de-soltar.ps1
   ```

   `-ExecutionPolicy Bypass` vale solo para esta vez; no cambia la configuración de Windows.

2. En el Explorador, agarra un archivo, llévalo hasta el **borde derecho** de la pantalla (la de más a la derecha, si tienes dos) y **quédate quieto** con el botón presionado.
   - ¿Aparece la tarjeta?
   - Sin mover el mouse, ¿la tarjeta cambia a "Soltar para mandar 1 archivo(s)"? En la consola sale `DragEnter a los … ms`.
   - Suelta: ¿la tarjeta dice "Recibido"? ¿La consola muestra el nombre del archivo?

3. Repite con **tres archivos** y con **una carpeta**.

4. Arrastra un **texto** seleccionado de una página web hasta el borde: la tarjeta debe decir "Esto no se puede mandar todavía".

5. Abre un `.zip` en el Explorador y arrastra un archivo de **adentro del zip** hasta el borde. Anota qué dice la consola (se espera que no lo acepte).

6. Cierra la ventana de PowerShell y prueba otra vez el paso 2 **sin** el truco de `SetCursorPos`, para saber si hace falta:

   ```powershell
   powershell -STA -ExecutionPolicy Bypass -File .\zona-de-soltar.ps1 -SinSetCursorPos
   ```

**Qué mandar:** lo que salió en la consola (se puede copiar y pegar) y si en algún caso la tarjeta apareció pero no aceptó el archivo hasta mover el mouse hacia adentro. Si PowerShell muestra un error al arrancar, pega el error.

---

## Prueba 4 (opcional): aviso en el celular

```powershell
& $adb -s $equipo shell cmd notification post -S bigtext -t Brinquito prueba "'Llegó prueba-foto.jpg'"
```

**Qué mandar:** si apareció un aviso en el POCO, o el error que dio.
