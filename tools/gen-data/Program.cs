using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using IronPerimeter.Core;

internal static class Program
{
    private const string DataDir = "Assets/Game/Data";
    private const string ResourcesDir = "Assets/Game/Resources";
    private const string ScriptsDir = "Assets/Game/Scripts/Gameplay/Data";

    private static readonly Dictionary<string, string> Files = new Dictionary<string, string>();

    private static int Main(string[] args)
    {
        var check = (Array.IndexOf(args, "--check") >= 0 || Array.IndexOf(args, "check") >= 0);
        var root = FindRoot();
        Directory.SetCurrentDirectory(root);

        var balance = BalanceData.CreateDefault();
        var stages = StageLibrary.CreateDefaults();

        var towerPaths = new List<string>();
        foreach (TowerKind kind in Enum.GetValues(typeof(TowerKind)))
        {
            var path = DataDir + "/Towers/" + kind + ".asset";
            towerPaths.Add(path);
            var levels = new StringBuilder("  levels:\n");
            for (var level = 1; level <= balance.MaxLevel; level++)
            {
                var s = balance.Tower(kind, level);
                levels.Append("  - cost: ").Append(s.Cost.ToString(CultureInfo.InvariantCulture)).Append('\n');
                levels.Append("    range: ").Append(N(s.Range)).Append('\n');
                levels.Append("    minRange: ").Append(N(s.MinRange)).Append('\n');
                levels.Append("    fireInterval: ").Append(N(s.FireInterval)).Append('\n');
                levels.Append("    damage: ").Append(N(s.Damage)).Append('\n');
                levels.Append("    damageType: ").Append((int)s.DamageType).Append('\n');
                levels.Append("    splashRadius: ").Append(N(s.SplashRadius)).Append('\n');
                levels.Append("    projectileSpeed: ").Append(N(s.ProjectileSpeed)).Append('\n');
            }

            Add(path, "TowerData", kind.ToString(), new[]
            {
                F("kind", (int)kind),
                F("displayName", DisplayName(kind)),
                C("color", TowerColor(kind)),
                levels.ToString().TrimEnd('\n'),
            });
        }

        var enemyPaths = new List<string>();
        foreach (EnemyKind kind in Enum.GetValues(typeof(EnemyKind)))
        {
            var s = balance.Enemy(kind);
            var path = DataDir + "/Enemies/" + kind + ".asset";
            enemyPaths.Add(path);
            Add(path, "EnemyData", kind.ToString(), new[]
            {
                F("kind", (int)kind),
                F("displayName", kind.ToString()),
                F("maxHp", s.MaxHp),
                F("speed", s.Speed),
                F("armor", (int)s.Armor),
                F("reward", s.Reward),
                F("leakDamage", s.LeakDamage),
                C("color", EnemyColor(kind)),
            });
        }

        var stagePaths = new List<string>();
        for (var i = 0; i < stages.Length; i++)
        {
            var stage = stages[i];
            var fileName = (i + 1).ToString("00", CultureInfo.InvariantCulture) + "_" + FileSafe(stage.Name);
            var stagePath = DataDir + "/Stages/" + fileName + ".asset";
            stagePaths.Add(stagePath);
            Add(stagePath, "StageData", fileName, StageFields(stage));
        }

        var catalogFields = new List<string>
        {
            F("sellRefundRate", balance.SellRefundRate),
            R("towers", towerPaths),
            R("enemies", enemyPaths),
            R("stages", stagePaths),
        };
        Add(ResourcesDir + "/GameCatalog.asset", "GameCatalog", "GameCatalog", catalogFields.ToArray());

        var stale = 0;
        foreach (var pair in Files)
        {
            var existing = File.Exists(pair.Key) ? File.ReadAllText(pair.Key) : null;
            if (existing == pair.Value)
            {
                continue;
            }

            stale++;
            if (check)
            {
                Console.Error.WriteLine("Stale or missing: " + pair.Key);
                continue;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(pair.Key));
            File.WriteAllText(pair.Key, pair.Value, new UTF8Encoding(false));
            Console.WriteLine("Wrote " + pair.Key);
        }

        if (!check)
        {
            EnsureMetas();
        }

        if (check && stale > 0)
        {
            Console.Error.WriteLine("Run: dotnet run --project tools/gen-data");
            return 1;
        }

        Console.WriteLine(check ? "Data assets up to date." : "Done (" + stale + " file(s) changed).");
        return 0;
    }

    private static void Add(string path, string scriptName, string objectName, string[] fields)
    {
        var scriptGuid = Guid(ScriptsDir + "/" + scriptName + ".cs");
        var sb = new StringBuilder();
        sb.Append("%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!114 &11400000\nMonoBehaviour:\n");
        sb.Append("  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n");
        sb.Append("  m_PrefabAsset: {fileID: 0}\n  m_GameObject: {fileID: 0}\n  m_Enabled: 1\n  m_EditorHideFlags: 0\n");
        sb.Append("  m_Script: {fileID: 11500000, guid: ").Append(scriptGuid).Append(", type: 3}\n");
        sb.Append("  m_Name: ").Append(objectName).Append('\n');
        sb.Append("  m_EditorClassIdentifier: \n");
        foreach (var field in fields)
        {
            sb.Append(field.EndsWith("\n", StringComparison.Ordinal) ? field : field + "\n");
        }

        Files[path] = sb.ToString();
    }

    private static void EnsureMetas()
    {
        foreach (var path in Files.Keys)
        {
            var meta = path + ".meta";
            if (File.Exists(meta))
            {
                continue;
            }

            File.WriteAllText(
                meta,
                "fileFormatVersion: 2\nguid: " + Guid(path) + "\nNativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 11400000\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n",
                new UTF8Encoding(false));
        }
    }

    private static string F(string name, int value) => "  " + name + ": " + value.ToString(CultureInfo.InvariantCulture);

    private static string F(string name, float value) => "  " + name + ": " + N(value);

    private static string F(string name, string value) => "  " + name + ": " + value;

    private static string C(string name, float[] rgba) =>
        "  " + name + ": {r: " + N(rgba[0]) + ", g: " + N(rgba[1]) + ", b: " + N(rgba[2]) + ", a: 1}";

    private static string L(string name, string[] values)
    {
        var sb = new StringBuilder("  " + name + ":\n");
        foreach (var v in values)
        {
            sb.Append("  - '").Append(v).Append("'\n");
        }

        return sb.ToString().TrimEnd('\n');
    }

    private static string R(string name, List<string> paths)
    {
        var sb = new StringBuilder("  " + name + ":\n");
        foreach (var p in paths)
        {
            sb.Append("  - {fileID: 11400000, guid: ").Append(Guid(p)).Append(", type: 2}\n");
        }

        return sb.ToString().TrimEnd('\n');
    }

    private static string N(float value) => value.ToString("R", CultureInfo.InvariantCulture);

    // Same algorithm as tools/gen_meta.py: md5 of the forward-slash asset path.
    private static string Guid(string path)
    {
        using (var md5 = MD5.Create())
        {
            var hash = md5.ComputeHash(Encoding.UTF8.GetBytes(path));
            var sb = new StringBuilder();
            foreach (var b in hash)
            {
                sb.Append(b.ToString("x2"));
            }

            return sb.ToString();
        }
    }

    private static string FindRoot()
    {
        var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "ProjectSettings", "ProjectVersion.txt")))
        {
            dir = dir.Parent;
        }

        if (dir == null)
        {
            throw new InvalidOperationException("Run from inside the repository.");
        }

        return dir.FullName;
    }

    private static string[] StageFields(StageDef stage)
    {
        var paths = new StringBuilder("  paths:\n");
        foreach (var path in stage.Paths)
        {
            paths.Append("  - points:\n");
            foreach (var p in path)
            {
                paths.Append("    - {x: ").Append(N(p.X)).Append(", y: ").Append(N(p.Y)).Append("}\n");
            }
        }

        var slots = new StringBuilder("  slots:\n");
        foreach (var p in stage.Slots)
        {
            slots.Append("  - {x: ").Append(N(p.X)).Append(", y: ").Append(N(p.Y)).Append("}\n");
        }

        var waves = new StringBuilder("  waves:\n");
        foreach (var wave in stage.Waves)
        {
            waves.Append("  - clearBonus: ").Append(wave.ClearBonus.ToString(CultureInfo.InvariantCulture)).Append('\n');
            waves.Append("    groups:\n");
            foreach (var g in wave.Groups)
            {
                waves.Append("    - kind: ").Append((int)g.Kind).Append('\n');
                waves.Append("      count: ").Append(g.Count).Append('\n');
                waves.Append("      interval: ").Append(N(g.Interval)).Append('\n');
                waves.Append("      delay: ").Append(N(g.Delay)).Append('\n');
                waves.Append("      spawnIndex: ").Append(g.SpawnIndex).Append('\n');
            }
        }

        return new[]
        {
            F("stageName", stage.Name),
            F("width", stage.Width),
            F("height", stage.Height),
            paths.ToString().TrimEnd('\n'),
            slots.ToString().TrimEnd('\n'),
            F("startGold", stage.StartGold),
            F("startLives", stage.StartLives),
            F("interWaveDelay", stage.InterWaveDelay),
            F("enemyHpScale", stage.EnemyHpScale),
            waves.ToString().TrimEnd('\n'),
        };
    }

    private static string FileSafe(string name)
    {
        var sb = new StringBuilder();
        foreach (var c in name)
        {
            if (char.IsLetterOrDigit(c))
            {
                sb.Append(c);
            }
        }

        return sb.ToString();
    }

    private static string DisplayName(TowerKind kind)
    {
        switch (kind)
        {
            case TowerKind.MachineGun: return "Machine Gun";
            case TowerKind.Sniper: return "Sniper";
            case TowerKind.Mortar: return "Mortar";
            default: return kind.ToString();
        }
    }

    private static float[] TowerColor(TowerKind kind)
    {
        switch (kind)
        {
            case TowerKind.MachineGun: return new[] { 0.35f, 0.5f, 0.35f };
            case TowerKind.Sniper: return new[] { 0.3f, 0.4f, 0.55f };
            case TowerKind.Mortar: return new[] { 0.55f, 0.45f, 0.3f };
            default: return new[] { 0.5f, 0.5f, 0.5f };
        }
    }

    private static float[] EnemyColor(EnemyKind kind)
    {
        switch (kind)
        {
            case EnemyKind.Infantry: return new[] { 0.7f, 0.25f, 0.2f };
            case EnemyKind.Jeep: return new[] { 0.8f, 0.55f, 0.15f };
            default: return new[] { 0.45f, 0.2f, 0.2f };
        }
    }
}
