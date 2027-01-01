# Registro de decisiones (ADR)

Cada decisión de arquitectura importante tiene un archivo corto: el contexto, lo que se decidió, por qué y lo que
cuesta. Un ADR **no se borra**: si una decisión cambia, se escribe uno nuevo que la reemplaza y el viejo pasa a
"Reemplazada por…". Plantilla: [plantilla.md](plantilla.md).

| # | Decisión | Estado | Fecha |
|---|----------|--------|-------|
| [0001](0001-registrar-decisiones.md) | Registrar las decisiones con ADR | Aceptada | 2026-12-30 |
| [0002](0002-puntero-con-mouse-virtual-uhid.md) | El puntero en Android es un mouse virtual UHID | Aceptada (Mharco) | 2026-12-30 |
| [0003](0003-volver-con-ctrl-derecho.md) | En el hito 1 se vuelve a la PC con `Ctrl` derecho | Aceptada (Mharco) | 2026-12-30 |
| [0004](0004-capas-con-puertos-y-adaptadores.md) | Capas con puertos y adaptadores; núcleo sin dependencias | Aceptada | 2026-12-30 |
| [0005](0005-canal-socket-local-y-adb-forward.md) | Canal por socket local abstracto y `adb forward` | Aceptada | 2026-12-30 |
| [0006](0006-protocolo-binario-con-vectores-compartidos.md) | Protocolo binario de tamaño fijo, con vectores de prueba compartidos | Aceptada | 2026-12-30 |
| [0007](0007-captura-con-raw-input-y-gancho.md) | Captura con Raw Input y gancho de bajo nivel, sin cambios globales | Aceptada | 2026-12-30 |
| [0008](0008-probar-uhid-antes-de-windows.md) | Probar UHID en los equipos antes de construir la parte de Windows | Aceptada | 2026-12-30 |
| [0009](0009-agente-sin-android-jar.md) | El agente no compila contra `android.jar`; d8 sale del Android SDK | Aceptada | 2026-12-30 |
| [0010](0010-xunit-v3-y-microsoft-testing-platform.md) | Pruebas de C# con xUnit v3 sobre Microsoft.Testing.Platform y coverlet | Aceptada | 2026-12-30 |
| [0011](0011-teclado-virtual-uhid-por-posicion.md) | El teclado en Android es un teclado virtual UHID que recibe posiciones de tecla | Aceptada (Mharco) | 2026-12-31 |
| [0012](0012-cuando-existe-el-teclado.md) | Cuándo existe "Brinquito Teclado" en el dispositivo | Aceptada (Mharco) | 2026-12-31 |
| [0013](0013-portapapeles-al-cruzar.md) | El portapapeles se sincroniza al cruzar | Aceptada (Mharco) | 2027-01-01 |
| [0014](0014-mensajes-de-largo-variable.md) | Mensajes de largo variable con cabecera fija | Aceptada | 2026-12-31 |
| [0015](0015-un-equipo-activo-a-la-vez.md) | Un equipo activo a la vez, elegido en el menú del icono | Aceptada (Mharco) | 2027-01-01 |
| [0016](0016-compartir-localhost-con-adb-reverse.md) | Compartir `localhost` con `adb reverse` y un reconciliador | Aceptada (Mharco) | 2027-01-01 |
