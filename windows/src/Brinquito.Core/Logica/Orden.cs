using Brinquito.Core.Protocolo;

namespace Brinquito.Core.Logica;

/// <summary>Lo que <see cref="ModeStateMachine"/> pide hacer, en orden.</summary>
public abstract record Orden;

/// <summary>Devolver el mouse a Windows (siempre la primera al salir del Modo dispositivo).</summary>
public sealed record LiberarMouse : Orden;

/// <summary>Bloquear el mouse para Windows y ocultar el puntero (RF-3.4, RF-3.5).</summary>
public sealed record CapturarMouse : Orden;

/// <summary>Poner el puntero de la PC en un punto (RF-6.2).</summary>
public sealed record MoverPuntero(int X, int Y) : Orden;

/// <summary>Mandar un mensaje al agente.</summary>
public sealed record EnviarMensaje(Mensaje Mensaje) : Orden;

/// <summary>Bloquear el teclado para Windows: las teclas van al dispositivo (RF-9.2).</summary>
public sealed record CapturarTeclado : Orden;

/// <summary>Devolver el teclado a Windows (RF-12).</summary>
public sealed record LiberarTeclado : Orden;
