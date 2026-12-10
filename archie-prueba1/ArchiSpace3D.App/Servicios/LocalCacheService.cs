using System.Text.Json;
using ArchiSpace3D.Models;

namespace ArchiSpace3D.Services;

public sealed class OfflineStudioCacheSnapshot
{
    public DateTime LastSyncUtc { get; set; }
    public List<ProyectoDto> Proyectos { get; set; } = new();
    public Dictionary<int, string> PlanosJson { get; set; } = new();
    public Dictionary<int, string> MedicionesJsonPorProyecto { get; set; } = new();
}

/// <summary>
/// Almacén local persistente en JSON para mostrar proyectos y planos CAD cuando no hay red o la API está despertando.
/// </summary>
public static class LocalCacheService
{
    private static readonly SemaphoreSlim _ioLock = new(1, 1);
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = false,
        PropertyNameCaseInsensitive = true
    };

    private static string? _overrideBaseDir;

    internal static void ConfigureStorageDirectoryForTests(string? directory)
    {
        _overrideBaseDir = directory;
    }

    private static string ResolveFilePath(int userId)
    {
        string baseDir;
        if (!string.IsNullOrWhiteSpace(_overrideBaseDir))
        {
            baseDir = _overrideBaseDir;
        }
        else
        {
#if ANDROID || IOS || MACCATALYST || WINDOWS
            baseDir = FileSystem.AppDataDirectory;
#else
            baseDir = Path.GetTempPath();
#endif
        }

        Directory.CreateDirectory(baseDir);
        int safeId = userId > 0 ? userId : 0;
        return Path.Combine(baseDir, $"archie_offline_{safeId}.json");
    }

    private static async Task<OfflineStudioCacheSnapshot> ReadSnapshotUnsafeAsync(string path)
    {
        if (!File.Exists(path)) return new OfflineStudioCacheSnapshot();
        try
        {
            string raw = await File.ReadAllTextAsync(path);
            return JsonSerializer.Deserialize<OfflineStudioCacheSnapshot>(raw, _jsonOptions)
                   ?? new OfflineStudioCacheSnapshot();
        }
        catch
        {
            return new OfflineStudioCacheSnapshot();
        }
    }

    private static async Task WriteSnapshotUnsafeAsync(string path, OfflineStudioCacheSnapshot snapshot)
    {
        string json = JsonSerializer.Serialize(snapshot, _jsonOptions);
        await File.WriteAllTextAsync(path, json);
    }

    public static async Task SaveProjectsAsync(int userId, IEnumerable<ProyectoDto> proyectos)
    {
        if (userId <= 0 && string.IsNullOrWhiteSpace(_overrideBaseDir)) return;

        await _ioLock.WaitAsync();
        try
        {
            string path = ResolveFilePath(userId);
            var snapshot = await ReadSnapshotUnsafeAsync(path);
            snapshot.Proyectos = proyectos.ToList();
            snapshot.LastSyncUtc = DateTime.UtcNow;
            await WriteSnapshotUnsafeAsync(path, snapshot);
        }
        catch { }
        finally
        {
            _ioLock.Release();
        }
    }

    public static async Task<(bool Found, List<ProyectoDto> Proyectos, DateTime LastSyncUtc)> LoadProjectsAsync(int userId)
    {
        await _ioLock.WaitAsync();
        try
        {
            string path = ResolveFilePath(userId);
            var snapshot = await ReadSnapshotUnsafeAsync(path);
            return (snapshot.Proyectos.Count > 0, snapshot.Proyectos, snapshot.LastSyncUtc);
        }
        catch
        {
            return (false, new List<ProyectoDto>(), DateTime.MinValue);
        }
        finally
        {
            _ioLock.Release();
        }
    }

    public static async Task SavePlanJsonAsync(int userId, int projectId, string planJson)
    {
        if (projectId <= 0 || string.IsNullOrWhiteSpace(planJson)) return;

        await _ioLock.WaitAsync();
        try
        {
            string path = ResolveFilePath(userId);
            var snapshot = await ReadSnapshotUnsafeAsync(path);
            snapshot.PlanosJson[projectId] = planJson;
            snapshot.LastSyncUtc = DateTime.UtcNow;
            await WriteSnapshotUnsafeAsync(path, snapshot);
        }
        catch { }
        finally
        {
            _ioLock.Release();
        }
    }

    public static async Task<string?> LoadPlanJsonAsync(int userId, int projectId)
    {
        if (projectId <= 0) return null;

        await _ioLock.WaitAsync();
        try
        {
            string path = ResolveFilePath(userId);
            var snapshot = await ReadSnapshotUnsafeAsync(path);
            return snapshot.PlanosJson.TryGetValue(projectId, out var json) ? json : null;
        }
        catch
        {
            return null;
        }
        finally
        {
            _ioLock.Release();
        }
    }

    public static async Task SaveMeasurementsJsonAsync(int userId, int projectId, string json)
    {
        if (projectId <= 0 || string.IsNullOrWhiteSpace(json)) return;

        await _ioLock.WaitAsync();
        try
        {
            string path = ResolveFilePath(userId);
            var snapshot = await ReadSnapshotUnsafeAsync(path);
            snapshot.MedicionesJsonPorProyecto[projectId] = json;
            snapshot.LastSyncUtc = DateTime.UtcNow;
            await WriteSnapshotUnsafeAsync(path, snapshot);
        }
        catch { }
        finally
        {
            _ioLock.Release();
        }
    }

    public static async Task<string?> LoadMeasurementsJsonAsync(int userId, int projectId)
    {
        if (projectId <= 0) return null;

        await _ioLock.WaitAsync();
        try
        {
            string path = ResolveFilePath(userId);
            var snapshot = await ReadSnapshotUnsafeAsync(path);
            return snapshot.MedicionesJsonPorProyecto.TryGetValue(projectId, out var json) ? json : null;
        }
        catch
        {
            return null;
        }
        finally
        {
            _ioLock.Release();
        }
    }

    public static void InvalidateUserCache(int userId)
    {
        try
        {
            string path = ResolveFilePath(userId);
            if (File.Exists(path))
                File.Delete(path);
        }
        catch { }
    }
}
