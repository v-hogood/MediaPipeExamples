using AVFoundation;
using CoreFoundation;
using CoreGraphics;
using CoreMedia;
using Foundation;
using MediaPipeTasksCommon;
using MediaPipeTasksVision;
using UIKit;

namespace ImageClassification;

//
// This protocol must be adopted by any class that wants to get the classification results of the image classifier in live stream mode.
//
public interface IImageClassifierServiceLiveStreamDelegate
{
    void DidFinishClassification(ImageClassifierService imageClassifierService,
                                 ResultBundle? result,
                                 NSError error);
}

//
// This protocol must be adopted by any class that wants to take appropriate actions during  different stages of image classification on videos.
//
public interface IImageClassifierServiceVideoDelegate
{
    void DidFinishClassificationOnVideoFrame(ImageClassifierService imageClassifierService,
                                             int index);
    void WillBeginClassification(ImageClassifierService imageClassifierService,
                                 int totalFrameCount);
}

// Initializes and calls the MediaPipe APIs for classification.
public class ImageClassifierService
{
    IImageClassifierServiceLiveStreamDelegate liveStreamDelegate;
    IImageClassifierServiceVideoDelegate videoDelegate;

    ImageClassifier imageClassifier;
    private VisionRunningMode runningMode;
    private float scoreThreshold;
    private int maxResult;
    private string modelPath;
    private ImageClassifierDelegate imageClassifierDelegate;

    public ImageClassifierService(
        Model model,
        float scoreThreshold,
        int maxResult,
        VisionRunningMode runningMode,
        ImageClassifierDelegate imageClassifierDelegate)
    {
        modelPath = model.ModelPath();
        if (modelPath == null) return;
        this.scoreThreshold = scoreThreshold;
        this.runningMode = runningMode;
        this.maxResult = maxResult;
        this.imageClassifierDelegate = imageClassifierDelegate;

        CreateImageClassifier();
    }

    private void CreateImageClassifier()
    {
        var imageClassifierOptions = new ImageClassifierOptions();
        imageClassifierOptions.RunningMode = runningMode;
        imageClassifierOptions.ScoreThreshold = scoreThreshold;
        imageClassifierOptions.MaxResults = maxResult;
        var baseOptions = new BaseOptions();
        baseOptions.ModelAssetPath = modelPath;
        baseOptions.Delegate = imageClassifierDelegate.FromDelegate();
        imageClassifierOptions.BaseOptions = baseOptions;
        if (runningMode == VisionRunningMode.LiveStream)
        {
            imageClassifierOptions.LiveStreamResultHandler = new((result, timestamp) =>
                DidFinishClassification(imageClassifier, result: result.Success, timestampInMilliseconds: timestamp, error: null));
        }
        try
        {
            imageClassifier = new(options: imageClassifierOptions);
        }
        catch (NSErrorException error)
        {
            Console.WriteLine(error);
        }
    }

    public static ImageClassifierService VideoClassifierService(
        Model model,
        float scoreThreshold,
        int maxResult,
        IImageClassifierServiceVideoDelegate videoDelegate,
        ImageClassifierDelegate imageClassifierDelegate)
    {
        var imageClassifierService = new ImageClassifierService(
            model: model,
            scoreThreshold: scoreThreshold,
            maxResult: maxResult,
            runningMode: VisionRunningMode.Video,
            imageClassifierDelegate: imageClassifierDelegate);
        imageClassifierService.videoDelegate = videoDelegate;

        return imageClassifierService;
    }

    public static ImageClassifierService LiveStreamClassifierService(
        Model model,
        float scoreThreshold,
        int maxResult,
        IImageClassifierServiceLiveStreamDelegate liveStreamDelegate,
        ImageClassifierDelegate imageClassifierDelegate)
    {
        var imageClassifierService = new ImageClassifierService(
            model: model,
            scoreThreshold: scoreThreshold,
            maxResult: maxResult,
            runningMode: VisionRunningMode.LiveStream,
            imageClassifierDelegate: imageClassifierDelegate);
        imageClassifierService.liveStreamDelegate = liveStreamDelegate;

        return imageClassifierService;
    }

    public static ImageClassifierService StillImageClassifierService(
        Model model,
        float scoreThreshold,
        int maxResult,
        ImageClassifierDelegate imageClassifierDelegate)
    {
        var imageClassifierService = new ImageClassifierService(
            model: model,
            scoreThreshold: scoreThreshold,
            maxResult: maxResult,
            runningMode: VisionRunningMode.Image,
            imageClassifierDelegate: imageClassifierDelegate);

        return imageClassifierService;
    }

    // MARK: - Classification Methods for Different Modes
    //
    // This method return ImageClassifierResult and infrenceTime when receive an image
    //
    public ResultBundle? Classify(UIImage image)
    {
        MPImage mpImage;
        try
        {
            mpImage = new MPImage(uiImage: image);
        }
        catch (NSErrorException)
        {
            return null;
        }
        Console.WriteLine(mpImage.Orientation);
        try
        {
            var startDate = new NSDate();
            var result = imageClassifier?.Classify(image: mpImage);
            var inferenceTime = new NSDate().GetSecondsSince(startDate) * 1000;
            return new() { inferenceTime = inferenceTime, imageClassifierResults = new[] { result } };
        }
        catch (NSErrorException error)
        {
            Console.WriteLine(error);
            return null;
        }
    }

    public void ClassifyAsync(
        CMSampleBuffer sampleBuffer,
        UIImageOrientation orientation,
        nint timeStamp)
    {
        MPImage image;
        try
        {
            image = new MPImage(sampleBuffer: sampleBuffer, orientation: orientation);
            imageClassifier?.ClassifyAsync(image: image, timestampInMilliseconds: timeStamp);
        }
        catch (NSErrorException error)
        {
            Console.WriteLine(error);
            return;
        }
        sampleBuffer.Dispose();
        // https://stackoverflow.com/questions/30850676/avcaptureoutput-didoutputsamplebuffer-stops-getting-called
        GC.Collect();
        GC.WaitForPendingFinalizers();
    }

    public ResultBundle? Classify(
        AVAsset videoAsset,
        double durationInMilliseconds,
        double inferenceIntervalInMilliseconds)
    {
        var startDate = new NSDate();
        var assetGenerator = ImageGenerator(videoAsset);

        var frameCount = (int)(durationInMilliseconds / inferenceIntervalInMilliseconds);
        DispatchQueue.MainQueue.DispatchAsync(() =>
            videoDelegate?.WillBeginClassification(this, totalFrameCount: frameCount));

        var imageClassifierResultTuple = ClassifyObjectsInFramesGenerated(
            assetGenerator: assetGenerator,
            frameCount: frameCount,
            inferenceIntervalMs: inferenceIntervalInMilliseconds);

        return new() {
            inferenceTime=  new NSDate().GetSecondsSince(startDate) / (double)frameCount * 1000,
            imageClassifierResults = imageClassifierResultTuple.Item1,
            size = imageClassifierResultTuple.Item2 };
    }

    private AVAssetImageGenerator ImageGenerator(AVAsset videoAsset)
    {
        var generator = new AVAssetImageGenerator(asset: videoAsset);
        generator.RequestedTimeToleranceBefore = new(value: 1, timescale: 25);
        generator.RequestedTimeToleranceAfter = new(value: 1, timescale: 25);
        generator.AppliesPreferredTrackTransform = true;

        return generator;
    }

    private (ImageClassifierResult[], CGSize) ClassifyObjectsInFramesGenerated(
        AVAssetImageGenerator assetGenerator,
        int frameCount,
        double inferenceIntervalMs)
    {
        var imageClassifierResults = new ImageClassifierResult[frameCount];
        var videoSize = CGSize.Empty;

        for (int i = 0; i < frameCount; i++)
        {
            var timestampMs = (int)inferenceIntervalMs * i; // ms
                CGImage image;

            var time = new CMTime(value: timestampMs, timescale: 1000);
            CMTime actualTime;
            NSError error;
#pragma warning disable CA1422
            image = assetGenerator.CopyCGImageAtTime(requestedTime: time, actualTime: out actualTime, outError: out error);
#pragma warning restore CA1422
            if (error != null)
            {
                Console.WriteLine(error);
                return (imageClassifierResults, videoSize);
            }

            var uiImage = new UIImage(cgImage: image);
            videoSize = uiImage.Size;

            try
            {
                var result = imageClassifier?.Classify(
                    videoFrame: new(uiImage: uiImage),
                    timestampInMilliseconds: timestampMs);
                imageClassifierResults[i] = result;
                DispatchQueue.MainQueue.DispatchAsync(() =>
                    videoDelegate?.DidFinishClassificationOnVideoFrame(this, index: i));
            }
            catch (NSErrorException ex)
            {
                Console.WriteLine(ex);
            }
            return (imageClassifierResults, videoSize);
        }

        return (imageClassifierResults, videoSize);
    }

    // MARK: - ImageClassifierLiveStreamDelegate
    public void DidFinishClassification(
        ImageClassifier imageClassifier,
        ImageClassifierResult result,
        IntPtr timestampInMilliseconds,
        NSError error)
    {
        if (result == null)
        {
            liveStreamDelegate?.DidFinishClassification(this, result: null, error: error);
            return;
        }

        var resultBundle = new ResultBundle()
        {
            inferenceTime = new NSDate().SecondsSince1970 * 1000 - (double)timestampInMilliseconds,
            imageClassifierResults = new[] { result }
        };
        liveStreamDelegate?.DidFinishClassification(this, result: resultBundle, error: null);
    }
}

// A result from inference, the time it takes for inference to be
// performed.
public struct ResultBundle
{
    public ResultBundle() { }
    public double inferenceTime;
    public ImageClassifierResult[] imageClassifierResults;
    public CGSize size = CGSize.Empty;
}
