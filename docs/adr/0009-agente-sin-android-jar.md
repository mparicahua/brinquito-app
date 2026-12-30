# 0009. El agente no compila contra `android.jar`; d8 sale del Android SDK

- **Estado:** Aceptada (cambia la tarea T0.3 de tasks.md, que decía compilar contra `android.jar`)
- **Fecha:** 2026-12-30
- **Decide:** Claude

## Contexto

El agente corre con `app_process` y necesita muy poco de Android: abrir `/dev/uhid` y, en la tarea T2.4, un
`LocalServerSocket`. Compilar contra `android.jar` obliga a tener el Android SDK solo para compilar y probar.

## Decisión

- El agente es Kotlin/JVM puro: compila y se prueba con JUnit sin el Android SDK.
- Lo poco de Android se usa por **reflexión** y en clases pequeñas que solo corren en el dispositivo
  (`UhidDevice` abre `/dev/uhid` con `android.system.Os.open`, y si no puede, con `RandomAccessFile`).
- La conversión a DEX (`agenteJar`) usa `d8` de las *build-tools* del Android SDK (`ANDROID_HOME` o `sdk.dir`). El
  runner de GitHub ya lo trae, así que el jar sale del CI como artefacto `brinquito-agente`.

## Por qué

- Las pruebas del agente corren en cualquier computadora con Java 17.
- Descartado: `d8` desde el repositorio Maven de Google (no está disponible en todos los entornos) y un módulo
  Android completo (Android Gradle Plugin) para un programa de consola.

## Consecuencias

- Las clases que solo corren en el dispositivo (`UhidDevice`, `PruebaUhid`, `Main`) quedan fuera de la cobertura de
  Kover, y se prueban en los equipos.
- Para generar el jar en una computadora propia hace falta el Android SDK (Android Studio lo instala), pero para
  probarlo basta con descargar el artefacto del CI.
- Si más adelante se usa mucho de Android, se puede volver a compilar contra `android.jar` con un ADR nuevo.
