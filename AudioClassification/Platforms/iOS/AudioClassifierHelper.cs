using AVFoundation;
using CoreAnimation;
using CoreFoundation;
using Foundation;
using MediaPipeTasksAudio;
using MediaPipeTasksCommon;

namespace AudioClassification;

public interface IAudioClassifierHelperDelegate
{
    void DidFinishClassification(AudioClassifierHelper helper,
        List<ResultCategory> categories, double inferenceTime);
    void DidFailWithError(AudioClassifierHelper helper,
        NSError error);
}

public class AudioClassifierHelper : NSObject
{
    public IAudioClassifierHelperDelegate Delegate;

    AudioClassifier audioClassifier;
    AudioRecord audioRecord;
    NSTimer timer;

    string modelPath;
    public float ScoreThreshold;
    public int MaxResults;
    private double sampleRate = 16000.0;
    private int channelCount = 1;
    private double lastInferenceStartTime = 0;

    public AudioClassifierHelper(string modelPath, float scoreThreshold = 0.3f, int maxResults = 3)
    {
        this.modelPath = modelPath;
        this.ScoreThreshold = scoreThreshold;
        this.MaxResults = maxResults;
    }

    public void StartLiveClassification()
    {
        var session = AVAudioSession.SharedInstance();
        session.RequestRecordPermission((granted) =>
        {
            if (!granted)
            {
                this.Delegate?.DidFailWithError(this, new NSError(
                    domain: new NSString("AudioClassifierHelper"),
                    code: -1,
                    userInfo: new NSDictionary(NSError.LocalizedDescriptionKey, new NSString("Microphone permission was denied"))
                ));
            }
            return;
        });

        DispatchQueue.MainQueue.DispatchAsync(() =>
        {
            try
            {
                session.SetCategory(AVAudioSessionCategory.PlayAndRecord,
                    mode: AVAudioSessionMode.Default,
                    options: AVAudioSessionCategoryOptions.DefaultToSpeaker | AVAudioSessionCategoryOptions.AllowBluetooth);
                session.SetActive(true, outError: out NSError error);
                if (error != null)
                    throw new NSErrorException(error);
                
                var options = new AudioClassifierOptions();
                var baseOptions = new BaseOptions();
                baseOptions.ModelAssetPath = this.modelPath;
                options.BaseOptions = baseOptions;
                options.RunningMode = AudioRunningMode.AudioStream;
                options.ScoreThreshold = this.ScoreThreshold;
                options.MaxResults = this.MaxResults;
                options.AudioStreamResultHandler = new((result) =>
                    DidFinishClassification(audioClassifier, result: result.Success, timestampInMilliseconds: 0, error: null));

                this.audioClassifier = new AudioClassifier(options: options);

                var format = new AudioDataFormat(channelCount: (nint)this.channelCount, sampleRate: this.sampleRate);
                var bufferLength = (nint) this.sampleRate * 2;
                this.audioRecord = new AudioRecord(audioDataFormat: format, bufferLength: bufferLength);

                this.audioRecord?.StartRecording();

                // Classify audio every 500ms
                this.timer = NSTimer.CreateScheduledTimer(interval: 0.5, repeats: true, (_) => {
                    this.ClassifyAsync();
                });
            }
            catch (NSErrorException error)
            {
                this.Delegate?.DidFailWithError(this, error: error.Error);
            }
      });
    }

    private void ClassifyAsync()
    {
        if (audioRecord == null || audioClassifier == null) return;
        try
        {
            var audioFormat = new AudioDataFormat(
                channelCount: (nint)channelCount, sampleRate: sampleRate);
            var sampleCount = (nint)(sampleRate * 0.975);
            var audioData = new AudioData(format: audioFormat, sampleCount: sampleCount);
            audioData.Load(audioRecord: audioRecord);

            lastInferenceStartTime = CAAnimation.CurrentMediaTime();
            var timestamp = (int)(CAAnimation.CurrentMediaTime() * 1000);
            audioClassifier.ClassifyAsync(
                audioBlock: audioData, timestampInMilliseconds: timestamp);
        }
        catch (NSErrorException error)
        {
            Delegate?.DidFailWithError(this, error: error.Error);
        }
    }

    public void StopLiveClassification()
    {
        timer?.Invalidate();
        timer = null;

        try
        {
            audioRecord?.Stop();
            audioRecord = null;
            audioClassifier?.Close();
            audioClassifier = null;
            AVAudioSession.SharedInstance().SetActive(false,
                options: AVAudioSessionSetActiveOptions.NotifyOthersOnDeactivation);
        }
        catch (NSErrorException error)
        {
            Console.WriteLine($"Error stopping audio classification: {error}");
        }
    }

    // MARK: - AudioClassifierStreamDelegate

    public void DidFinishClassification(
        AudioClassifier audioClassifier,
        AudioClassifierResult result,
        nint timestampInMilliseconds,
        NSError error)
    {
        if (error != null)
        {
            DispatchQueue.MainQueue.DispatchAsync(() =>
                this.Delegate?.DidFailWithError(this, error: error));
            return;
        }

        var inferenceTime = (CAAnimation.CurrentMediaTime() - lastInferenceStartTime) * 1000.0;
        var categories = new List<ResultCategory>();
        var classificationResult = result?.ClassificationResults[0];
        if (classificationResult != null)
        {
            var head = classificationResult.Classifications[0];
            categories = new List<ResultCategory>(head.Categories);
        }

        DispatchQueue.MainQueue.DispatchAsync(()=>
            this.Delegate?.DidFinishClassification(
                this,
                categories: categories,
                inferenceTime: Math.Max(1.0, inferenceTime)));
    }
}
