# Probar el hito 2 (teclado) en la laptop y el POCO

Guía para las tareas **T7.1, T10.2 y T10.3** de [specs/tasks.md](../specs/tasks.md).
Responde: **¿lo que escribes en la PC sale en el celular, con la `ñ`, las tildes y los atajos, sin que nada llegue
a Windows y sin teclas pegadas al volver?**

Toma unos 15 minutos. Los resultados van en [pruebas-hito2.md](pruebas-hito2.md). Lo que necesitas es lo mismo que
en el hito 1 ([probar-hito1.md](probar-hito1.md) §1): la laptop, el POCO con depuración USB, Platform-Tools en
`C:\platform-tools` y el artefacto **Brinquito** del CI de este PR.

## 1. Primero: la prueba rápida del teclado (T7.1)

Comprueba lo más riesgoso antes que lo demás: que HyperOS acepte el teclado virtual y deje elegirle la distribución.

1. Del `.zip` del artefacto **Brinquito**, copia `brinquito-agente.jar` a `C:\platform-tools`.
2. En PowerShell, en `C:\platform-tools`:

   ```powershell
   .\adb push brinquito-agente.jar /data/local/tmp/
   .\adb shell CLASSPATH=/data/local/tmp/brinquito-agente.jar app_process / dev.brinquito.agente.prototipo.PruebaTeclado 30
   ```

3. Tienes 30 segundos. En el celular:
   1. Si sale un aviso de teclado físico, tócalo; si no, ve a **Ajustes → Ajustes adicionales → Idiomas e
      introducción de texto → Teclado físico** (en HyperOS puede llamarse distinto; busca "Teclado físico" en
      Ajustes).
   2. Toca **Brinquito Teclado** y elige **Español (Latinoamérica)** (o la misma distribución que muestra el menú
      de Brinquito en la PC).
   3. Abre una nota o un chat y toca donde se escribe.
4. Al terminar la cuenta, el programa escribe solo. Con *Español (Latinoamérica)* debería salir: **`Hola ñ @ á`**.
5. Corre el comando **otra vez**: si Android recuerda la distribución, ya no tienes que elegirla y vuelve a salir
   lo mismo.

Anota: si salió el aviso, si pudiste elegir la distribución, qué texto salió las dos veces y la salida de
PowerShell. Si la distribución no se puede elegir o sale otro texto, para aquí y avísame.

## 2. El teclado con Brinquito (T10.2)

Abre `Brinquito.exe` como en el hito 1. En el menú del icono, arriba, dice **Teclado de la PC: …**: esa es la
distribución que tienes que tener elegida en el celular.

### T1. Escribir

1. Salta al celular empujando el borde. Abre una nota y toca donde se escribe.
2. Escribe: `¿Qué tal? Año, niño, pingüino, café @ 123 + * { } < >`. Tiene que salir igual.
3. Mantén una letra apretada: se repite como en un teclado normal.
4. Mientras tanto, mira la PC: **no se escribe nada en Windows**.

### T2. Atajos y teclas especiales

1. Selecciona texto con `Shift` + flechas, cópialo con `Ctrl` **izquierdo** + `C` y pégalo con `Ctrl` izquierdo + `V`.
2. `Enter` envía o salta de línea; `Retroceso` y `Supr` borran; `Inicio` y `Fin` mueven el cursor.
3. `Win` sola, `Alt+Tab` y `Esc`: anota qué hace Android con cada una (en Windows no debe pasar nada).
4. Las teclas de volumen de la laptop cambian el volumen **de la PC** (se quedan en Windows).

### T3. Volver sin teclas pegadas

1. Mantén `Shift` apretado y presiona `Ctrl` **derecho**: el mouse y el teclado vuelven a la PC.
2. Suelta `Shift`. En el celular no debe quedar nada en mayúsculas pegadas; en la PC, escribe algo en el Bloc de
   notas: sale normal.
3. Cuando el mouse está en la PC, toca una caja de texto del celular con el dedo: **el teclado de la pantalla del
   celular sale normal** (Brinquito Teclado se quita al volver, RF-13).
4. Salta otra vez al celular: anota si Android muestra algún aviso al conectarse el teclado.

### T4. Desconexión

Con el mouse en el celular, escribe y desconecta el cable a mitad de una palabra: el mouse y el teclado vuelven a la
PC al instante y nada queda pegado.

## 3. Medición (T10.3)

Escribe un rato en el celular y abre **Ver medición** en el menú del icono. Anota la ida y vuelta del latido y los
intervalos entre envíos, como en el hito 1.

## 4. Qué mandar

La tabla de [pruebas-hito2.md](pruebas-hito2.md) llena (o lo que viste en cada prueba) y, si algo falla, **Abrir el
registro** del menú: Brinquito no guarda qué teclas presionaste, solo tiempos y errores.
