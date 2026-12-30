# 0010. Pruebas de C# con xUnit v3 sobre Microsoft.Testing.Platform y coverlet

- **Estado:** Aceptada
- **Fecha:** 2026-12-30
- **Decide:** Claude

## Contexto

design.md §1 eligió xUnit y coverlet. Con el SDK de .NET 10, xUnit v3 ya no corre con el ejecutor clásico (VSTest)
de `dotnet test`: usa Microsoft.Testing.Platform (MTP).

## Decisión

- `xunit.v3` con MTP, activado en `windows/global.json` (`"test": { "runner": "Microsoft.Testing.Platform" }`).
- Cobertura con `coverlet.MTP`: `dotnet test --coverlet --coverlet-include "[Brinquito.Core]*" --coverlet-threshold 80`.
- Dobles de prueba hechos a mano; sin biblioteca de *mocks*. Para el tiempo, `FakeTimeProvider` cuando haga falta.

## Por qué

- Es lo actual y lo que .NET 10 espera; evita depender de un ejecutor que se está retirando.
- coverlet sigue siendo el estándar abierto y puede exigir el mínimo de cobertura.
- Dobles a mano: los puertos son pocos y pequeños; un doble escrito a mano se lee mejor que una configuración de *mock*.

## Consecuencias

- `dotnet test` se corre con `--project` o `--solution` (sintaxis nueva de MTP).
- Visual Studio 2026 y Rider entienden MTP; en versiones viejas del IDE las pruebas se corren por consola.
