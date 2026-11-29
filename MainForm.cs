using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace KeyEventLogger;

public sealed record KeyEventRecord(
    DateTime Timestamp,
    string EventType,
    string KeyInfo,
    Keys Modifiers)
{
    public string Format()
    {
        string modifierText = Modifiers == Keys.None ? "-" : Modifiers.ToString();
        return $"[{Timestamp:yyyy-MM-dd HH:mm:ss.fff}] {EventType,-8} | Tuş: {KeyInfo,-16} | Modifiers: {modifierText}";
    }
}

public sealed class MainForm : Form
{
    private readonly Label _lblStatus;
    private readonly ListBox _logListBox;
    private readonly Button _btnStart;
    private readonly Button _btnStop;
    private readonly Button _btnClear;
    private readonly Button _btnSave;

    private readonly List<KeyEventRecord> _records = new();
    private bool _isRecording;

    public MainForm()
    {
        Text = "YMH219 - Key Event Logger (Eğitsel)";
        Size = new Size(760, 500);
        MinimumSize = new Size(640, 400);
        StartPosition = FormStartPosition.CenterScreen;

        // Odak alt kontrollerdeyken bile tuş olaylarının forma ulaşmasını sağlar
        KeyPreview = true;

        // Üst durum göstergesi paneli
        var topPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 48,
            Padding = new Padding(12, 8, 12, 8)
        };

        _lblStatus = new Label
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(10, 0, 0, 0)
        };
        topPanel.Controls.Add(_lblStatus);

        // Alt kontrol butonları paneli
        var bottomPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 56,
            Padding = new Padding(12, 10, 12, 10),
            FlowDirection = FlowDirection.LeftToRight
        };

        _btnStart = CreateButton("Başlat");
        _btnStop = CreateButton("Durdur");
        _btnClear = CreateButton("Temizle");
        _btnSave = CreateButton("Kaydet (.txt)");

        _btnStart.Click += BtnStart_Click;
        _btnStop.Click += BtnStop_Click;
        _btnClear.Click += BtnClear_Click;
        _btnSave.Click += BtnSave_Click;

        bottomPanel.Controls.AddRange(new Control[] { _btnStart, _btnStop, _btnClear, _btnSave });

        // Orta kayıt listesi
        var contentPanel = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12, 4, 12, 4)
        };

        _logListBox = new ListBox
        {
            Dock = DockStyle.Fill,
            Font = new Font("Consolas", 9.5f),
            HorizontalScrollbar = true,
            IntegralHeight = false
        };
        contentPanel.Controls.Add(_logListBox);

        // Dock sıralaması: Fill en önce, Top ve Bottom sonra eklenir
        Controls.Add(contentPanel);
        Controls.Add(topPanel);
        Controls.Add(bottomPanel);

        // Yalnızca bu pencere odaktayken tetiklenen form olayları
        KeyDown += MainForm_KeyDown;
        KeyPress += MainForm_KeyPress;
        KeyUp += MainForm_KeyUp;

        UpdateStatusUI();
    }

    private static Button CreateButton(string text)
    {
        return new Button
        {
            Text = text,
            Width = 120,
            Height = 34,
            Margin = new Padding(0, 0, 10, 0),
            TabStop = false // Kayıt sırasında Space/Enter ile yanlışlıkla tıklanmayı önler
        };
    }

    private void BtnStart_Click(object? sender, EventArgs e)
    {
        _isRecording = true;
        UpdateStatusUI();
        _logListBox.Focus();
    }

    private void BtnStop_Click(object? sender, EventArgs e)
    {
        _isRecording = false;
        UpdateStatusUI();
    }

    private void BtnClear_Click(object? sender, EventArgs e)
    {
        _records.Clear();
        _logListBox.Items.Clear();
    }

    private void BtnSave_Click(object? sender, EventArgs e)
    {
        if (_records.Count == 0)
        {
            MessageBox.Show(
                "Kaydedilecek herhangi bir tuş kaydı bulunmuyor.",
                "Bilgi",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        using var saveDialog = new SaveFileDialog
        {
            Title = "Tuş Kayıtlarını Kaydet",
            Filter = "Metin Dosyaları (*.txt)|*.txt|Tüm Dosyalar (*.*)|*.*",
            DefaultExt = "txt",
            FileName = $"key_events_{DateTime.Now:yyyyMMdd_HHmmss}.txt"
        };

        if (saveDialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            using var writer = new StreamWriter(saveDialog.FileName, append: false, Encoding.UTF8);
            foreach (KeyEventRecord record in _records)
            {
                writer.WriteLine(record.Format());
            }

            MessageBox.Show(
                $"{_records.Count} adet kayıt başarıyla kaydedildi:\n{saveDialog.FileName}",
                "Kayıt Başarılı",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (UnauthorizedAccessException ex)
        {
            MessageBox.Show(
                $"Seçilen konuma yazma izni yok:\n{ex.Message}",
                "Erişim Hatası",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        catch (IOException ex)
        {
            MessageBox.Show(
                $"Dosya yazılırken bir G/Ç hatası oluştu:\n{ex.Message}",
                "Dosya Hatası",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Beklenmeyen bir hata oluştu:\n{ex.Message}",
                "Hata",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void MainForm_KeyDown(object? sender, KeyEventArgs e)
    {
        if (!_isRecording) return;
        AddLog("KeyDown", e.KeyCode.ToString(), e.Modifiers);
    }

    private void MainForm_KeyPress(object? sender, KeyPressEventArgs e)
    {
        if (!_isRecording || char.IsControl(e.KeyChar)) return;
        AddLog("KeyPress", $"'{e.KeyChar}'", ModifierKeys);
    }

    private void MainForm_KeyUp(object? sender, KeyEventArgs e)
    {
        if (!_isRecording) return;
        AddLog("KeyUp", e.KeyCode.ToString(), e.Modifiers);
    }

    private void AddLog(string eventType, string keyInfo, Keys modifiers)
    {
        var record = new KeyEventRecord(DateTime.Now, eventType, keyInfo, modifiers);
        _records.Add(record);

        _logListBox.Items.Add(record.Format());
        _logListBox.TopIndex = _logListBox.Items.Count - 1;
    }

    private void UpdateStatusUI()
    {
        if (_isRecording)
        {
            _lblStatus.Text = "● KAYIT AKTİF — Yalnızca bu pencere odaktayken basılan tuşlar kaydediliyor";
            _lblStatus.BackColor = Color.FromArgb(220, 252, 231);
            _lblStatus.ForeColor = Color.FromArgb(22, 101, 52);
            _btnStart.Enabled = false;
            _btnStop.Enabled = true;
        }
        else
        {
            _lblStatus.Text = "■ KAYIT DURDURULDU — Kayda başlamak için 'Başlat' butonuna tıklayın";
            _lblStatus.BackColor = Color.FromArgb(243, 244, 246);
            _lblStatus.ForeColor = Color.FromArgb(75, 85, 99);
            _btnStart.Enabled = true;
            _btnStop.Enabled = false;
        }
    }
}
