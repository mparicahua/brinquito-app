# 0015. Un equipo activo a la vez, elegido en el menú del icono

- **Estado:** Aceptada (Mharco, 2027-01-01)
- **Fecha:** 2027-01-01
- **Decide:** Mharco

## Contexto

Mharco tiene el POCO F5 Pro y la Galaxy Tab S10 FE y quiere poder enchufar los dos. Hasta el hito 3, Brinquito usa el primer equipo compatible que ve ADB y no deja elegir (RF-1.6). Con dos equipos hay dos caminos: uno activo a la vez, elegido en el menú, o uno por borde (el celular a la derecha y la tablet a la izquierda) con dos agentes conectados al mismo tiempo.

## Decisión

**Un equipo activo a la vez**, elegido en el submenú **Equipos** del icono, que recuerda el último elegido (specs/hito-equipos.md, RF-E1 y RF-E2). Mharco: "El 1 ahora, el 2 luego". El borde de salto se guarda por equipo (RF-E3) para preparar el otro camino.

## Por qué

- El `ConnectionSupervisor` ya maneja una sesión; solo hay que decirle cuál. La regla de elección es una función pura que se prueba con TDD.
- No toca el agente, el protocolo ni el detector de borde.
- Dos equipos en uso a la vez obliga a tener dos sesiones, un detector de borde por equipo y reglas para que dos equipos no compartan borde. Da para su propio hito, con su propia prueba.

## Consecuencias

- Para pasar al otro equipo hay que abrir el menú del icono (dos clics).
- El hito de dos equipos a la vez, después del hito 4, reemplazará o ampliará esta decisión con un ADR nuevo.
