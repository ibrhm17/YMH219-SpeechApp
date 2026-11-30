using System.Runtime.InteropServices;
using System.Speech.Recognition;
using System.Speech.Synthesis;

namespace SpeechApp;

internal sealed class SpeechService : IDisposable
{
    private const string SynthesisError =
        "Metin seslendirilemedi. Windows konuşma seslerini ve ses çıkış aygıtını kontrol edin.";
    private const string RecognitionError =
        "Konuşma tanıma başlatılamadı. Windows konuşma paketini, mikrofonu ve uygulama izinlerini kontrol edin.";
    private const string RecognitionInterrupted =
        "Konuşma tanıma kesildi. Mikrofon bağlantısını ve uygulama izinlerini kontrol edin.";
    private const string RecognitionStopError = "Konuşma tanıma durdurulamadı.";

    private SpeechSynthesizer? _synthesizer;
    private SpeechRecognitionEngine? _recognizer;
    private bool _recognitionStarting;
    private bool _stopRequested;
    private bool _disposed;

    public event EventHandler<SpeechTextEventArgs>? SpeechRecognized;
    public event EventHandler<SpeechOperationEventArgs>? SpeechCompleted;
    public event EventHandler<SpeechOperationEventArgs>? RecognitionCompleted;

    public void Speak(string text)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentException.ThrowIfNullOrWhiteSpace(text);

        try
        {
            _synthesizer ??= CreateSynthesizer();
            _synthesizer.SpeakAsync(text);
        }
        catch (Exception exception) when (IsSpeechError(exception))
        {
            throw new InvalidOperationException(SynthesisError, exception);
        }
    }

    public void StopSpeaking()
    {
        try
        {
            _synthesizer?.SpeakAsyncCancelAll();
        }
        catch (Exception exception) when (IsSpeechError(exception))
        {
            throw new InvalidOperationException("Seslendirme durdurulamadı.", exception);
        }
    }

    public string StartRecognition()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (_recognizer is not null)
        {
            throw new InvalidOperationException("Konuşma tanıma zaten etkin.");
        }

        try
        {
            _recognizer = CreateRecognizer();
            var culture = _recognizer.RecognizerInfo.Culture;
            _recognizer.LoadGrammar(new DictationGrammar());
            _recognizer.SetInputToDefaultAudioDevice();
            _recognizer.AudioStateChanged += OnRecognitionAudioStateChanged;
            _recognizer.SpeechRecognized += OnSpeechRecognized;
            _recognizer.RecognizeCompleted += OnRecognitionCompleted;
            _recognitionStarting = true;
            _recognizer.RecognizeAsync(RecognizeMode.Multiple);
            return $"{culture.NativeName} ({culture.Name})";
        }
        catch (Exception exception) when (IsSpeechError(exception))
        {
            ReleaseRecognizer();
            throw new InvalidOperationException(RecognitionError, exception);
        }
    }

    public void StopRecognition()
    {
        // SAPI starts audio asynchronously. An immediate stop waits for its first audio notification.
        if (_recognitionStarting)
        {
            _stopRequested = true;
            return;
        }

        try
        {
            _recognizer?.RecognizeAsyncStop();
        }
        catch (Exception exception) when (IsSpeechError(exception))
        {
            throw new InvalidOperationException(RecognitionStopError, exception);
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        try
        {
            // During startup the library's worker still uses the engine. Its next event releases it.
            if (!_recognitionStarting)
            {
                ReleaseRecognizer();
            }
        }
        finally
        {
            if (_synthesizer is not null)
            {
                _synthesizer.SpeakCompleted -= OnSpeechCompleted;
                _synthesizer.Dispose();
                _synthesizer = null;
            }
        }
    }

    private SpeechSynthesizer CreateSynthesizer()
    {
        var synthesizer = new SpeechSynthesizer();
        try
        {
            var availableVoices = synthesizer.GetInstalledVoices()
                .Where(voice => voice.Enabled && !string.IsNullOrWhiteSpace(voice.VoiceInfo.Name))
                .ToArray();
            if (availableVoices.Length == 0)
            {
                throw new InvalidOperationException("Kullanılabilir bir Windows konuşma sesi bulunamadı.");
            }

            var turkishVoice = availableVoices.FirstOrDefault(voice =>
                voice.VoiceInfo.Culture?.TwoLetterISOLanguageName == "tr");

            if (turkishVoice is not null)
            {
                synthesizer.SelectVoice(turkishVoice.VoiceInfo.Name);
            }

            synthesizer.SetOutputToDefaultAudioDevice();
            synthesizer.SpeakCompleted += OnSpeechCompleted;
            return synthesizer;
        }
        catch
        {
            synthesizer.Dispose();
            throw;
        }
    }

    private static SpeechRecognitionEngine CreateRecognizer()
    {
        var installedRecognizers = SpeechRecognitionEngine.InstalledRecognizers();
        try
        {
            var turkishRecognizer = installedRecognizers.FirstOrDefault(recognizer =>
                recognizer.Culture.TwoLetterISOLanguageName == "tr");

            return turkishRecognizer is null
                ? new SpeechRecognitionEngine()
                : new SpeechRecognitionEngine(turkishRecognizer);
        }
        finally
        {
            foreach (var recognizer in installedRecognizers)
            {
                recognizer.Dispose();
            }
        }
    }

    private void ReleaseRecognizer()
    {
        var recognizer = _recognizer;
        if (recognizer is null)
        {
            return;
        }

        _recognizer = null;
        _recognitionStarting = false;
        _stopRequested = false;
        recognizer.RecognizeCompleted -= OnRecognitionCompleted;
        recognizer.SpeechRecognized -= OnSpeechRecognized;
        recognizer.AudioStateChanged -= OnRecognitionAudioStateChanged;
        recognizer.Dispose();
    }

    private void OnRecognitionAudioStateChanged(object? sender, AudioStateChangedEventArgs args)
    {
        if (!_recognitionStarting || args.AudioState == AudioState.Stopped ||
            !ReferenceEquals(sender, _recognizer))
        {
            return;
        }

        _recognitionStarting = false;
        if (_disposed)
        {
            ReleaseRecognizer();
            return;
        }

        if (_stopRequested)
        {
            try
            {
                StopRecognition();
            }
            catch (InvalidOperationException)
            {
                ReleaseRecognizer();
                RecognitionCompleted?.Invoke(this, new SpeechOperationEventArgs(RecognitionStopError));
            }
        }
    }

    private void OnSpeechRecognized(object? sender, SpeechRecognizedEventArgs args)
    {
        if (!_disposed && ReferenceEquals(sender, _recognizer))
        {
            SpeechRecognized?.Invoke(this, new SpeechTextEventArgs(args.Result.Text));
        }
    }

    private void OnSpeechCompleted(object? sender, SpeakCompletedEventArgs args)
    {
        if (!_disposed && ReferenceEquals(sender, _synthesizer))
        {
            var errorMessage = args.Error is null or OperationCanceledException ? null : SynthesisError;
            SpeechCompleted?.Invoke(this, new SpeechOperationEventArgs(errorMessage));
        }
    }

    private void OnRecognitionCompleted(object? sender, RecognizeCompletedEventArgs args)
    {
        if (!ReferenceEquals(sender, _recognizer))
        {
            return;
        }

        var errorMessage = args.Error is not null || (args.InputStreamEnded && !args.Cancelled)
            ? RecognitionInterrupted
            : null;
        ReleaseRecognizer();
        if (!_disposed)
        {
            RecognitionCompleted?.Invoke(this, new SpeechOperationEventArgs(errorMessage));
        }
    }

    private static bool IsSpeechError(Exception exception) => exception is
        InvalidOperationException or ArgumentException or NotSupportedException or
        ExternalException or UnauthorizedAccessException or IOException or OperationCanceledException;
}

internal sealed class SpeechTextEventArgs(string text) : EventArgs
{
    public string Text { get; } = text;
}

internal sealed class SpeechOperationEventArgs(string? errorMessage) : EventArgs
{
    public string? ErrorMessage { get; } = errorMessage;
}
