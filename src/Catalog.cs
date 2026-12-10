using System;
using System.Collections.Generic;
using Microsoft.Win32;

namespace LeanWin
{
    /// <summary>
    /// The curated list of every change LeanWin can make. Rules for contributing:
    ///  - Never touch Defender, Firewall, Windows Update, RPC, Event Log or audio/network core services.
    ///  - Every tweak must be reversible (registry value, service start mode, task state, or command).
    ///  - Mark anything that can break a visible feature as Moderate or Advanced.
    /// </summary>
    public static class Catalog
    {
        public static readonly List<Tweak> All = Build();

        public const string Privacy = "Privacy";
        public const string Explorer = "Explorer & usability";
        public const string Performance = "Performance";
        public const string Services = "Services";
        public const string Tasks = "Scheduled tasks";
        public const string Bloatware = "Bloatware";

        public static List<Tweak> Build()
        {
            List<Tweak> t = new List<Tweak>();

            AddPrivacy(t);
            AddExplorer(t);
            AddPerformance(t);
            AddServices(t);
            AddTasks(t);
            AddBloatware(t);

            return t;
        }

        // ---------------------------------------------------------------- privacy

        private static void AddPrivacy(List<Tweak> t)
        {
            t.Add(Reg("telemetry", Privacy,
                "Limit telemetry to security-only",
                "Sets the Windows diagnostic data policy to the minimum level (Security). Windows still sends the small amount of data Microsoft requires, but optional telemetry is off.",
                RiskLevel.Safe, true,
                Dw(RegistryHive.LocalMachine,
                    "SOFTWARE\\Policies\\Microsoft\\Windows\\DataCollection", "AllowTelemetry", 0)));

            t.Add(Reg("feedback-prompts", Privacy,
                "Stop feedback prompts and surveys",
                "Turns off the Windows Feedback Hub prompts and the periodic 'How likely are you to recommend Windows' surveys.",
                RiskLevel.Safe, true,
                Dw(RegistryHive.CurrentUser, "Software\\Microsoft\\Siuf\\Rules", "NumberOfSIUFInPeriod", 0),
                Dw(RegistryHive.LocalMachine,
                    "SOFTWARE\\Policies\\Microsoft\\Windows\\DataCollection", "DoNotShowFeedbackNotifications", 1)));

            t.Add(Reg("advertising-id", Privacy,
                "Disable the advertising ID",
                "Stops apps from using a per-user advertising identifier to personalise ads. Does not block ads, just tracking.",
                RiskLevel.Safe, true,
                Dw(RegistryHive.CurrentUser,
                    "Software\\Microsoft\\Windows\\CurrentVersion\\AdvertisingInfo", "Enabled", 0),
                Dw(RegistryHive.LocalMachine,
                    "SOFTWARE\\Policies\\Microsoft\\Windows\\AdvertisingInfo", "DisabledByGroupPolicy", 1)));

            t.Add(Reg("activity-feed", Privacy,
                "Turn off activity history",
                "Stops Windows collecting and uploading the timeline of apps and documents you use, and stops publishing activities to your Microsoft account.",
                RiskLevel.Safe, true,
                Dw(RegistryHive.LocalMachine,
                    "SOFTWARE\\Policies\\Microsoft\\Windows\\System", "EnableActivityFeed", 0),
                Dw(RegistryHive.LocalMachine,
                    "SOFTWARE\\Policies\\Microsoft\\Windows\\System", "PublishUserActivities", 0),
                Dw(RegistryHive.LocalMachine,
                    "SOFTWARE\\Policies\\Microsoft\\Windows\\System", "UploadUserActivities", 0)));

            t.Add(Reg("tailored-experiences", Privacy,
                "Disable tailored experiences",
                "Stops Windows using your diagnostic data to show personalised tips, ads and recommendations.",
                RiskLevel.Safe, true,
                Dw(RegistryHive.CurrentUser,
                    "Software\\Microsoft\\Windows\\CurrentVersion\\Privacy",
                    "TailoredExperiencesWithDiagnosticDataEnabled", 0)));

            t.Add(Reg("suggested-content", Privacy,
                "Disable suggested and promoted content",
                "Stops Windows from silently installing promoted apps and showing 'suggestions' in Start, Settings, the lock screen and the taskbar.",
                RiskLevel.Safe, true,
                Dw(RegistryHive.CurrentUser,
                    "Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "SilentInstalledAppsEnabled", 0),
                Dw(RegistryHive.CurrentUser,
                    "Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "SystemPaneSuggestionsEnabled", 0),
                Dw(RegistryHive.CurrentUser,
                    "Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "PreInstalledAppsEnabled", 0),
                Dw(RegistryHive.CurrentUser,
                    "Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "OemPreInstalledAppsEnabled", 0),
                Dw(RegistryHive.CurrentUser,
                    "Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "RotatingLockScreenOverlayEnabled", 0),
                Dw(RegistryHive.CurrentUser,
                    "Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "SoftLandingEnabled", 0),
                Dw(RegistryHive.CurrentUser,
                    "Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "SubscribedContentEnabled", 0),
                Dw(RegistryHive.CurrentUser,
                    "Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "SubscribedContent-338387Enabled", 0),
                Dw(RegistryHive.CurrentUser,
                    "Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "SubscribedContent-338388Enabled", 0),
                Dw(RegistryHive.CurrentUser,
                    "Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "SubscribedContent-338389Enabled", 0),
                Dw(RegistryHive.CurrentUser,
                    "Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "SubscribedContent-338393Enabled", 0),
                Dw(RegistryHive.CurrentUser,
                    "Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "SubscribedContent-353696Enabled", 0)));

            t.Add(Reg("consumer-features", Privacy,
                "Disable Windows consumer features",
                "Applies the 'no consumer experience' policies so Windows stops downloading suggested apps, tips and soft-landing content.",
                RiskLevel.Safe, true,
                Dw(RegistryHive.LocalMachine,
                    "SOFTWARE\\Policies\\Microsoft\\Windows\\CloudContent", "DisableWindowsConsumerFeatures", 1),
                Dw(RegistryHive.LocalMachine,
                    "SOFTWARE\\Policies\\Microsoft\\Windows\\CloudContent", "DisableSoftLanding", 1)));

            t.Add(Reg("search-web-results", Privacy,
                "Disable web results in Start search",
                "Makes Start menu and taskbar search local-only: no Bing results, no web suggestions. Start search keeps working for installed apps and files.",
                RiskLevel.Safe, true,
                Dw(RegistryHive.LocalMachine,
                    "SOFTWARE\\Policies\\Microsoft\\Windows\\Windows Search", "DisableWebSearch", 1),
                Dw(RegistryHive.LocalMachine,
                    "SOFTWARE\\Policies\\Microsoft\\Windows\\Windows Search", "ConnectedSearchUseWeb", 0),
                Dw(RegistryHive.LocalMachine,
                    "SOFTWARE\\Policies\\Microsoft\\Windows\\Windows Search", "AllowCortana", 0),
                Dw(RegistryHive.LocalMachine,
                    "SOFTWARE\\Policies\\Microsoft\\Windows\\Windows Search", "EnableDynamicContentInWSB", 0)));

            t.Add(Reg("widgets-policy", Privacy,
                "Disable Widgets / news and interests",
                "Removes the Widgets board (Windows 11) and the news and interests feed from the taskbar via policy.",
                RiskLevel.Safe, true,
                Dw(RegistryHive.LocalMachine,
                    "SOFTWARE\\Policies\\Microsoft\\Dsh", "AllowNewsAndInterests", 0)));

            t.Add(Reg("copilot-policy", Privacy,
                "Disable Windows Copilot",
                "Turns off the Copilot integration on Windows 11 23H2 and newer. Ignored on builds that do not have Copilot.",
                RiskLevel.Safe, true,
                Dw(RegistryHive.CurrentUser,
                    "Software\\Policies\\Microsoft\\Windows\\WindowsCopilot", "TurnOffWindowsCopilot", 1)));

            t.Add(Reg("input-personalization", Privacy,
                "Stop typing and handwriting data collection",
                "Disables the inking/typing personalization dictionary and contact harvesting used to improve suggestions. Typing still works normally.",
                RiskLevel.Safe, true,
                Dw(RegistryHive.CurrentUser,
                    "Software\\Microsoft\\InputPersonalization", "RestrictImplicitTextCollection", 1),
                Dw(RegistryHive.CurrentUser,
                    "Software\\Microsoft\\InputPersonalization", "RestrictImplicitInkCollection", 1),
                Dw(RegistryHive.CurrentUser,
                    "Software\\Microsoft\\InputPersonalization\\TrainedDataStore", "HarvestContacts", 0),
                Dw(RegistryHive.CurrentUser,
                    "Software\\Microsoft\\Input\\TIPC", "Enabled", 0)));

            t.Add(Reg("speech-privacy", Privacy,
                "Disable online speech recognition",
                "Stops sending voice samples to Microsoft for cloud speech recognition. Built-in offline dictation may be affected on some builds.",
                RiskLevel.Moderate, true,
                Dw(RegistryHive.CurrentUser,
                    "Software\\Microsoft\\Speech_OneCore\\Settings\\OnlineSpeechPrivacy", "HasAccepted", 0)));

            t.Add(Reg("app-launch-tracking", Privacy,
                "Stop tracking app launches",
                "Disables the Start menu's tracking of which programs you launch, used for 'most used' suggestions.",
                RiskLevel.Safe, true,
                Dw(RegistryHive.CurrentUser,
                    "Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "Start_TrackProgs", 0)));

            t.Add(Reg("clipboard-sync", Privacy,
                "Disable cross-device clipboard",
                "Stops clipboard history from syncing between your devices. Local copy and paste is unaffected.",
                RiskLevel.Safe, true,
                Dw(RegistryHive.LocalMachine,
                    "SOFTWARE\\Policies\\Microsoft\\Windows\\System", "AllowCrossDeviceClipboard", 0)));

            t.Add(Reg("error-reporting", Privacy,
                "Disable Windows Error Reporting",
                "Stops crash reports and memory dumps being created and sent to Microsoft. Apps still crash the same way; only reporting stops.",
                RiskLevel.Safe, true,
                Dw(RegistryHive.LocalMachine,
                    "SOFTWARE\\Microsoft\\Windows\\Windows Error Reporting", "Disabled", 1)));

            t.Add(Reg("delivery-optimization", Privacy,
                "Disable update peer-to-peer sharing",
                "Sets Delivery Optimization to HTTP-only, so Windows does not upload update pieces to other PCs on the internet or your LAN.",
                RiskLevel.Safe, true,
                Dw(RegistryHive.LocalMachine,
                    "SOFTWARE\\Policies\\Microsoft\\Windows\\DeliveryOptimization", "DODownloadMode", 0)));

            t.Add(Reg("sync-provider-ads", Privacy,
                "Hide sync provider notifications",
                "Removes the OneDrive / Office 'sign in' style notification ads from File Explorer.",
                RiskLevel.Safe, true,
                Dw(RegistryHive.CurrentUser,
                    "Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "ShowSyncProviderNotifications", 0)));

            t.Add(Reg("location-policy", Privacy,
                "Disable location services",
                "Turns off the Windows location provider system-wide. Find My Device, weather widgets and map apps lose location. Reversible.",
                RiskLevel.Moderate, true,
                Dw(RegistryHive.LocalMachine,
                    "SOFTWARE\\Policies\\Microsoft\\Windows\\LocationAndSensors", "DisableLocation", 1)));
        }

        // --------------------------------------------------------------- explorer

        private static void AddExplorer(List<Tweak> t)
        {
            t.Add(Reg("show-file-extensions", Explorer,
                "Show known file extensions",
                "Makes File Explorer show .exe, .pdf, .docx and other extensions. A basic safety improvement: you can see exactly what a file is.",
                RiskLevel.Safe, true,
                Dw(RegistryHive.CurrentUser,
                    "Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "HideFileExt", 0)));

            t.Add(Reg("open-this-pc", Explorer,
                "Open File Explorer at This PC",
                "File Explorer opens at This PC instead of Quick Access. A preference, not a performance change.",
                RiskLevel.Safe, false,
                Dw(RegistryHive.CurrentUser,
                    "Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "LaunchTo", 1)));

            t.Add(Reg("classic-context-menu", Explorer,
                "Restore the classic right-click menu",
                "Brings back the full Windows 10 context menu instead of the shortened Windows 11 one. No more 'Show more options'. Restart Explorer to see it.",
                RiskLevel.Moderate, false,
                Sz(RegistryHive.CurrentUser,
                    "Software\\Classes\\CLSID\\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\\InprocServer32", "", "")));
        }

        // ------------------------------------------------------------ performance

        private static void AddPerformance(List<Tweak> t)
        {
            t.Add(Reg("game-dvr", Performance,
                "Disable Game DVR background recording",
                "Turns off Xbox Game Bar background capture, which constantly records gameplay and costs GPU/CPU time. The Game Bar overlay can still be opened if you use it.",
                RiskLevel.Safe, true,
                Dw(RegistryHive.CurrentUser, "System\\GameConfigStore", "GameDVR_Enabled", 0),
                Dw(RegistryHive.CurrentUser,
                    "Software\\Microsoft\\Windows\\CurrentVersion\\GameDVR", "AppCaptureEnabled", 0),
                Dw(RegistryHive.LocalMachine,
                    "SOFTWARE\\Policies\\Microsoft\\Windows\\GameDVR", "AllowGameDVR", 0)));

            t.Add(Reg("visual-effects", Performance,
                "Faster menus and window effects",
                "Switches visual effects to 'best performance' and removes the menu open delay. Windows looks plainer but feels snappier. Restart Explorer to apply.",
                RiskLevel.Safe, true,
                Dw(RegistryHive.CurrentUser,
                    "Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\VisualEffects", "VisualFXSetting", 2),
                Sz(RegistryHive.CurrentUser, "Control Panel\\Desktop", "MenuShowDelay", "0")));

            t.Add(Reg("disable-transparency", Performance,
                "Disable window transparency",
                "Turns off the acrylic/transparency effects. Saves a little GPU time, mostly useful on older hardware.",
                RiskLevel.Safe, false,
                Dw(RegistryHive.CurrentUser,
                    "Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize", "EnableTransparency", 0)));

            t.Add(Reg("background-apps", Performance,
                "Stop apps running in the background",
                "Forces the Windows policy that denies Store apps background execution. Notifications and background sync from those apps stop until you open them.",
                RiskLevel.Moderate, false,
                Dw(RegistryHive.LocalMachine,
                    "SOFTWARE\\Policies\\Microsoft\\Windows\\AppPrivacy", "LetAppsRunInBackground", 2)));

            t.Add(Reg("prefetch", Performance,
                "Disable Prefetch / SysMain hints",
                "Turns off the Prefetch and Superfetch registry hints. Only do this on an SSD; on a hard drive it can slow app launches.",
                RiskLevel.Moderate, false,
                Dw(RegistryHive.LocalMachine,
                    "SYSTEM\\CurrentControlSet\\Control\\Session Manager\\Memory Management\\PrefetchParameters",
                    "EnablePrefetcher", 0),
                Dw(RegistryHive.LocalMachine,
                    "SYSTEM\\CurrentControlSet\\Control\\Session Manager\\Memory Management\\PrefetchParameters",
                    "EnableSuperfetch", 0)));

            t.Add(Cmd("hibernation", Performance,
                "Disable hibernation and Fast Startup",
                "Deletes hiberfil.sys, freeing several GB, and disables Fast Startup. Sleep still works; hibernation does not until you revert.",
                RiskLevel.Moderate, false,
                "powercfg /h off",
                "powercfg /h on",
                "Re-enables hibernation and Fast Startup."));

            t.Add(Cmd("high-performance", Performance,
                "Use the High performance power plan",
                "Sets the High performance power plan. On laptops this increases power use and heat. Reverting selects Balanced.",
                RiskLevel.Moderate, false,
                "powercfg /setactive SCHEME_MIN",
                "powercfg /setactive SCHEME_BALANCED",
                "Switches back to Balanced. If you use a custom plan, pick it again in Settings."));

            t.Add(Cmd("ntfs-last-access", Performance,
                "Disable NTFS last-access timestamps",
                "Stops Windows writing a timestamp every time a file is read. A small I/O win, mainly noticeable on busy or older disks.",
                RiskLevel.Moderate, false,
                "fsutil behavior set disablelastaccess 1",
                "fsutil behavior set disablelastaccess 0",
                "Restores last-access timestamp updates."));
        }

        // --------------------------------------------------------------- services

        private static void AddServices(List<Tweak> t)
        {
            t.Add(Svc("svc-diagtrack", "Connected User Experiences and Telemetry",
                "The main Windows telemetry service (DiagTrack). Disabling it is the single most effective privacy service change.",
                "DiagTrack", "Disabled", RiskLevel.Safe, true));

            t.Add(Svc("svc-dmwappush", "Device Management WAP Push",
                "Handles WAP push messages for device management. Not needed on a normal home or work PC.",
                "dmwappushservice", "Disabled", RiskLevel.Safe, true));

            t.Add(Svc("svc-wer", "Windows Error Reporting Service",
                "Collects and sends crash dumps. Disabling stops reports; apps still run and crash normally.",
                "WerSvc", "Disabled", RiskLevel.Safe, true));

            t.Add(Svc("svc-fax", "Fax",
                "Legacy fax support. Almost nobody sends faxes from Windows anymore.",
                "Fax", "Disabled", RiskLevel.Safe, true));

            t.Add(Svc("svc-remoteaccess", "Routing and Remote Access",
                "Legacy dial-up/VPN routing service. Not used by normal VPN clients.",
                "RemoteAccess", "Disabled", RiskLevel.Safe, true));

            t.Add(Svc("svc-remoteregistry", "Remote Registry",
                "Allows remote computers to edit this PC's registry. A security liability on a normal PC.",
                "RemoteRegistry", "Disabled", RiskLevel.Safe, true));

            t.Add(Svc("svc-mapsbroker", "Downloaded Maps Manager",
                "Background service for offline maps. Disable if you use a phone or online maps instead.",
                "MapsBroker", "Disabled", RiskLevel.Safe, true));

            t.Add(Svc("svc-retaildemo", "Retail Demo Service",
                "Only used by store demo mode. Safe to disable on any personal PC.",
                "RetailDemo", "Disabled", RiskLevel.Safe, true));

            t.Add(Svc("svc-wallet", "WalletService",
                "Legacy Microsoft Wallet service for Store purchases. Payment in the Store still works via the Store app.",
                "WalletService", "Disabled", RiskLevel.Safe, true));

            t.Add(Svc("svc-messaging", "MessagingService",
                "Legacy SMS/MMS messaging service. Not used on desktops.",
                "MessagingService", "Disabled", RiskLevel.Safe, true));

            t.Add(Svc("svc-insider", "Windows Insider Service",
                "Only needed if you join the Windows Insider preview programme.",
                "wisvc", "Disabled", RiskLevel.Safe, true));

            t.Add(Svc("svc-sharedaccess", "Internet Connection Sharing",
                "Lets this PC share its internet connection with other devices. Disable if you do not use ICS / mobile hotspot from this PC.",
                "SharedAccess", "Disabled", RiskLevel.Moderate, false));

            t.Add(Svc("svc-lfsvc", "Geolocation Service",
                "Provides location to apps. Find My Device and location-aware apps stop working.",
                "lfsvc", "Disabled", RiskLevel.Moderate, false));

            t.Add(Svc("svc-xblauth", "Xbox Live Auth Manager",
                "Xbox Live sign-in. Disable only if you do not use Xbox, Game Pass or Xbox-linked games.",
                "XblAuthManager", "Disabled", RiskLevel.Moderate, false));

            t.Add(Svc("svc-xblgamesave", "Xbox Live Game Save",
                "Cloud saves for Xbox games. Disable only if you never play Xbox/Game Pass titles.",
                "XblGameSave", "Disabled", RiskLevel.Moderate, false));

            t.Add(Svc("svc-xboxgip", "Xbox Accessory Management",
                "Manages Xbox controllers. Disable if you use a standard keyboard and mouse.",
                "XboxGipSvc", "Disabled", RiskLevel.Moderate, false));

            t.Add(Svc("svc-xboxnetapi", "Xbox Live Networking",
                "Networking for Xbox Live features. Disable only if you do not use Xbox services.",
                "XboxNetApiSvc", "Disabled", RiskLevel.Moderate, false));

            t.Add(Svc("svc-sysmain", "SysMain (Superfetch)",
                "Prefetches frequently used programs. On an SSD most of the benefit is gone; disabling can reduce background disk activity. Test before keeping it.",
                "SysMain", "Disabled", RiskLevel.Moderate, false));

            t.Add(Svc("svc-pca", "Program Compatibility Assistant",
                "Watches for programs that fail and offers compatibility fixes. Set to Manual so old apps can still trigger it on demand.",
                "PcaSvc", "Manual", RiskLevel.Moderate, false));

            t.Add(Svc("svc-diagsvc", "Diagnostic Execution Service",
                "Runs Windows diagnostic packages. Manual keeps troubleshooting available when you ask for it.",
                "DiagSvc", "Manual", RiskLevel.Moderate, false));

            t.Add(Svc("svc-dps", "Diagnostic Policy Service",
                "Coordinates Windows troubleshooting and diagnostics. Manual is a calm middle ground.",
                "DPS", "Manual", RiskLevel.Moderate, false));

            t.Add(Svc("svc-wdiservicehost", "Diagnostic Service Host",
                "Hosts diagnostic tools. Manual keeps them available on demand.",
                "WdiServiceHost", "Manual", RiskLevel.Moderate, false));

            t.Add(Svc("svc-wdisystemhost", "Diagnostic System Host",
                "Hosts system diagnostics. Manual keeps them available on demand.",
                "WdiSystemHost", "Manual", RiskLevel.Moderate, false));

            t.Add(Svc("svc-wsearch", "Windows Search indexer",
                "Indexes files, e-mail and Start menu results. Disabling reduces background I/O and memory but breaks fast Start menu search and Outlook search.",
                "WSearch", "Disabled", RiskLevel.Advanced, false));

            t.Add(Svc("svc-wpn", "Windows Push Notifications",
                "Delivers toast notifications and live tiles. Disabling saves memory but stops app notifications until re-enabled.",
                "WpnService", "Disabled", RiskLevel.Advanced, false));
        }

        // ------------------------------------------------------------------ tasks

        private static void AddTasks(List<Tweak> t)
        {
            t.Add(SchTask("task-compat-appraiser", "Microsoft Compatibility Appraiser",
                "\\Microsoft\\Windows\\Application Experience\\Microsoft Compatibility Appraiser",
                "Periodically scans installed programs and sends compatibility telemetry.", true));

            t.Add(SchTask("task-programdataupdater", "Program Data Updater",
                "\\Microsoft\\Windows\\Application Experience\\ProgramDataUpdater",
                "Companion telemetry task for the Application Experience programme.", true));

            t.Add(SchTask("task-ceip-consolidator", "CEIP Consolidator",
                "\\Microsoft\\Windows\\Customer Experience Improvement Program\\Consolidator",
                "Consolidates Customer Experience Improvement Program data.", true));

            t.Add(SchTask("task-ceip-usbceip", "CEIP USB data collector",
                "\\Microsoft\\Windows\\Customer Experience Improvement Program\\UsbCeip",
                "Collects USB device usage statistics for the improvement programme.", true));

            t.Add(SchTask("task-feedback-dmclient", "Feedback DmClient",
                "\\Microsoft\\Windows\\Feedback\\Siuf\\DmClient",
                "Downloads feedback prompts and survey configuration.", true));

            t.Add(SchTask("task-feedback-dmclient-download", "Feedback DmClient scenario download",
                "\\Microsoft\\Windows\\Feedback\\Siuf\\DmClientOnScenarioDownload",
                "Downloads feedback scenarios in the background.", true));

            t.Add(SchTask("task-disk-diag", "Disk Diagnostic data collector",
                "\\Microsoft\\Windows\\DiskDiagnostic\\Microsoft-Windows-DiskDiagnosticDataCollector",
                "Collects disk diagnostic telemetry.", true));

            t.Add(SchTask("task-wer-queue", "Windows Error Reporting queue",
                "\\Microsoft\\Windows\\Windows Error Reporting\\QueueReporting",
                "Queues crash reports for upload. Disable together with the Error Reporting service.", true));

            t.Add(SchTask("task-maps-update", "Maps update task",
                "\\Microsoft\\Windows\\Maps\\MapsUpdateTask",
                "Downloads offline map updates. Safe to disable if you do not use offline maps.", true));
        }

        // -------------------------------------------------------------- bloatware

        private static void AddBloatware(List<Tweak> t)
        {
            t.Add(Appx("appx-bingnews", "Bing News",
                "Microsoft.BingNews",
                "The preinstalled News app. Removing it does not affect the taskbar news feed policy.", true));

            t.Add(Appx("appx-bingweather", "Bing Weather",
                "Microsoft.BingWeather",
                "The preinstalled Weather app. The taskbar weather widget is controlled separately.", true));

            t.Add(Appx("appx-gethelp", "Get Help",
                "Microsoft.GetHelp",
                "Support-app launcher that mostly opens web pages. Safe to remove.", true));

            t.Add(Appx("appx-getstarted", "Tips / Get Started",
                "Microsoft.Getstarted",
                "The 'Welcome to Windows' tips app.", true));

            t.Add(Appx("appx-3dviewer", "3D Viewer",
                "Microsoft.Microsoft3DViewer",
                "Legacy 3D model viewer. Very rarely used.", true));

            t.Add(Appx("appx-officehub", "Office hub",
                "Microsoft.MicrosoftOfficeHub",
                "Promotional Office hub. Real Office installs are unaffected.", true));

            t.Add(Appx("appx-solitaire", "Solitaire Collection",
                "Microsoft.MicrosoftSolitaireCollection",
                "Preinstalled Solitaire with ads. Remove it, or keep it if you play.", true));

            t.Add(Appx("appx-feedbackhub", "Feedback Hub",
                "Microsoft.WindowsFeedbackHub",
                "Used to send feedback to Microsoft. The feedback policies are separate.", true));

            t.Add(Appx("appx-maps", "Windows Maps",
                "Microsoft.WindowsMaps",
                "Offline/online maps app. Safe to remove if you use a phone or browser.", true));

            t.Add(Appx("appx-soundrecorder", "Sound Recorder",
                "Microsoft.WindowsSoundRecorder",
                "Simple voice recorder. Remove only if you never record audio.", true));

            t.Add(Appx("appx-mixedreality", "Mixed Reality Portal",
                "Microsoft.MixedReality*",
                "Headset portal for Windows Mixed Reality. Not needed on a normal desktop.", true));

            t.Add(Appx("appx-skype", "Skype (Store app)",
                "Microsoft.SkypeApp",
                "The Store version of Skype. The desktop Skype app and Teams are separate.", true));

            t.Add(Appx("appx-todos", "Microsoft To Do",
                "Microsoft.Todos",
                "Task list app. Keep it if you actually use To Do.", true));

            t.Add(Appx("appx-family", "Microsoft Family",
                "Microsoft*Family*",
                "Family safety / parental controls app. Keep it if you manage a child account.", true));

            t.Add(Appx("appx-clipchamp", "Clipchamp",
                "Clipchamp.Clipchamp",
                "Video editor. Removes cleanly; keep it if you use it.", true));

            t.Add(Appx("appx-powerautomate", "Power Automate",
                "Microsoft.PowerAutomateDesktop",
                "Desktop flow automation app. Keep it if you build flows.", true));

            t.Add(Appx("appx-journal", "Microsoft Journal",
                "Microsoft.MicrosoftJournal",
                "Digital ink journal app for pen devices. Remove if you do not use a pen.", true));

            t.Add(Appx("appx-paint3d", "Paint 3D",
                "Microsoft.MSPaint",
                "Legacy Paint 3D. Classic Paint is unaffected.", true));

            t.Add(Appx("appx-cortana", "Cortana",
                "Microsoft.549981C3F5F10",
                "The Cortana app. Search itself keeps working.", true));

            t.Add(Appx("appx-xbox-identity", "Xbox Identity Provider",
                "Microsoft.XboxIdentityProvider",
                "Sign-in component used by some Xbox/Game Pass games. Only remove if you never play them.", false));

            t.Add(Appx("appx-xbox-overlay", "Xbox Game Bar overlay",
                "Microsoft.XboxGamingOverlay",
                "The Game Bar overlay. Removing it frees background resources but removes the Win+G overlay.", false));

            t.Add(Appx("appx-xbox-gameoverlay", "Xbox Game Overlay",
                "Microsoft.XboxGameOverlay",
                "In-game overlay component. Only relevant for Xbox/Game Pass games.", false));

            t.Add(Appx("appx-xbox-tcui", "Xbox TCUI",
                "Microsoft.Xbox.TCUI",
                "Xbox title UI component. Only needed by Xbox games.", false));

            t.Add(Appx("appx-xbox-app", "Xbox Console Companion",
                "Microsoft.XboxApp",
                "Older Xbox console companion app.", false));

            t.Add(Appx("appx-gamingapp", "Xbox app",
                "Microsoft.GamingApp",
                "The modern Xbox app used for Game Pass. Keep it if you use Game Pass.", false));

            t.Add(Appx("appx-people", "People",
                "Microsoft.People",
                "Contacts app. Windows can still show contacts from Mail; remove if unused.", false));

            t.Add(Appx("appx-zunevideo", "Movies & TV",
                "Microsoft.ZuneVideo",
                "Movies & TV player. Keep it if you play purchased videos.", false));

            t.Add(Appx("appx-zunemusic", "Media Player (legacy)",
                "Microsoft.ZuneMusic",
                "The legacy Groove/Media Player app. Remove if you use VLC, MPV or Spotify.", false));

            t.Add(Appx("appx-teams-consumer", "Teams (personal)",
                "MicrosoftTeams",
                "The personal/consumer Teams client. Work Teams (MSTeams) is a different package.", false));

            t.Add(Appx("appx-outlook", "New Outlook",
                "Microsoft.OutlookForWindows",
                "The new Outlook for Windows. Keep it if you use it for mail.", false));

            t.Add(Appx("appx-stickynotes", "Sticky Notes",
                "Microsoft.MicrosoftStickyNotes",
                "Sticky Notes app. Remove only if you do not use notes.", false));

            t.Add(Appx("appx-yourphone", "Phone Link",
                "Microsoft.YourPhone",
                "Links your PC to an Android/iPhone. Remove if you do not pair a phone.", false));
        }

        // ---------------------------------------------------------------- helpers

        private static Tweak New(string id, string category, string name, string description,
            RiskLevel risk, bool on, TweakKind kind)
        {
            Tweak t = new Tweak();
            t.Id = id;
            t.Category = category;
            t.Name = name;
            t.Description = description;
            t.Risk = risk;
            t.DefaultOn = on;
            t.Kind = kind;
            return t;
        }

        private static Tweak Reg(string id, string category, string name, string description,
            RiskLevel risk, bool on, params RegValue[] values)
        {
            Tweak t = New(id, category, name, description, risk, on, TweakKind.Registry);
            t.Values.AddRange(values);
            return t;
        }

        private static Tweak Svc(string id, string name, string description, string service,
            string start, RiskLevel risk, bool on)
        {
            Tweak t = New(id, Services, name, description, risk, on, TweakKind.Service);
            t.ServiceName = service;
            t.ServiceStart = start;
            t.StopService = true;
            return t;
        }

        private static Tweak Appx(string id, string name, string pattern, string description, bool on)
        {
            Tweak t = New(id, Bloatware, name, description, RiskLevel.Moderate, on, TweakKind.Appx);
            t.AppxPattern = pattern;
            return t;
        }

        private static Tweak SchTask(string id, string name, string path, string description, bool on)
        {
            Tweak t = New(id, Tasks, name, description, RiskLevel.Safe, on, TweakKind.ScheduledTask);
            t.TaskPath = path;
            return t;
        }

        private static Tweak Cmd(string id, string category, string name, string description,
            RiskLevel risk, bool on, string command, string revertCommand, string revertNote)
        {
            Tweak t = New(id, category, name, description, risk, on, TweakKind.Command);
            t.Command = command;
            t.RevertCommand = revertCommand;
            t.RevertNote = revertNote;
            return t;
        }

        private static RegValue Dw(RegistryHive hive, string path, string name, int value)
        {
            return new RegValue(hive, path, name, value, RegistryValueKind.DWord);
        }

        private static RegValue Sz(RegistryHive hive, string path, string name, string value)
        {
            return new RegValue(hive, path, name, value, RegistryValueKind.String);
        }

        // ------------------------------------------------------------------ query

        public static Tweak Find(string id)
        {
            foreach (Tweak t in All)
            {
                if (string.Equals(t.Id, id, StringComparison.OrdinalIgnoreCase)) return t;
            }
            return null;
        }

        public static List<string> Categories()
        {
            List<string> list = new List<string>();
            foreach (Tweak t in All)
            {
                if (!list.Contains(t.Category)) list.Add(t.Category);
            }
            return list;
        }

        public static List<Tweak> InCategory(string category)
        {
            List<Tweak> list = new List<Tweak>();
            foreach (Tweak t in All)
            {
                if (string.Equals(t.Category, category, StringComparison.Ordinal)) list.Add(t);
            }
            return list;
        }

        public static string CategoryDescription(string category)
        {
            if (category == Privacy)
                return "Telemetry, ads, suggestions and diagnostic uploads. These are registry policies and are fully reversible.";
            if (category == Explorer)
                return "Small quality-of-life changes to File Explorer and the right-click menu.";
            if (category == Performance)
                return "Reduce background work and visual overhead. Some options trade a feature for speed - read each card.";
            if (category == Services)
                return "Set unnecessary Windows services to Manual or Disabled. This is the biggest lever for process count. Read each description before disabling a service you actually use.";
            if (category == Tasks)
                return "Stop maintenance tasks that exist only to collect telemetry or diagnostics.";
            if (category == Bloatware)
                return "Removes inbox Store apps for the current user. Anything you miss can be reinstalled from the Microsoft Store.";
            return "";
        }

        public static List<Tweak> SelectPreset(string preset)
        {
            List<Tweak> list = new List<Tweak>();
            foreach (Tweak t in All)
            {
                bool include;
                if (preset == "recommended") include = t.DefaultOn;
                else if (preset == "aggressive") include = t.Risk != RiskLevel.Advanced;
                else if (preset == "max") include = true;
                else include = false;

                if (include) list.Add(t);
            }
            return list;
        }

        /// <summary>Sanity checks used at startup and by --audit.</summary>
        public static List<string> Validate()
        {
            List<string> issues = new List<string>();
            HashSet<string> ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            string[] blocked =
            {
                "windefend", "securityhealthservice", "wuauserv", "bits", "cryptsvc",
                "eventlog", "schedule", "rpcss", "dcomlaunch", "gpsvc", "profsvc",
                "audiosrv", "themes", "winmgmt", "lanmanserver", "lanmanworkstation",
                "dhcp", "dnscache", "nsi", "wcmsvc", "wlansvc", "mpssvc", "bfe"
            };

            foreach (Tweak t in All)
            {
                if (string.IsNullOrEmpty(t.Id)) issues.Add("Tweak with empty id: " + t.Name);
                else if (!ids.Add(t.Id)) issues.Add("Duplicate tweak id: " + t.Id);

                if (t.Risk == RiskLevel.Advanced && t.DefaultOn)
                    issues.Add("Advanced tweak is enabled by default: " + t.Id);

                if (t.Kind == TweakKind.Registry && t.Values.Count == 0)
                    issues.Add("Registry tweak has no values: " + t.Id);

                if (t.Kind == TweakKind.Service)
                {
                    if (string.IsNullOrEmpty(t.ServiceName))
                        issues.Add("Service tweak has no service name: " + t.Id);
                    else if (Array.IndexOf(blocked, t.ServiceName.ToLowerInvariant()) >= 0)
                        issues.Add("Tweak targets a critical service: " + t.Id + " -> " + t.ServiceName);
                }

                if (t.Kind == TweakKind.Appx && string.IsNullOrEmpty(t.AppxPattern))
                    issues.Add("Store app tweak has no package pattern: " + t.Id);

                if (t.Kind == TweakKind.ScheduledTask && string.IsNullOrEmpty(t.TaskPath))
                    issues.Add("Task tweak has no path: " + t.Id);

                if (t.Kind == TweakKind.Command && string.IsNullOrEmpty(t.Command))
                    issues.Add("Command tweak has no command: " + t.Id);
            }

            return issues;
        }
    }
}
