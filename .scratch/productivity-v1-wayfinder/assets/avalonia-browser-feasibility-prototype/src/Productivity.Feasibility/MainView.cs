using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Productivity.Feasibility;

public sealed partial class MainView : UserControl
{
    private static readonly SolidColorBrush Ink = new(Color.Parse("#17263D"));
    private static readonly SolidColorBrush Canvas = new(Color.Parse("#F4F0E8"));
    private static readonly SolidColorBrush Paper = new(Color.Parse("#FFFDF8"));
    private static readonly SolidColorBrush FocusBrush = new(Color.Parse("#175C82"));
    private static readonly SolidColorBrush Evergreen = new(Color.Parse("#237257"));
    private static readonly SolidColorBrush Amber = new(Color.Parse("#C77A20"));

    private readonly ObservableCollection<string> _entries = [];
    private readonly TextBox _capture = new() { PlaceholderText = "What has your attention?", MinHeight = 52 };
    private readonly TextBox _textProbe = new()
    {
        Text = "Grüße · Ελληνικά · 日本語 · العربية · 👩🏽‍💻",
        AcceptsReturn = true,
        MinHeight = 74,
        TextWrapping = TextWrapping.Wrap
    };
    private readonly ListBox _entryList;
    private readonly TextBlock _journeyStatus = StatusText("Ready for an offline capture.");
    private readonly TextBox _technicalStatus = new()
    {
        Text = "Run each probe and retain the output. This field is read-only but selectable for copying.",
        IsReadOnly = true,
        AcceptsReturn = true,
        MinHeight = 120,
        TextWrapping = TextWrapping.Wrap,
        Foreground = Ink
    };
    private readonly TextBlock _startupStatus = StatusText("Measuring usable launch…");
    private readonly Grid _journeyGrid = new();
    private readonly Border _captureCard;
    private readonly Border _planCard;
    private bool _loaded;

    public MainView()
    {
        Background = Canvas;
        _entryList = new ListBox { ItemsSource = _entries, MinHeight = 92 };
        AutomationProperties.SetName(_capture, "Quick capture text");
        AutomationProperties.SetHelpText(_capture, "Saves an Inbox Entry to IndexedDB without synchronization.");
        AutomationProperties.SetName(_textProbe, "International text and input method probe");
        AutomationProperties.SetName(_entryList, "Durably saved Inbox Entries");

        _captureCard = Card("CAPTURE → EXECUTE", BuildCaptureJourney());
        _planCard = Card("PLAN → REVIEW", BuildPlanningJourney());
        _journeyGrid.ColumnDefinitions = new ColumnDefinitions("*,*");
        _journeyGrid.RowDefinitions = new RowDefinitions("Auto,Auto");
        _journeyGrid.ColumnSpacing = 16;
        _journeyGrid.RowSpacing = 16;
        _journeyGrid.Children.Add(_captureCard);
        _journeyGrid.Children.Add(_planCard);
        Grid.SetColumn(_planCard, 1);

        var content = new StackPanel
        {
            Spacing = 18,
            Margin = new Thickness(20),
            Children =
            {
                BuildHeader(),
                _startupStatus,
                _journeyGrid,
                Card("BROWSER FEASIBILITY LAB", BuildTechnicalProbe()),
                BuildGateNote()
            }
        };

        Content = new ScrollViewer { Content = content };
        SizeChanged += (_, _) => ApplyResponsiveLayout(Bounds.Width);
        AttachedToVisualTree += async (_, _) => await InitializeAsync();
    }

    private Control BuildHeader()
    {
        var title = new TextBlock
        {
            Text = "MESSY DAY / FEASIBILITY PROBE",
            FontSize = 30,
            FontWeight = FontWeight.Bold,
            Foreground = Ink,
            TextWrapping = TextWrapping.Wrap
        };
        AutomationProperties.SetHeadingLevel(title, 1);

        return new StackPanel
        {
            Spacing = 5,
            Children =
            {
                new TextBlock { Text = "AVALONIA BROWSER · THROWAWAY EVIDENCE", Foreground = FocusBrush, FontWeight = FontWeight.SemiBold },
                title,
                new TextBlock
                {
                    Text = "One integrated slice exercises local capture, planning, completion, review, durable browser state and reconnect catch-up.",
                    FontSize = 16,
                    Foreground = Ink,
                    TextWrapping = TextWrapping.Wrap
                }
            }
        };
    }

    private Control BuildCaptureJourney()
    {
        var save = ActionButton("Save Inbox Entry offline", FocusBrush);
        save.Click += async (_, _) => await SaveCaptureAsync();

        var complete = ActionButton("Complete Current Action", Evergreen);
        complete.Click += async (_, _) =>
        {
            var watch = Stopwatch.StartNew();
            _journeyStatus.Text = "Input feedback visible; committing completion locally…";
            var duration = await PersistAsync();
            _journeyStatus.Text = $"Current Action completed. feedback={watch.Elapsed.TotalMilliseconds:F1} ms; IndexedDB={duration:F1} ms";
        };

        return new StackPanel
        {
            Spacing = 10,
            Children =
            {
                new TextBlock { Text = "Quick capture", FontSize = 22, FontWeight = FontWeight.Bold, Foreground = Ink },
                _capture,
                save,
                new TextBlock { Text = "Current Action", FontWeight = FontWeight.SemiBold, Foreground = FocusBrush },
                new TextBlock { Text = "Draft the feasibility verdict", FontSize = 20, TextWrapping = TextWrapping.Wrap },
                new TextBlock { Text = "18:42 elapsed · one current Action", Foreground = Ink },
                complete,
                _journeyStatus,
                new TextBlock { Text = "Saved Inbox Entries", FontWeight = FontWeight.SemiBold },
                _entryList
            }
        };
    }

    private Control BuildPlanningJourney()
    {
        var confirm = ActionButton("Confirm Daily Plan", FocusBrush);
        confirm.Click += async (_, _) =>
        {
            var watch = Stopwatch.StartNew();
            _journeyStatus.Text = "Plan confirmation visible; saving locally…";
            var duration = await PersistAsync();
            _journeyStatus.Text = $"Daily Plan confirmed locally in {watch.Elapsed.TotalMilliseconds:F1} ms (IndexedDB {duration:F1} ms).";
        };

        var review = ActionButton("Return unfinished Action to pool", Amber);
        review.Click += async (_, _) =>
        {
            var duration = await PersistAsync();
            _journeyStatus.Text = $"Daily Review choice retained locally in {duration:F1} ms; synchronization was not consulted.";
        };

        return new StackPanel
        {
            Spacing = 10,
            Children =
            {
                new TextBlock { Text = "Today · 4h 20m available", FontSize = 22, FontWeight = FontWeight.Bold, Foreground = Ink },
                PlanLine("09:00", "Write gate evidence", "45m · high importance"),
                PlanLine("10:00", "Test offline relaunch", "30m · computer"),
                PlanLine("11:00", "Capacity conflict", "20m over · explicit choice", Amber),
                confirm,
                new Separator(),
                new TextBlock { Text = "Daily Review", FontSize = 22, FontWeight = FontWeight.Bold, Foreground = Ink },
                new TextBlock { Text = "Test phone text entry remains unfinished.", TextWrapping = TextWrapping.Wrap },
                review,
                new TextBlock { Text = "International text / IME", FontWeight = FontWeight.SemiBold },
                _textProbe,
                new TextBlock { Text = "Try selection, clipboard, dead keys, composition, 200% text and an on-screen keyboard.", TextWrapping = TextWrapping.Wrap }
            }
        };
    }

    private Control BuildTechnicalProbe()
    {
        var capabilities = ActionButton("Inspect PWA + accessibility capabilities", FocusBrush);
        capabilities.Click += async (_, _) => await RunAsync("Capability inspection", ProbeServices.Current.InspectCapabilitiesAsync);

        var frames = ActionButton("Measure 60 fps budget", FocusBrush);
        frames.Click += async (_, _) => await RunAsync("Frame measurement", ProbeServices.Current.MeasureFramesAsync);

        var resources = ActionButton("Measure transfer + memory", FocusBrush);
        resources.Click += async (_, _) => await RunAsync("Transfer and memory measurement", ProbeServices.Current.MeasureTransferAndMemoryAsync);

        var signalR = ActionButton("Run SignalR reconnect + catch-up", FocusBrush);
        signalR.Click += async (_, _) =>
        {
            _technicalStatus.Text = "SignalR probe starting…";
            try
            {
                _technicalStatus.Text = await ProbeServices.Current.RunSignalRProbeAsync(
                    message => _technicalStatus.Text = message);
            }
            catch (Exception exception)
            {
                _technicalStatus.Text = $"SignalR probe failed: {exception.Message}";
            }
        };

        var notification = ActionButton("Show locally generated notification", FocusBrush);
        notification.Click += async (_, _) => await RunAsync("Notification", ProbeServices.Current.ShowNotificationAsync);

        var update = ActionButton("Activate waiting safe update", Amber);
        update.Click += async (_, _) => await RunAsync("Update activation", ProbeServices.Current.ActivateUpdateAsync);

        var manual = ActionButton("Show manual test checklist", Amber);
        manual.Click += async (_, _) => await RunAsync("Manual test checklist", ProbeServices.Current.ShowManualChecklistAsync);

        AutomationProperties.SetLiveSetting(_technicalStatus, AutomationLiveSetting.Polite);

        return new StackPanel
        {
            Spacing = 10,
            Children =
            {
                new WrapPanel
                {
                    Orientation = Orientation.Horizontal,
                    ItemHeight = 52,
                    Children = { capabilities, frames, resources, signalR, notification, update, manual }
                },
                _technicalStatus,
                new TextBlock
                {
                    Text = "Durability proof: save an Entry, reload, then force-close the installed PWA after another save and cold-launch offline. Update proof: deploy with a new service-worker cache version, verify the old version remains active until this button is used, then verify data remains.",
                    TextWrapping = TextWrapping.Wrap
                }
            }
        };
    }

    private static Control BuildGateNote() => new Border
    {
        Background = new SolidColorBrush(Color.Parse("#F4D7A8")),
        BorderBrush = Ink,
        BorderThickness = new Thickness(2),
        Padding = new Thickness(14),
        Child = new TextBlock
        {
            Text = "Gate rule: every requirement must pass on a representative Android phone and Linux laptop. One unsupported requirement fails Avalonia for the v1 PWA; the platform-neutral C# core remains valid.",
            Foreground = Ink,
            FontWeight = FontWeight.SemiBold,
            TextWrapping = TextWrapping.Wrap
        }
    };

    private async Task InitializeAsync()
    {
        if (_loaded)
        {
            return;
        }

        _loaded = true;
        try
        {
            var json = await ProbeServices.Current.LoadSnapshotAsync();
            if (!string.IsNullOrWhiteSpace(json))
            {
                var snapshot = JsonSerializer.Deserialize(json, ProbeJsonContext.Default.ProbeSnapshot);
                if (snapshot is not null)
                {
                    foreach (var entry in snapshot.Entries)
                    {
                        _entries.Add(entry);
                    }
                }
            }

            var usable = await ProbeServices.Current.MarkUsableAsync();
            _startupStatus.Text = $"Avalonia usable at {usable:F0} ms from navigation. ADR 0006: warm ≤1000 ms, cold offline ≤2000 ms.";
        }
        catch (Exception exception)
        {
            _startupStatus.Text = $"Startup/storage initialization failed: {exception.Message}";
        }
    }

    private async Task SaveCaptureAsync()
    {
        if (string.IsNullOrWhiteSpace(_capture.Text))
        {
            _journeyStatus.Text = "Enter capture text first.";
            return;
        }

        var watch = Stopwatch.StartNew();
        var text = _capture.Text.Trim();
        _entries.Insert(0, text);
        _capture.Text = string.Empty;
        _journeyStatus.Text = $"Input feedback visible at {watch.Elapsed.TotalMilliseconds:F1} ms; committing to IndexedDB…";
        var duration = await PersistAsync();
        _journeyStatus.Text = $"Saved “{text}” locally in {watch.Elapsed.TotalMilliseconds:F1} ms (IndexedDB {duration:F1} ms).";
    }

    private Task<double> PersistAsync()
    {
        var json = JsonSerializer.Serialize(
            new ProbeSnapshot([.. _entries], DateTimeOffset.UtcNow),
            ProbeJsonContext.Default.ProbeSnapshot);
        return ProbeServices.Current.SaveSnapshotAsync(json);
    }

    private async Task RunAsync(string name, Func<Task<string>> probe)
    {
        _technicalStatus.Text = $"{name} running…";
        try
        {
            _technicalStatus.Text = await probe();
        }
        catch (Exception exception)
        {
            _technicalStatus.Text = $"{name} failed: {exception.Message}";
        }
    }

    private void ApplyResponsiveLayout(double width)
    {
        var phone = width < 760;
        _journeyGrid.ColumnDefinitions = phone ? new ColumnDefinitions("*") : new ColumnDefinitions("*,*");
        Grid.SetColumn(_captureCard, 0);
        Grid.SetRow(_captureCard, 0);
        Grid.SetColumn(_planCard, phone ? 0 : 1);
        Grid.SetRow(_planCard, phone ? 1 : 0);
    }

    private static Border Card(string eyebrow, Control child) => new()
    {
        Background = Paper,
        BorderBrush = Ink,
        BorderThickness = new Thickness(2),
        Padding = new Thickness(16),
        Child = new StackPanel
        {
            Spacing = 12,
            Children =
            {
                new TextBlock { Text = eyebrow, Foreground = FocusBrush, FontWeight = FontWeight.Bold },
                child
            }
        }
    };

    private static Button ActionButton(string text, IBrush background)
    {
        var button = new Button
        {
            Content = text,
            Background = background,
            Foreground = Brushes.White,
            MinHeight = 48,
            MinWidth = 180,
            Padding = new Thickness(14, 8),
            Margin = new Thickness(0, 0, 8, 8),
            HorizontalContentAlignment = HorizontalAlignment.Center
        };
        AutomationProperties.SetName(button, text);
        return button;
    }

    private static Border PlanLine(string time, string title, string detail, IBrush? accent = null) => new()
    {
        BorderBrush = accent ?? Ink,
        BorderThickness = new Thickness(0, 0, 0, 2),
        Padding = new Thickness(4, 8),
        Child = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("70,*"),
            Children =
            {
                new TextBlock { Text = time, FontWeight = FontWeight.Bold },
                new StackPanel
                {
                    Spacing = 2,
                    Children =
                    {
                        new TextBlock { Text = title, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap },
                        new TextBlock { Text = detail, Foreground = accent ?? Ink, TextWrapping = TextWrapping.Wrap }
                    }
                }.AtColumn(1)
            }
        }
    };

    private static TextBlock StatusText(string text)
    {
        var block = new TextBlock
        {
            Text = text,
            Foreground = Ink,
            TextWrapping = TextWrapping.Wrap,
            FontFamily = FontFamily.Default
        };
        AutomationProperties.SetLiveSetting(block, AutomationLiveSetting.Polite);
        return block;
    }

    private sealed record ProbeSnapshot(List<string> Entries, DateTimeOffset SavedAt);

    [JsonSerializable(typeof(ProbeSnapshot))]
    private sealed partial class ProbeJsonContext : JsonSerializerContext;
}

internal static class GridExtensions
{
    public static T AtColumn<T>(this T control, int column) where T : Control
    {
        Grid.SetColumn(control, column);
        return control;
    }
}
