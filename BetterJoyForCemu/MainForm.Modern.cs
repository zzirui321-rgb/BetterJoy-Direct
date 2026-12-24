using System;
using System.Collections.Generic;
using System.Configuration;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Win32;

namespace BetterJoyForCemu {
    public partial class MainForm {
        private Label connectionStatus;
        private Label driverStatus;
        private Label guideText;
        private Label[] playerLabels;
        private Button[] slotButtons;
        private Button[] locateButtons;
        private Button bluetoothButton;
        private Button xboxTestButton;
        private FlowLayoutPanel actionsPanel;
        private readonly Dictionary<Control, int> actionWidths = new Dictionary<Control, int>();
        private Button languageButton;
        private Button themeButton;
        private Label subtitleLabel;
        private RoundedPanel statusPanel;
        private RoundedPanel projectPanel;
        private RoundedTable quickOptionsPanel;
        private RoundedTable[] deviceCards;
        private Timer themeTimer;
        private UiTheme themeFrom, themeTo;
        private DateTime themeStart;
        private CheckBox steamShortcutsBox;
        private Label gyroModeLabel;
        private ComboBox gyroModeBox;
        private Button buttonLayoutButton;
        private Label buttonLayoutHint;
        private TabPage guideTab;
        private TabPage logTab;
        private TabPage advancedTab;
        private Timer statusTimer;
        private UiTextCatalog uiText;
        private bool updatingQuickOptions;

        public static bool PreviewOnly;
        public static string PreviewLanguage;
        public static string PreviewTheme;

        private void BuildModernInterface() {
            uiText = UiTextCatalog.ForCode(PreviewLanguage ?? ConfigurationManager.AppSettings["UiLanguage"]);
            UiTheme.Current = UiTheme.ForCode(PreviewTheme ?? ConfigurationManager.AppSettings["UiTheme"]);

            SuspendLayout();
            AutoSize = false;
            AutoSizeMode = AutoSizeMode.GrowOnly;
            AutoScaleMode = AutoScaleMode.Dpi;
            DoubleBuffered = true;
            Font = new Font("Microsoft YaHei UI", 10);
            ClientSize = new Size(900, 700);
            MinimumSize = new Size(760, 620);
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            Controls.Clear();

            var root = new TableLayoutPanel {
                Dock = DockStyle.Fill,
                Padding = new Padding(24),
                ColumnCount = 1,
                RowCount = 7
            };
            // Keep the original 980x820 composition while using a smaller default window.
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 82));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 174));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 82));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 29));
            Controls.Add(root);

            var heading = new Panel { Dock = DockStyle.Fill };
            heading.Controls.Add(new Label {
                Text = "BetterJoy Direct",
                Font = new Font("Segoe UI", 25, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(0, 0)
            });
            subtitleLabel = new Label {
                Text = "SWITCH PRO  →  USB / BLUETOOTH  →  XBOX 360",
                AutoSize = true,
                Location = new Point(2, 57)
            };
            heading.Controls.Add(subtitleLabel);
            projectPanel = CreateProjectPanel();
            heading.Controls.Add(projectPanel);
            root.Controls.Add(heading, 0, 0);

            var status = statusPanel = new RoundedPanel {
                Dock = DockStyle.Fill,
                Padding = new Padding(18),
                Radius = 12
            };
            connectionStatus = new Label {
                AutoSize = true,
                Font = new Font("Microsoft YaHei UI", 12, FontStyle.Bold),
                Location = new Point(18, 12)
            };
            driverStatus = new Label { AutoSize = true, Location = new Point(18, 43) };
            status.Controls.Add(connectionStatus);
            status.Controls.Add(driverStatus);
            root.Controls.Add(status, 0, 1);

            var devices = new TableLayoutPanel {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                Padding = new Padding(0, 14, 0, 7)
            };
            slotButtons = new[] { con1, con2, con3, con4 };
            locateButtons = new[] { loc1, loc2, loc3, loc4 };
            playerLabels = new Label[4];
            deviceCards = new RoundedTable[4];
            for (int i = 0; i < 4; i++) {
                devices.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
                var card = deviceCards[i] = new RoundedTable {
                    Dock = DockStyle.Fill,
                    Margin = new Padding(0, 0, i == 3 ? 0 : 12, 0),
                    RowCount = 3,
                    Radius = 12
                };
                card.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
                card.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
                card.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
                playerLabels[i] = new Label {
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleCenter,
                    BackColor = Color.Transparent // lets the rounded card corners show through
                };
                card.Controls.Add(playerLabels[i], 0, 0);

                slotButtons[i].Dock = DockStyle.Fill;
                slotButtons[i].Margin = new Padding(12, 2, 12, 2);
                slotButtons[i].BackgroundImageLayout = ImageLayout.Zoom;
                slotButtons[i].BackgroundImage = null;
                slotButtons[i].Font = new Font("Microsoft YaHei UI", 11);
                slotButtons[i].FlatStyle = FlatStyle.Flat;
                slotButtons[i].FlatAppearance.BorderSize = 0;
                card.Controls.Add(slotButtons[i], 0, 1);

                locateButtons[i].Dock = DockStyle.Fill;
                locateButtons[i].Margin = new Padding(12, 2, 12, 6);
                StyleButton(locateButtons[i]);
                card.Controls.Add(locateButtons[i], 0, 2);
                devices.Controls.Add(card, i, 0);
            }
            root.Controls.Add(devices, 0, 2);

            var actions = actionsPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true };
            actions.SizeChanged += (s, e) => FitActionRow();
            bluetoothButton = new Button { Width = 147, Height = 35 };
            bluetoothButton.Click += (s, e) => Process.Start(new ProcessStartInfo("ms-settings:bluetooth") { UseShellExecute = true });
            xboxTestButton = new Button { Width = 138, Height = 35 };
            xboxTestButton.Click += (s, e) => Process.Start("joy.cpl");
            btn_open3rdP.Size = new Size(140, 35);
            AutoCalibrate.Size = new Size(128, 35);
            languageButton = new Button { Width = 96, Height = 35 };
            languageButton.Click += (s, e) => ToggleLanguage();
            themeButton = new Button { Width = 140, Height = 35 };
            themeButton.Click += (s, e) => CycleTheme();
            foreach (var button in new[] { bluetoothButton, xboxTestButton, btn_open3rdP, AutoCalibrate, languageButton, themeButton }) {
                StyleButton(button);
                actions.Controls.Add(button);
            }
            AutoCalibrate.Visible = allowCalibration;
            root.Controls.Add(actions, 0, 3);

            var quickOptions = quickOptionsPanel = new RoundedTable {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(11, 7, 11, 4),
                Radius = 12
            };
            quickOptions.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            quickOptions.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            var primaryOptions = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = new Padding(0) };
            var layoutOptions = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = new Padding(0) };
            steamShortcutsBox = new CheckBox { AutoSize = true, Checked = RuntimeOptions.SteamShortcutsEnabled, Margin = new Padding(0, 2, 22, 0) };
            gyroModeLabel = new Label { AutoSize = true, Margin = new Padding(0, 4, 8, 0) };
            gyroModeBox = new ThemedComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 185, Margin = new Padding(0) };
            primaryOptions.Controls.Add(steamShortcutsBox);
            primaryOptions.Controls.Add(gyroModeLabel);
            primaryOptions.Controls.Add(gyroModeBox);
            buttonLayoutButton = new Button { Width = 230, Height = 30, Margin = new Padding(0) };
            StyleButton(buttonLayoutButton);
            buttonLayoutHint = new Label { AutoSize = true, Margin = new Padding(10, 6, 0, 0) };
            layoutOptions.Controls.Add(buttonLayoutButton);
            layoutOptions.Controls.Add(buttonLayoutHint);
            quickOptions.Controls.Add(primaryOptions, 0, 0);
            quickOptions.Controls.Add(layoutOptions, 0, 1);
            root.Controls.Add(quickOptions, 0, 4);
            buttonLayoutButton.Click += (s, e) => {
                string layout = RuntimeOptions.ButtonLayout == RuntimeOptions.LayoutNintendo
                    ? RuntimeOptions.LayoutXbox : RuntimeOptions.LayoutNintendo;
                RuntimeOptions.SetButtonLayout(layout);
                bool swapAB, swapXY;
                RuntimeOptions.GetButtonSwaps(out swapAB, out swapXY);
                SaveAppSettings("SwapAB", swapAB ? "true" : "false", "SwapXY", swapXY ? "true" : "false");
                RefreshButtonLayout();
            };

            steamShortcutsBox.CheckedChanged += (s, e) => {
                if (updatingQuickOptions) return;
                RuntimeOptions.SetSteamShortcuts(steamShortcutsBox.Checked);
                SaveAppSetting("EnableSteamShortcuts", steamShortcutsBox.Checked ? "true" : "false");
                RefreshConnectionStatus();
            };
            gyroModeBox.SelectedIndexChanged += (s, e) => {
                if (updatingQuickOptions || gyroModeBox.SelectedIndex < 0) return;
                string mode = GyroModeFromIndex(gyroModeBox.SelectedIndex);
                RuntimeOptions.SetGyroMode(mode);
                SaveAppSetting("GyroToJoyOrMouse", mode);
                RefreshConnectionStatus();
            };

            var tabs = new ThemedTabControl { Dock = DockStyle.Fill };
            guideTab = new TabPage { Padding = new Padding(16) };
            guideText = new Label { Dock = DockStyle.Fill };
            guideTab.Controls.Add(guideText);
            tabs.TabPages.Add(guideTab);

            logTab = new TabPage { Padding = new Padding(8) };
            console.Dock = DockStyle.Fill;
            console.Font = new Font("Consolas", 10);
            console.BorderStyle = BorderStyle.None;
            logTab.Controls.Add(console);
            tabs.TabPages.Add(logTab);

            advancedTab = new TabPage { Padding = new Padding(8) };
            settingsTable.Dock = DockStyle.Top;
            settingsTable.AutoSize = true;
            settingsTable.ColumnStyles.Clear();
            settingsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65));
            settingsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35));
            var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            scroll.Controls.Add(settingsTable);
            settingsApply.Dock = DockStyle.Bottom;
            settingsApply.Height = 36;
            StyleButton(settingsApply);
            advancedTab.Controls.Add(scroll);
            advancedTab.Controls.Add(settingsApply);
            tabs.TabPages.Add(advancedTab);
            root.Controls.Add(tabs, 0, 5);

            var footer = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
            // The designer mirrors these two boxes (RightToLeft), which put the tick box after the text.
            // Every footer option uses the same layout instead: tick box first, then the text.
            foreach (var box in new[] { passiveScanBox, startInTrayBox }) {
                box.RightToLeft = RightToLeft.No;
                box.CheckAlign = ContentAlignment.MiddleLeft;
                box.AutoSize = true;
                box.Margin = new Padding(0, 0, 24, 0);
            }
            footer.Controls.Add(passiveScanBox);
            footer.Controls.Add(startInTrayBox);
            InitializeUpdateChecks(footer);
            root.Controls.Add(footer, 0, 6);

            ApplyLanguage();
            ApplyTheme();
            statusTimer = new Timer { Interval = 800 };
            statusTimer.Tick += (s, e) => RefreshConnectionStatus();
            statusTimer.Start();
            FormClosed += (s, e) => statusTimer.Dispose();
            SystemEvents.UserPreferenceChanged += OnSystemPreferenceChanged;
            FormClosed += (s, e) => SystemEvents.UserPreferenceChanged -= OnSystemPreferenceChanged;
            ResumeLayout(true);
        }

        protected override void OnHandleCreated(EventArgs e) {
            base.OnHandleCreated(e);
            UiTheme.ApplyTitleBar(this, UiTheme.Current.IsDark);
        }

        private static void StyleButton(Button button) {
            UiTheme.Current.StyleButton(button);
            button.Font = new Font("Microsoft YaHei UI", 10);
            button.Cursor = Cursors.Hand;
        }

        private void ToggleLanguage() {
            uiText = uiText.Toggle();
            ApplyLanguage();
            SaveLanguagePreference();
        }

        private void ApplyLanguage() {
            Text = uiText["WindowTitle"] + " · v" + ProjectInfo.Version;
            connectionStatus.Text = uiText["WaitingInitial"];
            driverStatus.Text = uiText["DriverChecking"];
            for (int i = 0; i < playerLabels.Length; i++) {
                playerLabels[i].Text = String.Format(uiText["Player"], i + 1);
                locateButtons[i].Text = uiText["Locate"];
                if (!slotButtons[i].Enabled) slotButtons[i].Text = uiText["Disconnected"];
            }
            bluetoothButton.Text = uiText["ConnectBluetooth"];
            xboxTestButton.Text = uiText["TestXbox"];
            btn_open3rdP.Text = uiText["ThirdParty"];
            AutoCalibrate.Text = uiText["Calibrate"];
            languageButton.Text = uiText["LanguageButton"];
            RefreshThemeButton();
            FitActionRow();
            guideTab.Text = uiText["GuideTab"];
            logTab.Text = uiText["LogTab"];
            advancedTab.Text = uiText["AdvancedTab"];
            guideText.Text = uiText["GuideBody"];
            settingsApply.Text = uiText["SaveRestart"];
            passiveScanBox.Text = uiText["AutoReconnect"];
            startInTrayBox.Text = uiText["StartInTray"];
            steamShortcutsBox.Text = uiText["SteamShortcutsToggle"];
            gyroModeLabel.Text = uiText["GyroModeLabel"];
            RefreshGyroModeItems();
            RefreshButtonLayout();
            RefreshProjectInfo();
            exitToolStripMenuItem.Text = uiText["Exit"];
            notifyIcon.BalloonTipText = uiText["TrayHint"];
            RefreshConnectionStatus();
        }

        private void SaveLanguagePreference() {
            SaveAppSetting("UiLanguage", uiText.Code);
        }

        private void CycleTheme() {
            TransitionToTheme(UiTheme.Current.Next());
            RefreshThemeButton();
            SaveAppSetting("UiTheme", themeTo != null ? themeTo.Mode : UiTheme.Current.Mode);
        }

        // Keeps the action buttons on one row. When the labels get wider than the window (a long
        // translation or the theme button), the buttons give up some width, never below their text,
        // instead of wrapping out of view; they get their own width back when there is room again.
        private void FitActionRow() {
            if (actionsPanel == null) return;
            var buttons = new List<Button>();
            int total = 0;
            foreach (Control control in actionsPanel.Controls) {
                if (control == AutoCalibrate && !allowCalibration) continue;
                int preferred;
                if (!actionWidths.TryGetValue(control, out preferred)) {
                    preferred = control.Width;
                    actionWidths[control] = preferred;
                }
                control.Width = preferred;
                total += preferred + control.Margin.Horizontal;
                var button = control as Button;
                if (button != null) buttons.Add(button);
            }
            int excess = total - (actionsPanel.ClientSize.Width - 6);
            for (int pass = 0; pass < 4 && excess > 0 && buttons.Count > 0; pass++) {
                int share = Math.Max(1, excess / buttons.Count);
                foreach (Button button in buttons) {
                    int floor = TextRenderer.MeasureText(button.Text, button.Font).Width + 8;
                    int cut = Math.Min(share, Math.Max(0, button.Width - floor));
                    button.Width -= cut;
                    excess -= cut;
                }
            }
        }

        private void RefreshThemeButton() {
            themeButton.Text = UiTheme.ButtonLabel(UiTheme.Current.Mode, uiText.Code);
        }

        // An automatic theme follows Windows when the user switches between light and dark apps.
        private void OnSystemPreferenceChanged(object sender, UserPreferenceChangedEventArgs e) {
            if (e.Category != UserPreferenceCategory.General || IsDisposed || Disposing) return;
            if (UiTheme.Current.Mode != UiTheme.AutoMode) return;
            if (InvokeRequired) { BeginInvoke(new Action(ApplySystemTheme)); return; }
            ApplySystemTheme();
        }

        private void ApplySystemTheme() {
            if (IsDisposed || Disposing) return;
            UiTheme refreshed = UiTheme.Current.Refresh();
            if (refreshed.IsDark == UiTheme.Current.IsDark) return;
            TransitionToTheme(refreshed);
        }

        // Fades the palette from the current theme to the target one over a short moment.
        private void TransitionToTheme(UiTheme target) {
            if (themeTimer != null) themeTimer.Stop();
            if (!IsHandleCreated || !Visible || WindowState == FormWindowState.Minimized) {
                UiTheme.Current = target;
                themeTo = null;
                ApplyTheme();
                return;
            }
            themeFrom = UiTheme.Current;
            themeTo = target;
            // The structural switch (title bar, drop-down painting) happens once, up front, and can
            // take a moment, so the fade only starts counting after it is done.
            UiTheme.Current = UiTheme.Blend(themeFrom, themeTo, 0f);
            ApplyTheme();
            themeStart = DateTime.UtcNow;
            if (themeTimer == null) {
                themeTimer = new Timer { Interval = 15 };
                themeTimer.Tick += (s, e) => ThemeStep();
                FormClosed += (s, e) => themeTimer.Dispose();
            }
            themeTimer.Start();
        }

        private void ThemeStep() {
            double elapsed = (DateTime.UtcNow - themeStart).TotalMilliseconds / 180.0;
            if (elapsed >= 1.0) {
                themeTimer.Stop();
                UiTheme.Current = themeTo;
                themeTo = null;
                ApplyTheme();
                return;
            }
            float eased = (float)(1.0 - Math.Pow(1.0 - elapsed, 3));
            UiTheme.Current = UiTheme.Blend(themeFrom, themeTo, eased);
            ApplyTheme(true);
        }

        private void ApplyTheme() {
            ApplyTheme(false);
        }

        private void ApplyTheme(bool colorsOnly) {
            UiTheme t = UiTheme.Current;
            SuspendLayout();
            BackColor = t.Window;
            ForeColor = t.Text;
            t.Apply(this, colorsOnly);

            subtitleLabel.ForeColor = t.Muted;
            statusPanel.BackColor = t.StatusOk;
            foreach (var card in deviceCards) { card.BackColor = t.Surface; card.BorderColor = t.Border; }
            foreach (var label in playerLabels) label.ForeColor = t.Muted;
            quickOptionsPanel.BackColor = t.Surface;
            quickOptionsPanel.BorderColor = t.Border;
            projectPanel.BackColor = t.Surface;
            projectPanel.BorderColor = t.Border;
            projectVersion.BackColor = t.Badge;
            projectVersion.ForeColor = t.ButtonText;
            guideTab.BackColor = t.Surface;
            logTab.BackColor = t.Surface;
            advancedTab.BackColor = t.Surface;
            console.BackColor = t.Console;
            console.ForeColor = t.ConsoleText;
            RefreshSlotColors();
            RefreshProjectInfo();

            if (!colorsOnly) UiTheme.ApplyTitleBar(this, t.IsDark);
            ResumeLayout(true);
            Invalidate(true);
        }

        // Connected slots are tinted by battery level; empty slots show the card behind them.
        private void RefreshSlotColors() {
            foreach (Button slot in slotButtons) {
                var joycon = slot.Tag as Joycon;
                slot.ForeColor = UiTheme.Current.Text;
                ButtonSkin.SetRadius(slot, 10);
                slot.BackColor = slot.Enabled && joycon != null
                    ? UiTheme.Current.Battery(joycon.battery) : Color.Transparent;
            }
        }

        private bool SaveAppSetting(string key, string value) {
            return SaveAppSettings(key, value);
        }

        private bool SaveAppSettings(params string[] pairs) {
            try {
                var configFile = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
                for (int i = 0; i < pairs.Length; i += 2) {
                    var setting = configFile.AppSettings.Settings[pairs[i]];
                    if (setting == null)
                        configFile.AppSettings.Settings.Add(pairs[i], pairs[i + 1]);
                    else
                        setting.Value = pairs[i + 1];
                }
                configFile.Save(ConfigurationSaveMode.Modified);
                ConfigurationManager.RefreshSection("appSettings");
                for (int i = 0; i < pairs.Length; i += 2)
                    UpdateSettingsEditorValue(pairs[i], pairs[i + 1]);
                return true;
            } catch (ConfigurationErrorsException) {
                AppendTextBox(uiText["SettingSaveError"] + "\r\n");
            } catch (UnauthorizedAccessException) {
                AppendTextBox(uiText["SettingSaveError"] + "\r\n");
            } catch (IOException) {
                AppendTextBox(uiText["SettingSaveError"] + "\r\n");
            }
            return false;
        }

        private void UpdateSettingsEditorValue(string key, string value) {
            for (int row = 0; row < settingsTable.RowCount; row++) {
                Control keyControl = settingsTable.GetControlFromPosition(0, row);
                Control valueControl = settingsTable.GetControlFromPosition(1, row);
                if (keyControl == null || valueControl == null || keyControl.Text != key) continue;
                if (valueControl is TextBox) {
                    valueControl.Text = value;
                    return;
                }
                if (valueControl is CheckBox) {
                    bool enabled;
                    if (Boolean.TryParse(value, out enabled)) ((CheckBox)valueControl).Checked = enabled;
                    return;
                }
            }
        }

        private void RefreshButtonLayout() {
            string suffix = RuntimeOptions.ButtonLayout == RuntimeOptions.LayoutNintendo ? "Nintendo"
                : RuntimeOptions.ButtonLayout == RuntimeOptions.LayoutXbox ? "Xbox" : "Custom";
            buttonLayoutButton.Text = uiText["ButtonLayout" + suffix];
            buttonLayoutHint.Text = uiText["ButtonLayoutHint" + suffix];
        }

        private void RefreshGyroModeItems() {
            updatingQuickOptions = true;
            try {
                gyroModeBox.Items.Clear();
                gyroModeBox.Items.Add(uiText["GyroOff"]);
                gyroModeBox.Items.Add(uiText["GyroLeftStick"]);
                gyroModeBox.Items.Add(uiText["GyroRightStick"]);
                gyroModeBox.Items.Add(uiText["GyroMouse"]);
                gyroModeBox.SelectedIndex = GyroModeToIndex(RuntimeOptions.GyroMode);
            } finally {
                updatingQuickOptions = false;
            }
        }

        private static int GyroModeToIndex(string mode) {
            if (mode == RuntimeOptions.GyroLeftStick) return 1;
            if (mode == RuntimeOptions.GyroRightStick) return 2;
            if (mode == RuntimeOptions.GyroMouse) return 3;
            return 0;
        }

        private static string GyroModeFromIndex(int index) {
            if (index == 1) return RuntimeOptions.GyroLeftStick;
            if (index == 2) return RuntimeOptions.GyroRightStick;
            if (index == 3) return RuntimeOptions.GyroMouse;
            return RuntimeOptions.GyroOff;
        }

        public string GetUiText(string key) {
            return uiText == null ? key : uiText[key];
        }

        public void SetSlotDisconnected(Button button) {
            if (button != null) button.Text = GetUiText("Disconnected");
        }

        private void RefreshConnectionStatus() {
            int count = Program.mgr == null ? 0 : Program.mgr.j.Count(j => j.state > Joycon.state_.DROPPED);
            connectionStatus.Text = count == 0
                ? uiText["WaitingStatus"]
                : String.Format(uiText["ConnectedStatus"], count);

            driverStatus.Text = Program.emClient == null
                ? uiText["DriverUnavailable"]
                : (RuntimeOptions.SteamShortcutsEnabled ? uiText["DriverReady"] : uiText["DriverReadyNoShortcuts"]);
        }
    }
}
