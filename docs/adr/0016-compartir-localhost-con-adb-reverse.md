# 0016. Compartir `localhost` con `adb reverse` y un reconciliador

- **Estado:** Aceptada (Mharco, 2027-01-01)
- **Fecha:** 2027-01-01
- **Decide:** Mharco

## Contexto

Mharco programa páginas web en la PC (por ejemplo, Live Server en el puerto 5500) y quiere abrirlas en el celular. Lo probó a mano con `adb -s 35c3c100 reverse tcp:5500 tcp:5500` y funcionó. ADB pierde esos `reverse` cuando se desconecta el cable, se reinicia el celular u otra herramienta reinicia el servidor ADB. Otras herramientas (React Native, Flutter) también usan `adb reverse`.

## Decisión

Brinquito guarda una lista de puertos y, para cada puerto compartido, mantiene en **todos los equipos conectados y autorizados** (no solo en el activo; Mharco: "las dos como sugieres") el equivalente de `adb reverse tcp:P tcp:P` con AdvancedSharpAdbClient. Un **reconciliador** puro compara cada 5 s (y cuando aparece un equipo) los `reverse` que debería haber con los que hay, y crea o quita solo los suyos, sin pisar los de otras herramientas (`allowRebind: false`). Al salir quita los que creó.

## Por qué

- Es lo que ya funcionó a mano, y el equipo lo ve como su propio `localhost`, así que las páginas que exigen un origen seguro (cámara, *service workers*) funcionan.
- No pasa por el agente ni por el protocolo: funciona aunque el mouse no esté en uso.
- Comparar lo deseado con lo que hay repone los puertos pase lo que pase, sin adivinar la causa.
- Descartado: abrir la página por la IP de la PC en la Wi-Fi (necesita abrir el firewall y no es `localhost`) y hacer un proxy propio por el socket del agente (mucho trabajo para lo mismo).

## Consecuencias

- Cualquier app del equipo puede abrir ese `localhost` mientras el puerto esté compartido, igual que con `adb reverse` a mano; se dice en la guía.
- Un servidor que escucha solo en IPv6 (`::1`) puede no verse si `adb.exe` conecta el lado de la PC por `127.0.0.1` (riesgo R-E2, se prueba en TE0.3).
- Como los puertos van a todos los equipos, la misma página se puede ver en el POCO y en la tablet a la vez, aunque el mouse esté en uno solo.
