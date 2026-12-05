using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Savers
{
    /// <summary>The Settings dialog, laid out from the product's list of options.</summary>
    internal sealed class ConfigForm : Form
    {
        readonly Settings settings;
        readonly Dictionary<Option, Control> inputs = new Dictionary<Option, Control>();
        float scale = 1f;

        int S(int value) { return (int)Math.Round(value * scale); }

        void Place(Control control, int x, int y, int width, int height)
        {
            control.SetBounds(S(x), S(y), S(width), S(height));
        }

        public ConfigForm(Settings settings)
        {
            this.settings = settings;
            SuspendLayout();

            Text = Product.Name + " Settings";
            Font = SystemFonts.MessageBoxFont;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterScreen;

            // Positions below are written for 100% display scaling and multiplied up by
            // hand. WinForms' automatic scaling resized some of these controls twice.
            AutoScaleMode = AutoScaleMode.None;
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) scale = g.DpiX / 96f;

            int top = 18;
            bool lastWasChoice = false;
            foreach (Option option in Product.Options)
            {
                if (option.Choices == null)
                {
                    AddSlider(option, top);
                    top += 56;
                    lastWasChoice = false;
                }
                else
                {
                    AddChoice(option, top);
                    top += 38;
                    lastWasChoice = true;
                }
            }
            int buttons = top + (lastWasChoice ? 22 : 4);
            ClientSize = new Size(S(400), S(buttons + 42));

            Button ok = new Button();
            ok.Text = "OK";
            Place(ok, 216, buttons, 80, 28);
            ok.Click += delegate { Save(); DialogResult = DialogResult.OK; };
            Button cancel = new Button();
            cancel.Text = "Cancel";
            cancel.DialogResult = DialogResult.Cancel;
            Place(cancel, 304, buttons, 80, 28);
            Controls.Add(ok);
            Controls.Add(cancel);
            AcceptButton = ok;
            CancelButton = cancel;

            ResumeLayout(false);
            PerformLayout();
        }

        void AddSlider(Option option, int top)
        {
            Label label = new Label();
            label.Text = option.Caption;
            label.TextAlign = ContentAlignment.MiddleLeft;
            Place(label, 16, top, 84, 28);

            TrackBar bar = new TrackBar();
            bar.AutoSize = false;
            Place(bar, 102, top, 230, 40);
            bar.Minimum = option.Min;
            bar.Maximum = option.Max;
            bar.TickFrequency = option.Tick;
            bar.LargeChange = Math.Max(1, option.Tick);
            bar.Value = settings[option.Key];

            Label value = new Label();
            value.TextAlign = ContentAlignment.MiddleRight;
            Place(value, 336, top, 48, 28);
            value.Text = bar.Value.ToString();
            bar.ValueChanged += delegate { value.Text = bar.Value.ToString(); };

            Controls.Add(label);
            Controls.Add(bar);
            Controls.Add(value);
            inputs[option] = bar;
        }

        void AddChoice(Option option, int top)
        {
            Label label = new Label();
            label.Text = option.Caption;
            label.TextAlign = ContentAlignment.MiddleLeft;
            Place(label, 16, top, 84, 28);

            ComboBox box = new ComboBox();
            box.DropDownStyle = ComboBoxStyle.DropDownList;
            box.Items.AddRange(option.Choices);
            box.SelectedIndex = settings[option.Key];
            Place(box, 110, top + 2, 150, 24);

            Controls.Add(label);
            Controls.Add(box);
            inputs[option] = box;
        }

        void Save()
        {
            foreach (KeyValuePair<Option, Control> input in inputs)
            {
                TrackBar bar = input.Value as TrackBar;
                settings[input.Key.Key] = bar != null ? bar.Value : ((ComboBox)input.Value).SelectedIndex;
            }
            try { settings.Save(); }
            catch (Exception ex)
            {
                MessageBox.Show(this, "The settings could not be saved.\n\n" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    internal sealed class WindowHandle : IWin32Window
    {
        readonly IntPtr handle;
        public WindowHandle(IntPtr handle) { this.handle = handle; }
        public IntPtr Handle { get { return handle; } }
    }
}
