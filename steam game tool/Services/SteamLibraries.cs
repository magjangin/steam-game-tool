using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace steam_game_tool;

/// <summary>
/// 스캔할 폴더를 찾는 쪽. 레지스트리와 libraryfolders.vdf 만 읽고,
/// 게임 폴더 안을 들여다보는 일은 <see cref="UnityInspector"/> 가 맡는다.
/// </summary>
public static class SteamLibraries
{
    /// <summary>
    /// 스캔 폴더 입력란의 글을 경로 목록으로 나눈다. 구분자는 세미콜론과 줄 바꿈뿐이다.
    /// 쉼표로는 나누지 않는다 — Windows 경로에는 쉼표가 들어갈 수 있다("D:\Games, Old\steamapps\common").
    /// 앞뒤 공백과 따옴표를 떼고, 대소문자만 다른 중복은 뺀다. 존재 여부는 확인하지 않는다.
    /// </summary>
    public static List<string> SplitRootList(string? text) =>
        (text ?? "").Split([';', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Select(p => p.Trim().Trim('"').Trim())
            .Where(p => p.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    /// <summary>레지스트리에서 Steam 설치 폴더를 찾는다. 가리키는 폴더가 없으면 다음 후보로 넘어간다.</summary>
    public static string? FindSteamPath()
    {
        foreach (var (hive, sub, val) in new[]
        {
            (Registry.CurrentUser,  @"Software\Valve\Steam",             "SteamPath"),
            (Registry.LocalMachine, @"SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath"),
            (Registry.LocalMachine, @"SOFTWARE\Valve\Steam",             "InstallPath"),
        })
        {
            try
            {
                using var key = hive.OpenSubKey(sub);
                if (key?.GetValue(val) is string p && Directory.Exists(p))
                    return Path.GetFullPath(p);
            }
            catch { /* 무시하고 다음 후보 */ }
        }
        return null;
    }

    /// <summary>
    /// 해당 폴더가 하위 게임들을 담는 컨테이너(common)가 아니라, 그 자체로 독립 실행 가능한 단일 Unity 게임 폴더인지 판별한다.
    /// (폴더명이 common 이 아니고, 직하에 실행 파일(.exe)과 함께 *_Data 또는 Unity 플레이어/MonoBleedingEdge 가 존재하는 경우)
    /// </summary>
    public static bool IsGameDirectory(string dir)
    {
        if (!Directory.Exists(dir)) return false;
        var dirName = Path.GetFileName(dir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        if (string.Equals(dirName, "common", StringComparison.OrdinalIgnoreCase))
            return false;

        try
        {
            bool hasExe = Directory.EnumerateFiles(dir, "*.exe", SearchOption.TopDirectoryOnly).Any();
            if (!hasExe) return false;

            if (Directory.EnumerateDirectories(dir, "*_Data", SearchOption.TopDirectoryOnly).Any())
                return true;

            if (File.Exists(Path.Combine(dir, "GameAssembly.dll")) ||
                File.Exists(Path.Combine(dir, "UnityPlayer.dll")))
                return true;

            if (Directory.Exists(Path.Combine(dir, "MonoBleedingEdge")))
                return true;
        }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"[SteamLibraries] 게임 폴더 확인 실패 ({dir}): {ex.Message}"); }
        return false;
    }

    /// <summary>
    /// 드라이브 루트 등에 별도로 보존해 둔 독립 Unity 게임 폴더(Muse Dash, STARTRAIL custom mode 등)를 탐색한다.
    /// </summary>
    public static List<string> FindPreservedGameFolders() => FindPreservedGameFolders(ReadyDriveRoots());

    private static List<string> FindPreservedGameFolders(IEnumerable<string> driveRoots)
    {
        var preserved = new List<string>();
        try
        {
            foreach (var driveRoot in driveRoots)
            {
                string[] rootDirs;
                try { rootDirs = Directory.GetDirectories(driveRoot); }
                catch { continue; }

                foreach (var dir in rootDirs)
                {
                    var name = Path.GetFileName(dir);
                    if (name.StartsWith("$") ||
                        name.Equals("System Volume Information", StringComparison.OrdinalIgnoreCase) ||
                        name.Equals("Windows", StringComparison.OrdinalIgnoreCase) ||
                        name.Equals("ProgramData", StringComparison.OrdinalIgnoreCase) ||
                        name.Equals("source", StringComparison.OrdinalIgnoreCase) ||
                        name.Equals("steam", StringComparison.OrdinalIgnoreCase) ||
                        name.Equals("SteamLibrary", StringComparison.OrdinalIgnoreCase))
                        continue;

                    if (IsGameDirectory(dir))
                    {
                        preserved.Add(dir);
                    }
                }
            }
        }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"[SteamLibraries] 보존 게임 폴더 탐색 실패: {ex.Message}"); }
        return preserved;
    }

    /// <summary>
    /// 스캔할 steamapps\common 폴더들과 Steam 외부 보존본 게임 폴더들을 찾는다.
    /// libraryfolders.vdf 의 모든 라이브러리 + 흔한 위치 + 외부 Unity 보존본을 후보로 모은다.
    /// </summary>
    public static List<string> FindCommonFolders()
    {
        var libs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void AddLib(string? libRoot)
        {
            if (string.IsNullOrWhiteSpace(libRoot)) return;
            try
            {
                var full = Path.GetFullPath(libRoot);
                if (Directory.Exists(full))
                    libs.Add(full);
            }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"[SteamLibraries] 라이브러리 경로 정규화 실패 ({libRoot}): {ex.Message}"); }
        }

        // 1. 레지스트리 경로
        AddLib(FindSteamPath());

        // 2. 각 드라이브의 기본 Steam 설치 위치 및 흔한 라이브러리 위치
        // 드라이브 목록은 한 번만 읽는다. 잠든 외장·네트워크 드라이브는 IsReady 확인만으로도 오래 걸린다.
        var driveRoots = ReadyDriveRoots();
        try
        {
            foreach (var root in driveRoots)
            {
                AddLib(Path.Combine(root, "Program Files (x86)", "Steam"));
                AddLib(Path.Combine(root, "Program Files", "Steam"));
                AddLib(Path.Combine(root, "Steam"));
                AddLib(Path.Combine(root, "steam"));
                AddLib(Path.Combine(root, "SteamLibrary"));
                AddLib(Path.Combine(root, "Games", "Steam"));
            }
        }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"[SteamLibraries] 기본 라이브러리 경로 탐색 실패: {ex.Message}"); }

        // 3. libraryfolders.vdf 를 재귀적으로 탐색하여 등록된 모든 라이브러리 경로 수집
        var checkedVdfs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var queue = new Queue<string>(libs);

        while (queue.Count > 0)
        {
            var cur = queue.Dequeue();
            var vdfCandidates = new[]
            {
                Path.Combine(cur, "steamapps", "libraryfolders.vdf"),
                Path.Combine(cur, "config", "libraryfolders.vdf"),
            };

            foreach (var vdf in vdfCandidates)
            {
                if (File.Exists(vdf) && checkedVdfs.Add(vdf))
                {
                    try
                    {
                        var text = File.ReadAllText(vdf);
                        foreach (Match m in Regex.Matches(text, "\"path\"\\s*\"([^\"]+)\"", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2)))
                        {
                            var parsed = m.Groups[1].Value.Replace("\\\\", "\\");
                            if (Directory.Exists(parsed) && libs.Add(parsed))
                            {
                                queue.Enqueue(parsed);
                            }
                        }
                    }
                    catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"[SteamLibraries] VDF 파싱 실패 ({vdf}): {ex.Message}"); }
                }
            }
        }

        // 4. 각 라이브러리에서 실제로 존재하는 common 폴더만 반환
        var results = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var lib in libs)
        {
            var common = Path.Combine(lib, "steamapps", "common");
            if (Directory.Exists(common) && seen.Add(common))
                results.Add(common);
        }

        // 5. Steam 외부에 보존된 독립 Unity 게임 폴더들도 함께 반환
        foreach (var preserved in FindPreservedGameFolders(driveRoots))
        {
            if (seen.Add(preserved))
                results.Add(preserved);
        }

        return results;
    }

    /// <summary>준비된(마운트된) 드라이브의 루트 경로들. 읽지 못하면 빈 목록.</summary>
    private static List<string> ReadyDriveRoots()
    {
        var roots = new List<string>();
        try
        {
            foreach (var drive in DriveInfo.GetDrives())
            {
                try
                {
                    if (drive.IsReady) roots.Add(drive.RootDirectory.FullName);
                }
                catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"[SteamLibraries] 드라이브 상태 확인 실패: {ex.Message}"); }
            }
        }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"[SteamLibraries] 드라이브 열거 실패: {ex.Message}"); }
        return roots;
    }

    /// <summary>
    /// steamapps\common 경로에서 라이브러리 루트를 되짚는다.
    /// (…\SteamLibrary\steamapps\common → …\SteamLibrary)
    /// 구조가 다르면 null.
    /// </summary>
    internal static string? LibraryRootOf(string commonDir)
    {
        try
        {
            var normalized = Path.TrimEndingDirectorySeparator(Path.GetFullPath(commonDir));
            var steamapps = Directory.GetParent(normalized);
            if (steamapps is null) return null;
            if (!steamapps.Name.Equals("steamapps", StringComparison.OrdinalIgnoreCase)) return null;
            return steamapps.Parent?.FullName;
        }
        catch { return null; }
    }

    /// <summary>
    /// 지정한 경로들(비어 있으면 자동 감지한 모든 라이브러리)에서 <c>steamapps</c> 폴더들을 찾는다.
    /// 입력이 <c>steamapps\common</c>, <c>steamapps</c>, 라이브러리 루트, 또는 <c>common</c> 아래 게임 폴더여도 되짚는다.
    /// </summary>
    public static List<string> FindSteamAppsFolders(IEnumerable<string>? roots = null)
    {
        var candidates = roots?.ToList();
        if (candidates is null || candidates.Count == 0)
        {
            candidates = FindCommonFolders();
            if (FindSteamPath() is { } steamPath)
                candidates.Add(steamPath);
        }

        var results = new List<string>();
        foreach (var raw in candidates)
        {
            if (string.IsNullOrWhiteSpace(raw)) continue;
            try
            {
                var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(raw));
                string? steamapps = null;

                if (LibraryRootOf(full) is { } libFromCommon)
                    steamapps = Path.Combine(libFromCommon, "steamapps");
                else if (Path.GetFileName(full).Equals("steamapps", StringComparison.OrdinalIgnoreCase))
                    steamapps = full;
                else if (Directory.Exists(Path.Combine(full, "steamapps")))
                    steamapps = Path.Combine(full, "steamapps");
                else if (Directory.GetParent(full) is { } parent && LibraryRootOf(parent.FullName) is { } libFromGame)
                    steamapps = Path.Combine(libFromGame, "steamapps");

                if (steamapps is not null && Directory.Exists(steamapps) &&
                    !results.Contains(steamapps, StringComparer.OrdinalIgnoreCase))
                {
                    results.Add(steamapps);
                }
            }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"[SteamLibraries] steamapps 경로 탐색 실패 ({raw}): {ex.Message}"); }
        }
        return results;
    }
}
