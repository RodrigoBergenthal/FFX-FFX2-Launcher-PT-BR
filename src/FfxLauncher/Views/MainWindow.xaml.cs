using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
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
        TxtVersionFooter.Text = $"v{DiagnosticService.GetCurrentAppVersion()}";
        Loaded += MainWindow_Loaded;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        SpawnPyreflies();

        // Always run smart automatic Steam detection (AppID 359870 Registry -> VDF/ACF -> C..Z scan)
        _state.GameDirectory = await Task.Run(() => SteamLocator.FindGameDirectory(_state.GameDirectory));
        _state.Save();

        await CheckUpdatesAsync(interactive: false);
    }

    // Subtle floating Zanarkand Pyreflies (pure WPF lightweight animation)
    private void SpawnPyreflies()
    {
        var rng = new Random(42);
        var colors = new[]
        {
            Color.FromArgb(200, 125, 211, 252), // Spira cyan
            Color.FromArgb(190, 56, 189, 248),  // Sapphire glow
            Color.FromArgb(185, 251, 191, 36),  // Zanarkand gold
            Color.FromArgb(165, 253, 224, 71)   // Warm amber
        };

        for (int i = 0; i < 22; i++)
        {
            double size = rng.NextDouble() * 4.5 + 2.2;
            var color = colors[i % colors.Length];
            var dot = new Ellipse
            {
                Width = size,
                Height = size,
                Fill = new SolidColorBrush(color),
                Opacity = 0.0,
                Effect = new BlurEffect { Radius = size * 1.4 }
            };

            double startX = rng.NextDouble() * 740 + 10;
            double startY = rng.NextDouble() * 420 + 60;
            Canvas.SetLeft(dot, startX);
            Canvas.SetTop(dot, startY);
            PyreflyCanvas.Children.Add(dot);

            double durationSec = rng.NextDouble() * 8 + 7;
            double delaySec = rng.NextDouble() * 5;

            var animY = new DoubleAnimation
            {
                From = startY,
                To = startY - (rng.NextDouble() * 140 + 70),
                Duration = TimeSpan.FromSeconds(durationSec),
                BeginTime = TimeSpan.FromSeconds(delaySec),
                RepeatBehavior = RepeatBehavior.Forever
            };
            var animX = new DoubleAnimation
            {
                From = startX,
                To = startX + (rng.NextDouble() * 50 - 25),
                Duration = TimeSpan.FromSeconds(durationSec * 0.7),
                BeginTime = TimeSpan.FromSeconds(delaySec),
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever
            };
            var animOp = new DoubleAnimation
            {
                From = 0.05,
                To = rng.NextDouble() * 0.65 + 0.25,
                Duration = TimeSpan.FromSeconds(durationSec * 0.5),
                BeginTime = TimeSpan.FromSeconds(delaySec),
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever
            };

            dot.BeginAnimation(Canvas.TopProperty, animY);
            dot.BeginAnimation(Canvas.LeftProperty, animX);
            dot.BeginAnimation(OpacityProperty, animOp);
        }
    }

    private void SetBusy(bool busy, string? progressText = null, double? percent = null)
    {
        _isBusy = busy;
        BtnInstall.IsEnabled = !busy;
        BtnRepair.IsEnabled = !busy;
        BtnCheckUpdate.IsEnabled = !busy;
        BtnRemove.IsEnabled = !busy;

        if (busy)
        {
            ProgressPanel.Visibility = Visibility.Visible;
            if (progressText is not null) TxtProgress.Text = progressText;
            if (percent.HasValue)
            {
                ProgressBarMain.IsIndeterminate = false;
                ProgressBarMain.Value = percent.Value;
            }
            else
            {
                ProgressBarMain.IsIndeterminate = true;
            }
        }
        else
        {
            ProgressPanel.Visibility = Visibility.Hidden;
            ProgressBarMain.IsIndeterminate = false;
            ProgressBarMain.Value = 0;
        }
    }

    private async Task CheckUpdatesAsync(bool interactive)
    {
        if (_isBusy) return;
        SetBusy(true, "Verificando atualizações no GitHub...", null);

        try
        {
            var (manifest, fromRemote, syncMsg) = await _manifestService.FetchAsync();
            _manifest = manifest;
            _state.LastUpdateCheckUtc = DateTime.UtcNow;
            _state.Save();

            TxtSyncLabel.Text = fromRemote ? "GitHub conectado" : "Modo offline";
            DotSync.Fill = new SolidColorBrush(fromRemote
                ? Color.FromRgb(34, 197, 94)
                : Color.FromRgb(245, 158, 11));

            _diag = await _diagnosticService.InspectAsync(_state.GameDirectory, _manifest, _state);
            ApplyUi();
            SetBusy(false);

            if (!interactive) return;

            if (_diag.AppUpdateAvailable)
            {
                var ask = MessageBox.Show(
                    $"Nova versão do instalador disponível: v{_diag.RemoteAppVersion} (atual: v{_diag.CurrentAppVersion}).\n\n" +
                    $"{_manifest.Launcher.ReleaseNotes}\n\n" +
                    "Deseja baixar e atualizar o aplicativo automaticamente agora?",
                    "Atualização do Aplicativo",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Information);
                if (ask == MessageBoxResult.Yes)
                    await ApplyAppSelfUpdateAsync();
            }
            else if (_diag.PackUpdateAvailable)
            {
                var ask = MessageBox.Show(
                    $"Nova versão da tradução unificada disponível: v{_diag.RemotePackVersion}!\n\n" +
                    $"{_manifest.UnifiedTranslation.ReleaseNotes}\n\n" +
                    "Deseja aplicar a atualização agora?",
                    "Atualização da Tradução",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Information);
                if (ask == MessageBoxResult.Yes)
                    await RunInstallOrRepairAsync(isRepair: false);
            }
            else if (!fromRemote)
            {
                MessageBox.Show($"Não foi possível conectar ao GitHub no momento.\n{syncMsg}",
                    "Modo Offline", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            else
            {
                MessageBox.Show(
                    $"Tudo está na última versão disponível!\n\n" +
                    $"• Aplicativo: v{_diag.CurrentAppVersion}\n" +
                    $"• Tradução FFX + FFX-2: v{_manifest.UnifiedTranslation.Version}",
                    "Tudo Atualizado",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
        }
        catch (Exception ex)
        {
            SetBusy(false);
            if (interactive)
                MessageBox.Show($"Erro ao verificar atualizações:\n{ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async Task RefreshOnlyAsync()
    {
        _diag = await _diagnosticService.InspectAsync(_state.GameDirectory, _manifest, _state);
        ApplyUi();
    }

    private void ApplyUi()
    {
        TxtHeadline.Text = _diag.Headline;
        TxtDetail.Text = _diag.Detail;
        TxtGamePathShort.Text = _diag.GameFound
            ? $"Steam detectada ✓  ({System.IO.Path.GetPathRoot(_diag.GameDirectory)?.TrimEnd('\\')} · FFX & FFX-2)"
            : "Jogo não localizado automaticamente";
        TxtGamePathShort.ToolTip = _diag.GameFound ? _diag.GameDirectory : null;
        BtnRescanFolder.Visibility = _diag.GameFound ? Visibility.Collapsed : Visibility.Visible;

        var dotColor = _diag.OverallStatus switch
        {
            InstallStatus.InstalledUpToDate => Color.FromRgb(34, 197, 94),
            InstallStatus.UpdateAvailable => Color.FromRgb(251, 191, 36),
            InstallStatus.NotInstalled => Color.FromRgb(56, 189, 248),
            InstallStatus.NeedsRepair => Color.FromRgb(245, 158, 11),
            _ => Color.FromRgb(239, 68, 68)
        };
        StatusDot.Fill = new SolidColorBrush(dotColor);
        StatusDotGlow.Color = dotColor;

        // Primary Button smart label
        if (_diag.PackUpdateAvailable)
        {
            TxtBtnInstallTitle.Text = "ATUALIZAR";
            TxtBtnInstallSub.Text = $"FFX + FFX-2 → v{_manifest.UnifiedTranslation.Version}";
        }
        else if (_diag.OverallStatus == InstallStatus.InstalledUpToDate)
        {
            TxtBtnInstallTitle.Text = "INSTALAR";
            TxtBtnInstallSub.Text = "Instalado ✓ (clique p/ reinstalar)";
        }
        else
        {
            TxtBtnInstallTitle.Text = "INSTALAR";
            TxtBtnInstallSub.Text = $"FFX + FFX-2 (~{_manifest.UnifiedTranslation.SizeBytes / (1024.0 * 1024.0):F0} MB)";
        }

        // Update Button highlight when update available
        if (_diag.AppUpdateAvailable || _diag.PackUpdateAvailable)
        {
            BtnCheckUpdate.BorderBrush = new SolidColorBrush(Color.FromRgb(251, 191, 36));
            TxtBtnUpdateTitle.Text = "ATUALIZAÇÃO NOVA!";
            TxtBtnUpdateSub.Text = _diag.AppUpdateAvailable
                ? $"App v{_diag.RemoteAppVersion} disponível"
                : $"Tradução v{_diag.RemotePackVersion} disponível";
        }
        else
        {
            BtnCheckUpdate.BorderBrush = new SolidColorBrush(Color.FromRgb(51, 83, 125));
            TxtBtnUpdateTitle.Text = "VERIFICAR ATUALIZAÇÃO";
            TxtBtnUpdateSub.Text = "Tradução e aplicativo";
        }

        BtnRemove.Visibility = (_diag.GameFound && (_diag.TotalModFileCount > 0 || _diag.LoaderActiveAndValid || _diag.LoaderDisabled))
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private async Task RunInstallOrRepairAsync(bool isRepair)
    {
        if (_isBusy) return;
        if (!_diag.GameFound)
        {
            // Retry smart auto-search first before alerting the user
            SetBusy(true, "Buscando instalação na Steam...", null);
            _state.GameDirectory = await Task.Run(() => SteamLocator.FindGameDirectory());
            _state.Save();
            await RefreshOnlyAsync();
            SetBusy(false);

            if (!_diag.GameFound)
            {
                MessageBox.Show(
                    "Não foi possível localizar FINAL FANTASY X/X-2 HD Remaster automaticamente.\n" +
                    "Verifique se o jogo está instalado pela Steam e tente novamente.",
                    "Jogo não encontrado", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
        }

        // Offer to clean legacy 20 GB Tribo Gamer backup if detected
        if (_diag.LegacyVbfBackupDetected)
        {
            var gb = _diag.LegacyBackupBytes / (1024.0 * 1024.0 * 1024.0);
            var cleanOld = MessageBox.Show(
                $"Detectamos uma instalação antiga baseada em VBF ocupando {gb:F1} GB na pasta Backup\\.\n\n" +
                "Deseja restaurar o FFX_Data.vbf original da Steam e liberar esse espaço antes de aplicar a tradução otimizada?",
                "Liberar Espaço (Instalação Antiga)",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            if (cleanOld == MessageBoxResult.Yes)
            {
                SetBusy(true, "Restaurando VBF original e liberando espaço...", null);
                await Task.Run(() => InstallerService.RestoreLegacyVbfBackupIfPresent(_diag.GameDirectory));
            }
        }

        var progress = new Progress<(double Percent, string Status)>(p => SetBusy(true, p.Status, p.Percent));
        SetBusy(true, isRepair ? "Iniciando reparo da tradução..." : "Iniciando instalação otimizada...", 2);

        try
        {
            await _installerService.InstallOrRepairUnifiedAsync(
                _diag.GameDirectory,
                _manifest.UnifiedTranslation,
                _state,
                cleanModsFirst: isRepair,
                progress);

            await RefreshOnlyAsync();
            SetBusy(false);

            MessageBox.Show(
                (isRepair ? "Reparo concluído com sucesso!\n\n" : "Tradução instalada com sucesso!\n\n") +
                $"• Final Fantasy X PT-BR: {_diag.FfxModFileCount} arquivos\n" +
                $"• Final Fantasy X-2 + Last Mission PT-BR: {_diag.Ffx2ModFileCount} arquivos\n" +
                "• External File Loader validado (SHA-256 OK)\n\n" +
                "Seus arquivos originais (.vbf) continuam intactos. Basta abrir o jogo normalmente pela Steam!",
                isRepair ? "Reparo Concluído" : "Pronto para Jogar",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            SetBusy(false);
            MessageBox.Show($"Não foi possível concluir a operação:\n\n{ex.Message}",
                "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async Task ApplyAppSelfUpdateAsync()
    {
        var progress = new Progress<(double Percent, string Status)>(p => SetBusy(true, p.Status, p.Percent));
        SetBusy(true, "Baixando nova versão do aplicativo...", 5);
        try
        {
            await _selfUpdateService.DownloadAndApplyUpdateAsync(_manifest.Launcher, progress);
            Application.Current.Shutdown();
        }
        catch (Exception ex)
        {
            SetBusy(false);
            MessageBox.Show($"Erro ao atualizar o aplicativo:\n{ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    // ==================== UI EVENTS ====================

    private void TopBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed) DragMove();
    }

    private void BtnMinimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void BtnClose_Click(object sender, RoutedEventArgs e) => Close();

    private async void BtnInstall_Click(object sender, RoutedEventArgs e)
        => await RunInstallOrRepairAsync(isRepair: false);

    private async void BtnRepair_Click(object sender, RoutedEventArgs e)
        => await RunInstallOrRepairAsync(isRepair: true);

    private async void BtnCheckUpdate_Click(object sender, RoutedEventArgs e)
        => await CheckUpdatesAsync(interactive: true);

    private async void BtnRescanFolder_Click(object sender, RoutedEventArgs e)
    {
        if (_isBusy) return;
        SetBusy(true, "Buscando jogo automaticamente em todos os discos...", null);
        _state.GameDirectory = await Task.Run(() => SteamLocator.FindGameDirectory());
        _state.Save();
        await RefreshOnlyAsync();
        SetBusy(false);

        if (!_diag.GameFound)
        {
            var ask = MessageBox.Show(
                "A busca automática não encontrou o jogo nos diretórios da Steam.\n" +
                "Deseja apontar manualmente para a pasta do jogo?",
                "Busca Inteligente", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (ask == MessageBoxResult.Yes)
            {
                var dlg = new OpenFolderDialog { Title = "Selecione a pasta FINAL FANTASY FFX&FFX-2 HD Remaster" };
                if (dlg.ShowDialog() == true && SteamLocator.IsValidGameDirectory(dlg.FolderName))
                {
                    _state.GameDirectory = dlg.FolderName;
                    _state.Save();
                    await RefreshOnlyAsync();
                }
            }
        }
    }

    private async void BtnRemove_Click(object sender, RoutedEventArgs e)
    {
        if (_isBusy || !_diag.GameFound) return;
        var ask = MessageBox.Show(
            "Remover a tradução PT-BR (FFX + FFX-2) e o External File Loader?\n\n" +
            "O jogo voltará instantaneamente ao inglês original da Steam e seus saves não serão afetados.",
            "Desinstalar Tradução",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        if (ask != MessageBoxResult.Yes) return;

        try
        {
            InstallerService.UninstallUnified(_diag.GameDirectory, _state);
            await RefreshOnlyAsync();
            MessageBox.Show("Tradução removida com sucesso!", "Desinstalado", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Erro ao remover:\n{ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void BtnCredits_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show(
            "FINAL FANTASY X / X-2 HD Remaster — Tradução PT-BR\n\n" +
            "• Instalador Unificado & Atualizador (MIT): RodrigoBergenthal\n" +
            "• Tradução FFX PT-BR: Brazilian Warriors & Tribo Gamer / Central de Traduções\n" +
            "  (Rhadamants, Heero Yui, Sergio-F, Brtraducoes, TyAgO-ExTrEmE)\n" +
            "• Tradução FFX-2 + Last Mission PT-BR: ManoXande, MarcioVinicius & RodrigoBergenthal\n" +
            "• External File Loader: ffgriever (offsets Steam 2026 por ManoXande)\n\n" +
            "GitHub: github.com/RodrigoBergenthal/FFX-FFX2-Launcher-PT-BR",
            "Créditos da Comunidade BR",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }
}
