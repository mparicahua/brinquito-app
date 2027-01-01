# Probar el hito 3 (portapapeles) en la laptop y el POCO

Guía para las tareas **T11.1 y T14.2** de [specs/tasks.md](../specs/tasks.md).
Responde: **¿lo que copias en la PC se pega en el celular al saltar, y lo que copias en el celular se pega en la PC
al volver con `Ctrl` derecho?**

Toma unos 15 minutos. Los resultados van en [pruebas-hito3.md](pruebas-hito3.md). Lo que necesitas es lo mismo que
en el hito 1 ([probar-hito1.md](probar-hito1.md) §1): la laptop, el POCO con depuración USB, Platform-Tools en
`C:\platform-tools` y el artefacto **Brinquito** del CI de este PR.

## 1. Primero: la prueba rápida del portapapeles (T11.1)

Comprueba lo más riesgoso antes que lo demás: que HyperOS deje a `Shell` (el usuario con el que corre el agente)
escribir y leer el portapapeles.

1. Del `.zip` del artefacto **Brinquito**, copia `brinquito-agente.jar` a `C:\platform-tools`.
2. En PowerShell, en `C:\platform-tools`:

   ```powershell
   .\adb push brinquito-agente.jar /data/local/tmp/
   .\adb shell CLASSPATH=/data/local/tmp/brinquito-agente.jar app_process / dev.brinquito.agente.prototipo.PruebaPortapapeles 40
   ```

3. El programa escribe en el portapapeles del celular y te da 40 segundos. En el celular:
   1. Abre una nota y **pega**: debería salir `Brinquito: ñandú, acción 😀` y, en otra línea, `segunda línea`.
   2. Selecciona una palabra cualquiera y **cópiala**.
4. El programa ve que copiaste algo, lo lee y lo muestra en PowerShell (`texto: ...`).

Anota: si el texto pegado salió bien, si PowerShell muestra lo que copiaste, los tiempos (`OK en ... ms`) y qué
avisos salieron en el celular (por ejemplo, "Shell pegó desde tu portapapeles" o la vista previa de "copiado"). Si
sale `FALLO` o HyperOS pide un permiso, para aquí y mándame la salida completa.

## 2. El portapapeles con Brinquito (T14.2)

Abre `Brinquito.exe` como en el hito 1. En el menú del icono está **Compartir portapapeles**, marcado.

### C1. De la PC al celular

1. En la PC, copia un texto (por ejemplo, una dirección web del navegador).
2. Salta al celular empujando el borde. Abre un chat o una nota y pega con `Ctrl` izquierdo + `V` (o manteniendo el
   dedo y **Pegar**): sale lo que copiaste en la PC.
3. Copia en la PC un texto de varias líneas con tildes y un emoji (por ejemplo, de un documento) y repite: sale
   igual, con sus líneas.

### C2. Del celular a la PC

1. Con el mouse en el celular, selecciona un texto y cópialo (`Ctrl` izquierdo + `C` o **Copiar**).
2. Vuelve con `Ctrl` derecho. En el Bloc de notas, pega con `Ctrl` + `V`: sale lo que copiaste en el celular.
3. Anota si Android mostró "Shell pegó desde tu portapapeles" al volver.

### C3. Sin copiar nada no se pisa nada

1. Copia algo en la PC, salta al celular, **no copies nada allí** y vuelve con `Ctrl` derecho.
2. Pega en la PC: sigue estando lo que copiaste en la PC. En el celular no debió salir ningún aviso al volver.

### C4. Límites y privacidad

1. Copia en la PC un texto enorme (por ejemplo, selecciona todo un documento muy largo, de más de 256 KB) y salta:
   no llega al celular, y el menú del icono lo dice en una frase.
2. Si usas un administrador de contraseñas en la PC (KeePass, Bitwarden, 1Password…), copia una contraseña y salta:
   no debería llegar al celular y el menú dice que el programa lo marcó como privado. Si no usas ninguno, marca ➖.
3. Desmarca **Compartir portapapeles**, copia algo nuevo y salta: no llega. Vuelve a marcarlo.

### C5. Desconexión

Copia en la PC un texto grande (unos 200 KB), salta al celular y desconecta el cable enseguida: el mouse y el
teclado vuelven a la PC al instante.

## 3. Qué mandar

La tabla de [pruebas-hito3.md](pruebas-hito3.md) llena (o lo que viste en cada prueba), la salida de PowerShell de
la prueba rápida y, si algo falla, **Abrir el registro** del menú: Brinquito no guarda el texto del portapapeles,
solo si se mandó o por qué no.
