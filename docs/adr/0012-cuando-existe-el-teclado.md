# 0012. Cuándo existe "Brinquito Teclado" en el dispositivo

- **Estado:** Propuesta (pendiente de Mharco)
- **Fecha:** 2026-12-31
- **Decide:** Mharco

## Contexto

Cuando Android tiene un teclado físico conectado, esconde el teclado de la pantalla. Si "Brinquito Teclado" queda conectado todo el tiempo, al tocar el celular con el dedo (con el mouse en la PC) no saldría el teclado de la pantalla.

## Decisión

Propuesta: **opción A**, el teclado existe solo en Modo dispositivo. La PC manda `TECLADO(1)` al saltar y `TECLADO(0)` al volver; el mouse sigue creado todo el tiempo, como en el hito 1. La opción B (teclado conectado todo el tiempo) queda como alternativa.

## Por qué

- Con la opción A el celular se usa con el dedo como siempre cuando el mouse no está allí.
- Crear y quitar un dispositivo UHID toma unos milisegundos.
- La opción B es más simple, pero obliga a activar *Usar teclado en pantalla* en Android para no perder el teclado de la pantalla.

## Consecuencias

- Hace falta el mensaje `TECLADO` en el protocolo v2.
- Si Android muestra un aviso en cada conexión y molesta, se cambia a la opción B con un ADR nuevo.
