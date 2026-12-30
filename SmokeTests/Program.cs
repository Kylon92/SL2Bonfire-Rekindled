using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using BonfireCore.Models;
using BonfireCore.Models.BND4;
using SL2Bonfire;

static void Check(bool success, string message)
{
    if (!success) throw new Exception(message);
}

if (args.Contains("--require-aot"))
    Check(!System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported, "Expected native smoke tests");

var root = Directory.CreateTempSubdirectory("bonfire-").FullName;
try
{
    var profiles = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "profiles"), "*.bin");
    Check(profiles.Length == 5, "Missing bundled profiles");
    foreach (var path in profiles)
    {
        var game = new GameProfile();
        game.LoadProfile(path);
        Check(game.IsValid, path);
        var input = Path.Combine(root, game.GameTitle);
        Directory.CreateDirectory(input);
        for (var i = 11; i >= 0; i--)
            File.WriteAllBytes(Path.Combine(input, $"USER_DATA{i:00}"), [(byte)i, 123, 42]);

        foreach (var unicode in new[] { true, false })
        {
            game.IsUnicode = unicode;
            var encrypted = game.SaveEncryptionKey != null;
            var packed = Path.Combine(input, "packed");
            var output = Path.Combine(input, "unpacked");
            Check(game.LoadEntries(input) && game.Pack(packed, encrypted), game.Reporter.Message);
            Check(game.Unpack(Path.Combine(packed, game.FileName), output, encrypted), game.Reporter.Message);
            Check(game.IsUnicode == unicode && game.Bnd4.Entries.Length == 12, "Invalid archive");
            for (var i = 0; i < 12; i++)
            {
                var name = $"USER_DATA{i:00}";
                Check(game.Bnd4.Entries[i].EntryName == name, "Entry order changed");
                Check(File.ReadAllBytes(Path.Combine(output, name)).SequenceEqual(File.ReadAllBytes(Path.Combine(input, name))), name);
            }
        }
        Console.WriteLine($"Passed archive round trips for {game.GameTitle}");
    }

    var editor = new GameProfile();
    editor.LoadProfile(profiles.Single(p => Path.GetFileName(p).StartsWith("Elden Ring")));
    var edits = Directory.CreateDirectory(Path.Combine(root, "editing")).FullName;
    var character = new byte[128];
    var metadata = new byte[13000];
    var encodedName = System.Text.Encoding.Unicode.GetBytes("Ash");
    encodedName.CopyTo(character, 8);
    encodedName.CopyTo(metadata, editor.SlotsDataOffset!.Value);
    metadata[editor.SlotsOccupancyOffset!.Value] = 1;
    BitConverter.GetBytes(76561198000000000L).CopyTo(metadata, editor.SteamIdOffsetInUserDataFile!.Value);
    for (var i = 0; i <= 10; i++)
        File.WriteAllBytes(Path.Combine(edits, $"USER_DATA{i:00}"), i switch
        {
            0 => character, 10 => metadata, _ => new byte[128]
        });
    Check(editor.LoadEntries(edits), "Load failed");
    editor.GetCharacterSlots();
    var slots = editor.CharacterSlots.ToArray();
    Check(slots[0].CharacterName == "Ash", "Incorrect slot");
    slots[0] = new CharacterSlot(1, true, slots[0].Offset) { CharacterName = "Ember" };
    Check(editor.ChangeCharactersNames(slots, edits).GetAwaiter().GetResult(), "Rename failed");
    Check(editor.LoadEntries(edits), "Reload failed");
    editor.GetCharacterSlots();
    Check(editor.CharacterSlots[0].CharacterName == "Ember", "Name did not persist");
    const string id = "76561198000000001";
    Check(editor.PatchSteamIdInUnpackedFiles(id, edits).GetAwaiter().GetResult(), "Resign failed");
    Check(editor.LoadEntries(edits) && editor.GetSteamId64() == id, "ID did not persist");
    Console.WriteLine("Passed name and SteamID edits");

    var destination = Directory.CreateDirectory(Path.Combine(root, "existing")).FullName;
    File.WriteAllText(Path.Combine(destination, "original"), "keep");
    var bad = Path.Combine(root, "invalid.sl2");
    foreach (var name in new[] { "../outside", @"..\outside", "/absolute" })
    {
        new Bnd4File { Entries = [new Bnd4Entry(name, [42])] }.SaveSl2File(bad);
        try
        {
            new GameProfile().Unpack(bad, destination, false);
            throw new Exception("Unsafe path accepted");
        }
        catch (InvalidDataException) { }
        Check(File.ReadAllText(Path.Combine(destination, "original")) == "keep", "Workspace lost");
    }
    Console.WriteLine("Passed unsafe path and workspace preservation checks");

    AppBuilder.Configure<App>().UseHeadless(new AvaloniaHeadlessPlatformOptions()).SetupWithoutStarting();
    var window = new MainWindow();
    window.Show();
    Check(window.Title?.StartsWith("SL2Bonfire-Rekindled v") == true, "Missing product name or version");
    var selector = window.FindControl<ComboBox>("Profiles")!;
    Check(selector.ItemCount == profiles.Length, "Missing profile choices");
    for (var i = 0; i < selector.ItemCount; i++)
    {
        selector.SelectedIndex = i;
        Check(window.FindControl<StackPanel>("Actions")!.IsEnabled, "Profile selection failed");
    }
    window.Close();
    Console.WriteLine("Passed headless window and profile selection checks");
}
finally { Directory.Delete(root, true); }
