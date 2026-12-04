// SPDX-License-Identifier: GPL-2.0-only
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Security.Cryptography;
using System.Windows.Forms;

namespace WebysAntivirus
{
    internal sealed class PasswordManagerForm : Form
    {
        private readonly PasswordVault vault = new PasswordVault();
        private readonly bool darkMode;
        private readonly ListView entries = new ListView();
        private readonly TextBox search = new TextBox();
        private readonly Label summary = new Label();
        private readonly System.Windows.Forms.Timer clipboardTimer = new System.Windows.Forms.Timer { Interval = 25000 };
        private string copiedPassword;

        public PasswordManagerForm(bool isDark)
        {
            darkMode = isDark;
            Text = "Weby's Antivirus | Password Manager";
            StartPosition = FormStartPosition.CenterParent;
            MinimumSize = new Size(850, 560);
            Size = new Size(950, 650);
            Font = new Font("Segoe UI", 9.5F);
            BackColor = darkMode ? Color.FromArgb(24, 34, 50) : Color.FromArgb(245, 248, 251);
            ForeColor = darkMode ? Color.FromArgb(235, 241, 248) : Color.FromArgb(31, 43, 58);

            Label title = new Label { Text = "Password Manager", Font = new Font("Segoe UI", 24F, FontStyle.Bold), AutoSize = true, Location = new Point(24, 18), ForeColor = ForeColor };
            Label subtitle = new Label { Text = "Your passwords are encrypted for this Windows account and stored on this PC.", AutoSize = true, Location = new Point(28, 62), ForeColor = ForeColor };
            summary.SetBounds(28, 98, 870, 28);
            search.SetBounds(24, 132, 878, 30);
            search.PlaceholderText = "Search accounts, websites, or usernames";
            entries.SetBounds(24, 174, 878, 330);
            entries.View = View.Details;
            entries.FullRowSelect = true;
            entries.GridLines = true;
            entries.Columns.Add("Account", 190);
            entries.Columns.Add("Website or app", 250);
            entries.Columns.Add("Username", 250);
            entries.Columns.Add("Check", 150);
            entries.DoubleClick += delegate { EditSelected(); };

            Controls.AddRange(new Control[] { title, subtitle, summary, search, entries });
            AddButton("Add sign-in", 24, 520, 135, AddEntry);
            AddButton("Edit", 172, 520, 90, EditSelected);
            AddButton("Delete", 275, 520, 90, DeleteSelected);
            AddButton("Copy username", 378, 520, 145, delegate { CopySelected(false); });
            AddButton("Copy password", 536, 520, 145, delegate { CopySelected(true); });
            Label note = new Label
            {
                Text = "This vault does not sync or autofill. The local check flags short or reused passwords; it does not check breach databases. Clipboard contents may be read by other apps before they are cleared.",
                Location = new Point(28, 570), Size = new Size(860, 42), ForeColor = ForeColor, Font = new Font("Segoe UI", 8.5F)
            };
            Controls.Add(note);

            search.TextChanged += delegate { RefreshEntries(); };
            clipboardTimer.Tick += ClearClipboard;
            FormClosed += delegate { clipboardTimer.Stop(); ClearPasswordClipboard(); };
            RefreshEntries();
        }

        private void AddButton(string text, int x, int y, int width, Action action)
        {
            Button button = new Button { Text = text, Location = new Point(x, y), Size = new Size(width, 36), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
            button.Click += delegate { action(); };
            Controls.Add(button);
        }

        private void RefreshEntries()
        {
            entries.BeginUpdate();
            entries.Items.Clear();
            try
            {
                List<PasswordEntry> all = vault.Load();
                string filter = search.Text.Trim();
                int shortCount = 0, reusedCount = 0;
                for (int i = 0; i < all.Count; i++)
                {
                    PasswordEntry entry = all[i];
                    bool reused = false;
                    for (int j = 0; j < all.Count; j++)
                    {
                        if (i != j && entry.Password.Length > 0 && entry.Password == all[j].Password) { reused = true; break; }
                    }
                    if (entry.Password.Length < 12) shortCount++;
                    if (reused) reusedCount++;
                    if (filter.Length > 0 && (entry.Title ?? "").IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0 &&
                        (entry.Website ?? "").IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0 &&
                        (entry.Username ?? "").IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0) continue;

                    ListViewItem row = new ListViewItem(entry.Title);
                    row.SubItems.Add(entry.Website);
                    row.SubItems.Add(entry.Username);
                    row.SubItems.Add(reused ? "Reused" : entry.Password.Length < 12 ? "Short" : "No issue detected");
                    row.Tag = entry.Id;
                    entries.Items.Add(row);
                }
                summary.Text = all.Count + " saved sign-in(s) • " + shortCount + " short • " + reusedCount + " reused. Checks run on this PC.";
            }
            catch (Exception ex)
            {
                summary.Text = "Could not open the encrypted vault: " + ex.Message;
            }
            finally { entries.EndUpdate(); }
        }

        private PasswordEntry SelectedEntry()
        {
            if (entries.SelectedItems.Count == 0) return null;
            Guid id = (Guid)entries.SelectedItems[0].Tag;
            return vault.Load().Find(x => x.Id == id);
        }

        private void AddEntry() => EditEntry(new PasswordEntry());

        private void EditSelected()
        {
            try
            {
                PasswordEntry entry = SelectedEntry();
                if (entry != null) EditEntry(entry);
            }
            catch (Exception ex) { ShowError("Could not read the vault: " + ex.Message); }
        }

        private void EditEntry(PasswordEntry entry)
        {
            using (Form dialog = new Form
            {
                Text = entry.Title.Length == 0 ? "Add sign-in" : "Edit sign-in",
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                ClientSize = new Size(500, 430),
                Font = Font
            })
            {
                TextBox title = AddField(dialog, "Account name", 20, 18, entry.Title);
                TextBox website = AddField(dialog, "Website or app", 20, 78, entry.Website);
                TextBox username = AddField(dialog, "Username or email", 20, 138, entry.Username);
                TextBox password = AddField(dialog, "Password", 20, 198, entry.Password);
                password.UseSystemPasswordChar = true;
                password.Width = 365;
                CheckBox reveal = new CheckBox { Text = "Show", Location = new Point(407, 226), AutoSize = true };
                reveal.CheckedChanged += delegate { password.UseSystemPasswordChar = !reveal.Checked; };
                dialog.Controls.Add(reveal);
                Button generate = new Button { Text = "Generate strong password", Location = new Point(20, 258), Size = new Size(210, 32) };
                generate.Click += delegate { password.Text = PasswordVault.GeneratePassword(); };
                dialog.Controls.Add(generate);
                dialog.Controls.Add(new Label { Text = "Notes", Location = new Point(20, 300), AutoSize = true });
                TextBox notes = new TextBox { Location = new Point(20, 322), Size = new Size(460, 48), Multiline = true, Text = entry.Notes };
                dialog.Controls.Add(notes);
                Button save = new Button { Text = "Save", Location = new Point(380, 382), Size = new Size(100, 32) };
                Button cancel = new Button { Text = "Cancel", Location = new Point(268, 382), Size = new Size(100, 32), DialogResult = DialogResult.Cancel };
                save.Click += delegate
                {
                    if (String.IsNullOrWhiteSpace(title.Text) || String.IsNullOrEmpty(password.Text))
                    {
                        MessageBox.Show(dialog, "Enter an account name and password.", "Required details", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }
                    entry.Title = title.Text.Trim();
                    entry.Website = website.Text.Trim();
                    entry.Username = username.Text.Trim();
                    entry.Password = password.Text;
                    entry.Notes = notes.Text;
                    entry.ModifiedUtc = DateTime.UtcNow;
                    try
                    {
                        List<PasswordEntry> all = vault.Load();
                        all.RemoveAll(x => x.Id == entry.Id);
                        all.Add(entry);
                        vault.Save(all);
                        dialog.DialogResult = DialogResult.OK;
                        dialog.Close();
                    }
                    catch (Exception ex) { MessageBox.Show(dialog, "Could not save the encrypted vault: " + ex.Message, "Password Manager", MessageBoxButtons.OK, MessageBoxIcon.Error); }
                };
                dialog.Controls.Add(save);
                dialog.Controls.Add(cancel);
                dialog.AcceptButton = save;
                dialog.CancelButton = cancel;
                if (dialog.ShowDialog(this) == DialogResult.OK) RefreshEntries();
            }
        }

        private static TextBox AddField(Form form, string label, int x, int y, string value)
        {
            form.Controls.Add(new Label { Text = label, Location = new Point(x, y), AutoSize = true });
            TextBox box = new TextBox { Location = new Point(x, y + 21), Size = new Size(460, 25), Text = value ?? "" };
            form.Controls.Add(box);
            return box;
        }

        private void DeleteSelected()
        {
            try
            {
                PasswordEntry entry = SelectedEntry();
                if (entry == null) return;
                if (MessageBox.Show(this, "Delete this sign-in from the encrypted vault?", "Delete sign-in", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
                List<PasswordEntry> all = vault.Load();
                all.RemoveAll(x => x.Id == entry.Id);
                vault.Save(all);
                RefreshEntries();
            }
            catch (Exception ex) { ShowError("Could not update the vault: " + ex.Message); }
        }

        private void CopySelected(bool password)
        {
            try
            {
                PasswordEntry entry = SelectedEntry();
                if (entry == null) return;
                string value = password ? entry.Password : entry.Username;
                if (String.IsNullOrEmpty(value)) { MessageBox.Show(this, "Nothing is saved in that field.", "Password Manager", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
                Clipboard.SetText(value);
                if (password)
                {
                    copiedPassword = value;
                    clipboardTimer.Stop();
                    clipboardTimer.Start();
                }
            }
            catch (Exception ex) { ShowError("Could not copy that value: " + ex.Message); }
        }

        private void ClearClipboard(object sender, EventArgs e)
        {
            clipboardTimer.Stop();
            ClearPasswordClipboard();
        }

        private void ClearPasswordClipboard()
        {
            try
            {
                if (!String.IsNullOrEmpty(copiedPassword) && Clipboard.ContainsText() && Clipboard.GetText() == copiedPassword) Clipboard.Clear();
            }
            catch { }
            finally { copiedPassword = null; }
        }

        private void ShowError(string message) => MessageBox.Show(this, message, "Password Manager", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
