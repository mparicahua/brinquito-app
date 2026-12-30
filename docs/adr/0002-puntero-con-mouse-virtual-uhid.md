# 0002. El puntero en Android es un mouse virtual UHID

- **Estado:** Aceptada
- **Fecha:** 2026-12-30
- **Decide:** Mharco

## Contexto

Brinquito tiene que mover un puntero visible en el celular, con fluidez, sin espejar la pantalla y sin root.
La investigación completa, con fuentes, está en [design.md §3](../../specs/design.md).

## Decisión

Un **agente** que la PC copia al dispositivo y ejecuta con `app_process` (usuario `shell`) abre `/dev/uhid` y
registra un **mouse HID virtual**. Android lo trata como un mouse USB y dibuja su puntero nativo.

## Por qué

| Opción | Por qué no |
|--------|------------|
| `adb shell input` | 100 ms o más por evento y sin puntero |
| `sendevent` | No hay un mouse que imitar; sin puntero |
| `InputManager.injectInputEvent` | Rápido, pero Android no dibuja puntero para eventos inyectados |
| App con accesibilidad + overlay | Hay que instalar un APK y activar accesibilidad; sin hover ni rueda real. **Plan B** |
| AOA por USB | En Windows choca con ADB en el mismo cable |

UHID da hover, clic derecho, rueda y la velocidad de puntero de Android sin código extra, y el mismo agente servirá
para el teclado (hito 2).

## Consecuencias

- Mínimo **Android 10** (en Android 6 `/dev/uhid` está cerrado para `shell`; 7 a 9 sin confirmar).
- El agente vive mientras viva ADB: la PC lo relanza al reconectar (RF-7.5).
- Riesgo principal: que HyperOS lo bloquee. Por eso se prueba primero ([ADR 0008](0008-probar-uhid-antes-de-windows.md)).
- Brinquito no toma código ni diseño de scrcpy: UHID es una función del kernel y se programa desde su documentación.
