using System.Diagnostics;
using System.Reflection;
using System.Runtime.Versioning;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Storage;
using CopyWords.Core.Models;
using CopyWords.Core.Services;
using CopyWords.Core.Services.Wrappers;
using CopyWords.Core.Validators;
using CopyWords.Core.ViewModels;
using CopyWords.MAUI.Navigation;
using CopyWords.MAUI.Services;
using CopyWords.Parsers;
using CopyWords.Parsers.Services;
using FluentValidation;
using Microsoft.Extensions.Logging;
#if DEBUG
using Microsoft.Maui.DevFlow.Agent;
#endif
using Syncfusion.Maui.Core.Hosting;
using Syncfusion.Maui.Toolkit.Hosting;

namespace CopyWords.MAUI;

public static class MauiProgram
{
    private static IServiceProvider _serviceProvider = default!;

    public static TService? GetService<TService>() where TService : class
    {
        try
        {
            return _serviceProvider?.GetService<TService>();
        }
        catch (ObjectDisposedException)
        {
            // Service provider has been disposed, likely due to app lifecycle
            return null;
        }
    }

    [SupportedOSPlatform("windows10.0.17763")]
    [SupportedOSPlatform("maccatalyst15.0")]
    [SupportedOSPlatform("android26.0")]
    public static MauiApp CreateMauiApp()
    {
        GlobalSettings globalSettings = ReadGlobalSettings();

        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureSyncfusionToolkit()
            .ConfigureSyncfusionCore()
            .UseMauiCommunityToolkit(options => options.SetShouldEnableSnackbarOnWindows(true))
            .UseMauiCommunityToolkitMediaElement(isAndroidForegroundServiceEnabled: false);

        if (!string.IsNullOrEmpty(globalSettings.SentryDsn))
        {
            builder.UseSentry(options =>
            {
                // The DSN is the only required setting.
                options.Dsn = globalSettings.SentryDsn;

                // Use debug mode if you want to see what the SDK is doing.
                // Debug messages are written to stdout with Console.Writeline,
                // and are viewable in your IDE's debug console or with 'adb logcat', etc.
                // This option is not recommended when deploying your application.
                options.Debug = true;

                // Other Sentry options can be set here.
                // By default, only HTTP client errors with a response code between 500 and 599 are captured as error events.
                // We do not want this - our own error handling will capture and log errors as needed.
                options.CaptureFailedRequests = false;
            });
        }

        builder.ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                fonts.AddFont("MaterialIconsOutlined-Regular.otf", "MaterialIconsOutlined-Regular");
                fonts.AddFont("MaterialIcons-Regular.ttf", "MaterialIcons-Regular");
            });

#if DEBUG
        builder.Logging.AddDebug();
        builder.AddMauiDevFlowAgent();
#endif
        // Proxies for .net classes which don't have interfaces
        builder.Services.AddSingleton<IShellService, ShellService>();
        builder.Services.AddSingleton<IFileIOService, FileIOService>();
        builder.Services.AddSingleton<IConnectivityService, ConnectivityService>();
        builder.Services.AddSingleton<IEmailService, EmailService>();
        builder.Services.AddSingleton<IAppThemeService, AppThemeService>();
        builder.Services.AddSingleton(Preferences.Default);
        builder.Services.AddSingleton(FolderPicker.Default);
        builder.Services.AddSingleton(FilePicker.Default);
        builder.Services.AddSingleton(DeviceInfo.Current);
        builder.Services.AddSingleton(FileSaver.Default);
        builder.Services.AddSingleton(Share.Default);

        builder.Services.AddSingleton<ISettingsService, SettingsService>();
        builder.Services.AddSingleton<ICopySelectedToClipboardService, CopySelectedToClipboardService>();
        builder.Services.AddSingleton<IDialogService, DialogService>();
        builder.Services.AddSingleton<ISnackbarService, SnackbarService>();
        builder.Services.AddSingleton<IClipboardService, ClipboardService>();
        builder.Services.AddSingleton<ILaunchDarklyService, LaunchDarklyService>();
        builder.Services.AddSingleton<IInstantTranslationService, InstantTranslationService>();
        builder.Services.AddSingleton<ITranslationRefreshState, TranslationRefreshState>();
        builder.Services.AddSingleton<ISaveImageFileService, SaveImageFileService>();
        builder.Services.AddSingleton<ISaveSoundFileService, SaveSoundFileService>();
        builder.Services.AddSingleton<INavigationHistory, NavigationHistory>();
#if ANDROID
        builder.Services.AddSingleton<AndroidBackNavigationCoordinator>();
        builder.Services.AddSingleton<IBackNavigationCoordinator>(services =>
            services.GetRequiredService<AndroidBackNavigationCoordinator>());
#else
        builder.Services.AddSingleton<IBackNavigationCoordinator, NullBackNavigationCoordinator>();
#endif
        builder.Services.AddSingleton<IBuildConfiguration, BuildConfiguration>();
        builder.Services.AddSingleton<IGlobalSettings>(globalSettings);
        builder.Services.AddSingleton<IImageSharpWrapper, ImageSharpWrapper>();
        builder.Services.AddSingleton<IAnkiDroidService, AnkiDroidService>();
        builder.Services.AddSingleton<IAnkiContentApi, AnkiContentApiWrapper>();
        builder.Services.AddSingleton(AppInfo.Current);

        builder.Services.AddSingleton<IDDOPageParser, DDOPageParser>();
        builder.Services.AddSingleton<ISpanishDictPageParser, SpanishDictPageParser>();
        builder.Services.AddTransient<ILookUpWord, LookUpWord>();

        builder.Services.AddHttpClient<ITranslationsService, TranslationsService>();
        builder.Services.AddHttpClient<IFileDownloader, FileDownloader>();
        builder.Services.AddHttpClient<IUpdateService, UpdateService>();
        builder.Services.AddHttpClient<IFileDownloaderService, FileDownloaderService>();
        builder.Services.AddHttpClient<IAnkiConnectService, AnkiConnectService>();
        builder.Services.AddHttpClient<ISuggestionsService, SuggestionsService>();

        // ViewModels that need explicit disposal control
        builder.Services.AddTransient<MainWindowViewModel>();
        builder.Services.AddTransient<MainViewModel>();

        // Page ViewModels (typically Transient unless they need shared state)
        builder.Services.AddTransient<IWordViewModel, WordViewModel>();
        builder.Services.AddTransient<SettingsViewModel>();
        builder.Services.AddTransient<HistoryPageViewModel>();

        // App-level ViewModels
        builder.Services.AddSingleton<GetUpdateViewModel>();

        builder.Services.AddScoped<IValidator<SettingsViewModel>, SettingsViewModelValidator>();
        builder.Services.AddScoped<IValidator<AnkiNote>, AnkiNoteValidator>();

        var app = builder.Build();

        _serviceProvider = app.Services; // store service provider reference

        return app;
    }

    private static GlobalSettings ReadGlobalSettings()
    {
        GlobalSettings? globalSettings = null;

        var a = Assembly.GetExecutingAssembly();

        using var streamLocalFile = a.GetManifestResourceStream("CopyWords.MAUI.appsettings.Local.json");
        if (streamLocalFile != null)
        {
            streamLocalFile.Position = 0;
            globalSettings = System.Text.Json.JsonSerializer.Deserialize<GlobalSettings>(streamLocalFile);
        }

        if (globalSettings == null)
        {
            using var stream = a.GetManifestResourceStream("CopyWords.MAUI.appsettings.json");
            if (stream != null)
            {
                stream.Position = 0;
                globalSettings = System.Text.Json.JsonSerializer.Deserialize<GlobalSettings>(stream);
            }
        }

        if (globalSettings == null)
        {
            throw new Exception("Cannot deserialize CopyWords.MAUI.appsettings.json.");
        }

        ValidateGlobalSettings(globalSettings);

        return globalSettings;
    }

    private static void ValidateGlobalSettings(GlobalSettings settings)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(settings.TranslatorAppUrl))
        {
            errors.Add("TranslatorAppUrl must be defined in appsettings.");
        }

        if (string.IsNullOrWhiteSpace(settings.TranslatorAppRequestCode))
        {
            errors.Add("TranslatorAppRequestCode must be defined in appsettings.");
        }

        if (errors.Count > 0)
        {
            throw new InvalidOperationException(
                $"Invalid application settings:{Environment.NewLine}{string.Join(Environment.NewLine, errors)}");
        }
    }
}
