using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading;

namespace steam_game_tool;

/// <summary>
/// 설치된 DLL의 CRC-32 를 기억해 둔다. 직접 만든 빌드가 이미 깔린 게임은 계획할 때마다 DLL 을 통째로 읽어 견주는데,
/// 게임 1,100개면 10GB라 하드디스크에서 10분이 걸린다. 경로·크기·시각이 그대로인 파일은 지난번에 읽은 값을 쓴다.
/// steam-game-tool-rs 와 같은 파일을 같은 형식으로 쓴다. 형식을 바꾸면 양쪽을 함께 고친다.
/// </summary>
public sealed class InstalledCrcCache
{
    private sealed record KnownFile(long Length, long Modified, long Created, uint Crc32);

    /// <summary>
    /// zip 에 시각이 비어 있으면 1980년으로 풀리는데, 그런 파일은 다시 깔려도 시각이 같아 바뀐 것을 알 수 없다.
    /// </summary>
    private static readonly long EarliestTrustedTime = new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc).ToFileTimeUtc();

    private readonly string? _file;
    private readonly ConcurrentDictionary<string, KnownFile> _known;
    private int _changed;

    public static string DefaultFile => Path.Combine(MelonReleaseClient.CacheDirectory, "installed-crc.json");

    /// <param name="file">null 이면 디스크에 남기지 않는다.</param>
    public InstalledCrcCache(string? file = null)
    {
        _file = file;
        _known = new(Read(file));
    }

    private static IEnumerable<KeyValuePair<string, KnownFile>> Read(string? file)
    {
        try
        {
            if (file is not null && File.Exists(file))
                return JsonSerializer.Deserialize<Dictionary<string, KnownFile>>(File.ReadAllBytes(file), JsonSerializerOptions.Web) ?? [];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            // 깨졌으면 처음부터 다시 읽으면 된다.
        }
        return [];
    }

    public uint Crc32(FileInfo file, Func<string, uint> read)
    {
        var key = file.FullName.ToLowerInvariant();
        var (length, modified, created) = (file.Length, file.LastWriteTimeUtc.ToFileTimeUtc(), file.CreationTimeUtc.ToFileTimeUtc());
        if (_known.TryGetValue(key, out var k) && (k.Length, k.Modified, k.Created) == (length, modified, created))
            return k.Crc32;

        var crc = read(file.FullName);
        if (modified >= EarliestTrustedTime)
        {
            _known[key] = new KnownFile(length, modified, created, crc);
            Interlocked.Exchange(ref _changed, 1);
        }
        return crc;
    }

    /// <summary>새로 읽은 것이 있을 때만 쓴다. 못 써도 다음에 다시 읽을 뿐이라 계획을 막지 않는다.</summary>
    public void Save()
    {
        if (_file is null || Interlocked.Exchange(ref _changed, 0) == 0) return;
        var temp = $"{_file}.{Environment.ProcessId}.tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
            File.WriteAllBytes(temp, JsonSerializer.SerializeToUtf8Bytes(_known, JsonSerializerOptions.Web));
            File.Move(temp, _file, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            System.Diagnostics.Debug.WriteLine($"[InstalledCrcCache] 저장 실패: {ex.Message}");
            try { File.Delete(temp); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }
    }
}
