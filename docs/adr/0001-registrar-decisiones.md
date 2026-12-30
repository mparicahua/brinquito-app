# 0001. Registrar las decisiones con ADR

- **Estado:** Aceptada
- **Fecha:** 2026-12-30
- **Decide:** Mharco (pidió hacerlo "bien y correctamente estructurado y que no nos dé sorpresas luego")

## Contexto

En Manito y Nido algunas decisiones quedaron solo en conversaciones. Meses después cuesta recordar por qué se eligió
algo, y es fácil deshacerlo sin querer.

## Decisión

Cada decisión que cambie la arquitectura, una dependencia o lo que el usuario ve se escribe como un ADR corto en
`docs/adr/`, con la plantilla. La especificación (`specs/`) dice qué se construye; los ADR dicen por qué así.

## Por qué

Es barato (un archivo de una página), vive junto al código y se revisa en el mismo pull request.

## Consecuencias

- Un PR que cambia una decisión trae su ADR nuevo.
- Los ADR 0002 y 0003 recogen decisiones que ya estaban en design.md §3 y §4.4.
