# 0005. Canal por socket local abstracto y `adb forward`

- **Estado:** Aceptada
- **Fecha:** 2026-12-30
- **Decide:** Claude (ya estaba en design.md §1)

## Contexto

La PC tiene que mandar hasta 250 mensajes por segundo al agente con latencia de pocos milisegundos, sin abrir
puertos de red en el celular (RNF-7).

## Decisión

El agente escucha en el socket local abstracto de Android `brinquito` (`LocalServerSocket`). La PC crea
`adb forward tcp:0 localabstract:brinquito` y se conecta a `127.0.0.1:<puerto>` con `NoDelay = true`.

## Por qué

- Un solo proceso ADB abierto; cada mensaje cuesta lo que un socket, no lo que lanzar un comando.
- El socket abstracto no es visible en la red: solo se llega por ADB.
- Descartado: `adb shell` con entrada estándar (más capas y búferes) y un puerto TCP en el celular (abre red).

## Consecuencias

- El nombre del socket está en `AgentLaunch.cs` y en `Contrato.kt`; una prueba de contrato comprueba que coinciden.
- Cuando se agregue Wi-Fi (después del hito), el mismo `forward` funciona sobre la depuración inalámbrica.
