# 0008. Probar UHID en los equipos antes de construir la parte de Windows

- **Estado:** Aceptada
- **Fecha:** 2026-12-30
- **Decide:** Claude, a pedido de Mharco ("que no nos dé sorpresas luego")

## Contexto

Todo el diseño descansa en que el usuario `shell` pueda abrir `/dev/uhid` y que Android muestre el puntero en el
POCO F5 Pro (HyperOS) y en la Galaxy Tab S10 FE (One UI). Hay reportes en otros equipos, pero no en estos. En Manito,
una suposición parecida (accesibilidad en Android 14) dio una sorpresa tarde.

## Decisión

Antes de cualquier otra cosa se prueba un **prototipo mínimo** (`PruebaUhid`): crea el mouse virtual, mueve el
puntero en círculos y lo quita. No necesita la app de Windows: se lanza con dos comandos `adb`. Paso a paso en
[prototipo-uhid.md](../prototipo-uhid.md). Es la tarea **T0.7** de [tasks.md](../../specs/tasks.md).

## Por qué

- Cuesta una hora y responde la pregunta más cara del proyecto.
- El codificador de eventos UHID que usa ya tiene pruebas, así que si falla es por el equipo, no por los bytes.
- Mide de paso cuánto tarda cada escritura en UHID, el primer dato real de latencia.

## Consecuencias

- Si funciona en los dos equipos: se sigue con la Fase 1 sin cambios.
- Si falla en alguno: se para y se decide con Mharco entre ajustes del equipo o el plan B (accesibilidad).
