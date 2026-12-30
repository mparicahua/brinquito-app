# 0007. Captura con Raw Input y gancho de bajo nivel, sin cambios globales

- **Estado:** Aceptada
- **Fecha:** 2026-12-30
- **Decide:** Claude (ya en design.md §4.1)

## Contexto

En Modo dispositivo hay que leer el movimiento del mouse aunque el puntero de la PC esté quieto, impedir que los
clics lleguen a las ventanas de la PC y ocultar el puntero. Y si Brinquito se cae, el usuario **no puede quedarse
sin mouse** (RF-7.3).

## Decisión

- **Raw Input** (`WM_INPUT` con `RIDEV_INPUTSINK`) para leer el movimiento crudo, sin la aceleración de Windows.
- **Gancho `WH_MOUSE_LL`** que, solo en Modo dispositivo, descarta los eventos; su función solo lee una bandera.
- Puntero oculto con una **ventana transparente de 1×1** sin cursor, siempre encima.
- **Prohibido** `SetSystemCursor` y `ClipCursor`.

## Por qué

- Raw Input sigue llegando con el puntero quieto y da movimiento sin aceleración.
- El gancho y la ventana pertenecen al proceso: si Brinquito muere, Windows los quita solos y el mouse vuelve.
- `SetSystemCursor` y `ClipCursor` dejan el cambio puesto si la app se cae.

## Consecuencias

- La parte de Windows no tiene pruebas automáticas (necesita un escritorio real); se mantiene delgada y se prueba
  con la lista de [pruebas-hito1.md](../pruebas-hito1.md), incluido matar Brinquito desde el Administrador de tareas.
- Windows quita un gancho que tarda demasiado: por eso el gancho nunca espera nada ([arquitectura.md §5](../arquitectura.md)).
