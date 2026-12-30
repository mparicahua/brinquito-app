# Probar el hito 1 en la laptop y el celular

Guía para las tareas **T2.5, T3.5, T4.6, T4.7, T5.1, T5.2 y T5.3** de [specs/tasks.md](../specs/tasks.md).
Responde: **¿el mouse de la PC pasa al celular empujando el borde, se mueve con fluidez, hace clic y rueda, y
vuelve con `Ctrl` derecho, sin quedarte nunca sin mouse?**

Toma unos 20 minutos. Los resultados van en las tablas P1 a P4 de [pruebas-hito1.md](pruebas-hito1.md).

## 1. Qué necesitas

- La laptop con Windows 10 u 11 y el **POCO F5 Pro** con la **depuración USB** activada (igual que en
  [prototipo-uhid.md](prototipo-uhid.md) §2), conectado por cable.
- **Android SDK Platform-Tools** en `C:\platform-tools` (el mismo `adb` de la prueba rápida). Brinquito lo busca
  ahí, en el `PATH` y en el SDK de Android Studio.
- **El programa Brinquito**, que genera el CI:
  1. Abre el PR en GitHub → pestaña **Checks** → **CI** (o la pestaña **Actions** → el último run en verde de la rama).
  2. Abajo, en **Artifacts**, descarga **Brinquito** (un `.zip`). El agente del celular ya viene dentro.
  3. Descomprímelo en una carpeta, por ejemplo `C:\Brinquito`.
- Si al abrirlo Windows dice que falta **.NET**, instala el **.NET Desktop Runtime 10 (x64)** desde el enlace que
  muestra el aviso y vuelve a abrirlo.

Si Windows SmartScreen avisa que el programa no es conocido: **Más información → Ejecutar de todas formas** (el
programa no está firmado todavía).

## 2. Abrir Brinquito

1. Cierra cualquier otra cosa que use `adb` (Android Studio puede quedarse abierto).
2. Abre `C:\Brinquito\Brinquito.exe`. No sale ninguna ventana: aparece un **círculo** en el área de notificación
   (al lado del reloj; puede estar en la flechita **^**).
3. Colores del círculo:

| Color | Qué significa |
|-------|---------------|
| Gris | Buscando el celular |
| Turquesa | Listo: empuja el mouse contra el borde derecho |
| Azul con un punto blanco | El mouse está en el celular |
| Amarillo | Pausado |
| Rojo | Error: pasa el mouse sobre el círculo o ábrelo para leer qué pasó |

En unos segundos debería ponerse **turquesa** y avisar "Listo: empuja el mouse contra el borde para pasar a…".
Clic derecho en el círculo abre el menú: estado, **Borde de salto**, **Velocidad en el celular**, **Pausar**,
**Ver medición**, **Abrir el registro** y **Salir**.

## 3. Pruebas

Pon el celular **a la derecha** de la laptop (o elige otro borde en el menú).

### P1. Conexión

1. Anota cuánto tarda en ponerse turquesa después de abrirlo (meta: menos de 3 s, RF-1.4).
2. Desconecta el cable, espera a que se ponga gris, vuelve a conectarlo: tiene que volver a turquesa solo (T3.5).

### P2. Salto, movimiento, clics y rueda

1. Lleva el puntero al **borde derecho** y sigue empujando un poco: el puntero de la PC desaparece y aparece la
   **flecha de Android** en el celular.
2. Mueve el mouse: la flecha del celular se mueve en la misma dirección, suave.
3. Con el mouse en el celular, haz clic sobre la PC: **no debe pasar nada en Windows**.
4. **Clic izquierdo** abre una app; **mantener y arrastrar** mueve un icono o baja una lista.
5. **Clic derecho** funciona como **Atrás**.
6. La **rueda** baja y sube una página en la misma dirección que en la PC.
7. Prueba que **no** salte cuando no quieres: apuntar a la barra de desplazamiento de una ventana maximizada y
   arrastrar una ventana contra el borde no deben pasar el mouse al celular.

Si la flecha se siente muy lenta o muy rápida, cambia **Velocidad en el celular** en el menú (se guarda).

### P3. Volver y seguridad (las más importantes)

1. **`Ctrl` derecho**: el mouse vuelve a la PC, a la misma altura por donde salió.
2. Con el mouse en el celular, **desconecta el cable**: el mouse vuelve a la PC al instante.
3. Con el mouse en el celular, **`Win+L`**: al volver a entrar, el mouse funciona en la PC.
4. Con el mouse en el celular, **`Ctrl+Alt+Supr`** y luego Cancelar: el mouse funciona en la PC.
5. Abre el **Administrador de tareas** (`Ctrl+Shift+Esc`) y selecciona **Brinquito** en la lista. Pasa el mouse
   al celular y, solo con el teclado, finaliza la tarea (**Supr**, o **Alt+E**). El mouse de la PC tiene que volver
   a funcionar normal y la flecha del celular desaparecer.

### P4. Medición

Mueve el mouse en el celular en círculos unos 10 segundos, vuelve con `Ctrl` derecho y abre **Ver medición** en el
menú. Anota:

- **Ida y vuelta del latido**: mediana, p95 y máximo. La latencia de un movimiento es más o menos la mitad.
- **Tiempo entre envíos**: mediana, p95 y **mayor hueco** (meta: mayor hueco ≤ 20 ms, RNF-2).

Y en el Administrador de tareas: CPU y memoria de Brinquito en reposo (meta: < 1 % y < 80 MB).

## 4. Si algo falla

| Lo que ves | Qué hacer |
|------------|-----------|
| Rojo: "No encontré adb.exe" | Revisa que exista `C:\platform-tools\adb.exe` |
| Rojo: "Acepta el aviso de depuración USB" | Desbloquea el celular, acepta el aviso y espera |
| Rojo: "Android no dejó crear el mouse virtual" | En el POCO activa "Depuración USB (ajustes de seguridad)" y reinicia el celular |
| Se queda gris con el celular conectado | En PowerShell, `C:\platform-tools\adb devices` tiene que mostrar el celular con **device** |
| El puntero de la PC no desaparece o la flecha no aparece | Anota qué pasó y manda el registro |
| La flecha aparece pero no se mueve | Anota si usas mouse USB o el touchpad de la laptop, y manda el registro |
| **Te quedas sin mouse en la PC** | `Ctrl` derecho; si no vuelve, `Ctrl+Alt+Supr` → Administrador de tareas → Finalizar Brinquito. Anótalo: es lo más importante de arreglar |

**El registro** está en `%LOCALAPPDATA%\Brinquito\brinquito.log` (menú → **Abrir el registro**). Solo guarda
estados y errores, nunca lo que escribes. Mándalo junto con lo que anotaste si algo no funcionó.

## 5. Qué anotar y mandar

- Las tablas P1 a P4 de [pruebas-hito1.md](pruebas-hito1.md) para el POCO (la tablet queda para cuando la tengas).
- Si usaste **mouse USB o touchpad** (el movimiento crudo puede llegar distinto).
- Versión de Windows y de Android / HyperOS.
- El registro, si algo falló.
