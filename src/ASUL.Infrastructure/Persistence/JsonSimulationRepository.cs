using System.Text.Json;
using System.Text.Json.Serialization;
using ASUL.Core.Simulation;

namespace ASUL.Infrastructure.Persistence;

public sealed class JsonSimulationRepository
{
    private readonly JsonSerializerOptions _options = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task SaveAsync(SimulationEngine simulation, string path, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(simulation);
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("La ruta es obligatoria.", nameof(path));

        string fullPath = Path.GetFullPath(path);
        string? directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        await using FileStream stream = new(fullPath, FileMode.Create, FileAccess.Write, FileShare.None);
        await SaveAsync(simulation, stream, cancellationToken);
    }

    public async Task SaveAsync(
        SimulationEngine simulation, Stream destination, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(simulation);
        ArgumentNullException.ThrowIfNull(destination);
        if (!destination.CanWrite)
            throw new ArgumentException("El flujo de destino no permite escritura.", nameof(destination));
        await JsonSerializer.SerializeAsync(
            destination, simulation.CreateSnapshot(), _options, cancellationToken);
    }

    public async Task<SimulationEngine> LoadAsync(string path, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("La ruta es obligatoria.", nameof(path));
        string fullPath = Path.GetFullPath(path);
        if (!File.Exists(fullPath))
            throw new FileNotFoundException("No se encontró el archivo de simulación.", fullPath);

        await using FileStream stream = new(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        return await LoadAsync(stream, cancellationToken);
    }

    public async Task<SimulationEngine> LoadAsync(
        Stream source, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (!source.CanRead)
            throw new ArgumentException("El flujo de origen no permite lectura.", nameof(source));
        SimulationSnapshot snapshot = await JsonSerializer.DeserializeAsync<SimulationSnapshot>(
            source, _options, cancellationToken)
            ?? throw new InvalidDataException("El archivo no contiene una simulación válida.");
        return SimulationEngine.FromSnapshot(snapshot);
    }
}
