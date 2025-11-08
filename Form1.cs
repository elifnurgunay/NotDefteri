using System;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Microsoft.VisualBasic; // InputBox için

namespace NotDefteri
{
    public partial class Form1 : Form
    {
        private string currentFilePath = null;
        private bool isDirty = false;

        public Form1()
        {
            InitializeComponent();

            // Wire menu click handlers so ShortcutKeys defined in Designer work
            this.miFileNew.Click += miFileNew_Click;
            this.miFileOpen.Click += miFileOpen_Click;
            this.miFileSave.Click += miFileSave_Click;
            this.miFileSaveAs.Click += miFileSaveAs_Click;
            this.miFileExit.Click += miFileExit_Click;

            this.miEditUndo.Click += miEditUndo_Click;
            this.miEditRedo.Click += miEditRedo_Click;
            this.miEditCut.Click += miEditCut_Click;
            this.miEditCopy.Click += miEditCopy_Click;
            this.miEditPaste.Click += miEditPaste_Click;
            this.miEditSelectAll.Click += miEditSelectAll_Click;

            this.satırKaydırToolStripMenuItem.Click += miFormatWordWrap_Click;
            this.yazıTipiToolStripMenuItem.Click += miFormatFont_Click;

            this.miSearchFind.Click += miSearchFind_Click;

            txtEditor.ShortcutsEnabled = true;
            txtEditor.ReadOnly = false;
            txtEditor.Enabled = true;

            // Olaylar
            txtEditor.TextChanged += (s, e) => { isDirty = true; UpdateStatus(); UpdateTitle(); };
            txtEditor.SelectionChanged += (s, e) => UpdateStatus();

            this.FormClosing += Form1_FormClosing;

            // Drag & Drop
            this.DragEnter += (s, e) =>
            {
                if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy;
            };
            this.DragDrop += (s, e) =>
            {
                var files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files != null && files.Length > 0) TryLoadFromPath(files[0]);
            };

            UpdateTitle();
            UpdateStatus();
        }

        // Public helper so other classes (e.g. Program.cs) can update status safely
        public void SetStatusText(string text)
        {
            if (this.InvokeRequired)
            {
                this.BeginInvoke((Action)(() => lblStatus.Text = text));
            }
            else
            {
                lblStatus.Text = text;
            }
        }

        // Optional property for convenience
        public string StatusText
        {
            get { return lblStatus.Text; }
            set { SetStatusText(value); }
        }

        // ---------- Yardımcılar ----------
        private void UpdateTitle()
        {
            var name = string.IsNullOrEmpty(currentFilePath) ? "Adsız" : Path.GetFileName(currentFilePath);
            this.Text = $"{name}{(isDirty ? "*" : "")} - Not Defteri";
        }

        private void UpdateStatus()
        {
            int charIndex = txtEditor.SelectionStart;
            int line = txtEditor.GetLineFromCharIndex(charIndex);
            int col = charIndex - txtEditor.GetFirstCharIndexOfCurrentLine();
            lblStatus.Text = $"Satır: {line + 1}, Sütun: {col + 1} | Uzunluk: {txtEditor.TextLength}";
        }

        private bool PromptSaveIfDirty()
        {
            if (!isDirty) return true;

            var result = MessageBox.Show(
                "Kaydedilmemiş değişiklikler var. Kaydetmek ister misiniz?",
                "Onay",
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Question);

            if (result == DialogResult.Cancel) return false;
            if (result == DialogResult.No) return true;
            return SaveFile(false); // Yes → Kaydet
        }

        private void NewFile()
        {
            if (!PromptSaveIfDirty()) return;
            txtEditor.Clear();
            currentFilePath = null;
            isDirty = false;
            UpdateTitle();
            UpdateStatus();
        }

        private void TryLoadFromPath(string path)
        {
            try
            {
                string text = File.ReadAllText(path, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
                txtEditor.Text = text;
                currentFilePath = path;
                isDirty = false;
                UpdateTitle();
                UpdateStatus();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Dosya açılamadı:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OpenFile()
        {
            if (!PromptSaveIfDirty()) return;

            using (var ofd = new OpenFileDialog())
            {
                ofd.Title = "Dosya Aç";
                ofd.Filter = "Metin Dosyaları (*.txt)|*.txt|Tüm Dosyalar (*.*)|*.*";
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    TryLoadFromPath(ofd.FileName);
                }
            }
        }

        private bool SaveFile(bool forceSaveAs)
        {
            if (string.IsNullOrEmpty(currentFilePath) || forceSaveAs)
            {
                using (var sfd = new SaveFileDialog())
                {
                    sfd.Title = "Farklı Kaydet";
                    sfd.Filter = "Metin Dosyaları (*.txt)|*.txt|Tüm Dosyalar (*.*)|*.*";
                    if (!string.IsNullOrEmpty(currentFilePath))
                        sfd.FileName = Path.GetFileName(currentFilePath);

                    if (sfd.ShowDialog() != DialogResult.OK) return false;
                    currentFilePath = sfd.FileName;
                }
            }

            try
            {
                File.WriteAllText(currentFilePath, txtEditor.Text, new UTF8Encoding(false));
                isDirty = false;
                UpdateTitle();
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Kaydedilemedi:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        private void ToggleWordWrap()
        {
            txtEditor.WordWrap = !txtEditor.WordWrap;
            lblStatus.Text = txtEditor.WordWrap ? "Satır Kaydır: Açık" : "Satır Kaydır: Kapalı";
        }

        private void ChooseFont()
        {
            using (var fd = new FontDialog())
            {
                fd.Font = txtEditor.Font;
                if (fd.ShowDialog() == DialogResult.OK)
                {
                    txtEditor.Font = fd.Font;
                    UpdateStatus();
                }
            }
        }

        private void FindSimple()
        {
            string query = Interaction.InputBox("Bul:", "Bul", "");
            if (string.IsNullOrEmpty(query)) return;

            int start = txtEditor.SelectionStart + txtEditor.SelectionLength;
            int idx = txtEditor.Text.IndexOf(query, start, StringComparison.CurrentCultureIgnoreCase);
            if (idx < 0 && start > 0)
            {
                // başa sar
                idx = txtEditor.Text.IndexOf(query, 0, StringComparison.CurrentCultureIgnoreCase);
            }

            if (idx >= 0)
            {
                txtEditor.SelectionStart = idx;
                txtEditor.SelectionLength = query.Length;
                txtEditor.ScrollToCaret();
            }
            else
            {
                MessageBox.Show("Bulunamadı.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        // ---------- Event Handlers (Menü) ----------
        // Dosya
        private void miFileNew_Click(object sender, EventArgs e) => NewFile();
        private void miFileOpen_Click(object sender, EventArgs e) => OpenFile();
        private void miFileSave_Click(object sender, EventArgs e) => SaveFile(false);
        private void miFileSaveAs_Click(object sender, EventArgs e) => SaveFile(true);
        private void miFileExit_Click(object sender, EventArgs e) => this.Close();

        // Düzen
        private void miEditUndo_Click(object sender, EventArgs e) { if (txtEditor.CanUndo) txtEditor.Undo(); }
        private void miEditRedo_Click(object sender, EventArgs e) { if (txtEditor.CanRedo) txtEditor.Redo(); }
        private void miEditCut_Click(object sender, EventArgs e) => txtEditor.Cut();
        private void miEditCopy_Click(object sender, EventArgs e) => txtEditor.Copy();
        private void miEditPaste_Click(object sender, EventArgs e) => txtEditor.Paste();
        private void miEditSelectAll_Click(object sender, EventArgs e) => txtEditor.SelectAll();

        // Biçim
        private void miFormatWordWrap_Click(object sender, EventArgs e) => ToggleWordWrap();
        private void miFormatFont_Click(object sender, EventArgs e) => ChooseFont();

        // Ara
        private void miSearchFind_Click(object sender, EventArgs e) => FindSimple();

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!PromptSaveIfDirty())
            {
                e.Cancel = true;
            }
        }
    }
}
