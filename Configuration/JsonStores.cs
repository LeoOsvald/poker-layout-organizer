using System.Text.Json;
using System.Text.Json.Serialization;
using PokerLayoutPro.Core;
using PokerLayoutPro.Models;

namespace PokerLayoutPro.Configuration;

public sealed class JsonSettingsStore : ISettingsStore
{
    private readonly AppPaths _paths;
    private readonly IFileLogger _logger;
    private readonly JsonSerializerOptions _options = CreateOptions();

    public JsonSettingsStore(AppPaths paths, IFileLogger logger)
    {
        _paths = paths;
        _logger = logger;
        _paths.EnsureCreated();
    }

    public async Task<AppState> LoadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            if (!File.Exists(_paths.StateFile))
            {
                return DefaultDataFactory.CreateState();
            }

            await using var stream = File.OpenRead(_paths.StateFile);
            return await JsonSerializer.DeserializeAsync<AppState>(stream, _options, cancellationToken)
                ?? DefaultDataFactory.CreateState();
        }
        catch (Exception exception)
        {
            _logger.Error("Falha ao carregar state.json; defaults serão utilizados.", exception);
            return DefaultDataFactory.CreateState();
        }
    }

    public async Task SaveAsync(AppState state, CancellationToken cancellationToken = default)
    {
        try
        {
            _paths.EnsureCreated();
            var tempFile = _paths.StateFile + ".tmp";
            await using (var stream = File.Create(tempFile))
            {
                await JsonSerializer.SerializeAsync(stream, state, _options, cancellationToken);
            }
            File.Move(tempFile, _paths.StateFile, true);
        }
        catch (Exception exception)
        {
            _logger.Error("Falha ao salvar state.json.", exception);
        }
    }

    internal static JsonSerializerOptions CreateOptions() => new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };
}

public sealed class JsonLayoutRepository : ILayoutRepository
{
    private readonly AppPaths _paths;
    private readonly IFileLogger _logger;
    private readonly JsonSerializerOptions _options = JsonSettingsStore.CreateOptions();

    public JsonLayoutRepository(AppPaths paths, IFileLogger logger)
    {
        _paths = paths;
        _logger = logger;
        _paths.EnsureCreated();
    }

    public async Task<IReadOnlyList<LayoutDefinition>> LoadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            if (!File.Exists(_paths.LayoutsFile))
            {
                return [];
            }

            await using var stream = File.OpenRead(_paths.LayoutsFile);
            return await JsonSerializer.DeserializeAsync<List<LayoutDefinition>>(stream, _options, cancellationToken) ?? [];
        }
        catch (Exception exception)
        {
            _logger.Error("Falha ao carregar layouts.json.", exception);
            return [];
        }
    }

    public async Task SaveAsync(IEnumerable<LayoutDefinition> layouts, CancellationToken cancellationToken = default)
    {
        try
        {
            _paths.EnsureCreated();
            var tempFile = _paths.LayoutsFile + ".tmp";
            await using (var stream = File.Create(tempFile))
            {
                await JsonSerializer.SerializeAsync(stream, layouts.ToList(), _options, cancellationToken);
            }
            File.Move(tempFile, _paths.LayoutsFile, true);
        }
        catch (Exception exception)
        {
            _logger.Error("Falha ao salvar layouts.json.", exception);
        }
    }
}

