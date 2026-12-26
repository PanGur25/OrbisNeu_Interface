using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using SpacerUnion.Common;

namespace SpacerUnion.Windows
{
    // Values: reading, writing and links between the controls
    public partial class SettingsMain
    {
        //======================================== value handling ==========================================

        private static void PushInt(string key, int value)
        {
            Imports.Stack_PushString(key);
            Imports.Extern_SetSetting(value);
        }

        private static int PullInt(string key)
        {
            Imports.Stack_PushString(key);
            return Imports.Extern_GetSetting();
        }

        private void ReadValue(Setting setting)
        {
            // A blank line has no value to read.
            if (IsSeparator(setting))
            {
                return;
            }

            if (setting.Kind == SettingKind.Mods)
            {
                modList.LoadMods();
                return;
            }

            if (setting.StoreLocally)
            {
                setting.Value = setting.LocalGetter != null ? setting.LocalGetter() : 0;
            }
            else
            {
                setting.Value = PullInt(setting.Key);
            }

            if (setting.Kind == SettingKind.CheckTrack)
            {
                setting.TrackValue = Utils.Clamp(PullInt(setting.SecondaryKey), setting.Minimum, setting.Maximum);
            }

            ApplyValueToControl(setting);

            // A freshly read value is the value the core already has.
            setting.Dirty = false;
        }

        private void ApplyValueToControl(Setting setting)
        {
            switch (setting.Kind)
            {
                case SettingKind.CheckBox:
                    if (setting.Box != null && setting.Box.Checked != setting.Flag)
                    {
                        setting.Box.Checked = setting.Flag;
                    }
                    break;

                case SettingKind.CheckTrack:
                    if (setting.Box != null && setting.Box.Checked != setting.Flag)
                    {
                        setting.Box.Checked = setting.Flag;
                    }
                    if (setting.Track != null)
                    {
                        int trackValue = Utils.Clamp(setting.TrackValue, setting.Track.Minimum, setting.Track.Maximum);

                        if (setting.Track.Value != trackValue)
                        {
                            setting.Track.Value = trackValue;
                        }

                        if (setting.Track.Enabled != setting.Flag)
                        {
                            setting.Track.Enabled = setting.Flag;
                        }
                    }
                    break;

                case SettingKind.Track:
                case SettingKind.TrackBox:
                    if (setting.Track != null)
                    {
                        int value = Utils.Clamp(setting.Value, setting.Track.Minimum, setting.Track.Maximum);

                        if (setting.Track.Value != value)
                        {
                            setting.Track.Value = value;
                        }
                    }
                    SyncNumberBox(setting);
                    break;

                case SettingKind.Number:
                    SyncNumberBox(setting);
                    break;

                case SettingKind.RadioGroup:
                    for (int i = 0; i < setting.Radios.Count; i++)
                    {
                        bool isChecked = setting.RadioValues[i] == setting.Value;

                        if (setting.Radios[i].Checked != isChecked)
                        {
                            setting.Radios[i].Checked = isChecked;
                        }
                    }
                    break;
            }
        }

        // Writes the value of an option to the core. react is true for a change made by the user: such
        // an option is remembered as changed, so ApplyAll() does not write the ones nobody touched.
        private void PushValue(Setting setting, bool react)
        {
            if (setting.StoreLocally)
            {
                if (setting.LocalSetter != null)
                {
                    setting.LocalSetter(setting.Value);
                }
            }
            else
            {
                PushInt(setting.Key, setting.Value);
            }

            if (setting.Kind == SettingKind.CheckTrack && setting.SecondaryKey.Length != 0)
            {
                PushInt(setting.SecondaryKey, setting.TrackValue);
            }

            if (react)
            {
                setting.Dirty = true;
            }

            if (react && setting.AfterChange != null)
            {
                setting.AfterChange(setting);
            }
        }

        //========================================== row handlers ==========================================

        private void WireFormEvents()
        {
            buttonApply.Click += delegate { CloseWindow(); };

            KeyDown += new KeyEventHandler(OnFormKeyDown);
            FormClosing += new FormClosingEventHandler(OnFormClosingWindow);

            Shown += delegate { RelayoutPage(); };

            // A drag of the window asks for a relayout on every pixel of it: the measuring of the page
            // runs once after the burst instead.
            Resize += delegate { QueueRelayout(); };

            // The editor pushes its own interface font into every window.
            FontChanged += delegate
            {
                // With the font the height of the field and its place in the frame change as well.
                searchFieldTop = -1;

                LayoutSearchRow();
                QueueRelayout();
            };

            panelSearch.Resize += delegate { LayoutSearchRow(); };

            // ThemeApplier colors the window after us, so our own colors are set once the window
            // is about to be seen.
            VisibleChanged += delegate
            {
                if (Visible && IsHandleCreated && !IsDisposed)
                {
                    BeginInvoke(new MethodInvoker(delegate
                    {
                        if (!IsDisposed)
                        {
                            ApplyCustomTheme();
                        }
                    }));
                }
            };

            Theme.ThemeChanged += delegate { ApplyCustomTheme(); };
        }

        private void OnCheckChanged(object sender, EventArgs e)
        {
            CheckBox box = (CheckBox)sender;
            Setting setting = box.Tag as Setting;

            if (setting == null)
            {
                return;
            }

            setting.Value = box.Checked ? 1 : 0;

            if (setting.Track != null)
            {
                setting.Track.Enabled = box.Checked;
            }

            if (loading)
            {
                return;
            }

            PushValue(setting, true);
            UpdateDependencies();
            SyncCaption(setting);

            // Checking an option may change what the current search shows.
            if (Query.Length != 0)
            {
                UpdateSearch();
            }
        }

        private void OnTrackChanged(object sender, EventArgs e)
        {
            TrackBar track = (TrackBar)sender;
            Setting setting = track.Tag as Setting;

            if (setting == null)
            {
                return;
            }

            if (setting.Kind == SettingKind.CheckTrack)
            {
                setting.TrackValue = track.Value;

                if (!loading)
                {
                    PushInt(setting.SecondaryKey, setting.TrackValue);
                    setting.Dirty = true;
                }
            }
            else
            {
                setting.Value = track.Value;

                if (!loading)
                {
                    PushValue(setting, true);
                }
            }

            SyncCaption(setting);
            SyncNumberBox(setting);
        }

        private void OnNumberChanged(object sender, EventArgs e)
        {
            TextBox number = (TextBox)sender;
            Setting setting = number.Tag as Setting;

            if (setting == null || loading)
            {
                return;
            }

            int value;
            if (!int.TryParse(number.Text.Trim(), out value))
            {
                return;
            }

            value = Utils.Clamp(value, setting.Minimum, setting.Maximum);

            if (setting.Track != null)
            {
                if (setting.Track.Value != value)
                {
                    setting.Track.Value = value;  // writes through OnTrackChanged
                }
                else
                {
                    setting.Value = value;
                    PushValue(setting, true);
                }
            }
            else
            {
                setting.Value = value;
                PushValue(setting, true);
            }

            SyncCaption(setting);
        }

        private static void OnNumberKeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
            {
                e.Handled = true;
            }
        }

        private void OnRadioChanged(object sender, EventArgs e)
        {
            RadioButton radio = (RadioButton)sender;

            if (!radio.Checked)
            {
                return;
            }

            Setting setting = radio.Tag as Setting;
            if (setting == null || loading)
            {
                return;
            }

            int index = setting.Radios.IndexOf(radio);
            if (index < 0)
            {
                return;
            }

            setting.Value = setting.RadioValues[index];
            PushValue(setting, true);
        }

        // "Make some vob's fields to upper case" is meaningless while converting is disabled.
        private void UpdateDependencies()
        {
            foreach (Setting setting in settings)
            {
                if (setting.DependsOnKey == null || setting.Row == null)
                {
                    continue;
                }

                Setting owner;
                if (!byKey.TryGetValue(setting.DependsOnKey, out owner))
                {
                    continue;
                }

                bool enabled = owner.Flag;
                if (setting.InvertDependency)
                {
                    enabled = !enabled;
                }

                // Assigning Enabled invalidates the whole row with all its controls: worth doing only
                // when the row really changes.
                if (setting.Row.Enabled != enabled)
                {
                    setting.Row.Enabled = enabled;
                }
            }
        }

        //=========================================== captions =============================================

        // "Moving speed" + ": 42" for track options, minutes for the auto save check boxes.
        private void SyncCaption(Setting setting)
        {
            // Hidden options and blank lines have no caption to sync.
            if (!IsOption(setting))
            {
                return;
            }

            string caption = setting.CaptionText;
            int value = setting.Kind == SettingKind.CheckTrack ? setting.TrackValue : setting.Value;

            string text = setting.ShowValueInCaption ? caption + setting.ValueSeparator + value : caption;

            // A caption with AutoSize re-measures its row on any assignment, even the same text.
            if (setting.Box != null && setting.Box.Text != text)
            {
                setting.Box.Text = text;
            }

            if (setting.Caption != null && setting.Caption.Text != text)
            {
                setting.Caption.Text = text;
            }
        }

        private void SyncNumberBox(Setting setting)
        {
            if (setting.Number == null)
            {
                return;
            }

            int value = setting.Kind == SettingKind.CheckTrack ? setting.TrackValue : setting.Value;
            string text = value.ToString();

            if (setting.Number.Text != text)
            {
                setting.Number.Text = text;
            }
        }
    }
}
