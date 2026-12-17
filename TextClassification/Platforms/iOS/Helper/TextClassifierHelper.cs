using Foundation;
using MediaPipeTasksText;
using static TextClassification.TextClassifierHelper;

namespace TextClassification;

public class TextClassifierHelper
{
    private TextClassifier textClassifier;

    public TextClassifierHelper(Model model)
    {
        var modelPath = model.ModelPath();
        if (modelPath == null) return;
        try
        {
            textClassifier = new TextClassifier(modelPath: modelPath);
        }
        catch(NSErrorException error)
        {
            Console.WriteLine($"TextClassifier init error: {error}");
        }
    }

    public TextClassifierResult Classify(string text)
    {
        if (textClassifier == null || text == null) return null;
        try
        {
            var result = textClassifier.Classify(text: text);
            return result;
        }
        catch (NSErrorException error)
        {
            Console.WriteLine($"TextClassifier classify error: {error}");
            return null;
        }
    }

    public enum Model
    {
        MobileBert,
        AvgWordClassifier
    }
}

public static class Extensions
{
    public static string ToText(this Model model) =>
        model switch
        {
            Model.MobileBert => "Mobile Bert",
            Model.AvgWordClassifier => "Avg Word Classifier",
            _ => ""
        };

    public static Model ToModel(this string text) =>
        text switch
        {
            "Mobile Bert" => Model.MobileBert,
            "Avg Word Classifier" => Model.AvgWordClassifier,
            _ => Model.MobileBert
        };

    public static string ModelPath(this Model model) =>
        model switch
        {
            Model.MobileBert => NSBundle.MainBundle.PathForResource(
                "mobilebert", ofType: "tflite"),
            Model.AvgWordClassifier => NSBundle.MainBundle.PathForResource(
                "wordvec", ofType: "tflite"),
            _ => ""
        };
}
