namespace Flyoobe3.Views;

partial class NetworkView
{
    private System.ComponentModel.IContainer components = null!;
    private Label titleLabel = null!;
    private Label introLabel = null!;
    private GroupBox lancacheGroup = null!;
    private Label adapterLabel = null!;
    private ComboBox adapterBox = null!;
    private Label ipLabel = null!;
    private TextBox ipBox = null!;
    private Button testButton = null!;
    private Button applyButton = null!;
    private Button resetButton = null!;
    private Label hintLabel = null!;
    private GroupBox adaptersGroup = null!;
    private ListView adaptersList = null!;
    private ColumnHeader adapterColumn = null!;
    private ColumnHeader statusColumn = null!;
    private ColumnHeader dnsColumn = null!;
    private Button refreshButton = null!;
    private Button windowsSettingsButton = null!;
    private Label statusLabel = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing) components?.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        this.titleLabel = new System.Windows.Forms.Label();
        this.introLabel = new System.Windows.Forms.Label();
        this.lancacheGroup = new System.Windows.Forms.GroupBox();
        this.adapterLabel = new System.Windows.Forms.Label();
        this.adapterBox = new System.Windows.Forms.ComboBox();
        this.ipLabel = new System.Windows.Forms.Label();
        this.ipBox = new System.Windows.Forms.TextBox();
        this.testButton = new System.Windows.Forms.Button();
        this.applyButton = new System.Windows.Forms.Button();
        this.resetButton = new System.Windows.Forms.Button();
        this.hintLabel = new System.Windows.Forms.Label();
        this.adaptersGroup = new System.Windows.Forms.GroupBox();
        this.adaptersList = new System.Windows.Forms.ListView();
        this.adapterColumn = new System.Windows.Forms.ColumnHeader();
        this.statusColumn = new System.Windows.Forms.ColumnHeader();
        this.dnsColumn = new System.Windows.Forms.ColumnHeader();
        this.refreshButton = new System.Windows.Forms.Button();
        this.windowsSettingsButton = new System.Windows.Forms.Button();
        this.statusLabel = new System.Windows.Forms.Label();
        this.lancacheGroup.SuspendLayout();
        this.adaptersGroup.SuspendLayout();
        this.SuspendLayout();
        // 
        // titleLabel
        // 
        this.titleLabel.AutoSize = true;
        this.titleLabel.Font = new System.Drawing.Font("Segoe UI", 12F);
        this.titleLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(0)))), ((int)(((byte)(51)))), ((int)(((byte)(153)))));
        this.titleLabel.Location = new System.Drawing.Point(8, 12);
        this.titleLabel.Name = "titleLabel";
        this.titleLabel.Size = new System.Drawing.Size(70, 21);
        this.titleLabel.TabIndex = 0;
        this.titleLabel.Text = "Network";
        // 
        // introLabel
        // 
        this.introLabel.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
        this.introLabel.Location = new System.Drawing.Point(8, 44);
        this.introLabel.Name = "introLabel";
        this.introLabel.Size = new System.Drawing.Size(924, 36);
        this.introLabel.TabIndex = 1;
        this.introLabel.Text = "Point Windows DNS to a local LanCache server to speed up Windows Update, app, and game downloads, or open Windows network settings.";
        this.introLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
        // 
        // lancacheGroup
        // 
        this.lancacheGroup.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
        this.lancacheGroup.Controls.Add(this.hintLabel);
        this.lancacheGroup.Controls.Add(this.resetButton);
        this.lancacheGroup.Controls.Add(this.applyButton);
        this.lancacheGroup.Controls.Add(this.testButton);
        this.lancacheGroup.Controls.Add(this.ipBox);
        this.lancacheGroup.Controls.Add(this.ipLabel);
        this.lancacheGroup.Controls.Add(this.adapterBox);
        this.lancacheGroup.Controls.Add(this.adapterLabel);
        this.lancacheGroup.Location = new System.Drawing.Point(8, 88);
        this.lancacheGroup.Name = "lancacheGroup";
        this.lancacheGroup.Size = new System.Drawing.Size(924, 186);
        this.lancacheGroup.TabIndex = 2;
        this.lancacheGroup.TabStop = false;
        this.lancacheGroup.Text = "LanCache DNS";
        // 
        // adapterLabel
        // 
        this.adapterLabel.Location = new System.Drawing.Point(14, 28);
        this.adapterLabel.Name = "adapterLabel";
        this.adapterLabel.Size = new System.Drawing.Size(130, 24);
        this.adapterLabel.TabIndex = 0;
        this.adapterLabel.Text = "Network adapter:";
        this.adapterLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
        // 
        // adapterBox
        // 
        this.adapterBox.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
        this.adapterBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
        this.adapterBox.Location = new System.Drawing.Point(150, 29);
        this.adapterBox.Name = "adapterBox";
        this.adapterBox.Size = new System.Drawing.Size(756, 23);
        this.adapterBox.TabIndex = 1;
        // 
        // ipLabel
        // 
        this.ipLabel.Location = new System.Drawing.Point(14, 66);
        this.ipLabel.Name = "ipLabel";
        this.ipLabel.Size = new System.Drawing.Size(130, 24);
        this.ipLabel.TabIndex = 2;
        this.ipLabel.Text = "LanCache IP:";
        this.ipLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
        // 
        // ipBox
        // 
        this.ipBox.Location = new System.Drawing.Point(150, 67);
        this.ipBox.Name = "ipBox";
        this.ipBox.Size = new System.Drawing.Size(220, 23);
        this.ipBox.TabIndex = 3;
        // 
        // testButton
        // 
        this.testButton.FlatStyle = System.Windows.Forms.FlatStyle.System;
        this.testButton.Location = new System.Drawing.Point(382, 64);
        this.testButton.Name = "testButton";
        this.testButton.Size = new System.Drawing.Size(104, 28);
        this.testButton.TabIndex = 4;
        this.testButton.Text = "Test DNS";
        this.testButton.Click += new System.EventHandler(this.TestButton_Click);
        // 
        // applyButton
        // 
        this.applyButton.FlatStyle = System.Windows.Forms.FlatStyle.System;
        this.applyButton.Location = new System.Drawing.Point(150, 106);
        this.applyButton.Name = "applyButton";
        this.applyButton.Size = new System.Drawing.Size(160, 30);
        this.applyButton.TabIndex = 5;
        this.applyButton.Text = "Apply LanCache DNS";
        this.applyButton.Click += new System.EventHandler(this.ApplyButton_Click);
        // 
        // resetButton
        // 
        this.resetButton.FlatStyle = System.Windows.Forms.FlatStyle.System;
        this.resetButton.Location = new System.Drawing.Point(320, 106);
        this.resetButton.Name = "resetButton";
        this.resetButton.Size = new System.Drawing.Size(185, 30);
        this.resetButton.TabIndex = 6;
        this.resetButton.Text = "Reset to automatic (DHCP)";
        this.resetButton.Click += new System.EventHandler(this.ResetButton_Click);
        // 
        // hintLabel
        // 
        this.hintLabel.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
        this.hintLabel.ForeColor = System.Drawing.SystemColors.GrayText;
        this.hintLabel.Location = new System.Drawing.Point(14, 144);
        this.hintLabel.Name = "hintLabel";
        this.hintLabel.Size = new System.Drawing.Size(892, 34);
        this.hintLabel.TabIndex = 7;
        this.hintLabel.Text = "Sets the LanCache IP as the sole IPv4 DNS server on the selected adapter(s) and flushes the Windows DNS cache. Changing DNS requires administrator approval.";
        // 
        // adaptersGroup
        // 
        this.adaptersGroup.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
            | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
        this.adaptersGroup.Controls.Add(this.adaptersList);
        this.adaptersGroup.Location = new System.Drawing.Point(8, 282);
        this.adaptersGroup.Name = "adaptersGroup";
        this.adaptersGroup.Size = new System.Drawing.Size(924, 224);
        this.adaptersGroup.TabIndex = 3;
        this.adaptersGroup.TabStop = false;
        this.adaptersGroup.Text = "Current DNS resolvers";
        // 
        // adaptersList
        // 
        this.adaptersList.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
            | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
        this.adaptersList.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] {
            this.adapterColumn,
            this.statusColumn,
            this.dnsColumn});
        this.adaptersList.FullRowSelect = true;
        this.adaptersList.GridLines = true;
        this.adaptersList.HeaderStyle = System.Windows.Forms.ColumnHeaderStyle.Nonclickable;
        this.adaptersList.Location = new System.Drawing.Point(14, 24);
        this.adaptersList.MultiSelect = false;
        this.adaptersList.Name = "adaptersList";
        this.adaptersList.Size = new System.Drawing.Size(896, 186);
        this.adaptersList.TabIndex = 0;
        this.adaptersList.UseCompatibleStateImageBehavior = false;
        this.adaptersList.View = System.Windows.Forms.View.Details;
        // 
        // adapterColumn
        // 
        this.adapterColumn.Text = "Adapter";
        this.adapterColumn.Width = 240;
        // 
        // statusColumn
        // 
        this.statusColumn.Text = "Status";
        this.statusColumn.Width = 110;
        // 
        // dnsColumn
        // 
        this.dnsColumn.Text = "IPv4 DNS servers";
        this.dnsColumn.Width = 520;
        // 
        // refreshButton
        // 
        this.refreshButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
        this.refreshButton.FlatStyle = System.Windows.Forms.FlatStyle.System;
        this.refreshButton.Location = new System.Drawing.Point(8, 514);
        this.refreshButton.Name = "refreshButton";
        this.refreshButton.Size = new System.Drawing.Size(110, 30);
        this.refreshButton.TabIndex = 4;
        this.refreshButton.Text = "Refresh";
        this.refreshButton.Click += new System.EventHandler(this.RefreshButton_Click);
        // 
        // windowsSettingsButton
        // 
        this.windowsSettingsButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
        this.windowsSettingsButton.FlatStyle = System.Windows.Forms.FlatStyle.System;
        this.windowsSettingsButton.Location = new System.Drawing.Point(126, 514);
        this.windowsSettingsButton.Name = "windowsSettingsButton";
        this.windowsSettingsButton.Size = new System.Drawing.Size(210, 30);
        this.windowsSettingsButton.TabIndex = 5;
        this.windowsSettingsButton.Text = "Open Windows network settings";
        this.windowsSettingsButton.Click += new System.EventHandler(this.WindowsSettingsButton_Click);
        // 
        // statusLabel
        // 
        this.statusLabel.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
        this.statusLabel.ForeColor = System.Drawing.SystemColors.GrayText;
        this.statusLabel.Location = new System.Drawing.Point(8, 550);
        this.statusLabel.Name = "statusLabel";
        this.statusLabel.Size = new System.Drawing.Size(924, 22);
        this.statusLabel.TabIndex = 6;
        this.statusLabel.Text = "Ready.";
        this.statusLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
        // 
        // NetworkView
        // 
        this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
        this.Controls.Add(this.statusLabel);
        this.Controls.Add(this.windowsSettingsButton);
        this.Controls.Add(this.refreshButton);
        this.Controls.Add(this.adaptersGroup);
        this.Controls.Add(this.lancacheGroup);
        this.Controls.Add(this.introLabel);
        this.Controls.Add(this.titleLabel);
        this.Font = new System.Drawing.Font("Segoe UI", 9F);
        this.Name = "NetworkView";
        this.Size = new System.Drawing.Size(940, 580);
        this.lancacheGroup.ResumeLayout(false);
        this.lancacheGroup.PerformLayout();
        this.adaptersGroup.ResumeLayout(false);
        this.ResumeLayout(false);
        this.PerformLayout();
    }
}
