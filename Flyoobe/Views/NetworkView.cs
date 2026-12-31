using Flyoobe3.Services;

namespace Flyoobe3.Views;

//lets the user point Windows IPv4 DNS to a local LanCache server or open native Windows network settings
internal partial class NetworkView : UserControl, INavigationGuard
{
    private List<NetworkAdapterInfo> _adapters = new();
    private bool _loaded;

    public bool CanNavigateAway { get; private set; } = true;

    public NetworkView()
    {
        InitializeComponent();
        ApplyLocalization();
        ipBox.Text = AppSettings.Instance.LancacheIp ?? "";
    }

    private void ApplyLocalization()
    {
        titleLabel.Text = Loc.Get("Overview_Network");
        introLabel.Text = Loc.Get("Network_Intro");
        lancacheGroup.Text = Loc.Get("Network_LancacheGroup");
        adapterLabel.Text = Loc.Get("Network_AdapterLabel");
        ipLabel.Text = Loc.Get("Network_IpLabel");
        testButton.Text = Loc.Get("Network_TestButton");
        applyButton.Text = Loc.Get("Network_ApplyButton");
        resetButton.Text = Loc.Get("Network_ResetButton");
        hintLabel.Text = Loc.Get("Network_Hint");
        adaptersGroup.Text = Loc.Get("Network_CurrentDnsGroup");
        adaptersList.Columns[0].Text = Loc.Get("Network_ColumnAdapter");
        adaptersList.Columns[1].Text = Loc.Get("Network_ColumnStatus");
        adaptersList.Columns[2].Text = Loc.Get("Network_ColumnDns");
        refreshButton.Text = Loc.Get("Network_RefreshButton");
        windowsSettingsButton.Text = Loc.Get("Network_OpenWindowsSettings");
        statusLabel.Text = Loc.Get("Network_StatusReady");
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (System.ComponentModel.LicenseManager.UsageMode == System.ComponentModel.LicenseUsageMode.Designtime) return;
        if (_loaded) return;
        _loaded = true;
        RefreshAdapters();
    }

    private void RefreshAdapters()
    {
        var previousSelection = adapterBox.SelectedItem as AdapterChoice;
        var previousIndex = previousSelection?.Adapter?.InterfaceIndex;
        var wasAllActive = previousSelection != null && previousSelection.Adapter == null;

        _adapters = LancacheDnsService.GetAdapters();

        adapterBox.BeginUpdate();
        adapterBox.Items.Clear();

        var activeCount = _adapters.Count(a => a.IsUp);
        if (activeCount > 0)
            adapterBox.Items.Add(new AdapterChoice(null, Loc.Format("Network_AllActiveAdapters", activeCount)));

        foreach (var adapter in _adapters)
        {
            var state = adapter.IsUp ? Loc.Get("Network_StatusUp") : Loc.Get("Network_StatusDown");
            adapterBox.Items.Add(new AdapterChoice(adapter, $"{adapter.Name} ({state}) — {adapter.Description}"));
        }
        adapterBox.EndUpdate();

        if (adapterBox.Items.Count > 0)
        {
            AdapterChoice? match = null;
            if (wasAllActive)
                match = adapterBox.Items.Cast<AdapterChoice>().FirstOrDefault(c => c.Adapter == null);
            else if (previousIndex.HasValue)
                match = adapterBox.Items.Cast<AdapterChoice>().FirstOrDefault(c => c.Adapter?.InterfaceIndex == previousIndex.Value);

            adapterBox.SelectedItem = match ?? adapterBox.Items[0];
        }

        adaptersList.BeginUpdate();
        adaptersList.Items.Clear();
        foreach (var adapter in _adapters)
        {
            var row = new ListViewItem(adapter.Name);
            row.SubItems.Add(adapter.IsUp ? Loc.Get("Network_StatusUp") : Loc.Get("Network_StatusDown"));
            row.SubItems.Add(adapter.DnsSummary);
            if (!adapter.IsUp) row.ForeColor = SystemColors.GrayText;
            adaptersList.Items.Add(row);
        }
        adaptersList.EndUpdate();

        var hasTarget = adapterBox.Items.Count > 0;
        applyButton.Enabled = hasTarget;
        resetButton.Enabled = hasTarget;
    }

    private List<NetworkAdapterInfo> GetSelectedAdapters()
    {
        if (adapterBox.SelectedItem is not AdapterChoice choice)
            return new List<NetworkAdapterInfo>();

        if (choice.Adapter == null)
            return _adapters.Where(a => a.IsUp).ToList();

        return new List<NetworkAdapterInfo> { choice.Adapter };
    }

    private async void TestButton_Click(object? sender, EventArgs e)
    {
        if (!LancacheDnsService.TryValidateIp(ipBox.Text, out var ip, out var validationError))
        {
            statusLabel.Text = validationError ?? "";
            MessageBox.Show(this, validationError, Loc.Get("Overview_Network"),
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        SetBusy(true, Loc.Format("Network_TestingDns", ip!));
        try
        {
            var result = await LancacheDnsService.TestDnsAsync(ip!);
            statusLabel.Text = result.Message;
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async void ApplyButton_Click(object? sender, EventArgs e)
    {
        if (!LancacheDnsService.TryValidateIp(ipBox.Text, out var ip, out var validationError))
        {
            statusLabel.Text = validationError ?? "";
            MessageBox.Show(this, validationError, Loc.Get("Overview_Network"),
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var targets = GetSelectedAdapters();
        if (targets.Count == 0)
        {
            statusLabel.Text = Loc.Get("Network_NoAdaptersSelected");
            return;
        }

        var adapterNames = string.Join(", ", targets.Select(a => a.Name));
        var question = Loc.Format("Network_ApplyConfirm", ip!, adapterNames);
        if (MessageBox.Show(this, question, Loc.Get("Overview_Network"),
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        AppSettings.Instance.LancacheIp = ip!.ToString();
        AppSettings.Instance.Save();

        SetBusy(true, Loc.Format("Network_ApplyingDns", ip!));
        try
        {
            var error = await LancacheDnsService.ApplyDnsAsync(targets, ip!);
            RefreshAdapters();
            if (error == null)
            {
                statusLabel.Text = Loc.Format("Network_AppliedDns", ip!, adapterNames);
            }
            else
            {
                statusLabel.Text = error;
                MessageBox.Show(this, error, Loc.Get("Overview_Network"),
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async void ResetButton_Click(object? sender, EventArgs e)
    {
        var targets = GetSelectedAdapters();
        if (targets.Count == 0)
        {
            statusLabel.Text = Loc.Get("Network_NoAdaptersSelected");
            return;
        }

        var adapterNames = string.Join(", ", targets.Select(a => a.Name));
        var question = Loc.Format("Network_ResetConfirm", adapterNames);
        if (MessageBox.Show(this, question, Loc.Get("Overview_Network"),
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        SetBusy(true, Loc.Get("Network_ResettingDns"));
        try
        {
            var error = await LancacheDnsService.ResetDnsAsync(targets);
            RefreshAdapters();
            if (error == null)
            {
                statusLabel.Text = Loc.Format("Network_ResetDnsDone", adapterNames);
            }
            else
            {
                statusLabel.Text = error;
                MessageBox.Show(this, error, Loc.Get("Overview_Network"),
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void RefreshButton_Click(object? sender, EventArgs e)
    {
        RefreshAdapters();
        statusLabel.Text = Loc.Get("Network_Refreshed");
    }

    private void WindowsSettingsButton_Click(object? sender, EventArgs e) =>
        WindowsActions.OpenNetwork();

    private void SetBusy(bool busy, string? status = null)
    {
        CanNavigateAway = !busy;
        adapterBox.Enabled = !busy;
        ipBox.Enabled = !busy;
        testButton.Enabled = !busy;
        applyButton.Enabled = !busy && adapterBox.Items.Count > 0;
        resetButton.Enabled = !busy && adapterBox.Items.Count > 0;
        refreshButton.Enabled = !busy;
        if (status != null) statusLabel.Text = status;
    }

    private sealed class AdapterChoice
    {
        public NetworkAdapterInfo? Adapter { get; }
        private readonly string _label;

        public AdapterChoice(NetworkAdapterInfo? adapter, string label)
        {
            Adapter = adapter;
            _label = label;
        }

        public override string ToString() => _label;
    }
}
