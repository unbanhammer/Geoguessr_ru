using System.Diagnostics;
using System.Reflection;
using System.Text;

namespace GeoGuessrRuPatcher;

public sealed class MainForm : Form
{
    private readonly TextBox _pathBox = new();
    private readonly TextBox _logBox = new();
    private readonly Label _statusLabel = new();
    private readonly Button _installButton = new();
    private readonly Button _restoreButton = new();
    private readonly Button _checkButton = new();
    private readonly Button _browseButton = new();
    private readonly Button _openButton = new();
    private bool _busy;

    public MainForm()
    {
        Text = "GeoGuessr Duels — русификатор v1.0.1";
        ClientSize = new Size(880, 660);
        MinimumSize = new Size(800, 600);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9F);
        BackColor = Color.FromArgb(22, 24, 30);

        try
        {
            using Stream? iconStream = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.ico");
            if (iconStream != null) Icon = new Icon(iconStream);
        }
        catch { }

        BuildUi();
        Load += (_, _) => InitializePatcher();
        FormClosing += (_, e) =>
        {
            if (_busy)
            {
                e.Cancel = true;
                MessageBox.Show(this, "Дождитесь завершения операции с app.asar.",
                    "Операция выполняется", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        };
    }

    private void BuildUi()
    {
        var title = new Label
        {
            Text = "Русификатор GeoGuessr Duels",
            Font = new Font("Segoe UI", 16F, FontStyle.Bold),
            ForeColor = Color.FromArgb(238, 240, 246),
            AutoSize = true,
            Location = new Point(24, 16)
        };

        var subtitle = new Label
        {
            Text = "Английский интерфейс → русский. Фильтры пропускают известные никнеймы, чат и подписи на карте.",
            ForeColor = Color.FromArgb(158, 164, 176),
            AutoSize = true,
            Location = new Point(26, 50)
        };

        var pathLabel = new Label
        {
            Text = "Папка игры:",
            ForeColor = Color.FromArgb(158, 164, 176),
            AutoSize = true,
            Location = new Point(24, 92)
        };

        _pathBox.Location = new Point(122, 89);
        _pathBox.Size = new Size(600, 27);
        _pathBox.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _pathBox.BackColor = Color.FromArgb(32, 35, 42);
        _pathBox.ForeColor = Color.FromArgb(230, 232, 238);
        _pathBox.BorderStyle = BorderStyle.FixedSingle;
        _pathBox.TextChanged += (_, _) => UpdateStatus();

        _browseButton.Text = "Обзор...";
        _browseButton.Location = new Point(734, 88);
        _browseButton.FlatStyle = FlatStyle.Flat;
        _browseButton.BackColor = Color.FromArgb(42, 47, 56);
        _browseButton.ForeColor = Color.FromArgb(226, 230, 238);
        _browseButton.FlatAppearance.BorderSize = 0;
        _browseButton.Size = new Size(120, 29);
        _browseButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _browseButton.Click += BrowseButton_Click;

        _statusLabel.Location = new Point(122, 122);
        _statusLabel.Size = new Size(732, 22);
        _statusLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _statusLabel.AutoEllipsis = true;
        _statusLabel.ForeColor = Color.FromArgb(200, 205, 214);
        _statusLabel.Text = "Статус: проверка...";

        _installButton.Text = "Установить";
        _installButton.Location = new Point(24, 160);
        _installButton.Size = new Size(150, 36);
        _installButton.BackColor = Color.FromArgb(46, 125, 50);
        _installButton.ForeColor = Color.White;
        _installButton.FlatStyle = FlatStyle.Flat;
        _installButton.FlatAppearance.BorderSize = 0;
        _installButton.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _installButton.Click += InstallButton_Click;

        _restoreButton.Text = "Восстановить";
        _restoreButton.Location = new Point(190, 160);
        _restoreButton.Size = new Size(150, 36);
        _restoreButton.FlatStyle = FlatStyle.Flat;
        _restoreButton.BackColor = Color.FromArgb(42, 47, 56);
        _restoreButton.ForeColor = Color.FromArgb(226, 230, 238);
        _restoreButton.Click += RestoreButton_Click;

        _checkButton.Text = "Проверить";
        _checkButton.Location = new Point(356, 160);
        _checkButton.Size = new Size(120, 36);
        _checkButton.FlatStyle = FlatStyle.Flat;
        _checkButton.BackColor = Color.FromArgb(42, 47, 56);
        _checkButton.ForeColor = Color.FromArgb(226, 230, 238);
        _checkButton.Click += CheckButton_Click;

        _openButton.Text = "Открыть папку";
        _openButton.Location = new Point(492, 160);
        _openButton.Size = new Size(140, 36);
        _openButton.FlatStyle = FlatStyle.Flat;
        _openButton.BackColor = Color.FromArgb(42, 47, 56);
        _openButton.ForeColor = Color.FromArgb(226, 230, 238);
        _openButton.Click += OpenButton_Click;

        var protectedLabel = new Label
        {
            Text = "✓ фильтр никнеймов активен",
            ForeColor = Color.FromArgb(92, 184, 106),
            AutoSize = true,
            Location = new Point(664, 169),
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };

        var logGroup = new GroupBox
        {
            Text = "Журнал",
            BackColor = Color.FromArgb(30, 34, 42),
            ForeColor = Color.FromArgb(200, 205, 214),
            Location = new Point(24, 212),
            Size = new Size(832, 392),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
        };

        _logBox.Multiline = true;
        _logBox.ReadOnly = true;
        _logBox.ScrollBars = ScrollBars.None;
        _logBox.WordWrap = false;
        _logBox.Dock = DockStyle.Fill;
        _logBox.Font = new Font("Consolas", 9F);
        _logBox.BackColor = Color.FromArgb(30, 34, 42);
        _logBox.ForeColor = Color.FromArgb(208, 212, 220);
        logGroup.Controls.Add(_logBox);

        var footer = new Label
        {
            Text = "После обновления игры установку нужно повторить. Для машинного перевода нужен интернет. Версия 1.0.1.",
            ForeColor = Color.FromArgb(150, 156, 166),
            AutoSize = true,
            Location = new Point(26, 616),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left
        };

        Controls.AddRange(new Control[]
        {
            title, subtitle, pathLabel, _pathBox, _browseButton, _statusLabel,
            _installButton, _restoreButton, _checkButton, _openButton, protectedLabel,
            logGroup, footer
        });
    }

    private void InitializePatcher()
    {
        Log("GeoGuessr Duels RU Patcher 1.0.1");
        Log("Никнеймы, чат и названия на карте не переводятся.");

        string gameDir = GameLocator.FindGameDir();
        if (gameDir.Length > 0)
        {
            _pathBox.Text = gameDir;
            Log("Игра найдена: " + gameDir);
        }
        else
        {
            Log("Игра не найдена автоматически. Укажите папку GeoGuessr Duels вручную.");
        }

        if (IsGameRunning())
            Log("Внимание: игра запущена. Перед установкой её нужно закрыть.");

        UpdateStatus();
    }

    private string? GetAsarPath()
    {
        string raw = _pathBox.Text.Trim().Trim('"');
        if (raw.Length == 0) return null;

        try
        {
            string fullPath = Path.GetFullPath(raw);
            string? candidate = null;

            if (File.Exists(fullPath) &&
                string.Equals(Path.GetFileName(fullPath), "app.asar", StringComparison.OrdinalIgnoreCase))
            {
                candidate = fullPath;
            }
            else
            {
                string direct = Path.Combine(fullPath, "app.asar");
                if (File.Exists(direct)) candidate = direct;

                string nested = Path.Combine(fullPath, "resources", "app.asar");
                if (candidate == null && File.Exists(nested)) candidate = nested;
            }

            if (candidate == null) return null;

            // Не даём случайно изменить app.asar другого Electron-приложения.
            string? resourcesDir = Path.GetDirectoryName(candidate);
            string? gameDir = resourcesDir == null ? null : Directory.GetParent(resourcesDir)?.FullName;
            string resourcesName = resourcesDir == null ? "" : Path.GetFileName(resourcesDir);
            string gameName = gameDir == null ? "" : Path.GetFileName(gameDir);
            if (!string.Equals(resourcesName, "resources", StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(gameName, "GeoGuessr Duels", StringComparison.OrdinalIgnoreCase))
                return null;

            return candidate;
        }
        catch (ArgumentException) { }
        catch (NotSupportedException) { }
        catch (PathTooLongException) { }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }

        return null;
    }

    private string GetGameDir()
    {
        string? asar = GetAsarPath();
        if (asar == null) return _pathBox.Text.Trim();

        string? resources = Path.GetDirectoryName(asar);
        return resources == null ? _pathBox.Text.Trim() : Directory.GetParent(resources)?.FullName ?? resources;
    }

    private void UpdateStatus()
    {
        string? asar = GetAsarPath();
        if (asar == null)
        {
            _restoreButton.Enabled = false;
            _statusLabel.Text = "Статус: app.asar не найден. Укажите папку игры.";
            _statusLabel.ForeColor = Color.Firebrick;
            return;
        }

        string backup = asar + ".original";
        PatchState state;
        try
        {
            state = AsarPatcher.GetState(asar, backup);
        }
        catch (Exception ex)
        {
            _restoreButton.Enabled = false;
            _statusLabel.Text = "Статус: не удалось прочитать app.asar — " + ex.Message;
            _statusLabel.ForeColor = Color.Firebrick;
            return;
        }

        string running = IsGameRunning() ? "  ⚠ игра запущена" : "";

        switch (state)
        {
            case PatchState.Installed:
                _restoreButton.Enabled = !_busy;
                _statusLabel.Text = "Статус: русификатор установлен." + running;
                _statusLabel.ForeColor = Color.FromArgb(46, 125, 50);
                break;
            case PatchState.BackupOnly:
                _restoreButton.Enabled = false;
                _statusLabel.Text = "Статус: патч отсутствует, резервная копия сохранена." + running;
                _statusLabel.ForeColor = Color.FromArgb(92, 99, 110);
                break;
            case PatchState.NotInstalled:
                _restoreButton.Enabled = false;
                _statusLabel.Text = "Статус: русификатор не установлен." + running;
                _statusLabel.ForeColor = Color.FromArgb(92, 99, 110);
                break;
            default:
                _restoreButton.Enabled = false;
                _statusLabel.Text = "Статус: app.asar не найден." + running;
                _statusLabel.ForeColor = Color.Firebrick;
                break;
        }
    }

    private async void InstallButton_Click(object? sender, EventArgs e)
    {
        if (_busy) return;

        string? asar = GetAsarPath();
        if (asar == null)
        {
            MessageBox.Show(this,
                "Не найден resources\\app.asar внутри папки GeoGuessr Duels.\n\n" +
                "Укажите папку игры или её папку resources. Другие Electron-приложения патчер не изменяет.",
                "Файл не найден", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (!await EnsureGameClosedAsync()) return;

        string backup = asar + ".original";
        DialogResult confirm = MessageBox.Show(this,
            "Установить русификатор?\n\n" +
            "Будет изменён файл:\n" + asar + "\n\n" +
            "Оригинал сохранится как app.asar.original.",
            "Установка", MessageBoxButtons.OKCancel, MessageBoxIcon.Question);
        if (confirm != DialogResult.OK) return;

        DialogResult translationChoice = MessageBox.Show(this,
            "Для перевода неизвестных фраз патчер обращается к Google Translate и отправляет туда текст интерфейса. Cookies аккаунта не передаются.\n\n" +
            "Да — разрешить онлайн-перевод.\nНет — использовать только встроенный словарь, без сетевых запросов.",
            "Онлайн-перевод и конфиденциальность", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Information);
        if (translationChoice == DialogResult.Cancel) return;
        bool allowOnlineTranslation = translationChoice == DialogResult.Yes;

        string translator;
        try
        {
            translator = LoadTranslator();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        bool ok = await RunBusyAsync("Установка русификатора",
            () => Task.Run(() => AsarPatcher.Install(asar, backup, translator, allowOnlineTranslation, Log)));

        if (ok)
        {
            MessageBox.Show(this,
                "Готово. Запустите игру из Steam.\n\n" +
                "Первый запуск может занять несколько секунд: переводчик загружает словарь.",
                "Установлено", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private async void RestoreButton_Click(object? sender, EventArgs e)
    {
        if (_busy) return;

        string? asar = GetAsarPath();
        if (asar == null)
        {
            MessageBox.Show(this, "Не найден resources\\app.asar внутри папки GeoGuessr Duels.", "Ошибка",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        string backup = asar + ".original";
        if (!File.Exists(backup))
        {
            MessageBox.Show(this,
                "Резервная копия не найдена:\n" + backup + "\n\n" +
                "Восстанавливать нечего.",
                "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (!await EnsureGameClosedAsync()) return;

        DialogResult confirm = MessageBox.Show(this,
            "Восстановить оригинальный app.asar?\n\nРусификатор будет удалён.",
            "Восстановление", MessageBoxButtons.OKCancel, MessageBoxIcon.Question);
        if (confirm != DialogResult.OK) return;

        bool ok = await RunBusyAsync("Восстановление оригинала",
            () => Task.Run(() => AsarPatcher.Restore(asar, backup, Log)));

        if (ok)
        {
            MessageBox.Show(this, "Оригинальный app.asar восстановлен.",
                "Готово", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private void CheckButton_Click(object? sender, EventArgs e)
    {
        UpdateStatus();
        Log("Проверка: " + _statusLabel.Text);
    }

    private void BrowseButton_Click(object? sender, EventArgs e)
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "Выберите папку GeoGuessr Duels",
            UseDescriptionForTitle = true,
            ShowNewFolderButton = false
        };

        string current = GetGameDir();
        if (Directory.Exists(current)) dialog.SelectedPath = current;

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _pathBox.Text = dialog.SelectedPath;
            Log("Выбрана папка: " + dialog.SelectedPath);
            UpdateStatus();
        }
    }

    private void OpenButton_Click(object? sender, EventArgs e)
    {
        string dir = GetGameDir();
        if (!Directory.Exists(dir))
        {
            MessageBox.Show(this, "Папка игры не найдена.", "Ошибка",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = dir,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Не удалось открыть папку",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private Task<bool> EnsureGameClosedAsync()
    {
        Process[] processes;
        try
        {
            processes = Process.GetProcessesByName("GeoGuessr");
        }
        catch (Exception ex)
        {
            Log("Не удалось проверить состояние игры: " + ex.Message);
            return Task.FromResult(false);
        }

        if (processes.Length == 0) return Task.FromResult(true);

        DialogResult result = MessageBox.Show(this,
            "Игра GeoGuessr запущена. Сохраните прогресс и закройте игру обычным способом, затем повторите операцию.",
            "Игра запущена", MessageBoxButtons.OKCancel, MessageBoxIcon.Warning);
        foreach (Process process in processes) process.Dispose();
        if (result != DialogResult.OK)
        {
            Log("Операция отменена: игра запущена.");
            return Task.FromResult(false);
        }

        MessageBox.Show(this,
            "Патчер не будет принудительно завершать игровые процессы. Закройте GeoGuessr вручную и нажмите «Установить» или «Восстановить» ещё раз.",
            "Закройте игру", MessageBoxButtons.OK, MessageBoxIcon.Information);
        return Task.FromResult(false);
    }

    private async Task<bool> RunBusyAsync(string title, Func<Task> action)
    {
        SetBusy(true);
        Log("--- " + title + " ---");
        try
        {
            await action();
            return true;
        }
        catch (Exception ex)
        {
            Log("ОШИБКА: " + ex.Message);
            MessageBox.Show(this,
                ex.Message + "\n\nЕсли файл защищён, запустите патчер от имени администратора.",
                "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
        finally
        {
            SetBusy(false);
            UpdateStatus();
        }
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        _installButton.Enabled = !busy;
        _restoreButton.Enabled = !busy;
        _checkButton.Enabled = !busy;
        _browseButton.Enabled = !busy;
        _openButton.Enabled = !busy;
        _pathBox.Enabled = !busy;
        UseWaitCursor = busy;
    }

    private static bool IsGameRunning()
    {
        Process[] processes = Array.Empty<Process>();
        try
        {
            processes = Process.GetProcessesByName("GeoGuessr");
            return processes.Any(process =>
            {
                // Если Windows не даёт прочитать состояние процесса, считаем его
                // активным. Это безопаснее, чем изменять app.asar во время игры.
                try { return !process.HasExited; }
                catch { return true; }
            });
        }
        catch
        {
            // Не удалось проверить процессы — запрещаем изменение файлов.
            return true;
        }
        finally
        {
            foreach (Process process in processes) process.Dispose();
        }
    }

    private static string LoadTranslator()
    {
        using Stream? stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("translator.js");
        if (stream == null)
            throw new InvalidOperationException("Встроенный translator.js не найден в сборке.");

        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    private void Log(string message)
    {
        try
        {
            if (IsDisposed || Disposing || !_logBox.IsHandleCreated) return;

            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => Log(message)));
                return;
            }

            if (_logBox.TextLength > 200_000)
                _logBox.Clear();

            _logBox.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + message + Environment.NewLine);
            _logBox.SelectionStart = _logBox.TextLength;
            _logBox.ScrollToCaret();
        }
        catch
        {
            // Окно уже закрывается.
        }
    }
}
