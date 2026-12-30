# 0006. Protocolo binario de tamaño fijo, con vectores de prueba compartidos

- **Estado:** Aceptada
- **Fecha:** 2026-12-30
- **Decide:** Claude (formato ya en design.md §6)

## Contexto

La PC está en C# y el agente en Kotlin. Si los dos lados entienden distinto un byte, el puntero salta a lo loco y
el error solo se ve con el celular conectado.

## Decisión

- Mensajes binarios *little-endian* con un byte de tipo y tamaño fijo por tipo (design.md §6).
- Un archivo `protocolo/vectores.json` con cada mensaje, sus valores y sus bytes exactos. Las pruebas de **los dos
  lados** leen ese archivo (pruebas de contrato, tareas T1.1 a T1.3).
- Botones como estado completo, no como "presionar/soltar"; tipo desconocido = error y se cierra.

## Por qué

- Tamaño fijo: no hacen falta separadores ni longitudes, y es lo más rápido de leer.
- Un solo archivo de vectores es la "fuente de verdad": si un lado cambia sin el otro, el CI falla.
- Descartado: JSON o Protocol Buffers (más bytes, más dependencias, más latencia para 5 bytes de carga).

## Consecuencias

- Cambiar un mensaje = cambiar `VERSION_PROTOCOLO`, los vectores y los dos lados en el mismo PR.
- El saludo `HOLA` lleva la versión: un agente viejo responde `ERROR` y la PC copia el jar nuevo.
