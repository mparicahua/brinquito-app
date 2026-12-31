# 0011. El teclado en Android es un teclado virtual UHID que recibe posiciones de tecla

- **Estado:** Propuesta
- **Fecha:** 2026-12-31
- **Decide:** Mharco (al aprobar las specs del hito 2)

## Contexto

El hito 2 lleva el teclado de la PC al celular mientras el mouse está allí. Hay que elegir cómo llegan las teclas a Android y qué manda la PC: la letra que se escribió o la tecla que se presionó. El teclado de Mharco es de una laptop en español, con `ñ`, tildes y `AltGr`.

## Decisión

El agente crea un segundo dispositivo UHID, "Brinquito Teclado", con el descriptor estándar de un teclado de arranque. La PC manda el estado completo de las teclas presionadas como códigos de posición HID (mensaje `TECLAS`), y la distribución la elige el usuario una vez en Android, igual a la de Windows.

## Por qué

- Es el mismo mecanismo que ya funciona con el mouse en el POCO ([ADR 0002](0002-puntero-con-mouse-virtual-uhid.md)); no se instala nada.
- Android lo trata como un teclado USB: repetición, `Bloq Mayús`, teclas muertas, atajos y la distribución los hace él.
- Descartado: traducir a caracteres en la PC e inyectar texto. UHID no puede mandar texto, la inyección de eventos (opción C de design.md §3) pide el ajuste extra de Xiaomi, y los atajos necesitan teclas, no letras.
- Descartado: un solo dispositivo compuesto mouse + teclado. Obligaría a cambiar el mouse del hito 1 y no dejaría crear el teclado por separado (ADR 0012).

## Consecuencias

- El usuario elige la distribución en el celular la primera vez; Brinquito muestra cuál usa Windows para que sea la misma.
- El agente usa números de fabricante y producto fijos para que Android recuerde la distribución.
- Si la prueba T7.1 muestra que HyperOS no deja elegir o recordar la distribución, se vuelve a decidir con Mharco.
