using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;

namespace steam_game_tool;

/// <summary>보관소에 넣어 둔 직접 만든 MelonLoader 빌드 하나. 비트수마다 zip 하나를 가진다.</summary>
public sealed record CustomMelonBuild(string Tag, Version Version, IReadOnlyDictionary<PeArch, string> Zips);

/// <summary>
/// 직접 만든 MelonLoader 빌드 보관소: <c>&lt;루트&gt;\v0.7.5\MelonLoader.x64.zip</c>, <c>MelonLoader.x86.zip</c>.
/// <list type="bullet">
/// <item>공식 릴리스 캐시(<see cref="MelonReleaseClient.CacheDirectory"/>\v0.7.5)와 태그가 같으므로 <c>custom\</c> 아래에 따로 둔다.</item>
/// <item>다시 받을 수 있는 캐시가 아니다. 지우면 MelonLoader 를 다시 빌드해야 한다.</item>
/// <item>steam-game-tool-rs 도 같은 폴더를 읽고 쓴다. 폴더 구조를 바꾸면 두 도구를 함께 고친다.</item>
/// </list>
/// </summary>
public static class CustomMelonBuilds
{
    public static string DefaultRoot => Path.Combine(MelonReleaseClient.CacheDirectory, "custom");

    /// <summary>고른 폴더에서 빌드 결과를 찾아볼 자리. MelonLoader 저장소, Output, Release, win-x64 중 어느 것을 골라도 된다.</summary>
    private static readonly string[] BuildLocations =
        ["", "win-x64", "win-x86", @"Release\win-x64", @"Release\win-x86", @"Output\Release\win-x64", @"Output\Release\win-x86"];

    /// <summary>게임에 설치해 한 번이라도 실행하면 생기는 것. 그 게임 전용 파일이 섞이므로 빌드로 받지 않는다.</summary>
    private static readonly string[] UsedInstallMarks = ["Latest.log", "Logs", "Il2CppAssemblies", "Managed"];

    private static string ZipName(PeArch arch) => $"MelonLoader.{MelonLoaderInstaller.Describe(arch)}.zip";

    /// <summary>보관된 빌드. 최신 버전부터.</summary>
    public static List<CustomMelonBuild> List(string? root = null)
    {
        root ??= DefaultRoot;
        if (!Directory.Exists(root)) return [];

        var builds = new List<CustomMelonBuild>();
        foreach (var directory in Directory.EnumerateDirectories(root))
        {
            var tag = Path.GetFileName(directory);
            if (MelonVersions.Parse(tag) is not { } version) continue;
            var zips = new[] { PeArch.X64, PeArch.X86 }
                .Select(arch => (Arch: arch, Path: Path.Combine(directory, ZipName(arch))))
                .Where(z => File.Exists(z.Path))
                .ToDictionary(z => z.Arch, z => z.Path);
            if (zips.Count > 0) builds.Add(new(tag, version, zips));
        }
        return builds.OrderByDescending(b => b.Version).ToList();
    }

    /// <summary>보관된 빌드의 zip 을 연다.</summary>
    public static List<MelonPackage> Open(CustomMelonBuild build) =>
        build.Zips.OrderByDescending(z => z.Key)
            .Select(z => MelonLoaderInstaller.OpenPackage(z.Value) with { IsCustom = true })
            .ToList();

    /// <summary>
    /// 빌드 결과 폴더(프록시 DLL + MelonLoader\)나 MelonLoader*.zip 이 든 폴더를 보관소에 넣는다.
    /// 같은 버전·비트수가 이미 있으면 새 것으로 바꾼다. 하나라도 읽지 못하면 아무것도 바꾸지 않는다.
    /// </summary>
    /// <returns>이번에 넣은 빌드.</returns>
    public static List<CustomMelonBuild> Import(string source, string? root = null)
    {
        root ??= DefaultRoot;
        var staging = Path.Combine(root, ".import-" + Guid.NewGuid().ToString("N")[..8]);
        try
        {
            var staged = new List<MelonPackage>();
            void Stage(Action<string> write)
            {
                Directory.CreateDirectory(staging);
                var path = Path.Combine(staging, $"{staged.Count}.zip");
                write(path);
                staged.Add(MelonLoaderInstaller.OpenPackage(path));
            }

            foreach (var folder in BuildLocations.Select(l => Path.Combine(source, l)).Where(IsBuildFolder))
                Stage(path => ZipBuildFolder(folder, path));
            foreach (var zip in Directory.EnumerateFiles(source, "MelonLoader*.zip"))
                Stage(path => File.Copy(zip, path));

            if (staged.Count == 0)
                throw new InvalidDataException(
                    "MelonLoader 빌드를 찾지 못했습니다 — version.dll(또는 winhttp.dll)과 MelonLoader 폴더가 함께 있는 빌드 결과 폴더나, " +
                    "MelonLoader.x64.zip·MelonLoader.x86.zip 이 든 폴더를 고르세요.");
            if (staged.Any(p => p.Version is null))
                throw new InvalidDataException("MelonLoader.dll 에서 버전을 읽지 못했습니다.");
            var duplicate = staged.GroupBy(p => (Tag: TagOf(p.Version!), p.Arch)).FirstOrDefault(g => g.Count() > 1);
            if (duplicate is not null)
                throw new InvalidDataException(
                    $"{duplicate.Key.Tag} {MelonLoaderInstaller.Describe(duplicate.Key.Arch)} 빌드가 두 개 있습니다 — 하나만 든 폴더를 고르세요.");

            foreach (var package in staged)
            {
                var directory = Path.Combine(root, TagOf(package.Version!));
                Directory.CreateDirectory(directory);
                File.Move(package.ZipPath, Path.Combine(directory, ZipName(package.Arch)), overwrite: true);
            }

            var tags = staged.Select(p => TagOf(p.Version!)).ToHashSet(StringComparer.OrdinalIgnoreCase);
            return List(root).Where(b => tags.Contains(b.Tag)).ToList();
        }
        finally
        {
            try { if (Directory.Exists(staging)) Directory.Delete(staging, recursive: true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    /// <summary>CI 빌드는 네 자리를 모두 남겨야 폴더 이름에서 버전을 되읽을 수 있다.</summary>
    private static string TagOf(Version version) =>
        "v" + (MelonVersions.IsCiBuild(version) ? version.ToString(4) : MelonVersions.Format(version));

    private static bool IsBuildFolder(string folder)
    {
        var loader = Path.Combine(folder, "MelonLoader");
        if (!Directory.Exists(loader) || MelonLoaderInstaller.ProxyIn(folder) is null) return false;
        if (UsedInstallMarks.Any(m => Path.Exists(Path.Combine(loader, m))))
            throw new InvalidDataException(
                $"게임에 설치해 실행한 MelonLoader 폴더입니다: {folder}\n그 게임 전용 파일이 섞여 있어 다른 게임에 쓸 수 없습니다. 빌드 결과 폴더를 고르세요.");
        return true;
    }

    /// <summary>프록시 DLL 과 MelonLoader\ 만 담는다. 공식 배포 zip 과 같은 구성이다.</summary>
    private static void ZipBuildFolder(string folder, string zipPath)
    {
        using var zip = ZipFile.Open(zipPath, ZipArchiveMode.Create);
        var proxy = MelonLoaderInstaller.ProxyIn(folder)!;
        zip.CreateEntryFromFile(Path.Combine(folder, proxy), proxy, CompressionLevel.Optimal);
        foreach (var file in Directory.EnumerateFiles(Path.Combine(folder, "MelonLoader"), "*", SearchOption.AllDirectories)
                     .Order(StringComparer.OrdinalIgnoreCase))
            zip.CreateEntryFromFile(file, Path.GetRelativePath(folder, file).Replace('\\', '/'), CompressionLevel.Optimal);
    }
}
