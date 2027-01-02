# Brinquito App

[![CI](https://github.com/mparicahua/brinquito-app/actions/workflows/ci.yml/badge.svg)](https://github.com/mparicahua/brinquito-app/actions/workflows/ci.yml)
[![Licencia MIT](https://img.shields.io/badge/licencia-MIT-blue.svg)](LICENSE)

App para Windows que lleva el teclado y el mouse de la PC al celular Android, sin espejar la pantalla.
Empujas el mouse contra el borde de la pantalla y el puntero "brinca" al celular.

> **En construcción.** Hito 1 (listo): el mouse cruza el borde de la pantalla, mueve el puntero del celular con
> clics y rueda, y vuelve a la PC con `Ctrl` derecho. Hito 2 (en prueba): mientras el mouse está en el celular, lo
> que escribes en el teclado de la PC sale en el celular. Hito 3 (en prueba): lo que copias en la PC se pega en el
> celular al saltar, y lo que copias en el celular se pega en la PC al volver. Hito 4 (en prueba): arrastras archivos
> al borde y caen en Descargas/Brinquito del celular. Por ahora solo por USB; la conexión por Wi-Fi viene después.

## Probarlo

1. Activa la **depuración USB** en el celular (Android 10 o superior) y conéctalo por cable.
2. Pon `adb` de [Android SDK Platform-Tools](https://developer.android.com/tools/releases/platform-tools) en
   `C:\platform-tools` (o en el `PATH`).
3. Descarga **Brinquito** de los artefactos del CI, descomprímelo y abre `Brinquito.exe`.
4. Cuando el icono se ponga turquesa, empuja el mouse contra el borde derecho. `Ctrl` derecho lo trae de vuelta.
5. Para escribir en el celular: la primera vez, en el celular elige para **Brinquito Teclado** la misma
   distribución que usa Windows (Ajustes → Teclado físico). El menú del icono te dice cuál es.
6. El portapapeles pasa solo al cruzar: copia en la PC y salta para pegar en el celular; copia en el celular y
   vuelve con `Ctrl` derecho para pegar en la PC. Solo texto. Al volver, Android puede avisar "Shell pegó desde tu
   portapapeles": es Brinquito leyendo lo que copiaste. **Compartir portapapeles** en el menú lo apaga.
7. Con varios equipos enchufados (el celular y la tablet), elige en cuál trabajas en **Equipos**, en el menú del
   icono; Brinquito recuerda el último. En **Compartir localhost** anota puertos de la PC (por ejemplo, 5500 de Live
   Server) y ábrelos en el Chrome de tus equipos como `http://localhost:5500`.
8. Para pasar archivos: arrástralos desde el Explorador hasta el borde de salto y quédate quieto un momento; aparece
   una tarjeta "Soltar aquí". Al soltar, caen en **Descargas/Brinquito** del celular y salen en la Galería. También
   puedes usar **Mandar archivos…** en el menú del icono.

Paso a paso y lista de pruebas: [docs/probar-hito1.md](docs/probar-hito1.md) (mouse) y
[docs/probar-hito2.md](docs/probar-hito2.md) (teclado), [docs/probar-hito3.md](docs/probar-hito3.md) (portapapeles) y
[docs/probar-hito-equipos.md](docs/probar-hito-equipos.md) (equipos y localhost) y
[docs/probar-hito4.md](docs/probar-hito4.md) (archivos).

## Cómo está hecho

```mermaid
flowchart LR
    W["Windows<br/>Raw Input + gancho"] --> C["Brinquito.Core<br/>C# puro, TDD"]
    C --> A["Brinquito.Adb"]
    A == "ADB" ==> G["Agente en Android<br/>mouse y teclado UHID"]
    G --> P["Puntero y teclado<br/>nativos de Android"]
```

- **PC:** C# / .NET 10, WinForms en el área de notificación. El núcleo no depende de Windows ni de ADB.
- **Celular:** un agente pequeño en Kotlin que la PC copia y ejecuta con los permisos de ADB. Crea un mouse virtual
  por UHID, así Android dibuja su propio puntero, y un teclado virtual mientras el mouse está en el celular. No hay
  que instalar ninguna app ni tener root.

## Documentación

| Documento | Para qué |
|-----------|----------|
| [specs/requirements.md](specs/requirements.md) | Qué tiene que hacer (hito 1 mouse, hito 2 teclado) |
| [specs/design.md](specs/design.md) | Cómo funciona cada pieza y por qué UHID |
| [specs/tasks.md](specs/tasks.md) | Plan por fases, con TDD |
| [specs/hito-equipos.md](specs/hito-equipos.md) | Hito E: elegir el equipo y compartir localhost, antes de los archivos |
| [specs/hito4-archivos.md](specs/hito4-archivos.md) | Hito 4: pasar archivos de la PC al celular |
| [docs/arquitectura.md](docs/arquitectura.md) | Capas, puertos y reglas |
| [docs/adr/](docs/adr/) | Registro de decisiones |
| [docs/estrategia-de-pruebas.md](docs/estrategia-de-pruebas.md) | Cómo se prueba cada parte |
| [docs/prototipo-uhid.md](docs/prototipo-uhid.md) | Prueba rápida del puntero en un celular |
| [docs/probar-hito1.md](docs/probar-hito1.md) | Probar el hito 1 en la laptop y el celular |
| [docs/probar-hito2.md](docs/probar-hito2.md) | Probar el teclado (hito 2) |
| [docs/probar-hito3.md](docs/probar-hito3.md) | Probar el portapapeles (hito 3) |
| [docs/probar-hito-equipos.md](docs/probar-hito-equipos.md) | Probar los equipos y compartir localhost (hito E) |
| [docs/probar-hito4.md](docs/probar-hito4.md) | Probar los archivos (hito 4) |
| [protocolo/vectores.json](protocolo/vectores.json) | Mensajes del protocolo en bytes, compartidos por las pruebas de C# y Kotlin |

## Compilar y probar

Requisitos: .NET SDK 10 y JDK 17.

```bash
cd windows && dotnet test --solution Brinquito.sln
cd agente && ./gradlew test koverVerify ktlintCheck   # en Windows: gradlew.bat
```

El CI de GitHub Actions corre todo en cada pull request y deja `Brinquito.zip` y `brinquito-agente.jar` como artefactos.

## Licencia

[MIT](LICENSE) © 2026 Mharco Paricahua Akutak
