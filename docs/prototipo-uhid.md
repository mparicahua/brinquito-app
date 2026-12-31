# Prueba rápida del mouse virtual UHID

Guía para la tarea **T0.7** de [specs/tasks.md](../specs/tasks.md) ([ADR 0008](adr/0008-probar-uhid-antes-de-windows.md)).
Responde una sola pregunta antes de construir lo demás: **¿aparece el puntero de mouse en el POCO F5 Pro y en la
Galaxy Tab S10 FE cuando el agente crea un mouse virtual por UHID?**

No hace falta la app de Windows ni compilar nada. Toma unos 15 minutos la primera vez.

## 1. Qué necesitas

- La laptop con Windows y un cable USB de datos.
- **Android SDK Platform-Tools** (trae `adb`). Si no lo tienes: descárgalo de
  <https://developer.android.com/tools/releases/platform-tools>, descomprímelo, por ejemplo en `C:\platform-tools`.
- El archivo **`brinquito-agente.jar`**, que genera el CI:
  1. Abre el PR en GitHub → pestaña **Checks** → **CI** (o la pestaña **Actions** del repositorio → el último run en
     verde de la rama).
  2. Abajo, en **Artifacts**, descarga **brinquito-agente**. Es un `.zip`: descomprímelo y deja
     `brinquito-agente.jar` dentro de `C:\platform-tools` (así los comandos quedan cortos).

## 2. Activar la depuración USB

**POCO F5 Pro (HyperOS):**

1. Ajustes → **Sobre el teléfono** → toca **Versión de HyperOS** 7 veces hasta que diga que eres desarrollador.
2. Ajustes → **Ajustes adicionales** → **Opciones de desarrollador** → activa **Depuración USB**.

**Galaxy Tab S10 FE (One UI):**

1. Ajustes → **Acerca de la tablet** → **Información de software** → toca **Número de compilación** 7 veces.
2. Ajustes → **Opciones de desarrollador** → activa **Depuración USB**.

Conecta el equipo por USB. Cuando aparezca **¿Permitir depuración USB?**, marca "Permitir siempre desde esta
computadora" y toca **Permitir**.

## 3. Correr la prueba

Abre **PowerShell** en `C:\platform-tools` (en el Explorador: clic derecho en la carpeta → *Abrir en Terminal*) y
ejecuta, una línea a la vez:

```powershell
.\adb devices
.\adb push brinquito-agente.jar /data/local/tmp/
.\adb shell CLASSPATH=/data/local/tmp/brinquito-agente.jar app_process / dev.brinquito.agente.prototipo.PruebaUhid
```

- `adb devices` debe mostrar el equipo con la palabra **device**. Si dice *unauthorized*, acepta el aviso en la
  pantalla del equipo y repite.
- Mira la pantalla del equipo mientras corre el tercer comando (dura unos 10 segundos).
- Para repetir con más vueltas: añade un número al final, por ejemplo `... PruebaUhid 6`.

## 4. Qué debería pasar

En la pantalla del equipo:

1. Aparece una **flecha de mouse** (el puntero nativo de Android), al centro o donde Android la ponga.
2. La flecha dibuja **3 círculos**, suave.
3. Al terminar, la flecha **desaparece**.

En PowerShell, algo así:

```
== Brinquito: prueba del mouse virtual UHID ==
1/5 Abrí /dev/uhid (vía android.system.Os).
2/5 Creé el mouse virtual "Brinquito Mouse".
    [kernel] el kernel registró el mouse (UHID_START)
    [kernel] Android abrió el mouse (UHID_OPEN): buena señal
3/5 Ahora debería verse el puntero de mouse en la pantalla.
4/5 Dibujando 3 círculos...
    Tiempo por escritura en UHID: mediana 40 µs, p95 90 µs, máximo 400 µs.
5/5 Quité el mouse virtual: el puntero debería desaparecer. Fin de la prueba.
```

(Los tiempos van a ser otros; anótalos tal cual.)

## 5. Si algo falla

| Lo que ves | Qué significa | Qué probar |
|------------|---------------|------------|
| `FALLO: No pude abrir /dev/uhid ... Permission denied` | El sistema no deja que `shell` cree el mouse | En el POCO: Opciones de desarrollador → activa **Depuración USB (ajustes de seguridad)** (puede pedir la cuenta Mi), reinicia y repite. Anota el mensaje completo |
| Abre y crea el mouse, sale `UHID_OPEN`, pero no se ve la flecha | Android tiene el mouse pero no dibuja el puntero | Mueve un poco el equipo o tócalo y repite con `PruebaUhid 6`; anota si se ve algo |
| No sale `UHID_OPEN` | Android no tomó el dispositivo | Anota la salida completa |
| `ClassNotFoundException` o `Error: could not find class` | La ruta del jar está mal | Revisa que el `adb push` haya funcionado y repite |
| `adb` no se reconoce | No estás en la carpeta de Platform-Tools | Usa `cd C:\platform-tools` y repite |

## 6. Qué anotar y mandar

Para **cada equipo** (POCO y tablet):

- Versión de Android y de HyperOS / One UI (Ajustes → Sobre el teléfono).
- ¿Apareció la flecha? ¿Los círculos se vieron suaves? ¿Desapareció al final?
- ¿Hubo que activar "Depuración USB (ajustes de seguridad)"?
- La salida completa de PowerShell (copiar y pegar).

Con eso se marca T0.7 en [tasks.md](../specs/tasks.md) y se sigue con la Fase 1, o se decide el plan B.

## 7. Prueba rápida del teclado (hito 2)

La prueba del teclado virtual (`PruebaTeclado`, tarea T7.1) está en [probar-hito2.md](probar-hito2.md) §1.
