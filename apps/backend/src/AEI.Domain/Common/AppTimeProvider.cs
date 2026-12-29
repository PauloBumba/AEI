namespace AEI.Domain.Common;

/// <summary>
/// Relógio da aplicação — ponto único para "agora" (testes e workers
/// podem substituir). Fuso de Angola (Africa/Luanda, UTC+1 sem DST).
/// </summary>
public static class AppTimeProvider
{
    public static TimeProvider Current { get; set; } = TimeProvider.System;
}
