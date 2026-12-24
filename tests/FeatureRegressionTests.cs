using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using BetterJoyForCemu;

class FeatureRegressionTests {
    static void Fail(string message) {
        Console.Error.WriteLine("FAIL: " + message);
        Environment.Exit(1);
    }

    static void CheckUsbReceiverCalibration(MainForm form) {
        var device = new Joycon(IntPtr.Zero, true, false, .05f, true, "usb-receiver-test", "usb-receiver-test", 0, true, false, false, false, true);
        device.form = form;
        device.battery = 4;
        var load = typeof(Joycon).GetMethod("LoadCalibration", BindingFlags.Instance | BindingFlags.NonPublic);
        var frame = new byte[49]; frame[0] = 0x30; frame[2] = 0x80;
        frame[7] = frame[10] = 0x08;
        frame[8] = frame[11] = 0x80;
        Func<byte[], Action<byte[], int>, byte[]> streamed = (request, observe) => {
            for (int i = 0; i < 10; i++) observe?.Invoke(frame, frame.Length);
            return frame;
        };
        try { load.Invoke(device, new object[] { streamed }); }
        catch (TargetInvocationException e) { Fail("USB Pro cannot start when calibration exchanges return only full 0x30 frames: " + e.InnerException.Message); }
        var process = typeof(Joycon).GetMethod("ProcessInputReport", BindingFlags.Instance | BindingFlags.NonPublic);
        process.Invoke(device, new object[] { frame, 49, 0L });
        process.Invoke(device, new object[] { frame, 49, 300L });
        if (!device.InputReady || device.GetStick()[0] != 0 || device.GetStick2()[1] != 0)
            Fail("USB receiver did not settle with both sticks neutral using configured calibration");
        frame[3] = 0x08; frame[6] = 0xff; frame[7] = 0x0b; frame[19] = 0x32;
        process.Invoke(device, new object[] { frame, 49, 320L });
        if (!device.GetButton(Joycon.Button.A) || device.GetStick()[0] < .25f || device.packetCounter != 0 || device.Timestamp != 0)
            Fail("USB receiver fallback did not pass buttons/sticks while suppressing motion");
        frame[3] = 0; frame[6] = 0; frame[7] = 0x08;
        process.Invoke(device, new object[] { frame, 49, 340L });
        if (device.GetButton(Joycon.Button.A) || device.GetStick()[0] != 0)
            Fail("USB receiver fallback did not release input");

        var calibrated = new Joycon(IntPtr.Zero, true, false, .05f, true, "usb-calibration-test", "usb-calibration-test", 0, true, false, false, false, true);
        calibrated.form = form;
        calibrated.battery = 4;
        bool triedFactoryStick = false;
        Func<byte[], Action<byte[], int>, byte[]> calibratedExchange = (request, observe) => {
            if (request[1] == 0x80 && request[0] == 0x12) return streamed(request, observe);
            if (request[1] == 0x60 && request[0] == 0x3d) triedFactoryStick = true;
            var reply = new byte[49]; reply[0] = 0x21; reply[13] = 0x90; reply[14] = 0x10;
            Array.Copy(request, 0, reply, 15, request.Length);
            if (request[4] == 9) {
                for (int i = 20; i < 29; i += 3) { reply[i + 1] = 0x08; reply[i + 2] = 0x80; }
            }
            if (request[1] == 0x80 && (request[0] == 0x2e || request[0] == 0x3a)) {
                reply[21] = reply[23] = reply[25] = 0x40;
            }
            observe(reply, reply.Length);
            return reply;
        };
        load.Invoke(calibrated, new object[] { calibratedExchange });
        process.Invoke(calibrated, new object[] { frame, 49, 0L });
        if (!triedFactoryStick || calibrated.packetCounter != 3)
            Fail("Working factory calibration did not preserve motion after missing user calibration");

        var bluetooth = new Joycon(IntPtr.Zero, true, false, .05f, true, "bluetooth-calibration-test", "bluetooth-calibration-test", 0, true);
        bluetooth.form = form;
        ExpectCalibrationFailure(load, bluetooth, streamed, "Bluetooth Pro unexpectedly used USB fallback");
        ExpectCalibrationFailure(load, calibrated, (request, observe) => {
            for (int i = 0; i < 10; i++) observe(frame, 48);
            return new byte[48];
        }, "Truncated frames incorrectly enabled calibration fallback");
        ExpectCalibrationFailure(load, calibrated, (request, observe) => {
            streamed(request, observe);
            var badReply = new byte[49]; badReply[0] = 0x21; badReply[14] = 0x10;
            observe(badReply, badReply.Length);
            return badReply;
        }, "Malformed SPI response incorrectly enabled calibration fallback");
        Console.WriteLine("PASS: USB-only streaming calibration fallback, factory preference, strict reply validation, and neutral gameplay input");
    }

    static void PackStickAxes(byte[] report, int offset, int x, int y) {
        report[offset] = (byte)x;
        report[offset + 1] = (byte)((x >> 8) | (y << 4));
        report[offset + 2] = (byte)(y >> 4);
    }

    static void CheckInvalidProStickCalibration(MainForm form) {
        var load = typeof(Joycon).GetMethod("LoadCalibration", BindingFlags.Instance | BindingFlags.NonPublic);
        var process = typeof(Joycon).GetMethod("ProcessInputReport", BindingFlags.Instance | BindingFlags.NonPublic);
        foreach (bool usb in new[] { false, true }) {
            foreach (bool validRightFactory in new[] { false, true }) {
                var device = new Joycon(IntPtr.Zero, true, false, .05f, true, "invalid-stick-pro", "invalid-stick-pro", 0, true, usbTransport: usb);
                device.form = form;
                device.battery = 4;
                bool readRightFactory = false;
                Func<byte[], Action<byte[], int>, byte[]> exchange = (request, observe) => {
                    var reply = new byte[49];
                    reply[0] = 0x21;
                    reply[13] = 0x90;
                    reply[14] = 0x10;
                    Array.Copy(request, 0, reply, 15, request.Length);
                    if (request[4] == 9) {
                        for (int i = 20; i < 29; i++) reply[i] = 0xff;
                        if (validRightFactory && request[0] == 0x1d && request[1] == 0x80) {
                            // This user calibration would place the upper endpoint beyond the 12-bit range.
                            PackStickAxes(reply, 20, 2180, 2050);
                            PackStickAxes(reply, 23, 1200, 1200);
                            PackStickAxes(reply, 26, 2400, 1200);
                        }
                        if (validRightFactory && request[0] == 0x46 && request[1] == 0x60) {
                            readRightFactory = true;
                            PackStickAxes(reply, 20, 2180, 2050);
                            PackStickAxes(reply, 23, 1200, 1200);
                            PackStickAxes(reply, 26, 1200, 1200);
                        }
                    }
                    if (request[1] == 0x80 && (request[0] == 0x2e || request[0] == 0x3a))
                        reply[21] = reply[23] = reply[25] = 0x40;
                    observe(reply, reply.Length);
                    return reply;
                };
                load.Invoke(device, new object[] { exchange });

                var frame = new byte[49];
                frame[0] = 0x30;
                frame[2] = 0x80;
                PackStickAxes(frame, 6, 2013, 2004);
                PackStickAxes(frame, 9, validRightFactory ? 2180 : 1990, validRightFactory ? 2050 : 2094);
                process.Invoke(device, new object[] { frame, 49, 0L });
                frame[1] = 3;
                process.Invoke(device, new object[] { frame, 49, 300L });
                if (!device.InputReady || device.GetStick()[0] != 0 || device.GetStick()[1] != 0 ||
                    device.GetStick2()[0] != 0 || device.GetStick2()[1] != 0)
                    Fail("Pro sticks did not settle at center with invalid factory calibration (USB=" + usb + ")");
                if (device.packetCounter < 6)
                    Fail("Invalid stick calibration disabled valid Pro motion samples (USB=" + usb + ")");

                frame[1] = 6;
                frame[3] = 0x08;
                PackStickAxes(frame, 6, 3000, 2048);
                PackStickAxes(frame, 9, validRightFactory ? 2480 : 3000, validRightFactory ? 2050 : 2048);
                process.Invoke(device, new object[] { frame, 49, 320L });
                float rightX = device.GetStick2()[0];
                if (!device.GetButton(Joycon.Button.A) || device.GetStick()[0] < 0.4f ||
                    (validRightFactory ? !readRightFactory || Math.Abs(rightX - 0.25f) > 0.0001f : rightX < 0.4f))
                    Fail("Pro fallback lost gameplay inputs or discarded a valid factory calibration (USB=" + usb + ")");

                frame[1] = 9;
                frame[3] = 0;
                PackStickAxes(frame, 6, 2013, 2004);
                PackStickAxes(frame, 9, validRightFactory ? 2180 : 1990, validRightFactory ? 2050 : 2094);
                process.Invoke(device, new object[] { frame, 49, 340L });
                if (device.GetButton(Joycon.Button.A) || device.GetStick()[0] != 0 || device.GetStick()[1] != 0 ||
                    device.GetStick2()[0] != 0 || device.GetStick2()[1] != 0)
                    Fail("Pro sticks did not return to center after movement (USB=" + usb + ")");
            }
        }
        Console.WriteLine("PASS: invalid Pro stick calibration falls back on Bluetooth and USB, preserving valid calibration and motion");
    }


    static void ExpectCalibrationFailure(MethodInfo load, Joycon device, Func<byte[], Action<byte[], int>, byte[]> exchange, string message) {
        try { load.Invoke(device, new object[] { exchange }); }
        catch (TargetInvocationException e) when (e.InnerException is IOException) { return; }
        Fail(message);
    }

    [STAThread]
    static void Main() {
        var profile = LocateRumbleProfile.FromConfiguration();
        if (profile.Strength > 0.25f)
            Fail("Locate rumble is too strong: " + profile.Strength);
        if (profile.DurationMs > 180)
            Fail("Locate rumble lasts too long: " + profile.DurationMs + "ms");
        if (Math.Abs(profile.Strength - 0.18f) > 0.001f || profile.DurationMs != 120)
            Fail("Packaged locate defaults changed from the gentle 0.18 / 120ms profile");
        if (profile.LowFrequency < 40.875885f || profile.HighFrequency < 81.75177f)
            Fail("Locate rumble frequencies are outside the controller range");

        var chinese = UiTextCatalog.ForCode("zh-CN");
        var english = UiTextCatalog.ForCode("en-US");
        foreach (string key in UiTextCatalog.RequiredKeys) {
            if (!chinese.Contains(key) || String.IsNullOrWhiteSpace(chinese[key]))
                Fail("Missing Chinese UI text: " + key);
            if (!english.Contains(key) || String.IsNullOrWhiteSpace(english[key]))
                Fail("Missing English UI text: " + key);
        }
        if (chinese.Toggle().Code != "en-US" || english.Toggle().Code != "zh-CN")
            Fail("Language toggle does not switch both ways");
        if (UiTextCatalog.ForCode(null).Code != "zh-CN" || UiTextCatalog.ForCode("en-GB").Code != "en-US")
            Fail("Language normalization is inconsistent");
        if (chinese["LanguageButton"] == english["LanguageButton"])
            Fail("Language button does not expose the target language");

        if (UiTheme.ButtonLabel("dark", "en-US") != "Theme: Dark" || UiTheme.ButtonLabel("light", "en-US") != "Theme: Light" ||
            UiTheme.ButtonLabel("auto", "fr-FR") != "Theme: Auto" || UiTheme.ButtonLabel("dark", "zh-CN") != "主题：深色" ||
            UiTheme.ButtonLabel("dark", "zh-TW") == UiTheme.ButtonLabel("dark", "en-US") || UiTheme.ButtonLabel(null, "en-US") != "Theme: Auto")
            Fail("Theme button labels are wrong");
        if (!UiTheme.ForCode("dark", false).IsDark || UiTheme.ForCode("light", true).IsDark)
            Fail("An explicit theme must override the Windows setting");
        if (!UiTheme.ForCode("auto", true).IsDark || UiTheme.ForCode("auto", false).IsDark)
            Fail("The automatic theme does not follow the Windows setting");
        foreach (string unknown in new string[] { null, "", "  ", "blue", "Auto" }) {
            UiTheme fallback = UiTheme.ForCode(unknown, true);
            if (fallback.Mode != UiTheme.AutoMode || !fallback.IsDark)
                Fail("Unknown or empty theme '" + unknown + "' must behave as auto");
        }
        if (UiTheme.ForCode(" DARK ", false).Mode != UiTheme.DarkMode)
            Fail("Theme names are not normalized");
        UiTheme cycle = UiTheme.ForCode("auto", true);
        string order = cycle.Mode; cycle = cycle.Next(); order += ">" + cycle.Mode;
        cycle = cycle.Next(); order += ">" + cycle.Mode; cycle = cycle.Next(); order += ">" + cycle.Mode;
        if (order != "auto>light>dark>auto" || !cycle.IsDark)
            Fail("Theme button does not cycle auto > light > dark > auto: " + order);
        UiTheme blendLight = UiTheme.ForCode("light", false), blendDark = UiTheme.ForCode("dark", false);
        if (UiTheme.Blend(blendLight, blendDark, 0f).Window != blendLight.Window ||
            UiTheme.Blend(blendLight, blendDark, 1f).Window != blendDark.Window ||
            UiTheme.Blend(blendLight, blendDark, 1f).Mode != UiTheme.DarkMode ||
            UiTheme.Mix(System.Drawing.Color.Black, System.Drawing.Color.White, 0.5f).R < 120 ||
            UiTheme.Mix(System.Drawing.Color.Black, System.Drawing.Color.White, 0.5f).R > 135)
            Fail("Theme transition blending does not reach its endpoints");
        if (UiTheme.ForCode("light", true).Battery(4) != System.Drawing.Color.FromArgb(224, 241, 237) ||
            UiTheme.ForCode("light", true).Battery(3) != System.Drawing.Color.FromArgb(224, 241, 237) ||
            UiTheme.ForCode("light", true).Battery(2) != System.Drawing.Color.FromArgb(237, 241, 218) ||
            UiTheme.ForCode("light", true).Battery(1) != System.Drawing.Color.FromArgb(255, 232, 204) ||
            UiTheme.ForCode("light", true).Battery(0) != System.Drawing.Color.FromArgb(253, 219, 217) ||
            UiTheme.ForCode("light", true).Battery(-1) != System.Drawing.Color.FromArgb(253, 219, 217))
            Fail("Light battery colours changed");
        UiTheme darkTheme = UiTheme.ForCode("dark");
        if (darkTheme.Battery(4) == darkTheme.Battery(2) || darkTheme.Battery(2) == darkTheme.Battery(1) ||
            darkTheme.Battery(1) == darkTheme.Battery(0))
            Fail("Dark battery levels are not distinguishable");
        if (darkTheme.Text.GetBrightness() <= darkTheme.Window.GetBrightness() ||
            darkTheme.Text.GetBrightness() <= darkTheme.Surface.GetBrightness() ||
            darkTheme.Muted.GetBrightness() <= darkTheme.Surface.GetBrightness())
            Fail("Dark theme text is not lighter than its backgrounds");
        using (var stockDialog = new System.Windows.Forms.Form()) {
            System.Drawing.Color before = stockDialog.BackColor;
            UiTheme.ForCode("light").ApplyToDialog(stockDialog);
            if (stockDialog.BackColor != before) Fail("The light theme must leave stock dialogs untouched");
        }

        Type installerType = typeof(UiTextCatalog).Assembly.GetType("BetterJoyForCemu.ViGEmBusInstaller");
        if (installerType == null)
            Fail("ViGEmBus installer helper was not included in the application");
        MethodInfo getInstallerPath = installerType.GetMethod("GetInstallerPath", BindingFlags.Static | BindingFlags.NonPublic);
        if (getInstallerPath == null)
            Fail("ViGEmBus installer path resolver was not found");
        string fakeBase = Path.Combine(Path.GetTempPath(), "BetterJoy-Direct-driver-test");
        string resolvedInstallerPath = (string)getInstallerPath.Invoke(null, new object[] { fakeBase });
        string expectedInstallerPath = Path.Combine(fakeBase, "Drivers", "ViGEmBusSetup_x64.msi");
        if (!String.Equals(resolvedInstallerPath, expectedInstallerPath, StringComparison.OrdinalIgnoreCase))
            Fail("ViGEmBus installer path resolved incorrectly: " + resolvedInstallerPath);

        MainForm.PreviewOnly = true;
        MainForm.PreviewLanguage = "zh-CN";
        using (var form = new MainForm()) {
            form.ShowInTaskbar = false;
            form.Opacity = 0;
            form.Show();
            Application.DoEvents();
            CheckInvalidProStickCalibration(form);
            CheckUsbReceiverCalibration(form);
            var receiver = new Joycon(IntPtr.Zero, true, false, .05f, true, "receiver-test", "receiver-test", 0, true, false, false, true);
            receiver.form = form;
            receiver.battery = 0;
            typeof(Joycon).GetMethod("dump_calibration_data", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(receiver, null);
            var processReport = typeof(Joycon).GetMethod("ProcessInputReport", BindingFlags.Instance | BindingFlags.NonPublic);
            var receiverFrame = new byte[49]; receiverFrame[0] = 0x30;
            receiverFrame[7] = receiverFrame[10] = 0x08;
            receiverFrame[8] = receiverFrame[11] = 0x80;
            processReport.Invoke(receiver, new object[] { receiverFrame, 49, 0L });
            processReport.Invoke(receiver, new object[] { receiverFrame, 49, 300L });
            if (!receiver.InputReady) Fail("Receiver neutral gate did not arm with fixed counter");
            int motionSamples = receiver.packetCounter;
            ulong motionTimestamp = receiver.Timestamp;
            for (long time = 320; time <= 3000; time += 20)
                if ((int)processReport.Invoke(receiver, new object[] { receiverFrame, 49, time }) != 49)
                    Fail("Identical valid receiver frame lost its positive liveness result");
            receiverFrame[3] = 0x08;
            processReport.Invoke(receiver, new object[] { receiverFrame, 49, 3020L });
            if (!receiver.GetButton(Joycon.Button.A)) Fail("Fixed-counter receiver lost changed A input");
            receiverFrame[3] = 0;
            processReport.Invoke(receiver, new object[] { receiverFrame, 49, 3040L });
            if (receiver.GetButton(Joycon.Button.A)) Fail("Fixed-counter receiver lost A release");
            if (receiver.packetCounter != motionSamples || receiver.Timestamp != motionTimestamp)
                Fail("Button-only receiver reports fabricated new IMU samples or timestamps");
            receiverFrame[19] = 0x10;
            processReport.Invoke(receiver, new object[] { receiverFrame, 49, 3060L });
            if (receiver.packetCounter != motionSamples + 3 || receiver.Timestamp <= motionTimestamp)
                Fail("Receiver new IMU payload did not process all three real motion samples");
            if ((int)processReport.Invoke(receiver, new object[] { receiverFrame, 48, 3080L }) != 0)
                Fail("Short receiver report incorrectly retained liveness");
            receiverFrame[0] = 0x21;
            if ((int)processReport.Invoke(receiver, new object[] { receiverFrame, 49, 3100L }) != 0)
                Fail("Receiver command acknowledgement incorrectly retained liveness");
            var field = typeof(MainForm).GetField("languageButton", BindingFlags.Instance | BindingFlags.NonPublic);
            var button = field == null ? null : field.GetValue(form) as Button;
            if (button == null) Fail("Language button was not created");
            string before = form.GetUiText("Disconnected");
            button.PerformClick();
            string after = form.GetUiText("Disconnected");
            if (before == after || after != english["Disconnected"])
                Fail("Language button did not refresh the live interface");

            var showFromTray = typeof(MainForm).GetMethod("ShowFromTray", BindingFlags.Instance | BindingFlags.NonPublic);
            if (showFromTray == null) Fail("Tray restore method was not found");
            form.Hide();
            form.WindowState = FormWindowState.Minimized;
            form.ShowInTaskbar = false;
            bool sawRestoreVisible = false;
            bool restoreWasReadyBeforeVisible = false;
            EventHandler visibleChanged = (s, e) => {
                if (!form.Visible) return;
                sawRestoreVisible = true;
                restoreWasReadyBeforeVisible = form.WindowState == FormWindowState.Normal && form.ShowInTaskbar;
            };
            form.VisibleChanged += visibleChanged;
            showFromTray.Invoke(form, null);
            Application.DoEvents();
            form.VisibleChanged -= visibleChanged;
            if (!sawRestoreVisible || !restoreWasReadyBeforeVisible)
                Fail("Tray restore exposed the window before its normal/taskbar state was ready");

            Size initialClientSize = form.ClientSize;
            if (form.AutoSize || form.AutoSizeMode != AutoSizeMode.GrowOnly || form.FormBorderStyle != FormBorderStyle.Sizable || !form.MaximizeBox)
                Fail("Window chrome or autosizing prevents normal resizing");
            if (initialClientSize != new Size(900, 700))
                Fail("Default window size changed unexpectedly: " + initialClientSize);
            var rootLayout = form.Controls.Count == 0 ? null : form.Controls[0] as TableLayoutPanel;
            if (rootLayout == null || rootLayout.RowStyles.Count != 7)
                Fail("Modern root layout was not created");
            double headingToStatus = rootLayout.RowStyles[0].Height / rootLayout.RowStyles[1].Height;
            double devicesToActions = rootLayout.RowStyles[2].Height / rootLayout.RowStyles[3].Height;
            double actionsToOptions = rootLayout.RowStyles[3].Height / rootLayout.RowStyles[4].Height;
            if (Math.Abs(headingToStatus - 96.0 / 84.0) > 0.03 ||
                Math.Abs(devicesToActions - 204.0 / 56.0) > 0.08 ||
                Math.Abs(actionsToOptions - 48.0 / 82.0) > 0.03)
                Fail("Internal section proportions drifted from the original interface");
            if (initialClientSize.Width - form.MinimumSize.Width < 100 || initialClientSize.Height - form.MinimumSize.Height < 80)
                Fail("Minimum window size leaves too little resize range");
            Size smallerClientSize = new Size(initialClientSize.Width - 100, initialClientSize.Height - 80);
            form.ClientSize = smallerClientSize;
            Application.DoEvents();
            if (form.ClientSize != smallerClientSize)
                Fail("Window rejected a valid smaller client size");

            var desktopField = typeof(MainForm).GetField("desktopMappingsBox", BindingFlags.Instance | BindingFlags.NonPublic);
            var mappingButtonField = typeof(MainForm).GetField("btn_reassign_open", BindingFlags.Instance | BindingFlags.NonPublic);
            var shortcutsField = typeof(MainForm).GetField("steamShortcutsBox", BindingFlags.Instance | BindingFlags.NonPublic);
            var gyroField = typeof(MainForm).GetField("gyroModeBox", BindingFlags.Instance | BindingFlags.NonPublic);
            var mappingButton = mappingButtonField == null ? null : mappingButtonField.GetValue(form) as Button;
            var shortcutsBox = shortcutsField == null ? null : shortcutsField.GetValue(form) as CheckBox;
            var gyroBox = gyroField == null ? null : gyroField.GetValue(form) as ComboBox;
            if (desktopField != null || mappingButton == null || mappingButton.Parent != null)
                Fail("Removed desktop mapping controls are still exposed");
            if (shortcutsBox == null || gyroBox == null)
                Fail("Quick input controls were not created");
            if (!shortcutsBox.Checked || gyroBox.SelectedIndex != 0)
                Fail("Quick input controls do not match safe packaged defaults");

            var layoutField = typeof(MainForm).GetField("buttonLayoutButton", BindingFlags.Instance | BindingFlags.NonPublic);
            var layoutHintField = typeof(MainForm).GetField("buttonLayoutHint", BindingFlags.Instance | BindingFlags.NonPublic);
            var layoutButton = layoutField == null ? null : layoutField.GetValue(form) as Button;
            var layoutHint = layoutHintField == null ? null : layoutHintField.GetValue(form) as Label;
            if (layoutButton == null || layoutHint == null || layoutButton.Text != english["ButtonLayoutXbox"])
                Fail("Live Nintendo/Xbox layout button was not created with the current layout");
            layoutButton.PerformClick();
            Application.DoEvents();
            if (RuntimeOptions.ButtonLayout != RuntimeOptions.LayoutNintendo || layoutHint.Text != english["ButtonLayoutHintNintendo"])
                Fail("Layout button did not select the Nintendo letter mapping");
            RuntimeOptions.ReloadFromConfiguration();
            if (RuntimeOptions.ButtonLayout != RuntimeOptions.LayoutNintendo)
                Fail("Layout selection did not save both SwapAB and SwapXY");
            button.PerformClick();
            Application.DoEvents();
            if (layoutButton.Text != chinese["ButtonLayoutNintendo"])
                Fail("Language toggle lost or mislabeled the active Nintendo layout");
            button.PerformClick();
            Application.DoEvents();
            if (layoutButton.Right > layoutButton.Parent.ClientSize.Width || layoutButton.Bottom > layoutButton.Parent.ClientSize.Height ||
                layoutHint.Right > layoutHint.Parent.ClientSize.Width || layoutHint.Bottom > layoutHint.Parent.ClientSize.Height)
                Fail("Button layout controls are clipped at the smaller window size");
            layoutButton.PerformClick();
            Application.DoEvents();
            RuntimeOptions.ReloadFromConfiguration();
            if (RuntimeOptions.ButtonLayout != RuntimeOptions.LayoutXbox)
                Fail("Layout button did not restore and persist Xbox position mapping");

            var identity = (Label)typeof(MainForm).GetField("projectIdentity", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(form);
            var versionLabel = (Label)typeof(MainForm).GetField("projectVersion", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(form);
            var projectLink = (LinkLabel)typeof(MainForm).GetField("projectLink", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(form);
            var videoLink = (LinkLabel)typeof(MainForm).GetField("projectVideoLink", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(form);
            var updateButton = (Button)typeof(MainForm).GetField("updateButton", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(form);
            var autoUpdates = (CheckBox)typeof(MainForm).GetField("checkUpdatesBox", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(form);
            var guideLink = (LinkLabel)typeof(MainForm).GetField("updateGuideLink", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(form);
            var updateClient = typeof(MainForm).GetField("updateClient", BindingFlags.Instance | BindingFlags.NonPublic);
            var releaseField = typeof(MainForm).GetField("latestRelease", BindingFlags.Instance | BindingFlags.NonPublic);
            var failedField = typeof(MainForm).GetField("updateCheckFailed", BindingFlags.Instance | BindingFlags.NonPublic);
            var busyField = typeof(MainForm).GetField("checkingUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
            var refreshUpdates = typeof(MainForm).GetMethod("RefreshProjectInfo", BindingFlags.Instance | BindingFlags.NonPublic);
            if (!identity.Text.Contains(ProjectInfo.Author) || !identity.Text.Contains("Author") || !versionLabel.Text.Contains(ProjectInfo.Version) ||
                !form.Text.Contains(ProjectInfo.Version) || (string)projectLink.Tag != ProjectInfo.RepositoryUrl || (string)videoLink.Tag != ProjectInfo.VideoUrl ||
                videoLink.Top < projectLink.Bottom || videoLink.Text != english["VideoLink"] || guideLink.Text != english["UpdateGuide"])
                Fail("Author/version/link mismatch: " + identity.Text + " / " + versionLabel.Text + " / GitHub=" + projectLink.Bounds + " / video=" + videoLink.Bounds + " / " + videoLink.Text);
            if (updateClient.GetValue(form) != null)
                Fail("Preview UI initiated an update request");
            if (!autoUpdates.Checked) Fail("Packaged update-check preference is not enabled");
            autoUpdates.Checked = false;
            System.Configuration.ConfigurationManager.RefreshSection("appSettings");
            if (System.Configuration.ConfigurationManager.AppSettings["CheckForUpdates"] != "false")
                Fail("Automatic update preference did not persist");
            autoUpdates.Checked = true;
            var release = GitHubRelease.Parse("{\"tag_name\":\"direct-v0.8.0\",\"draft\":false,\"prerelease\":false,\"assets\":[]}");
            releaseField.SetValue(form, release);
            refreshUpdates.Invoke(form, null);
            if (!updateButton.Text.Contains("0.8.0")) Fail("New-release notification is not visible");
            button.PerformClick();
            Application.DoEvents();
            if (updateButton.Text != String.Format(chinese["UpdateAvailable"], release.Version))
                Fail("Language toggle lost the pending update");
            var instructions = (string)typeof(MainForm).GetMethod("BuildUpdateInstructions", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(form, null);
            if (!instructions.Contains(ProjectInfo.Version) || !instructions.Contains(chinese["UpdateAssetMissing"]))
                Fail("Missing release asset is not explained");
            button.PerformClick();
            Application.DoEvents();
            foreach (Control control in new Control[] { identity, versionLabel, projectLink, videoLink, updateButton, autoUpdates, guideLink })
                if (control.Right > control.Parent.ClientSize.Width || control.Bottom > control.Parent.ClientSize.Height)
                    Fail("Project/update controls are clipped in the compact window: " + control.Text);
            if (identity.Left + identity.PreferredSize.Width + 8 > versionLabel.Left)
                Fail("Author/version identity text does not fit");
            releaseField.SetValue(form, null);
            failedField.SetValue(form, true);
            refreshUpdates.Invoke(form, null);
            if (updateButton.Text != english["UpdateRetry"]) Fail("Failed update check is mislabeled as up-to-date");
            busyField.SetValue(form, true);
            refreshUpdates.Invoke(form, null);
            if (updateButton.Enabled || updateButton.Text != english["UpdateChecking"])
                Fail("Busy update check allows duplicate requests");
            busyField.SetValue(form, false);
            failedField.SetValue(form, false);
            refreshUpdates.Invoke(form, null);

            shortcutsBox.Checked = !shortcutsBox.Checked;
            gyroBox.SelectedIndex = 2;
            Application.DoEvents();
            if (RuntimeOptions.SteamShortcutsEnabled || RuntimeOptions.GyroMode != RuntimeOptions.GyroRightStick)
                Fail("Quick input controls did not update runtime behavior");
        }

        Console.WriteLine("PASS: real receiver parser preserves liveness, A press/release, and fresh-only IMU processing");
        Console.WriteLine("PASS: gentle locate profile " + profile.Strength + " for " + profile.DurationMs + "ms");
        Console.WriteLine("PASS: " + UiTextCatalog.RequiredKeys.Length + " bilingual UI strings and two-way toggle");
        Console.WriteLine("PASS: bundled ViGEmBus installer path resolves under Drivers");
        Console.WriteLine("PASS: live language button refresh and preference save");
        Console.WriteLine("PASS: desktop mapping UI removed; Steam shortcut and gyro controls remain live");
        Console.WriteLine("PASS: resize range and paint-ready tray restore");
        Console.WriteLine("PASS: live Nintendo/Xbox layout toggle, persistence, language refresh, and compact layout");
        Console.WriteLine("PASS: author/version links, update states, startup preference, preview isolation, and compact bounds");
    }
}
