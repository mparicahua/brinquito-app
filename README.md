# Brinquito App

[![CI](https://github.com/mparicahua/brinquito-app/actions/workflows/ci.yml/badge.svg)](https://github.com/mparicahua/brinquito-app/actions/workflows/ci.yml)
[![Licencia MIT](https://img.shields.io/badge/licencia-MIT-blue.svg)](LICENSE)

App para Windows que lleva el teclado y el mouse de la PC al celular Android, sin espejar la pantalla.
Empujas el mouse contra el borde de la pantalla y el puntero "brinca" al celular.

> **En construcción.** Primer hito, ya programado y en prueba: el mouse cruza el borde de la pantalla, mueve el
> puntero del celular con clics y rueda, y vuelve a la PC con `Ctrl` derecho. Por ahora solo por USB; el teclado,
> el portapapeles y la conexión por Wi-Fi vienen después.

## Probarlo

1. Activa la **depuración USB** en el celular (Android 10 o superior) y conéctalo por cable.
2. Pon `adb` de [Android SDK Platform-Tools](https://developer.android.com/tools/releases/platform-tools) en
   `C:\platform-tools` (o en el `PATH`).
3. Descarga **Brinquito** de los artefactos del CI, descomprímelo y abre `Brinquito.exe`.
4. Cuando el icono se ponga turquesa, empuja el mouse contra el borde derecho. `Ctrl` derecho lo trae de vuelta.

Paso a paso y lista de pruebas: [docs/probar-hito1.md](docs/probar-hito1.md).

## Cómo está hecho

```mermaid
flowchart LR
    W["Windows<br/>Raw Input + gancho"] --> C["Brinquito.Core<br/>C# puro, TDD"]
    C --> A["Brinquito.Adb"]
    A == "ADB" ==> G["Agente en Android<br/>mouse virtual UHID"]
    G --> P["Puntero nativo<br/>de Android"]
```

- **PC:** C# / .NET 10, WinForms en el área de notificación. El núcleo no depende de Windows ni de ADB.
- **Celular:** un agente pequeño en Kotlin que la PC copia y ejecuta con los permisos de ADB. Crea un mouse virtual
  por UHID, así Android dibuja su propio puntero. No hay que instalar ninguna app ni tener root.

## Documentación

| Documento | Para qué |
|-----------|----------|
| [specs/requirements.md](specs/requirements.md) | Qué tiene que hacer (requisitos del hito 1) |
| [specs/design.md](specs/design.md) | Cómo funciona cada pieza y por qué UHID |
| [specs/tasks.md](specs/tasks.md) | Plan por fases, con TDD |
| [docs/arquitectura.md](docs/arquitectura.md) | Capas, puertos y reglas |
| [docs/adr/](docs/adr/) | Registro de decisiones |
| [docs/estrategia-de-pruebas.md](docs/estrategia-de-pruebas.md) | Cómo se prueba cada parte |
| [docs/prototipo-uhid.md](docs/prototipo-uhid.md) | Prueba rápida del puntero en un celular |
| [docs/probar-hito1.md](docs/probar-hito1.md) | Probar el hito 1 en la laptop y el celular |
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
