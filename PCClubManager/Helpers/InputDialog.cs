using PCClubManager.Data.Repositories;

namespace PCClubManager.Helpers;

public static class InputDialog
{
    public static string? Show(string prompt, string title, bool clientAutocomplete = true)
    {
        var form = new Form
        {
            Text = title,
            Size = new Size(420, 260),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            BackColor = UIHelper.BackPanel
        };

        var lbl = new Label
        {
            Text = prompt,
            ForeColor = UIHelper.TextPrimary,
            Font = UIHelper.FontBody,
            AutoSize = true,
            MaximumSize = new Size(370, 0),
            Padding = new Padding(0, 0, 0, 8)
        };

        var txt = UIHelper.CreateTextBox(370);
        txt.Font = new Font("Segoe UI", 11);
        txt.Height = 30;

        var listBox = new ListBox
        {
            BackColor = UIHelper.BackInput,
            ForeColor = UIHelper.TextPrimary,
            Font = UIHelper.FontBody,
            BorderStyle = BorderStyle.FixedSingle,
            Visible = false,
            Height = 0,
            IntegralHeight = false
        };

        if (clientAutocomplete)
        {
            var repo = new UserRepository();
            txt.TextChanged += async (_, _) =>
            {
                var q = txt.Text.Trim();
                if (q.Length < 1) { listBox.Visible = false; listBox.Height = 0; return; }

                var results = (await repo.SearchClients(q))
                    .Select(u => $"{u.Username}  —  {u.FullName}  ({u.Balance:N0}\u20bd)")
                    .Take(8)
                    .ToList();

                listBox.Items.Clear();
                if (results.Count == 0) { listBox.Visible = false; listBox.Height = 0; return; }

                foreach (var r in results) listBox.Items.Add(r);
                listBox.Height = Math.Min(results.Count * 22, 176);
                listBox.Visible = true;
            };

            listBox.Click += (_, _) =>
            {
                if (listBox.SelectedItem is string item)
                {
                    txt.Text = item.Split("  —")[0].Trim();
                    listBox.Visible = false;
                    listBox.Height = 0;
                }
            };

            listBox.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Enter && listBox.SelectedItem is string item)
                {
                    txt.Text = item.Split("  —")[0].Trim();
                    listBox.Visible = false;
                    listBox.Height = 0;
                    txt.Focus();
                }
            };
        }

        var btnOk = UIHelper.CreateButton("OK", UIHelper.Accent, 110, 34);
        btnOk.DialogResult = DialogResult.OK;
        var btnCancel = UIHelper.CreateButton("\u041e\u0442\u043c\u0435\u043d\u0430", UIHelper.BackHover, 110, 34);
        btnCancel.DialogResult = DialogResult.Cancel;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 4,
            Padding = new Padding(16),
            BackColor = UIHelper.BackPanel
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));

        layout.SetColumnSpan(lbl, 2);
        layout.SetColumnSpan(txt, 2);
        layout.SetColumnSpan(listBox, 2);

        layout.Controls.Add(lbl, 0, 0);
        layout.Controls.Add(txt, 0, 1);
        txt.Dock = DockStyle.Top;
        layout.Controls.Add(listBox, 0, 2);
        listBox.Dock = DockStyle.Top;

        var btnPanel = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            Dock = DockStyle.Fill,
            BackColor = UIHelper.BackPanel
        };
        btnPanel.Controls.Add(btnCancel);
        btnPanel.Controls.Add(btnOk);
        layout.SetColumnSpan(btnPanel, 2);
        layout.Controls.Add(btnPanel, 0, 3);

        form.AcceptButton = btnOk;
        form.CancelButton = btnCancel;
        form.Controls.Add(layout);

        return form.ShowDialog() == DialogResult.OK ? txt.Text : null;
    }
}
