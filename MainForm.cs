using System.Drawing;

namespace SpeechApp;

internal sealed class MainForm : Form
{
    private enum Operation
    {
        Idle,
        Speaking,
        StoppingSpeech,
        Listening,
        StoppingRecognition
    }

    private static readonly Color Background = Color.FromArgb(239, 244, 249);
    private static readonly Color Ink = Color.FromArgb(22, 40, 63);
    private static readonly Color Muted = Color.FromArgb(74, 94, 113);
    private static readonly Color Accent = Color.FromArgb(18, 101, 116);
    private static readonly Color Error = Color.FromArgb(154, 41, 37);

    private readonly SpeechService speechService = new();
    private readonly RichTextBox speechText = CreateEditor("Seslendirilecek metin");
    private readonly RichTextBox recognizedText = CreateEditor("Tanınan konuşma");
    private readonly Button speakButton = CreateButton("Seslendir", primary: true);
    private readonly Button stopSpeechButton = CreateButton("Durdur");
    private readonly Button clearSpeechButton = CreateButton("Temizle");
    private readonly Button listenButton = CreateButton("Mikrofonu başlat", primary: true);
    private readonly Button stopRecognitionButton = CreateButton("Durdur");
    private readonly Button clearRecognitionButton = CreateButton("Temizle");
    private readonly Label statusTitle = CreateLabel("Hazır", 11, FontStyle.Bold, Accent);
    private readonly Label statusDetail = CreateLabel("", 10, FontStyle.Regular, Muted);
    private Operation operation;

    public MainForm()
    {
        Text = "YMH219 SpeechApp";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(948, 548);
        MinimumSize = new Size(850, 480);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI", 10);
        BackColor = Background;

        recognizedText.ReadOnly = true;
        recognizedText.BackColor = Color.White;
        SetStatus("Hazır", "Okutmak için metin yazın veya konuşmayı yazıya çevirmek için mikrofonu başlatın.");

        var content = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(24, 16, 24, 20),
            ColumnCount = 2,
            RowCount = 3
        };
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 92));
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));

        var banner = CreateBanner();
        content.Controls.Add(banner, 0, 0);
        content.SetColumnSpan(banner, 2);

        var speechCard = CreateCard(
            "Metni seslendir", "Yazdığınız metni Windows sesiyle okutun.",
            speechText, speakButton, stopSpeechButton, clearSpeechButton);
        speechCard.Margin = new Padding(0, 0, 8, 0);
        content.Controls.Add(speechCard, 0, 1);

        var recognitionCard = CreateCard(
            "Konuşmayı yazıya çevir", "Windows tanıyıcısının algıladığı konuşma burada görünür.",
            recognizedText, listenButton, stopRecognitionButton, clearRecognitionButton);
        recognitionCard.Margin = new Padding(8, 0, 0, 0);
        content.Controls.Add(recognitionCard, 1, 1);

        var status = CreateStatusPanel();
        content.Controls.Add(status, 0, 2);
        content.SetColumnSpan(status, 2);
        Controls.Add(content);

        speakButton.Click += (_, _) => StartSpeaking();
        stopSpeechButton.Click += (_, _) => StopSpeaking();
        clearSpeechButton.Click += (_, _) => speechText.Clear();
        listenButton.Click += (_, _) => StartListening();
        stopRecognitionButton.Click += (_, _) => StopListening();
        clearRecognitionButton.Click += (_, _) => recognizedText.Clear();
        speechText.TextChanged += (_, _) => UpdateControls();
        recognizedText.TextChanged += (_, _) => UpdateControls();

        speechService.SpeechCompleted += (_, args) => PostToUi(() => CompleteSpeaking(args));
        speechService.RecognitionCompleted += (_, args) => PostToUi(() => CompleteRecognition(args));
        speechService.SpeechRecognized += (_, args) => PostToUi(() => AppendRecognition(args.Text));

        UpdateControls();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            speechService.Dispose();
        }

        base.Dispose(disposing);
    }

    private static Panel CreateBanner()
    {
        var banner = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Ink,
            Margin = new Padding(0, 0, 0, 14)
        };

        var title = CreateLabel("Ses ve metin dönüştürücü", 21, FontStyle.Bold, Color.White);
        title.Location = new Point(17, 6);
        var subtitle = CreateLabel("Metinden sese ve konuşmadan metne", 10, FontStyle.Regular, Color.FromArgb(204, 222, 234));
        subtitle.Location = new Point(20, 47);
        banner.Controls.Add(title);
        banner.Controls.Add(subtitle);
        return banner;
    }

    private static TableLayoutPanel CreateCard(
        string title, string description, RichTextBox editor, params Button[] buttons)
    {
        var card = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Padding = new Padding(16, 13, 16, 10),
            ColumnCount = 1,
            RowCount = 4
        };
        card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        card.RowStyles.Add(new RowStyle(SizeType.Absolute, 31));
        card.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        card.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        card.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));

        card.Controls.Add(CreateLabel(title, 15, FontStyle.Bold, Ink), 0, 0);
        card.Controls.Add(CreateLabel(description, 9, FontStyle.Regular, Muted), 0, 1);
        card.Controls.Add(editor, 0, 2);

        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            Padding = new Padding(0, 8, 0, 0),
            WrapContents = false
        };
        toolbar.Controls.AddRange(buttons);
        card.Controls.Add(toolbar, 0, 3);
        return card;
    }

    private TableLayoutPanel CreateStatusPanel()
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Margin = new Padding(0, 12, 0, 0),
            Padding = new Padding(14, 5, 14, 4),
            ColumnCount = 1,
            RowCount = 2
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 23));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        statusDetail.AutoSize = false;
        statusDetail.Dock = DockStyle.Fill;
        statusDetail.AutoEllipsis = true;
        panel.Controls.Add(statusTitle, 0, 0);
        panel.Controls.Add(statusDetail, 0, 1);
        return panel;
    }

    private static Label CreateLabel(string text, float size, FontStyle style, Color color)
    {
        return new Label
        {
            Text = text,
            AutoSize = true,
            Margin = Padding.Empty,
            Font = new Font("Segoe UI", size, style),
            ForeColor = color
        };
    }

    private static RichTextBox CreateEditor(string name)
    {
        return new RichTextBox
        {
            AccessibleName = name,
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 12),
            ForeColor = Ink,
            DetectUrls = false,
            ScrollBars = RichTextBoxScrollBars.Vertical
        };
    }

    private static Button CreateButton(string text, bool primary = false)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            MinimumSize = new Size(77, 34),
            Margin = new Padding(0, 0, 7, 0),
            Padding = new Padding(8, 0, 8, 0),
            FlatStyle = FlatStyle.Flat,
            BackColor = primary ? Accent : Color.FromArgb(239, 244, 249),
            ForeColor = primary ? Color.White : Ink
        };
        button.FlatAppearance.BorderColor = primary ? Accent : Color.FromArgb(202, 213, 225);
        return button;
    }

    private void StartSpeaking()
    {
        if (operation != Operation.Idle || string.IsNullOrWhiteSpace(speechText.Text))
        {
            return;
        }

        try
        {
            speechService.Speak(speechText.Text);
            operation = Operation.Speaking;
            SetStatus("Seslendiriliyor", "Okumayı bitirmek için sol bölümdeki Durdur düğmesini kullanın.");
            UpdateControls();
        }
        catch (InvalidOperationException ex)
        {
            ShowError(ex.Message);
        }
    }

    private void StopSpeaking()
    {
        try
        {
            speechService.StopSpeaking();
            operation = Operation.StoppingSpeech;
            SetStatus("Seslendirme durduruluyor", "Windows'un işlemi sonlandırması bekleniyor.");
            UpdateControls();
        }
        catch (InvalidOperationException ex)
        {
            ShowError(ex.Message);
        }
    }

    private void StartListening()
    {
        if (operation != Operation.Idle)
        {
            return;
        }

        try
        {
            string language = speechService.StartRecognition();
            operation = Operation.Listening;
            SetStatus("Mikrofon dinliyor", $"Tanıma dili {language}. Bu dilde konuşun.");
            UpdateControls();
        }
        catch (InvalidOperationException ex)
        {
            ShowError(ex.Message);
        }
    }

    private void StopListening()
    {
        try
        {
            speechService.StopRecognition();
            operation = Operation.StoppingRecognition;
            SetStatus("Mikrofon durduruluyor", "Windows'un işlemi sonlandırması bekleniyor.");
            UpdateControls();
        }
        catch (InvalidOperationException ex)
        {
            ShowError(ex.Message);
        }
    }

    private void AppendRecognition(string result)
    {
        if (operation is not (Operation.Listening or Operation.StoppingRecognition))
        {
            return;
        }

        if (recognizedText.TextLength > 0)
        {
            recognizedText.AppendText(Environment.NewLine);
        }

        recognizedText.AppendText(result);
        recognizedText.ScrollToCaret();
    }

    private void CompleteSpeaking(SpeechOperationEventArgs result)
    {
        if (operation is not (Operation.Speaking or Operation.StoppingSpeech))
        {
            return;
        }

        bool stopped = operation == Operation.StoppingSpeech;
        operation = Operation.Idle;
        UpdateControls();
        Complete(result, stopped ? "Seslendirme durduruldu." : "Metin seslendirildi.");
    }

    private void CompleteRecognition(SpeechOperationEventArgs result)
    {
        if (operation is not (Operation.Listening or Operation.StoppingRecognition))
        {
            return;
        }

        bool stopped = operation == Operation.StoppingRecognition;
        operation = Operation.Idle;
        UpdateControls();
        Complete(result, stopped ? "Mikrofon durduruldu." : "Konuşma tanıma sona erdi.");
    }

    private void Complete(SpeechOperationEventArgs result, string detail)
    {
        if (result.ErrorMessage is string errorMessage)
        {
            ShowError(errorMessage);
            return;
        }

        SetStatus("Hazır", detail);
    }

    private void UpdateControls()
    {
        bool idle = operation == Operation.Idle;
        speakButton.Enabled = idle && !string.IsNullOrWhiteSpace(speechText.Text);
        stopSpeechButton.Enabled = operation == Operation.Speaking;
        clearSpeechButton.Enabled = idle && speechText.TextLength > 0;
        listenButton.Enabled = idle;
        stopRecognitionButton.Enabled = operation == Operation.Listening;
        clearRecognitionButton.Enabled = idle && recognizedText.TextLength > 0;
        speechText.ReadOnly = !idle;
    }

    private void PostToUi(Action action)
    {
        if (!IsHandleCreated || IsDisposed || Disposing)
        {
            return;
        }

        try
        {
            BeginInvoke(action);
        }
        catch (InvalidOperationException) when (IsDisposed || Disposing || !IsHandleCreated)
        {
            // Pencere kapanırken bekleyen ses olayları artık gösterilemez.
        }
    }

    private void SetStatus(string title, string detail, bool isError = false)
    {
        statusTitle.Text = title;
        statusTitle.ForeColor = isError ? Error : Accent;
        statusDetail.Text = detail;
        statusDetail.AccessibleDescription = detail;
    }

    private void ShowError(string message)
    {
        SetStatus("İşlem hatası", message, isError: true);
        MessageBox.Show(this, message, "SpeechApp", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
}
