using System;
using System.Drawing;
using System.Net;
using System.Windows.Forms;

namespace Flyby11
{
    /// <summary>
    /// Small dialog for the Lancache server used by the Fido ISO download. Saves on OK.
    /// </summary>
    public sealed class LancacheForm : Form
    {
        private readonly TextBox _addressBox;
        private readonly CheckBox _offBox;

        public LancacheForm()
        {
            Text = "Lancache server";
            Font = new Font("Segoe UI", 9.5f);
            AutoScaleMode = AutoScaleMode.Font;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(4);

            IPAddress builtIn = LancacheConfig.BuiltInIp;

            var layout = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                Dock = DockStyle.Fill,
                Padding = new Padding(12)
            };

            var intro = new Label
            {
                AutoSize = true,
                MaximumSize = new Size(420, 0),
                Margin = new Padding(3, 3, 3, 10),
                Text = "For the Fido ISO download, Flyby11 can point this PC's DNS at a Lancache server on your network " +
                       "and restore your DNS settings afterwards."
            };

            var prompt = new Label
            {
                AutoSize = true,
                Margin = new Padding(3, 0, 3, 4),
                Text = "Lancache IP address:"
            };

            _addressBox = new TextBox
            {
                Name = "lancacheAddressBox",
                Width = 420,
                Margin = new Padding(3, 0, 3, 8),
                Text = LancacheConfig.EffectiveIp?.ToString() ?? ""
            };

            var hint = new Label
            {
                AutoSize = true,
                MaximumSize = new Size(420, 0),
                ForeColor = SystemColors.GrayText,
                Margin = new Padding(3, 0, 3, 12),
                Text = builtIn != null
                    ? $"Build default: {builtIn}. Leave the box empty to use the build default."
                    : "Leave the box empty to download directly from Microsoft."
            };

            // Only needed when an empty box would still mean "use Lancache".
            _offBox = new CheckBox
            {
                Name = "lancacheOffBox",
                AutoSize = true,
                Margin = new Padding(3, 0, 3, 12),
                Text = "Turn Lancache off (ignore the build default)",
                Visible = builtIn != null,
                Checked = builtIn != null && LancacheConfig.IsDisabledByUser
            };
            _addressBox.Enabled = !_offBox.Checked;
            _offBox.CheckedChanged += (s, e) => _addressBox.Enabled = !_offBox.Checked;

            var buttons = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.RightToLeft,
                Dock = DockStyle.Fill,
                Margin = new Padding(0)
            };

            var cancelButton = new Button
            {
                Name = "cancelButton",
                Text = "Cancel",
                DialogResult = DialogResult.Cancel,
                AutoSize = true,
                MinimumSize = new Size(88, 28)
            };

            var okButton = new Button
            {
                Name = "okButton",
                Text = "OK",
                AutoSize = true,
                MinimumSize = new Size(88, 28)
            };
            okButton.Click += okButton_Click;

            buttons.Controls.Add(cancelButton);
            buttons.Controls.Add(okButton);

            layout.Controls.Add(intro, 0, 0);
            layout.Controls.Add(prompt, 0, 1);
            layout.Controls.Add(_addressBox, 0, 2);
            layout.Controls.Add(hint, 0, 3);
            layout.Controls.Add(_offBox, 0, 4);
            layout.Controls.Add(buttons, 0, 5);
            Controls.Add(layout);

            AcceptButton = okButton;
            CancelButton = cancelButton;

            Shown += delegate
            {
                _addressBox.Focus();
                _addressBox.SelectAll();
            };
        }

        private void okButton_Click(object sender, EventArgs e)
        {
            string text = _addressBox.Text.Trim();
            string value = "";

            if (_offBox.Checked)
            {
                value = LancacheConfig.DisabledValue;
            }
            else if (text.Length > 0)
            {
                IPAddress ip;
                if (!LancacheConfig.TryParseIPv4(text, out ip))
                {
                    MessageBox.Show(this, "Enter an IPv4 address such as 192.168.1.50.", "Lancache server",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    _addressBox.Focus();
                    _addressBox.SelectAll();
                    return;
                }

                // The build default is stored as "" so that a later build with another default still applies.
                if (!ip.Equals(LancacheConfig.BuiltInIp))
                    value = ip.ToString();
            }

            try
            {
                LancacheConfig.Save(value);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not save the setting: " + ex.Message, "Lancache server",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
