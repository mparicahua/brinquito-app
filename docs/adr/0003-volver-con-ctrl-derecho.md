# 0003. En el hito 1 se vuelve a la PC con `Ctrl` derecho

- **Estado:** Aceptada
- **Fecha:** 2026-12-30
- **Decide:** Mharco

## Contexto

Con un mouse relativo la PC manda "muévete +5, +3", pero no sabe dónde quedó el puntero en el dispositivo, porque
Android aplica su propia velocidad y aceleración. Sin esa posición no se puede detectar que el puntero tocó el borde
del celular para volver ([design.md §4.4](../../specs/design.md)).

## Decisión

En el primer hito se vuelve a la PC presionando la **tecla de regreso**, por defecto `Ctrl` derecho. Volver
empujando el borde del dispositivo se investiga después del hito.

## Por qué

- Es simple y siempre funciona, aunque el agente falle.
- `Ctrl` derecho casi no se usa solo y está en todos los teclados de laptop.
- Estimar la posición en la PC falla cuando Android acelera el puntero; leerla en el dispositivo necesita
  investigación (¿hay una forma de ≤ 20 ms en los dos equipos?).

## Consecuencias

- `ReturnHotkey` usa un gancho de teclado de bajo nivel (`WH_KEYBOARD_LL`, `VK_RCONTROL`).
- La tecla será configurable en la ventana de ajustes (RF-8.2).
- Queda una tarea después del hito para la vuelta por el borde.
