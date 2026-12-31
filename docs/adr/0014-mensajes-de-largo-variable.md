# 0014. Mensajes de largo variable con cabecera fija

- **Estado:** Propuesta (con el hito 3)
- **Fecha:** 2026-12-31
- **Decide:** Claude

## Contexto

El protocolo usa mensajes de tamaño fijo por tipo (ADR 0006): el lector sabe cuánto mide un mensaje con solo ver su primer byte. Un texto del portapapeles puede medir de 0 bytes a 256 KiB, así que no cabe en un tamaño fijo.

## Decisión

Se agrega un tipo de mensaje de largo variable: `PORTAPAPELES` (0x30) tiene una **cabecera fija** de 6 bytes (tipo, estado u8, largo u32) seguida de `largo` bytes de texto en UTF-8. El lector conoce el tamaño de la cabecera por el tipo, y el tamaño total por el campo `largo`. Un largo mayor a 262 144 bytes es un error de protocolo. Los demás mensajes siguen igual.

## Por qué

- El lector sigue sin necesitar separadores, y un desfase se detecta enseguida (tipo desconocido o largo imposible).
- Descartado partir el texto en trozos de tamaño fijo: más mensajes, más estado en los dos lados y nada que ganar con un solo usuario por conexión.
- Descartado mandar el texto por otro canal de ADB: abre un segundo socket solo para esto.

## Consecuencias

- `Tipo.tamano` (Kotlin) y su par en C# pasan a decir "cabecera de N bytes, largo variable" para este tipo; los vectores compartidos incluyen casos partidos y largos inválidos.
- Un texto de 256 KiB ocupa el socket unos milisegundos; el movimiento del mouse que llega detrás espera ese tiempo. Por eso el texto se manda solo al cruzar (ADR 0013) y con ese máximo.
- Amplía el ADR 0006; no lo reemplaza.
