using System;
using System.Configuration;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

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
        private ComboBox languageBox;
        private bool updatingLanguage;
        private bool languageIsAuto;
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

        private void BuildModernInterface() {
            string configuredLanguage = PreviewLanguage ?? ConfigurationManager.AppSettings["UiLanguage"];
            languageIsAuto = UiTextCatalog.IsAuto(configuredLanguage);
            uiText = UiTextCatalog.ForCode(configuredLanguage);

            SuspendLayout();
            AutoSize = false;
            AutoSizeMode = AutoSizeMode.GrowOnly;
            AutoScaleMode = AutoScaleMode.Dpi;
            DoubleBuffered = true;
            Font = new Font("Microsoft YaHei UI", 10);
            BackColor = Color.FromArgb(242, 245, 249);
            ForeColor = Color.FromArgb(27, 38, 57);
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
            heading.Controls.Add(new Label {
                Text = "SWITCH PRO  →  USB / BLUETOOTH  →  XBOX 360",
                AutoSize = true,
                ForeColor = Color.FromArgb(89, 105, 128),
                Location = new Point(2, 57)
            });
            heading.Controls.Add(CreateProjectPanel());
            root.Controls.Add(heading, 0, 0);

            var status = new Panel {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(224, 241, 237),
                Padding = new Padding(18)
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
            for (int i = 0; i < 4; i++) {
                devices.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
                var card = new TableLayoutPanel {
                    Dock = DockStyle.Fill,
                    BackColor = Color.White,
                    Margin = new Padding(0, 0, i == 3 ? 0 : 12, 0),
                    RowCount = 3
                };
                card.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
                card.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
                card.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
                playerLabels[i] = new Label {
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleCenter,
                    ForeColor = Color.FromArgb(89, 105, 128)
                };
                card.Controls.Add(playerLabels[i], 0, 0);

                slotButtons[i].Dock = DockStyle.Fill;
                slotButtons[i].Margin = new Padding(12, 2, 12, 2);
                slotButtons[i].BackgroundImageLayout = ImageLayout.Zoom;
                slotButtons[i].BackgroundImage = null;
                slotButtons[i].Font = new Font("Microsoft YaHei UI", 11);
                slotButtons[i].FlatStyle = FlatStyle.Flat;
                slotButtons[i].FlatAppearance.BorderSize = 0;
                slotButtons[i].BackColor = Color.White;
                card.Controls.Add(slotButtons[i], 0, 1);

                locateButtons[i].Dock = DockStyle.Fill;
                locateButtons[i].Margin = new Padding(12, 2, 12, 6);
                StyleButton(locateButtons[i]);
                card.Controls.Add(locateButtons[i], 0, 2);
                devices.Controls.Add(card, i, 0);
            }
            root.Controls.Add(devices, 0, 2);

            var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true };
            bluetoothButton = new Button { Width = 147, Height = 35 };
            bluetoothButton.Click += (s, e) => Process.Start(new ProcessStartInfo("ms-settings:bluetooth") { UseShellExecute = true });
            xboxTestButton = new Button { Width = 138, Height = 35 };
            xboxTestButton.Click += (s, e) => Process.Start("joy.cpl");
            btn_open3rdP.Size = new Size(140, 35);
            AutoCalibrate.Size = new Size(128, 35);
            foreach (var button in new[] { bluetoothButton, xboxTestButton, btn_open3rdP, AutoCalibrate }) {
                StyleButton(button);
                actions.Controls.Add(button);
            }
            languageBox = new ComboBox {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 170,
                Margin = new Padding(3, 6, 3, 0),
                Font = new Font("Microsoft YaHei UI", 10),
                Cursor = Cursors.Hand
            };
            languageBox.Items.Add(new LanguageChoice(UiTextCatalog.AutoCode, String.Empty));
            foreach (string code in UiTextCatalog.AvailableCodes)
                languageBox.Items.Add(new LanguageChoice(code, UiTextCatalog.NameOf(code)));
            languageBox.SelectedIndexChanged += (s, e) => ChangeLanguage();
            actions.Controls.Add(languageBox);
            AutoCalibrate.Visible = allowCalibration;
            root.Controls.Add(actions, 0, 3);

            var quickOptions = new TableLayoutPanel {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                BackColor = Color.White,
                Padding = new Padding(11, 7, 11, 4)
            };
            quickOptions.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            quickOptions.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            var primaryOptions = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = new Padding(0) };
            var layoutOptions = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = new Padding(0) };
            steamShortcutsBox = new CheckBox { AutoSize = true, Checked = RuntimeOptions.SteamShortcutsEnabled, Margin = new Padding(0, 2, 22, 0) };
            gyroModeLabel = new Label { AutoSize = true, Margin = new Padding(0, 4, 8, 0) };
            gyroModeBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 185, Margin = new Padding(0) };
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

            var tabs = new TabControl { Dock = DockStyle.Fill };
            guideTab = new TabPage { BackColor = Color.White, Padding = new Padding(16) };
            guideText = new Label { Dock = DockStyle.Fill };
            guideTab.Controls.Add(guideText);
            tabs.TabPages.Add(guideTab);

            logTab = new TabPage { Padding = new Padding(8), BackColor = Color.White };
            console.Dock = DockStyle.Fill;
            console.Font = new Font("Consolas", 10);
            console.BackColor = Color.FromArgb(24, 34, 49);
            console.ForeColor = Color.FromArgb(206, 224, 237);
            console.BorderStyle = BorderStyle.None;
            logTab.Controls.Add(console);
            tabs.TabPages.Add(logTab);

            advancedTab = new TabPage { Padding = new Padding(8), BackColor = Color.White };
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

            var footer = new FlowLayoutPanel { Dock = DockStyle.Fill };
            passiveScanBox.AutoSize = true;
            startInTrayBox.AutoSize = true;
            footer.Controls.Add(passiveScanBox);
            footer.Controls.Add(startInTrayBox);
            InitializeUpdateChecks(footer);
            root.Controls.Add(footer, 0, 6);

            ApplyLanguage();
            statusTimer = new Timer { Interval = 800 };
            statusTimer.Tick += (s, e) => RefreshConnectionStatus();
            statusTimer.Start();
            FormClosed += (s, e) => statusTimer.Dispose();
            ResumeLayout(true);
        }

        private static void StyleButton(Button button) {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.BackColor = Color.FromArgb(227, 234, 243);
            button.ForeColor = Color.FromArgb(29, 58, 92);
            button.Font = new Font("Microsoft YaHei UI", 10);
            button.Cursor = Cursors.Hand;
        }

        // Longer translations widen a button instead of being cut off; the original width is the minimum.
        private static void FitButton(Button button, int minimumWidth) {
            int wanted = TextRenderer.MeasureText(button.Text, button.Font).Width + 30;
            button.Width = Math.Max(minimumWidth, Math.Min(240, wanted));
        }

        // Shrinks the font of a fixed-size button until its text fits on one line.
        private static void FitFont(Button button, float startSize, float minimumSize) {
            float size = startSize;
            Font font = new Font(button.Font.FontFamily, size);
            while (size > minimumSize && TextRenderer.MeasureText(button.Text, font).Width > button.Width - 14) {
                font.Dispose();
                size -= 0.5f;
                font = new Font(button.Font.FontFamily, size);
            }
            button.Font = font;
        }

        private sealed class LanguageChoice {
            public readonly string Code;
            public string Name;
            public LanguageChoice(string code, string name) { Code = code; Name = name; }
            public override string ToString() { return Name; }
        }

        private void ChangeLanguage() {
            var choice = languageBox.SelectedItem as LanguageChoice;
            if (updatingLanguage || choice == null) return;
            bool auto = UiTextCatalog.IsAuto(choice.Code);
            if (auto == languageIsAuto && (auto || choice.Code == uiText.Code)) return;
            languageIsAuto = auto;
            uiText = UiTextCatalog.ForCode(choice.Code);
            ApplyLanguage();
            SaveLanguagePreference();
        }

        private void SelectCurrentLanguage() {
            updatingLanguage = true;
            try {
                ((LanguageChoice)languageBox.Items[0]).Name = uiText["LanguageAuto"];
                // Re-assigning the item makes the combo box repaint its new text.
                languageBox.Items[0] = languageBox.Items[0];
                for (int i = 1; i < languageBox.Items.Count; i++) {
                    if (!languageIsAuto && ((LanguageChoice)languageBox.Items[i]).Code == uiText.Code) {
                        languageBox.SelectedIndex = i;
                        return;
                    }
                }
                languageBox.SelectedIndex = 0;
            } finally {
                updatingLanguage = false;
            }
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
            SelectCurrentLanguage();
            FitButton(bluetoothButton, 147);
            FitButton(xboxTestButton, 138);
            FitButton(btn_open3rdP, 140);
            FitButton(AutoCalibrate, 128);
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
            SaveAppSetting("UiLanguage", languageIsAuto ? UiTextCatalog.AutoCode : uiText.Code);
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
