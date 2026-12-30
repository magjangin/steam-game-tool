using System.IO.Compression;
using steam_game_tool;

namespace SteamGameTool.Tests;

/// <summary>직접 만든 MelonLoader 빌드 보관소와, 공식판과 버전 번호가 같은 빌드를 가리는 규칙.</summary>
public partial class MelonLoaderInstallerTests
{
    private string CustomRoot => Path.Combine(_zipDir, "custom");

    /// <summary>MelonLoader 빌드 결과 모양: 프록시 DLL + MelonLoader\net35\MelonLoader.dll(버전 1.0.0).</summary>
    private string BuildFolder(string relative, ushort machine, string proxy = "version.dll")
    {
        var folder = Path.Combine(_zipDir, "build", relative);
        Directory.CreateDirectory(Path.Combine(folder, "MelonLoader", "net35"));
        File.WriteAllBytes(Path.Combine(folder, proxy), Pe(machine));
        File.Copy(VersionedDll, Path.Combine(folder, "MelonLoader", "net35", "MelonLoader.dll"));
        return folder;
    }

    private CustomMelonBuild ImportOne(string source) => Assert.Single(CustomMelonBuilds.Import(source, CustomRoot));

    [Fact]
    public void ImportsBothArchitecturesFromMelonLoaderRepositoryFolder()
    {
        BuildFolder(@"Output\Release\win-x64", X64);
        BuildFolder(@"Output\Release\win-x86", X86);

        var build = ImportOne(Path.Combine(_zipDir, "build"));
        Assert.Equal("v1.0.0", build.Tag);
        Assert.Equal([PeArch.X64, PeArch.X86], build.Zips.Keys.OrderDescending());
        Assert.Equal(build.Zips[PeArch.X64], Path.Combine(CustomRoot, "v1.0.0", "MelonLoader.x64.zip"));

        var packages = CustomMelonBuilds.Open(Assert.Single(CustomMelonBuilds.List(CustomRoot)));
        Assert.All(packages, p => Assert.True(p.IsCustom));
        Assert.Equal([PeArch.X64, PeArch.X86], packages.Select(p => p.Arch));
        Assert.Equal(["version.dll", "MelonLoader/net35/MelonLoader.dll"], packages[0].Files);
        // 보관소에 임시 폴더가 남지 않는다.
        Assert.Equal(["v1.0.0"], Directory.EnumerateDirectories(CustomRoot).Select(Path.GetFileName));
    }

    [Fact]
    public void ImportsZipsAndReplacesOnlyTheSameArchitecture()
    {
        ImportOne(BuildFolder("both-x86", X86));
        var before = File.ReadAllBytes(Path.Combine(CustomRoot, "v1.0.0", "MelonLoader.x86.zip"));

        var zips = Path.Combine(_zipDir, "zips");
        Directory.CreateDirectory(zips);
        using (var zip = ZipFile.Open(Path.Combine(zips, "MelonLoader.x64.zip"), ZipArchiveMode.Create))
        {
            using (var s = zip.CreateEntry("version.dll").Open()) s.Write(Pe(X64));
            zip.CreateEntryFromFile(VersionedDll, "MelonLoader/net35/MelonLoader.dll");
        }
        var build = ImportOne(zips);
        Assert.Equal(2, build.Zips.Count);
        Assert.Equal(before, File.ReadAllBytes(build.Zips[PeArch.X86]));
        // 원본 zip 은 옮기지 않고 복사한다.
        Assert.True(File.Exists(Path.Combine(zips, "MelonLoader.x64.zip")));
    }

    [Theory]
    [InlineData("Latest.log", false)]
    [InlineData("Il2CppAssemblies", true)]
    public void RefusesFolderOfGameThatAlreadyRan(string mark, bool isDirectory)
    {
        var folder = BuildFolder("game", X64);
        var path = Path.Combine(folder, "MelonLoader", mark);
        if (isDirectory) Directory.CreateDirectory(path);
        else File.WriteAllText(path, "log");

        Assert.Throws<InvalidDataException>(() => CustomMelonBuilds.Import(folder, CustomRoot));
        Assert.Empty(CustomMelonBuilds.List(CustomRoot));
    }

    [Fact]
    public void FailedImportKeepsStoredBuild()
    {
        var stored = ImportOne(BuildFolder("good", X64)).Zips[PeArch.X64];
        var before = File.ReadAllBytes(stored);

        // MelonLoader.dll 에서 버전을 읽지 못하는 빌드.
        var broken = BuildFolder("broken", X64);
        File.WriteAllText(Path.Combine(broken, "MelonLoader", "net35", "MelonLoader.dll"), "not a dll");
        Assert.Throws<InvalidDataException>(() => CustomMelonBuilds.Import(broken, CustomRoot));

        var empty = Path.Combine(_zipDir, "empty");
        Directory.CreateDirectory(empty);
        Assert.Throws<InvalidDataException>(() => CustomMelonBuilds.Import(empty, CustomRoot));

        Assert.Equal(before, File.ReadAllBytes(stored));
        Assert.Equal(["v1.0.0"], Directory.EnumerateDirectories(CustomRoot).Select(Path.GetFileName));
    }

    [Fact]
    public void CustomBuildReplacesOfficialInstallOfSameVersionNumber()
    {
        var gv = Modern("Gv");
        FakeInstall(gv.InstallDir);
        var packages = CustomMelonBuilds.Open(ImportOne(BuildFolder("x64", X64)));
        List<MelonPlan> Plan(bool replace) => MelonLoaderInstaller.PlanCustom([MelonLoaderInstaller.Inspect(gv)], packages, replace);
        // 설치본과 빌드의 버전 번호는 같고(1.0.0) 프록시 DLL 내용만 다르다.
        Assert.Equal(MelonLoaderInstaller.Inspect(gv).InstalledVersion, packages[0].Version);

        var kept = Plan(replace: false).Single();
        Assert.Equal(MelonSkip.InstalledMismatch, kept.Skip);
        Assert.Contains("같은 버전의 다른 빌드", MelonLoaderInstaller.Describe(kept));

        var plan = Plan(replace: true).Single();
        Assert.True(plan.Replaces);
        var report = MelonLoaderInstaller.Summarize([plan], packages, 0);
        Assert.Contains("[교체 1.0.0 → 1.0.0 직접 만든 빌드]", report);
        Assert.Contains("사용할 zip (직접 만든 빌드", report);

        Assert.Null(Assert.Single(MelonLoaderInstaller.InstallAll([plan])).Error);
        Assert.Equal("mine", File.ReadAllText(Path.Combine(gv.InstallDir, "Mods", "MyMod.dll")));
        Assert.Equal(MelonSkip.AlreadyInstalled, Plan(replace: true).Single().Skip);

        // 설치된 MelonLoader.dll 이 바뀌면 다시 다른 빌드로 본다.
        File.AppendAllText(Path.Combine(gv.InstallDir, "MelonLoader", "net35", "MelonLoader.dll"), "x");
        Assert.True(Plan(replace: true).Single().Replaces);
    }

    [Fact]
    public void ManualZipCanGoBackToOfficialBuildOfSameVersionNumber()
    {
        var gv = Modern("Gv");
        FakeInstall(gv.InstallDir);
        var installed = MelonVersions.FromFile(VersionedDll)!;

        var official = MelonLoaderInstaller.OpenPackage(ZipWithProxy(X64, "winhttp.dll"), installed);
        Assert.True(MelonLoaderInstaller.Plan(gv, [official], replace: true).Replaces);
        var sameProxy = MelonLoaderInstaller.OpenPackage(Zip(X64), installed);
        Assert.Equal(MelonSkip.AlreadyInstalled, MelonLoaderInstaller.Plan(gv, [sameProxy], replace: true).Skip);
    }

    [Fact]
    public void CustomBuildKeepsTheAutoInstallExclusions()
    {
        var packages = CustomMelonBuilds.Open(ImportOne(BuildFolder("x64", X64)));
        var legacy = Legacy("Cup");
        var removed = Modern("Removed");
        Directory.CreateDirectory(Path.Combine(removed.InstallDir, "UserLibs"));
        var x86 = Game("Old", X86, "Old_Data/Managed/Assembly-CSharp.dll", "MonoBleedingEdge/", "Old.exe");
        var fresh = Modern("Fresh");

        var plans = MelonLoaderInstaller.PlanCustom(new[] { legacy, removed, x86, fresh }.Select(MelonLoaderInstaller.Inspect), packages, replace: true);
        Assert.Equal([MelonSkip.NotAutoTarget, MelonSkip.RemovedByUser, MelonSkip.NoPackage, MelonSkip.None], plans.Select(p => p.Skip));
    }

    /// <summary>v0.7.5 의 결함: x86 프록시가 System32 로 넘기면 32비트 게임이 0xC000007B 로 꺼진다. x64 는 같은 경로가 맞다.</summary>
    [Fact]
    public void SkipsX86ZipWhoseProxyForwardsTo64BitSystemDlls()
    {
        MelonPackage Package(ushort machine)
        {
            var path = Path.Combine(_zipDir, $"forward-{machine}.zip");
            Directory.CreateDirectory(_zipDir);
            using (var zip = ZipFile.Open(path, ZipArchiveMode.Create))
            {
                using (var s = zip.CreateEntry("winhttp.dll").Open()) s.Write([.. Pe(machine), .. MelonLoaderInstaller.Wow64UnsafeForward]);
                zip.CreateEntryFromFile(VersionedDll, "MelonLoader/net35/MelonLoader.dll");
            }
            return MelonLoaderInstaller.OpenPackage(path);
        }

        MelonPackage[] packages = [Package(X64), Package(X86)];
        var x86 = MelonLoaderInstaller.Plan(Game("Old32", X86, "Old32_Data/Managed/Assembly-CSharp.dll", "MonoBleedingEdge/", "Old32.exe"), packages);
        Assert.Equal(MelonSkip.Breaks32Bit, x86.Skip);
        Assert.Contains("32비트 게임이 시작하자마자 꺼짐", MelonLoaderInstaller.Describe(x86));
        Assert.Equal(MelonSkip.None, MelonLoaderInstaller.Plan(Modern("New64"), packages).Skip);
    }

    [Fact]
    public void 설치된_파일의_CRC는_파일이_바뀔_때까지만_다시_쓴다()
    {
        var dir = Directory.CreateTempSubdirectory("sgt_crc_").FullName;
        try
        {
            var dll = Path.Combine(dir, "MelonLoader.dll");
            var store = Path.Combine(dir, "installed-crc.json");
            File.WriteAllText(dll, "build A");
            var time = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
            var reads = 0u;
            uint Crc(InstalledCrcCache cache) => cache.Crc32(new FileInfo(dll), _ => ++reads);

            File.SetLastWriteTimeUtc(dll, time);
            var cache = new InstalledCrcCache(store);
            Assert.Equal(1u, Crc(cache));
            cache.Save();
            // steam-game-tool-rs 가 함께 읽는 형식이다.
            var saved = System.Text.Json.JsonDocument.Parse(File.ReadAllBytes(store)).RootElement.GetProperty(dll.ToLowerInvariant());
            Assert.Equal(["length", "modified", "created", "crc32"], saved.EnumerateObject().Select(p => p.Name));
            Assert.Equal(time.ToFileTimeUtc(), saved.GetProperty("modified").GetInt64());

            Assert.Equal(1u, Crc(new InstalledCrcCache(store)));       // 그대로면 읽지 않는다
            File.SetLastWriteTimeUtc(dll, time.AddSeconds(1));
            Assert.Equal(2u, Crc(new InstalledCrcCache(store)));       // 다시 깔리면 읽는다

            File.SetLastWriteTimeUtc(dll, new DateTime(1980, 1, 1, 0, 0, 0, DateTimeKind.Utc));
            Assert.Equal(3u, Crc(cache));                              // 시각이 빈 zip 에서 나온 파일은
            Assert.Equal(4u, Crc(cache));                              // 기억하지 않는다

            File.WriteAllText(store, "{broken");
            Assert.Equal(5u, Crc(new InstalledCrcCache(store)));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }
}
