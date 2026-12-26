using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FfxLauncher.Models;
using FfxLauncher.Services;
using Microsoft.Win32;

namespace FfxLauncher.Views;

public partial class MainWindow : Window
{
    private readonly ManifestService _manifestService = new();
    private readonly DiagnosticService _diagnosticService = new();
    private readonly InstallerService _installerService = new();
    private readonly SelfUpdateService _selfUpdateService = new();

    private LocalState _state = LocalState.Load();
    private RemoteManifest _manifest = ManifestService.CreateFallbackManifest();
    private DiagnosticResult _diag = new();
    private bool _isBusy;

    public MainWindow()
    {
        InitializeComponent();
        TxtSidebarVersion.Text = $"v{DiagnosticService.GetCurrentLauncherVersion()}";
        ChkAutoCheck.IsChecked = _state.AutoCheckUpdatesOnStartup;
        Loaded += MainWindow_Loaded;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        // Auto-detect game folder on first launch
        if (string.IsNullOrWhiteSpace(_state.GameDirectory) || !SteamLocator.IsValidGameDirectory(_state.GameDirectory))
        {
            _state.GameDirectory = SteamLocator.FindGameDirectory(_state.GameDirectory);
            _state.Save();
        }

        if (_state.AutoCheckUpdatesOnStartup)
            await CheckUpdatesAndRefreshAsync(showUpToDateToast: false);
        else
            await RefreshDiagnosticsOnlyAsync();
    }

    private void Nav_Checked(object sender, RoutedEventArgs e)
    {
        if (PagePlay is null) return;
        PagePlay.Visibility = NavPlay.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PageTranslations.Visibility = NavTranslations.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PageDiagnostics.Visibility = NavDiagnostics.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PageCredits.Visibility = NavCredits.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
    }

    private void SetBusy(bool busy, string? status = null, double? percent = null)
    {
        _isBusy = busy;
        BtnSidebarCheckUpdates.IsEnabled = !busy;
        BtnInstallFfx2.IsEnabled = !busy;
        BtnToggleFfx2.IsEnabled = !busy;
        BtnUninstallFfx2.IsEnabled = !busy;
        BtnUpdateLauncher.IsEnabled = !busy;

        if (status is not null) TxtStatusBar.Text = status;
        if (percent.HasValue)
        {
            ProgressBarMain.Visibility = Visibility.Visible;
            ProgressBarMain.Value = percent.Value;
        }
        else if (!busy)
        {
            ProgressBarMain.Visibility = Visibility.Collapsed;
            ProgressBarMain.Value = 0;
        }
    }

    private async Task CheckUpdatesAndRefreshAsync(bool showUpToDateToast)
    {
        if (_isBusy) return;
        SetBusy(true, "Verificando atualizações no GitHub...", 25);
        TxtSyncState.Text = "Verificando...";

        try
        {
            var (manifest, fromRemote, msg) = await _manifestService.FetchAsync();
            _manifest = manifest;
            _state.LastUpdateCheckUtc = DateTime.UtcNow;
            _state.Save();

            TxtSyncState.Text = fromRemote ? "Online ✓" : "Offline";
            TxtSyncState.Foreground = fromRemote
                ? (Brush)FindResource("SuccessGreenBrush")
                : (Brush)FindResource("WarningAmberBrush");
            TxtManifestInfo.Text = msg;

            SetBusy(true, "Analisando integridade dos arquivos e traduções...", 65);
            _diag = await _diagnosticService.InspectAsync(_state.GameDirectory, _manifest, _state);
            ApplyUiState();

            SetBusy(false, fromRemote ? "Atualizações verificadas com sucesso." : msg);

            if (showUpToDateToast)
            {
                if (_diag.AnyUpdateAvailable)
                {
                    MessageBox.Show(
                        "Há atualizações disponíveis! Confira os destaques na aba 'Traduções & Atualizações'.",
                        "Atualizações Encontradas",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show(
                        "Tudo está atualizado na última versão disponível!",
                        "Tudo Atualizado",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
            }
        }
        catch (Exception ex)
        {
            SetBusy(false, $"Erro ao verificar atualizações: {ex.Message}");
        }
    }

    private async Task RefreshDiagnosticsOnlyAsync()
    {
        if (_isBusy) return;
        SetBusy(true, "Analisando pasta do jogo...", 50);
        try
        {
            _diag = await _diagnosticService.InspectAsync(_state.GameDirectory, _manifest, _state);
            ApplyUiState();
            SetBusy(false, "Diagnóstico atualizado.");
        }
        catch (Exception ex)
        {
            SetBusy(false, $"Erro no diagnóstico: {ex.Message}");
        }
    }

    private void ApplyUiState()
    {
        // Top Update Banner
        if (_diag.AnyUpdateAvailable)
        {
            UpdateBanner.Visibility = Visibility.Visible;
            var updates = new List<string>();
            if (_diag.LauncherUpdateAvailable) updates.Add($"Launcher v{_diag.RemoteLauncherVersion}");
            if (_diag.Ffx2Health == ComponentHealth.UpdateAvailable || _diag.LoaderHealth == ComponentHealth.UpdateAvailable)
                updates.Add($"FFX-2 PT-BR / Loader v{_manifest.Ffx2Translation.Version}");

            TxtBannerTitle.Text = "Atualização disponível antes de jogar!";
            TxtBannerDesc.Text = $"Disponível no GitHub: {string.Join(" · ", updates)}.";
        }
        else
        {
            UpdateBanner.Visibility = Visibility.Collapsed;
        }

        // Steam Patch Warning Banner
        if (_diag.GameFound && _diag.SteamBuildHealth == ComponentHealth.Warning)
        {
            SteamWarnBanner.Visibility = Visibility.Visible;
            TxtSteamWarn.Text = _diag.SteamBuildMessage;
        }
        else
        {
            SteamWarnBanner.Visibility = Visibility.Collapsed;
        }

        // Overall Hero Pill
        if (!_diag.GameFound)
        {
            SetBadge(PillOverall, TxtOverallPill, "Pasta do jogo não encontrada", "#3B151A", "#FCA5A5", "#EF4444");
        }
        else if (_diag.AnyUpdateAvailable)
        {
            SetBadge(PillOverall, TxtOverallPill, "Atualização disponível", "#3B270C", "#FDE68A", "#F59E0B");
        }
        else if (_diag.FfxHealth == ComponentHealth.Ok && _diag.Ffx2Health == ComponentHealth.Ok)
        {
            SetBadge(PillOverall, TxtOverallPill, "FFX + FFX-2 em PT-BR ✓", "#112E22", "#86EFAC", "#22C55E");
        }
        else
        {
            SetBadge(PillOverall, TxtOverallPill, "Pronto para configurar", "#142742", "#7DD3FC", "#38BDF8");
        }

        // Play Page Cards
        ApplyComponentBadge(BadgePlayFfx, TxtPlayFfxBadge, _diag.FfxHealth,
            okText: "PT-BR Ativo", missingText: "Inglês (Original)");
        ApplyComponentBadge(BadgeModFfx, TxtModFfxBadge, _diag.FfxHealth,
            okText: "Instalado ✓", missingText: "Não instalado");
        TxtPlayFfxStatus.Text = _diag.GameFound ? _diag.FfxMessage : "Selecione a pasta do jogo na aba Diagnóstico.";
        TxtModFfxDesc.Text = _diag.GameFound ? _diag.FfxMessage : _manifest.FfxTranslation.Notes;

        ApplyComponentBadge(BadgePlayFfx2, TxtPlayFfx2Badge, _diag.Ffx2Health,
            okText: $"v{_diag.Ffx2DetectedVersion} Ativo",
            updateText: $"Atualizar → v{_manifest.Ffx2Translation.Version}",
            disabledText: "Pausado",
            missingText: "Não instalado");
        ApplyComponentBadge(BadgeModFfx2, TxtModFfx2Badge, _diag.Ffx2Health,
            okText: $"v{_diag.Ffx2DetectedVersion} ✓",
            updateText: $"v{_manifest.Ffx2Translation.Version} disponível",
            disabledText: "Pausado",
            missingText: "Não instalado");
        TxtPlayFfx2Status.Text = _diag.GameFound ? _diag.Ffx2Message : "Selecione a pasta do jogo na aba Diagnóstico.";
        TxtModFfx2Desc.Text = _diag.GameFound ? _diag.Ffx2Message : _manifest.Ffx2Translation.ReleaseNotes;
        TxtModLoaderSub.Text = _diag.GameFound ? $"Loader: {_diag.LoaderMessage}" : "";

        // Launcher Self-Update Card
        if (_diag.LauncherUpdateAvailable)
        {
            SetBadge(BadgeModLauncher, TxtModLauncherBadge, $"Nova v{_diag.RemoteLauncherVersion}", "#3B270C", "#FDE68A", "#F59E0B");
            TxtModLauncherDesc.Text = $"Você está na v{_diag.CurrentLauncherVersion}. Novidades da v{_diag.RemoteLauncherVersion}: {_manifest.Launcher.ReleaseNotes}";
            BtnUpdateLauncher.Visibility = Visibility.Visible;
        }
        else
        {
            SetBadge(BadgeModLauncher, TxtModLauncherBadge, $"v{_diag.CurrentLauncherVersion} (Atualizado)", "#112E22", "#86EFAC", "#22C55E");
            TxtModLauncherDesc.Text = "Você está usando a versão mais recente do Launcher Unificado PT-BR.";
            BtnUpdateLauncher.Visibility = Visibility.Collapsed;
        }

        // Buttons enablement
        BtnLaunchFfx.IsEnabled = _diag.GameFound && _diag.FfxExeExists;
        BtnLaunchFfx2.IsEnabled = _diag.GameFound && _diag.Ffx2ExeExists;
        BtnLaunchWill.IsEnabled = _diag.GameFound && _diag.WillExeExists;
        BtnLaunchOrig.IsEnabled = _diag.GameFound && _diag.OriginalLauncherExists;

        BtnInstallFfx2.Content = _diag.Ffx2Health == ComponentHealth.UpdateAvailable
            ? $"Atualizar para v{_manifest.Ffx2Translation.Version}"
            : _diag.Ffx2Health == ComponentHealth.Ok
                ? "Reinstalar / Reparar FFX-2 PT-BR"
                : $"Instalar FFX-2 PT-BR v{_manifest.Ffx2Translation.Version}";

        BtnToggleFfx2.Visibility = _diag.LoaderPresent ? Visibility.Visible : Visibility.Collapsed;
        BtnToggleFfx2.Content = _diag.LoaderDisabled ? "Ativar Tradução FFX-2" : "Pausar Tradução FFX-2";
        BtnUninstallFfx2.Visibility = (_diag.LoaderPresent || _diag.Ffx2ModFileCount > 0) ? Visibility.Visible : Visibility.Collapsed;
        BtnUninstallFfx.Visibility = _diag.FfxOfficialUninstallerExists ? Visibility.Visible : Visibility.Collapsed;

        // Diagnostics Tab
        TxtGamePath.Text = _diag.GameFound ? _diag.GameDirectory : "(Não encontrada — clique em Alterar...)";
        var sb = new StringBuilder();
        sb.AppendLine($"Launcher         : v{_diag.CurrentLauncherVersion} (Remoto: v{_diag.RemoteLauncherVersion})");
        sb.AppendLine($"Build Steam      : {_diag.SteamBuildMessage}");
        sb.AppendLine($"FFX.exe SHA-256  : {(_diag.FfxExeSha256.Length > 0 ? _diag.FfxExeSha256 : "N/A")}");
        sb.AppendLine($"FFX-2.exe SHA-256: {(_diag.Ffx2ExeSha256.Length > 0 ? _diag.Ffx2ExeSha256 : "N/A")}");
        sb.AppendLine($"Loader DLL       : {_diag.LoaderMessage}");
        sb.AppendLine($"Loader SHA-256   : {(_diag.LoaderDllSha256.Length > 0 ? _diag.LoaderDllSha256 : "N/A")}");
        sb.AppendLine($"FFX-2 Mods       : {_diag.Ffx2ModFileCount} arquivos em data\\mods\\ffx_ps2\\ffx2");
        sb.AppendLine($"FFX_Data.vbf     : {_diag.FfxVbfSizeBytes:N0} bytes (Original Steam: {_manifest.SupportedSteamBuild.OriginalFfxVbfSize:N0})");
        sb.AppendLine($"metamenu.vbf     : {_diag.MetamenuVbfSizeBytes:N0} bytes (Original Steam: {_manifest.SupportedSteamBuild.OriginalMetamenuVbfSize:N0})");
        sb.AppendLine($"Backup FFX       : {(_diag.BackupTotalBytes > 0 ? $"{_diag.BackupTotalBytes / (1024.0 * 1024.0 * 1024.0):F2} GB em Backup\\" : "Nenhum")}");
        TxtDiagSummary.Text = sb.ToString().TrimEnd();
        TxtHookLog.Text = _diag.HookLogContent;
    }

    private static void ApplyComponentBadge(
        Border border,
        TextBlock label,
        ComponentHealth health,
        string okText = "OK",
        string updateText = "Atualizar",
        string disabledText = "Pausado",
        string missingText = "Não instalado")
    {
        switch (health)
        {
            case ComponentHealth.Ok:
                SetBadge(border, label, okText, "#112E22", "#86EFAC", "#22C55E");
                break;
            case ComponentHealth.UpdateAvailable:
                SetBadge(border, label, updateText, "#3B270C", "#FDE68A", "#F59E0B");
                break;
            case ComponentHealth.Disabled:
                SetBadge(border, label, disabledText, "#1E293B", "#CBD5E1", "#64748B");
                break;
            case ComponentHealth.Warning:
                SetBadge(border, label, "Atenção", "#3B151A", "#FCA5A5", "#EF4444");
                break;
            default:
                SetBadge(border, label, missingText, "#1C2438", "#94A3B8", "#334155");
                break;
        }
    }

    private static void SetBadge(Border border, TextBlock label, string text, string bgHex, string fgHex, string borderHex)
    {
        label.Text = text;
        label.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(fgHex));
        border.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(bgHex));
        border.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(borderHex));
        border.BorderThickness = new Thickness(1);
    }

    // ==================== BUTTON HANDLERS ====================

    private async void BtnCheckUpdates_Click(object sender, RoutedEventArgs e)
        => await CheckUpdatesAndRefreshAsync(showUpToDateToast: true);

    private void BtnBannerAction_Click(object sender, RoutedEventArgs e)
        => NavTranslations.IsChecked = true;

    private void BtnGoTranslations_Click(object sender, RoutedEventArgs e)
        => NavTranslations.IsChecked = true;

    private void ChkAutoCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        _state.AutoCheckUpdatesOnStartup = ChkAutoCheck.IsChecked == true;
        _state.Save();
    }

    private void BtnLaunchFfx_Click(object sender, RoutedEventArgs e) => TryLaunch("FFX.exe");
    private void BtnLaunchFfx2_Click(object sender, RoutedEventArgs e) => TryLaunch("FFX-2.exe");
    private void BtnLaunchWill_Click(object sender, RoutedEventArgs e) => TryLaunch("FFX&X-2_Will.exe");
    private void BtnLaunchOriginal_Click(object sender, RoutedEventArgs e) => TryLaunch("FFX&X-2_LAUNCHER.exe");
    private void BtnLaunchSteam_Click(object sender, RoutedEventArgs e) => GameLaunchService.LaunchViaSteam();

    private void TryLaunch(string exeName)
    {
        try
        {
            if (!_diag.GameFound)
            {
                MessageBox.Show("Selecione a pasta do jogo na aba Diagnóstico primeiro.", "Pasta não encontrada",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            GameLaunchService.LaunchExecutable(_diag.GameDirectory, exeName);
            TxtStatusBar.Text = $"Iniciando {exeName}...";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Não foi possível iniciar {exeName}:\n{ex.Message}", "Erro ao Iniciar",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void BtnInstallFfx2_Click(object sender, RoutedEventArgs e)
    {
        if (_isBusy) return;
        if (!_diag.GameFound)
        {
            MessageBox.Show("Localize a pasta do jogo na aba Diagnóstico antes de instalar.", "Pasta do Jogo",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var progress = new Progress<(double Percent, string Status)>(p => SetBusy(true, p.Status, p.Percent));
        SetBusy(true, "Iniciando download da tradução FFX-2 PT-BR...", 2);

        try
        {
            await _installerService.InstallOrUpdateFfx2Async(_diag.GameDirectory, _manifest.Ffx2Translation, _state, progress);
            SetBusy(false, "FFX-2 PT-BR instalado com sucesso!");
            await RefreshDiagnosticsOnlyAsync();
            MessageBox.Show(
                $"Tradução FFX-2 PT-BR v{_manifest.Ffx2Translation.Version} instalada e verificada com sucesso!\n" +
                "Seus arquivos originais (FFX2_Data.vbf) não foram modificados.",
                "Instalação Concluída",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            SetBusy(false, $"Falha na instalação: {ex.Message}");
            MessageBox.Show($"Erro ao instalar/atualizar o FFX-2 PT-BR:\n\n{ex.Message}", "Erro",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void BtnToggleFfx2_Click(object sender, RoutedEventArgs e)
    {
        if (_isBusy || !_diag.GameFound) return;
        try
        {
            var enable = _diag.LoaderDisabled;
            InstallerService.ToggleFfx2Enabled(_diag.GameDirectory, enable);
            await RefreshDiagnosticsOnlyAsync();
            TxtStatusBar.Text = enable ? "Tradução FFX-2 PT-BR ativada." : "Tradução FFX-2 PT-BR pausada (jogo em inglês original).";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Erro ao alternar tradução:\n{ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void BtnUninstallFfx2_Click(object sender, RoutedEventArgs e)
    {
        if (_isBusy || !_diag.GameFound) return;
        var confirm = MessageBox.Show(
            "Deseja remover o External File Loader e os arquivos da tradução PT-BR do FFX-2?\n\n" +
            "A tradução do Final Fantasy X e seus saves NÃO serão afetados.",
            "Desinstalar FFX-2 PT-BR",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        if (confirm != MessageBoxResult.Yes) return;

        try
        {
            InstallerService.UninstallFfx2(_diag.GameDirectory, _state);
            await RefreshDiagnosticsOnlyAsync();
            TxtStatusBar.Text = "FFX-2 PT-BR removido com sucesso.";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Erro ao desinstalar:\n{ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void BtnInstallFfxPackage_Click(object sender, RoutedEventArgs e)
    {
        if (_isBusy) return;
        var dlg = new OpenFileDialog
        {
            Title = "Selecione o pacote oficial do FFX PT-BR (Central de Traduções)",
            Filter = "Pacote FFX PT-BR (*.rar;*.exe;*.zip;*.7z)|*.rar;*.exe;*.zip;*.7z|Todos os arquivos (*.*)|*.*",
            InitialDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads")
        };

        if (dlg.ShowDialog() != true) return;

        var progress = new Progress<(double Percent, string Status)>(p => SetBusy(true, p.Status, p.Percent));
        SetBusy(true, "Preparando instalador oficial do FFX PT-BR...", 10);

        try
        {
            await _installerService.LaunchFfxOfficialPackageAsync(dlg.FileName, _manifest.FfxTranslation, progress);
            SetBusy(false, "Instalador oficial concluído.");
            await RefreshDiagnosticsOnlyAsync();
        }
        catch (Exception ex)
        {
            SetBusy(false, $"Erro: {ex.Message}");
            MessageBox.Show(ex.Message, "Instalador FFX PT-BR", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async void BtnUninstallFfx_Click(object sender, RoutedEventArgs e)
    {
        if (_isBusy || !_diag.GameFound) return;
        try
        {
            SetBusy(true, "Executando desinstalador oficial do FFX PT-BR...", 50);
            await InstallerService.RunFfxOfficialUninstallerAsync(_diag.GameDirectory);
            SetBusy(false, "Desinstalador oficial finalizado.");
            await RefreshDiagnosticsOnlyAsync();
        }
        catch (Exception ex)
        {
            SetBusy(false, $"Erro: {ex.Message}");
            MessageBox.Show($"Erro ao abrir o desinstalador oficial:\n{ex.Message}", "Erro",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void BtnUpdateLauncher_Click(object sender, RoutedEventArgs e)
    {
        if (_isBusy) return;
        var confirm = MessageBox.Show(
            $"Deseja baixar e instalar o Launcher v{_manifest.Launcher.Version} agora?\n\n" +
            $"Novidades:\n{_manifest.Launcher.ReleaseNotes}\n\n" +
            "O aplicativo será reiniciado automaticamente após a verificação SHA-256.",
            "Atualizar Launcher",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        if (confirm != MessageBoxResult.Yes) return;

        var progress = new Progress<(double Percent, string Status)>(p => SetBusy(true, p.Status, p.Percent));
        SetBusy(true, "Baixando atualização do Launcher...", 5);

        try
        {
            await _selfUpdateService.DownloadAndApplyUpdateAsync(_manifest.Launcher, progress);
            Application.Current.Shutdown();
        }
        catch (Exception ex)
        {
            SetBusy(false, $"Falha ao atualizar o Launcher: {ex.Message}");
            MessageBox.Show($"Não foi possível concluir a auto-atualização:\n{ex.Message}", "Erro na Atualização",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void BtnBrowseGame_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFolderDialog
        {
            Title = "Selecione a pasta FINAL FANTASY FFX&FFX-2 HD Remaster"
        };
        if (dlg.ShowDialog() != true) return;

        if (!SteamLocator.IsValidGameDirectory(dlg.FolderName))
        {
            MessageBox.Show(
                "A pasta selecionada não contém FFX.exe ou FFX-2.exe.\n" +
                "Selecione a pasta principal do jogo na Steam.",
                "Pasta Inválida",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        _state.GameDirectory = dlg.FolderName;
        _state.Save();
        await RefreshDiagnosticsOnlyAsync();
    }

    private async void BtnAutoDetect_Click(object sender, RoutedEventArgs e)
    {
        var detected = SteamLocator.FindGameDirectory();
        if (detected is null)
        {
            MessageBox.Show("Não foi possível localizar a pasta automaticamente. Use o botão 'Alterar...'.",
                "Auto-detecção", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        _state.GameDirectory = detected;
        _state.Save();
        await RefreshDiagnosticsOnlyAsync();
    }

    private void BtnOpenGameFolder_Click(object sender, RoutedEventArgs e)
    {
        if (_diag.GameFound) GameLaunchService.OpenFolder(_diag.GameDirectory);
    }

    private async void BtnRefreshDiag_Click(object sender, RoutedEventArgs e)
        => await RefreshDiagnosticsOnlyAsync();

    private void BtnOpenLauncherRepo_Click(object sender, RoutedEventArgs e)
        => GameLaunchService.OpenUrl("https://github.com/RodrigoBergenthal/FFX-FFX2-Launcher-PT-BR");

    private void BtnOpenFfx2Repo_Click(object sender, RoutedEventArgs e)
        => GameLaunchService.OpenUrl(_manifest.Ffx2Translation.ReleasePageUrl);

    private void BtnOpenCentral_Click(object sender, RoutedEventArgs e)
        => GameLaunchService.OpenUrl(_manifest.FfxTranslation.OfficialPageUrl);
}
