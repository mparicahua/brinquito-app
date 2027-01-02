# Probar el hito E (elegir equipo y compartir localhost) en la laptop, el POCO y la tablet

Guía para las tareas **TE0 y TE3** de [specs/hito-equipos.md](../specs/hito-equipos.md).
Responde: **¿puedo tener el POCO y la tablet enchufados, elegir en cuál trabajo desde el menú del icono, y abrir mi
página de `localhost` en los dos?**

Toma unos 15 minutos. Los resultados van en [pruebas-hito-equipos.md](pruebas-hito-equipos.md). Lo que necesitas es lo mismo que en el hito 1 ([probar-hito1.md](probar-hito1.md) §1): la
laptop, los equipos con depuración USB, Platform-Tools en `C:\platform-tools` y el artefacto **Brinquito** del CI de
este PR. Si hoy solo tienes el POCO, haz lo que se pueda con uno y deja lo de dos equipos para cuando tengas la tablet.

## 1. Comandos rápidos (TE0, opcional pero útil)

Con los equipos enchufados, en PowerShell, en `C:\platform-tools`:

```powershell
.\adb devices
.\adb -s SERIE shell settings get global device_name
.\adb -s SERIE shell getprop ro.product.marketname
```

Cambia `SERIE` por la de cada equipo (la primera columna de `adb devices`; la del POCO es `35c3c100`). Anota qué sale:
Brinquito muestra el primero de los dos que tenga texto, y si ninguno tiene, el modelo.

## 2. Equipos

Abre `Brinquito.exe`. En el menú del icono, arriba, está **Equipos**.

### E1. Ver los equipos

1. Con solo el POCO enchufado, abre **Equipos**: debe salir "POCO F5 Pro · Android 15" (o el nombre del paso 1) con
   un check. La entrada fantasma `127.0.0.1:5037` **no** debe salir.
2. Enchufa la tablet. Sin cerrar el menú, en menos de 2 segundos debe aparecer su línea, sin check.
3. La línea de estado de arriba debe decir "… (y 1 equipo más)".
4. Si la tablet pide el aviso de depuración USB, su línea sale en gris con "acepta el aviso de depuración USB".

### E2. Cambiar de equipo

1. Salta al POCO por el borde, mueve el puntero y vuelve con `Ctrl` derecho.
2. En **Equipos**, haz clic en la tablet. En unos 3 segundos el icono vuelve a turquesa y el aviso dice
   "Listo: … Galaxy Tab S10 FE". El puntero y "Brinquito Teclado" desaparecen del POCO.
3. Salta por el borde: el puntero aparece en la tablet. Escribe algo y copia y pega, para ver que el teclado y el
   portapapeles también van a la tablet.
4. Haz clic otra vez en la tablet: no pasa nada. Vuelve al POCO con un clic.

Anota cuánto tardó el **primer** cambio a la tablet (la primera vez copia el agente) y los siguientes.

### E3. Recordar y usar el otro

1. Con la tablet elegida, cierra Brinquito (**Salir**) y ábrelo de nuevo: debe conectarse a la tablet, no al POCO.
2. Desenchufa la tablet: Brinquito se pasa solo al POCO y dice "Galaxy Tab S10 FE no está conectado; usando POCO
   F5 Pro".
3. Vuelve a enchufar la tablet mientras usas el POCO: Brinquito **no** te quita el mouse; la tablet solo aparece en
   **Equipos**. Para volver a ella, elígela.

### E4. Borde por equipo

1. Con el POCO activo, en **Borde de salto (POCO F5 Pro)** elige **Derecho**.
2. Cambia a la tablet y en **Borde de salto (Galaxy Tab S10 FE)** elige **Izquierdo**. Salta por la izquierda.
3. Vuelve al POCO: el borde vuelve a ser el derecho solo.

## 3. Compartir localhost

Arranca tu página en la PC (por ejemplo, Live Server en el 5500).

### L1. Compartir un puerto

1. En el menú, **Compartir localhost → Agregar puerto…**, escribe `5500` y **Compartir**.
2. La línea dice "localhost:5500 · en POCO F5 Pro y Galaxy Tab S10 FE" (o solo el que tengas).
3. En el Chrome de cada equipo abre `http://localhost:5500`: carga tu página. Guarda un cambio en VS Code y mira que se
   recarga.
4. Con PowerShell: `.\adb -s SERIE reverse --list` muestra `tcp:5500 tcp:5500`.

### L2. Que se reponga solo

1. Desenchufa el POCO y vuelve a enchufarlo. En menos de 5 segundos, `http://localhost:5500` vuelve a cargar en el POCO
   sin tocar nada.
2. Si quieres, prueba también con `.\adb kill-server`: Brinquito se reconecta solo y repone el puerto.

### L3. Avisos

1. Detén Live Server y abre el menú: la línea dice "nada escucha en la PC".
2. Agrega un puerto que ya use otra herramienta a otro lado, por ejemplo:
   `.\adb -s SERIE reverse tcp:3000 tcp:4000` y después **Agregar puerto…** `3000`. Debe decir "3000: ya lo usa otra
   herramienta en el …" y `reverse --list` debe seguir con `tcp:3000 tcp:4000`. Quítalo después con
   `.\adb -s SERIE reverse --remove tcp:3000`.
3. (Opcional, riesgo R-E2) Arranca un servidor solo en IPv6, por ejemplo `python -m http.server 5600 --bind ::1`, y
   compártelo. Si la página no carga en el celular, la línea debe decir "escucha solo en IPv6". Anota si carga o no.

### L4. Dejar de compartir y salir

1. Haz clic en "localhost:5500": se quita el check y `reverse --list` ya no lo muestra. El puerto sigue en la lista.
2. Vuelve a marcarlo, y después **Salir**: `reverse --list` ya no debe mostrar el 5500, pero sí lo que hayan creado
   otras herramientas.

## 4. Medición con dos equipos (TE3.2)

Con los dos equipos enchufados y dos o tres puertos compartidos, mueve el mouse en el equipo activo un rato y abre
**Ver medición**. Compara con la del hito 1 (latido mediana 3 ms; envíos mediana 8 ms).

## Qué mandarme

- Lo que salió en el paso 1 para cada equipo.
- Qué pruebas fallaron y qué viste, y el registro (**Abrir el registro** en el menú) si algo raro pasó.
- El tiempo del primer cambio a la tablet y los números de **Ver medición**.

Seguridad: mientras un puerto está compartido, cualquier app del equipo puede abrir ese `localhost`, igual que con
`adb reverse` a mano. Brinquito no abre puertos de red en la PC ni en el equipo.
