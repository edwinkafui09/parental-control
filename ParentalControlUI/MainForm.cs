using System;
using System.IO;
using System.Runtime.Versioning;
using System.Windows.Forms;

namespace ParentalControlUI;

[SupportedOSPlatform("windows")]
public class MainForm : Form
{
    private readonly BlocklistManager _blocklistManager;
    private readonly ListBox _listBox;
    private readonly TextBox _txtDomain;
    private readonly Button _btnAdd;
    private readonly Button _btnRemove;

    public MainForm()
    {
        _blocklistManager = new BlocklistManager();
        _blocklistManager.Load();

        Text = "Parental Control";
        Width = 500;
        Height = 400;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;

        var lblTitle = new Label
        {
            Text = "Blocked Domains",
            Top = 10,
            Left = 10,
            Width = 460,
            Font = new System.Drawing.Font("Segoe UI", 12, System.Drawing.FontStyle.Bold)
        };

        _listBox = new ListBox
        {
            Top = 40,
            Left = 10,
            Width = 460,
            Height = 250
        };

        _txtDomain = new TextBox
        {
            Top = 305,
            Left = 10,
            Width = 340,
            PlaceholderText = "Enter domain (e.g. example.com)"
        };

        _btnAdd = new Button
        {
            Text = "Add",
            Top = 303,
            Left = 360,
            Width = 50
        };

        _btnRemove = new Button
        {
            Text = "Remove",
            Top = 303,
            Left = 420,
            Width = 55
        };

        _btnAdd.Click += OnAddClick;
        _btnRemove.Click += OnRemoveClick;

        Controls.Add(lblTitle);
        Controls.Add(_listBox);
        Controls.Add(_txtDomain);
        Controls.Add(_btnAdd);
        Controls.Add(_btnRemove);

        RefreshList();
    }

    private void RefreshList()
    {
        _listBox.Items.Clear();
        foreach (var domain in _blocklistManager.GetBlockedDomains())
            _listBox.Items.Add(domain);
    }

    private void OnAddClick(object? sender, EventArgs e)
    {
        var domain = _txtDomain.Text.Trim();
        if (!string.IsNullOrEmpty(domain))
        {
            _blocklistManager.AddDomain(domain);
            _txtDomain.Clear();
            RefreshList();
        }
    }

    private void OnRemoveClick(object? sender, EventArgs e)
    {
        if (_listBox.SelectedItem is string domain)
        {
            _blocklistManager.RemoveDomain(domain);
            RefreshList();
        }
    }
}
