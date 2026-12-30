using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using BonfireCore.Models;
using static BonfireCore.Models.GameProfile;

namespace SL2Bonfire;

public partial class MainWindow : Window
{
    private static readonly string Root = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SL2Bonfire-Rekindled");
    private readonly string[] _profiles = [];
    private readonly Dictionary<CharacterSlot, TextBox> _names = new();
    private GameProfile _game = new();
    private string? _saves;
    private bool IsRaw => Raw.IsChecked == true;
    private string Workspace => Path.Combine(Root, _game.GameTitle);
    private string Unpacked => Path.Combine(Workspace, IsRaw ? "raw" : "unpacked");
    private string Packed => Path.Combine(Workspace, "packed");
    private bool Supports(ActionsEnum action) => _game.AvailableActions.Contains((int)action);

    public MainWindow()
    {
        InitializeComponent();
        var version = typeof(App).Assembly.GetName().Version;
        Title = $"SL2Bonfire-Rekindled v{version?.ToString(3)}";
        Closing += (_, e) => e.Cancel = !Editor.IsEnabled;
        try
        {
            _profiles = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "profiles"), "*.bin")
                .Order(StringComparer.Ordinal).ToArray();
            Profiles.ItemsSource = _profiles.Select(Path.GetFileNameWithoutExtension).ToArray();
            if (_profiles.Length == 0) Status.Text = "No game profiles found.";
            else Profiles.SelectedIndex = 0;
        }
        catch (Exception ex) { Status.Text = ex.Message; }
    }

    private void SelectProfile(object? sender, SelectionChangedEventArgs e)
    {
        Actions.IsEnabled = false;
        ClearEdits();
        if (Profiles.SelectedIndex < 0) return;
        try
        {
            _game = new GameProfile();
            _game.LoadProfile(_profiles[Profiles.SelectedIndex]);
            Status.Text = _game.Reporter.Message;
            if (!_game.IsValid) return;
            Unicode.IsChecked = true;
            Raw.IsChecked = false;
            Raw.IsVisible = Supports(ActionsEnum.Deencrypting);
            _saves = OperatingSystem.IsWindows() && Directory.Exists(_game.SaveFolderPath)
                ? _game.SaveFolderPath : null;
            Saves.IsEnabled = _saves != null;
            Actions.IsEnabled = true;
            Status.Text = "Unpack an SL2 file or load the existing workspace.";
        }
        catch (Exception ex) { Status.Text = ex.Message; }
    }

    private void ClearEdits()
    {
        _names.Clear();
        Slots.Children.Clear();
        Ownership.IsVisible = Characters.IsVisible = false;
        NewId.Text = "";
    }

    private void RawChanged(object? sender, RoutedEventArgs e)
    {
        ClearEdits();
        Status.Text = IsRaw ? "Raw mode uses a separate folder. Encryption and editing are off."
            : "Load unpacked files to edit them.";
    }

    private void ShowEdits()
    {
        ClearEdits();
        if (IsRaw) return;
        if (Supports(ActionsEnum.ResigningSaveFile))
        {
            CurrentId.Text = $"Current ID   {_game.GetSteamId64()}";
            Ownership.IsVisible = true;
            ResignButton.IsEnabled = false;
        }
        foreach (var slot in _game.CharacterSlots.Where(s => s.IsOccupied))
        {
            var field = new TextBox
            {
                Text = slot.CharacterName, MaxLength = _game.MaxCharacterNameLength!.Value,
                Margin = new Avalonia.Thickness(0, 0, 10, 8)
            };
            _names.Add(slot, field);
            Slots.Children.Add(new StackPanel
            {
                Spacing = 4,
                Children = { new TextBlock { Text = $"Slot {slot.ID:00}" }, field }
            });
        }
        Characters.IsVisible = _names.Count > 0;
    }

    private void ValidateId(object? sender, TextChangedEventArgs e) =>
        ResignButton.IsEnabled = NewId.Text is { Length: 17 } id && id.All(char.IsAsciiDigit);

    private async Task Run(Func<Task<bool>>? operation = null)
    {
        Editor.IsEnabled = false;
        Status.Text = "Working…";
        _game.IsUnicode = Unicode.IsChecked == true;
        var folder = Unpacked;
        var raw = IsRaw;
        try
        {
            Status.Text = await Task.Run(async () =>
            {
                if (operation != null && !await operation())
                    throw new InvalidDataException(_game.Reporter.Message);
                var message = _game.Reporter.Message;
                if (!_game.LoadEntries(folder)) throw new InvalidDataException(_game.Reporter.Message);
                if (!raw && Supports(ActionsEnum.CharacterRenaming)) _game.GetCharacterSlots();
                return operation == null ? _game.Reporter.Message : message;
            });
            Unicode.IsChecked = _game.IsUnicode;
            ShowEdits();
        }
        catch (Exception ex)
        {
            ClearEdits();
            Status.Text = $"Could not finish. {ex.Message}";
        }
        finally { Editor.IsEnabled = true; }
    }

    private async void Unpack(object? sender, RoutedEventArgs e)
    {
        try
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Choose a save",
                SuggestedStartLocation = _saves == null ? null : await StorageProvider.TryGetFolderFromPathAsync(_saves),
                FileTypeFilter = [new FilePickerFileType("SL2 saves") { Patterns = ["*.sl2", "*.SL2"] }, FilePickerFileTypes.All]
            });
            if (files.Count == 0) return;
            var path = files[0].TryGetLocalPath() ?? throw new IOException("Please select a local file.");
            _saves = Path.GetDirectoryName(path);
            Saves.IsEnabled = _saves != null;
            var folder = Unpacked;
            var decrypt = Supports(ActionsEnum.Deencrypting) && !IsRaw;
            await Run(() => Task.FromResult(_game.Unpack(path, folder, decrypt)));
        }
        catch (Exception ex) { Status.Text = ex.Message; }
    }

    private async void LoadFiles(object? sender, RoutedEventArgs e) => await Run();

    private async void Pack(object? sender, RoutedEventArgs e)
    {
        var input = Unpacked;
        var output = Packed;
        var encrypt = Supports(ActionsEnum.Deencrypting) && !IsRaw;
        await Run(() => Task.FromResult(_game.LoadEntries(input) && _game.Pack(output, encrypt)));
    }

    private async void Resign(object? sender, RoutedEventArgs e)
    {
        var id = NewId.Text!;
        var folder = Unpacked;
        await Run(() => _game.PatchSteamIdInUnpackedFiles(id, folder));
    }

    private async void Rename(object? sender, RoutedEventArgs e)
    {
        var folder = Unpacked;
        var updated = _game.CharacterSlots.Select(s => new CharacterSlot(s.ID, s.IsOccupied, s.Offset)
        {
            CharacterName = s.IsOccupied ? _names[s].Text ?? "" : s.CharacterName
        }).ToArray();
        if (updated.Any(s => s.IsOccupied && string.IsNullOrWhiteSpace(s.CharacterName)))
        {
            Status.Text = "Enter a name for each occupied slot.";
            return;
        }
        await Run(() => _game.ChangeCharactersNames(updated, folder));
    }

    private async Task OpenFolder(string path)
    {
        try
        {
            if (!await Launcher.LaunchDirectoryInfoAsync(Directory.CreateDirectory(path)))
                Status.Text = path;
        }
        catch (Exception ex) { Status.Text = ex.Message; }
    }

    private async void OpenWorkspace(object? sender, RoutedEventArgs e) => await OpenFolder(Workspace);
    private async void OpenUnpacked(object? sender, RoutedEventArgs e) => await OpenFolder(Unpacked);
    private async void OpenPacked(object? sender, RoutedEventArgs e) => await OpenFolder(Packed);
    private async void OpenSaves(object? sender, RoutedEventArgs e) => await OpenFolder(_saves!);
}
