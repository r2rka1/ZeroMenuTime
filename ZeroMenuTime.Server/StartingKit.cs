using System.Text.Json;

namespace ZeroMenuTime.Server;

/// <summary>One thing of a starting kit that goes into the stash.</summary>
public sealed class KitItem
{
    public string Tpl { get; set; } = "";
    public int Count { get; set; } = 1;
}

/// <summary>A starting kit: what is worn, by equipment slot, the money, and what waits in the hideout's stash.</summary>
public sealed class KitSpec
{
    /// <summary>Equipment slot (Holster, FirstPrimaryWeapon, ArmorVest, TacticalVest, Backpack, Headwear, SecuredContainer, ...) to item template id.</summary>
    public Dictionary<string, string> Worn { get; set; } = new();
    public int Roubles { get; set; }
    public List<KitItem> Stash { get; set; } = [];
}

public sealed class StartingKitFile
{
    public string[] Help { get; set; } = [];
    /// <summary>"Default": the mod's small kit. "Edition": what the game's edition gives. "Custom": the kit under Custom.</summary>
    public string Mode { get; set; } = "Default";
    public KitSpec? Custom { get; set; }
    /// <summary>A kit for one edition of the game (standard, left_behind, prepare_for_escape, edge_of_darkness, unheard_edition): used instead of Mode for characters of that edition.</summary>
    public Dictionary<string, KitSpec> Editions { get; set; } = new();
}

/// <summary>
/// What a new character starts with is the server owner's choice, in startingkit.json beside this
/// mod's DLL. The file is written with the defaults the first time the server starts, and is never
/// part of the download, so an update does not overwrite it.
/// </summary>
public static class StartingKit
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true, WriteIndented = true,
    };

    public static string Path
    {
        get
        {
            string? ours = System.IO.Path.GetDirectoryName(typeof(StartingKit).Assembly.Location);
            return System.IO.Path.Combine(string.IsNullOrEmpty(ours) ? System.IO.Path.Combine("user", "mods", "ZeroMenuTime") : ours, "startingkit.json");
        }
    }

    /// <summary>Writes the file with its defaults if it is not there yet.</summary>
    public static void EnsureFile()
    {
        try
        {
            if (File.Exists(Path))
            {
                return;
            }
            var file = new StartingKitFile
            {
                Help =
                [
                    "What a new character (and a character after Reset) starts with.",
                    "Mode: \"Default\" = the mod's small kit. \"Edition\" = keep what the game's edition gives. \"Custom\" = the kit under Custom.",
                    "Worn: equipment slot -> item template id. Weapons and armour come as the game's default build. Pockets, knife, dogtag and armband always stay.",
                    "Roubles go into the secure container if one is worn, otherwise into the stash. Stash: things laid in the hideout's stash.",
                    "Editions: a kit for one edition (standard, left_behind, prepare_for_escape, edge_of_darkness, unheard_edition), used whatever Mode says.",
                    "Read every time a character is made: no server restart needed. A mistake in the file falls back to the default kit and is named in the server console.",
                ],
                Mode = "Default",
                Custom = new KitSpec
                {
                    Worn = new Dictionary<string, string>
                    {
                        { "Holster", "5448bd6b4bdc2dfc2f8b4569" }, { "ArmorVest", "5648a7494bdc2d9d488b4583" }, { "TacticalVest", "572b7adb24597762ae139821" },
                        { "Backpack", "56e335e4d2720b6c058b456d" }, { "SecuredContainer", "544a11ac4bdc2d470e8b456a" },
                    },
                    Roubles = 30000,
                    Stash =
                    [
                        new KitItem { Tpl = "5448c12b4bdc2d02308b456f", Count = 3 }, new KitItem { Tpl = "5737201124597760fc4431f1", Count = 56 },
                        new KitItem { Tpl = "5755356824597772cb798962", Count = 2 }, new KitItem { Tpl = "544fb25a4bdc2dfb738b4567", Count = 2 },
                        new KitItem { Tpl = "5448fee04bdc2dbc018b4567", Count = 1 }, new KitItem { Tpl = "5448ff904bdc2d6f028b456e", Count = 2 },
                    ],
                },
            };
            File.WriteAllText(Path, JsonSerializer.Serialize(file, Options));
            Console.WriteLine("[ZeroMenuTime] Starting kit: wrote " + Path);
        }
        catch (Exception e)
        {
            Console.WriteLine("[ZeroMenuTime] Starting kit: the file could not be written: " + e.Message);
        }
    }

    /// <summary>
    /// The choice for a character of the given edition: keep the edition's gear, a kit from the
    /// file, or (both false and null) the mod's own small kit.
    /// </summary>
    public static (bool KeepEdition, KitSpec? Kit) For(string? edition)
    {
        try
        {
            if (!File.Exists(Path))
            {
                return (false, null);
            }
            var file = JsonSerializer.Deserialize<StartingKitFile>(File.ReadAllText(Path), Options);
            if (file == null)
            {
                return (false, null);
            }
            foreach (var pair in file.Editions ?? new())
            {
                if (pair.Value != null && string.Equals(pair.Key, edition, StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine("[ZeroMenuTime] Starting kit: the kit for edition '" + pair.Key + "'");
                    return (false, pair.Value);
                }
            }
            string mode = (file.Mode ?? "").Trim();
            if (mode.Equals("Edition", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("[ZeroMenuTime] Starting kit: the edition's own gear is kept");
                return (true, null);
            }
            if (mode.Equals("Custom", StringComparison.OrdinalIgnoreCase) && file.Custom != null)
            {
                Console.WriteLine("[ZeroMenuTime] Starting kit: the custom kit");
                return (false, file.Custom);
            }
        }
        catch (Exception e)
        {
            Console.WriteLine("[ZeroMenuTime] Starting kit: startingkit.json could not be read (" + e.Message + "); the default kit is given");
        }
        return (false, null);
    }
}
