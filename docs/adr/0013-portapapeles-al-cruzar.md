# 0013. El portapapeles se sincroniza al cruzar

- **Estado:** Aceptada (Mharco, 2027-01-01)
- **Fecha:** 2026-12-31
- **Decide:** Mharco

## Contexto

El portapapeles se puede pasar de un lado al otro en dos momentos: cuando el mouse cruza (al saltar al celular y al volver a la PC) o cada vez que se copia algo. En el celular, el agente lee el portapapeles como `Shell`, y Android 12+ muestra "Shell pegó desde tu portapapeles" cada vez que lo lee.

## Decisión

**Opción A (elegida por Mharco el 2027-01-01):** al saltar al celular se manda lo último copiado en la PC, si cambió; al volver con la tecla de regreso se trae lo último copiado en el celular, si cambió. La opción B (siempre, al copiar) queda como alternativa (design.md §12.7).

## Por qué

- Solo se pega en el lado donde está el mouse, así que el momento del cruce basta para los casos de uso CU-6 y CU-7.
- El agente no tiene que escuchar el portapapeles del celular todo el tiempo: no hace falta una clase de Android hecha a mano para compilar (ADR 0009 queda igual) ni escribir en el socket desde dos hilos.
- El aviso de Android sale solo cuando de verdad cambió algo en el celular y se vuelve a la PC.
- Una contraseña copiada en la PC no viaja al celular si no se salta.

## Consecuencias

- Lo que se copie con el dedo en el celular mientras el mouse está en la PC llega a la PC recién en el siguiente ir y volver.
- Si se cambia a la opción B, se escribe un ADR nuevo que reemplaza este, con el cambio al ADR 0009.
