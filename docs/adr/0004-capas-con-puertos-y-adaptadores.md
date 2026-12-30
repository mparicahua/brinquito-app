# 0004. Capas con puertos y adaptadores; núcleo sin dependencias

- **Estado:** Aceptada
- **Fecha:** 2026-12-30
- **Decide:** Claude, a pedido de Mharco ("bien estructurado, sin sorpresas")

## Contexto

La lógica difícil (bordes, estados, agrupar movimiento, latido, protocolo) se mezcla fácil con la API de Windows y
con ADB. Si se mezclan, solo se puede probar con la laptop y el celular conectados, y cada cambio da miedo.

## Decisión

Cuatro proyectos de C# con dependencias en una sola dirección ([arquitectura.md §2](../arquitectura.md)):

- `Brinquito.Core` (`net10.0`): modelo, **puertos** (interfaces) y toda la lógica. Sin paquetes NuGet, sin Windows,
  sin red.
- `Brinquito.Adb` (`net10.0`) y `Brinquito.Windows` (`net10.0-windows`): **adaptadores** que implementan los puertos.
  Solo dependen del núcleo.
- `Brinquito.App` (`net10.0-windows`): raíz de composición; crea y conecta todo.

El tiempo se inyecta con `System.TimeProvider` de .NET (no con un reloj propio).

## Por qué

- El núcleo se prueba con TDD en milisegundos, en Linux o Windows, sin celular (RNF-9).
- Cambiar WinForms, la biblioteca de ADB o el mecanismo del puntero toca un solo proyecto.
- Separar `Brinquito.Windows` de `Brinquito.App` deja la parte delicada (ganchos, Raw Input) aislada de la interfaz.
- Descartado: un solo proyecto de Windows con carpetas (las reglas no se pueden comprobar) y una arquitectura más
  ceremoniosa con mediadores o inyección de dependencias por contenedor (demasiado para una app de bandeja).

## Consecuencias

- Las reglas se comprueban con pruebas (`ReglasDeArquitecturaTests`): el CI falla si el núcleo usa Windows, red o ADB,
  o si un adaptador depende de otro.
- El job `nucleo-linux` del CI compila y prueba el núcleo y el adaptador ADB en Linux.
- Hay un poco más de código (interfaces y dobles para pruebas), a cambio de poder probar casi todo sin hardware.
