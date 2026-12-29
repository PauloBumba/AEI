using AEI.Application.Common;
using AEI.Application.Territorial.Ports;
using AEI.BuildingBlocks.Application;
using AEI.Domain.Territorial;
using MediatR;

namespace AEI.Application.Territorial.Commands;

/// <summary>
/// Regista unidade geográfica no catálogo territorial. Level ∈
/// province|municipality|commune|city|locality; código único (CI);
/// parent tem de existir e estar num nível estritamente acima.
/// Autorizado: Admin|Operator.
/// </summary>
public sealed record RegisterGeographicUnitCommand(
    string Code, string Name, string Level, int? ParentId = null)
    : BaseCommand<GeographicUnit>, IAuthorizedRequest, IAuditableRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin, AeiRoles.Operator];
    public string AuditResource => "GeographicUnit";
    public override IReadOnlyCollection<string> CacheKeysToInvalidate => ["territory"];
}

/// <summary>
/// Abre uma nova vigência territorial para a unidade. Vigências da
/// mesma unidade nunca se sobrepõem (intervalos [from, to)) — 409.
/// Para suceder uma vigência aberta, fechar primeiro com
/// CloseTerritoryVersionCommand. Autorizado: Admin|Operator.
/// </summary>
public sealed record RegisterTerritoryVersionCommand(
    int UnitId, DateTime ValidFrom, DateTime? ValidTo = null,
    string? GeometryReference = null, string? SourceReference = null)
    : BaseCommand<TerritoryVersion>, IAuthorizedRequest, IAuditableRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin, AeiRoles.Operator];
    public string AuditResource => "TerritoryVersion";
    public override IReadOnlyCollection<string> CacheKeysToInvalidate => ["territory"];
}

/// <summary>
/// Fecha a vigência aberta (ValidTo nula) de uma unidade — passo
/// obrigatório antes de abrir a sucessora. Autorizado: Admin|Operator.
/// </summary>
public sealed record CloseTerritoryVersionCommand(int UnitId, DateTime ValidTo)
    : BaseCommand<bool>, IAuthorizedRequest, IAuditableRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin, AeiRoles.Operator];
    public string AuditResource => "TerritoryVersion";
    public override IReadOnlyCollection<string> CacheKeysToInvalidate => ["territory"];
}

/// <summary>
/// Regista correspondência entre códigos territoriais de épocas
/// diferentes. MappingType ∈ admin_change|merge|split|rename;
/// fromCode ≠ toCode. Autorizado: Admin|Operator.
/// </summary>
public sealed record RegisterTerritorialMappingCommand(
    string FromCode, string ToCode, string MappingType,
    DateTime EffectiveFrom, string? SourceReference = null)
    : BaseCommand<TerritorialMapping>, IAuthorizedRequest, IAuditableRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin, AeiRoles.Operator];
    public string AuditResource => "TerritorialMapping";
    public override IReadOnlyCollection<string> CacheKeysToInvalidate => ["territory"];
}

public sealed class RegisterGeographicUnitCommandHandler(
    IGeographicUnitRepository units)
    : IRequestHandler<RegisterGeographicUnitCommand, GeographicUnit>
{
    internal static readonly string[] LevelOrder =
        ["province", "municipality", "commune", "city", "locality"];

    public async Task<GeographicUnit> Handle(
        RegisterGeographicUnitCommand request, CancellationToken cancellationToken)
    {
        var code = request.Code?.Trim() ?? "";
        var name = request.Name?.Trim() ?? "";
        var level = request.Level?.Trim().ToLowerInvariant() ?? "";
        if (code.Length == 0 || name.Length == 0)
            throw new ArgumentException("Code e Name são obrigatórios.");
        var levelIndex = Array.IndexOf(LevelOrder, level);
        if (levelIndex < 0)
            throw new ArgumentException(
                $"Level inválido '{request.Level}'. Valores: {string.Join('|', LevelOrder)}.");
        if (await units.ExistsByCodeAsync(code, cancellationToken))
            throw new InvalidOperationException(
                $"Já existe uma unidade com o código '{code}'.");

        int? parentId = null;
        if (request.ParentId is { } pid)
        {
            var parent = await units.GetUnitAsync(pid, cancellationToken)
                ?? throw new KeyNotFoundException(
                    $"Unidade pai {pid} não encontrada.");
            var parentIndex = Array.IndexOf(LevelOrder, parent.Level);
            if (parentIndex < 0 || parentIndex >= levelIndex)
                throw new ArgumentException(
                    $"O pai tem de estar num nível acima de '{level}'.");
            parentId = pid;
        }
        // ParentId é opcional em qualquer nível — unidade pode existir
        // ainda não enquadrada (honesto, não bloqueia o registo).

        var unit = new GeographicUnit(code, name, level, parentId);
        units.Add(unit);
        return unit;
    }
}

public sealed class RegisterTerritoryVersionCommandHandler(
    ITerritoryVersionRepository versions,
    IGeographicUnitRepository units)
    : IRequestHandler<RegisterTerritoryVersionCommand, TerritoryVersion>
{
    public async Task<TerritoryVersion> Handle(
        RegisterTerritoryVersionCommand request, CancellationToken cancellationToken)
    {
        if (request.ValidTo is { } to && to <= request.ValidFrom)
            throw new ArgumentException("ValidTo tem de ser posterior a ValidFrom.");

        var unit = await units.GetUnitAsync(request.UnitId, cancellationToken)
            ?? throw new KeyNotFoundException(
                $"Unidade {request.UnitId} não encontrada.");

        var existing = await versions.GetVersionsAsync(
            request.UnitId, null, cancellationToken);
        var overlaps = existing.Any(v =>
            request.ValidFrom < (v.ValidTo ?? DateTime.MaxValue)
            && v.ValidFrom < (request.ValidTo ?? DateTime.MaxValue));
        if (overlaps)
            throw new InvalidOperationException(
                $"A nova vigência sobrepõe-se a uma vigência existente da unidade '{unit.Code}'. " +
                "Feche a vigência aberta antes de abrir a sucessora.");

        var version = new TerritoryVersion(unit.Id, request.ValidFrom,
            request.ValidTo, request.GeometryReference?.Trim(),
            request.SourceReference?.Trim());
        versions.Add(version);
        return version;
    }
}

public sealed class CloseTerritoryVersionCommandHandler(
    ITerritoryVersionRepository versions,
    IGeographicUnitRepository units)
    : IRequestHandler<CloseTerritoryVersionCommand, bool>
{
    public async Task<bool> Handle(
        CloseTerritoryVersionCommand request, CancellationToken cancellationToken)
    {
        var unit = await units.GetUnitAsync(request.UnitId, cancellationToken)
            ?? throw new KeyNotFoundException(
                $"Unidade {request.UnitId} não encontrada.");

        var open = await versions.FindOpenVersionAsync(unit.Id, cancellationToken)
            ?? throw new InvalidOperationException(
                $"A unidade '{unit.Code}' não tem vigência aberta para fechar.");

        open.Close(request.ValidTo);
        return true;
    }
}

public sealed class RegisterTerritorialMappingCommandHandler(
    ITerritorialMappingRepository mappings)
    : IRequestHandler<RegisterTerritorialMappingCommand, TerritorialMapping>
{
    internal static readonly HashSet<string> AllowedTypes =
        new(StringComparer.OrdinalIgnoreCase)
        { "admin_change", "merge", "split", "rename" };

    public async Task<TerritorialMapping> Handle(
        RegisterTerritorialMappingCommand request, CancellationToken cancellationToken)
    {
        var fromCode = request.FromCode?.Trim() ?? "";
        var toCode = request.ToCode?.Trim() ?? "";
        var type = request.MappingType?.Trim().ToLowerInvariant() ?? "";
        if (fromCode.Length == 0 || toCode.Length == 0)
            throw new ArgumentException("FromCode e ToCode são obrigatórios.");
        if (fromCode.Equals(toCode, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("FromCode e ToCode não podem ser iguais.");
        if (!AllowedTypes.Contains(type))
            throw new ArgumentException(
                $"MappingType inválido '{request.MappingType}'. Valores: {string.Join('|', AllowedTypes.Order())}.");

        var mapping = new TerritorialMapping(fromCode, toCode, type,
            request.EffectiveFrom, request.SourceReference?.Trim());
        mappings.Add(mapping);
        return mapping;
    }
}
