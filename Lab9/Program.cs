using System.Text;
using Microsoft.ML;
using Microsoft.ML.Data;

namespace MyMLApp;

// Структура строки CSV: тема, текст письма и два числовых признака плюс метка.
public class EmailData
{
    [LoadColumn(0)]
    public string Subject { get; set; } = string.Empty;

    [LoadColumn(1)]
    public string Message { get; set; } = string.Empty;

    // 1 — отправитель известен, 0 — неизвестен.
    [LoadColumn(2)]
    public float SenderKnown { get; set; }

    // 1 — есть вложения, 0 — нет вложений.
    [LoadColumn(3)]
    public float HasAttachments { get; set; }

    // true — спам (1), false — обычное письмо (0).
    [LoadColumn(4)]
    public bool IsSpam { get; set; }
}

// Результат работы классификатора: класс, вероятность и исходный score.
public class SpamPrediction
{
    [ColumnName("PredictedLabel")]
    public bool Prediction { get; set; }

    public float Probability { get; set; }

    public float Score { get; set; }
}

// Вспомогательный класс для ручного подсчёта матрицы ошибок.
public class EvaluationRow
{
    [ColumnName("IsSpam")]
    public bool IsSpam { get; set; }

    [ColumnName("PredictedLabel")]
    public bool Prediction { get; set; }
}

class Program
{
    static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;

        // Context хранит всё состояние ML.NET: загрузку данных, преобразования и обучение.
        var mlContext = new MLContext(seed: 42);

        // Файл данных копируется в папку сборки, поэтому путь не зависит от текущей директории.
        string dataPath = Path.Combine(AppContext.BaseDirectory, "data.csv");
        IDataView dataView = mlContext.Data.LoadFromTextFile<EmailData>(
            path: dataPath,
            separatorChar: ',',
            hasHeader: true,
            allowQuoting: true);

        int totalRows = mlContext.Data.CreateEnumerable<EmailData>(dataView, reuseRowObject: false).Count();
        Console.WriteLine($"Загружено писем: {totalRows}");
        Console.WriteLine();

        // 80% данных идут на обучение, 20% — на проверку качества.
        var split = mlContext.Data.TrainTestSplit(dataView, testFraction: 0.2, seed: 42);

        // Каждое текстовое поле превращается в отдельный числовой вектор признаков,
        // затем оба вектора объединяются с бинарными признаками отправителя и вложений.
        var pipeline = mlContext.Transforms.Text.FeaturizeText("SubjectFeatures", nameof(EmailData.Subject))
            .Append(mlContext.Transforms.Text.FeaturizeText("MessageFeatures", nameof(EmailData.Message)))
            .Append(mlContext.Transforms.Concatenate(
                "Features",
                "SubjectFeatures",
                "MessageFeatures",
                nameof(EmailData.SenderKnown),
                nameof(EmailData.HasAttachments)))
            .Append(mlContext.BinaryClassification.Trainers.SdcaLogisticRegression(
                labelColumnName: nameof(EmailData.IsSpam),
                featureColumnName: "Features"));

        // Обучение модели на тренировочной выборке.
        var model = pipeline.Fit(split.TrainSet);
        Console.WriteLine("Модель обучена на тренировочной выборке.");
        Console.WriteLine();

        // Оценка качества на тестовой выборке, которую модель не видела при обучении.
        var predictions = model.Transform(split.TestSet);
        var metrics = mlContext.BinaryClassification.Evaluate(
            data: predictions,
            labelColumnName: nameof(EmailData.IsSpam),
            scoreColumnName: "Score",
            predictedLabelColumnName: "PredictedLabel");

        Console.WriteLine("Качество модели на тестовой выборке:");
        Console.WriteLine($"  Accuracy (точность):        {metrics.Accuracy:P2}");
        Console.WriteLine($"  AUC (площадь под ROC):      {metrics.AreaUnderRocCurve:F3}");
        Console.WriteLine($"  Precision (спам):           {metrics.PositivePrecision:F3}");
        Console.WriteLine($"  Recall (спам):              {metrics.PositiveRecall:F3}");
        Console.WriteLine($"  F1 (спам):                  {metrics.F1Score:F3}");
        Console.WriteLine();

        // Матрица ошибок считается вручную по предсказаниям тестовой выборки.
        int truePositive = 0, falsePositive = 0, trueNegative = 0, falseNegative = 0;
        foreach (var row in mlContext.Data.CreateEnumerable<EvaluationRow>(predictions, reuseRowObject: false))
        {
            if (row.IsSpam && row.Prediction)
                truePositive++;
            else if (!row.IsSpam && row.Prediction)
                falsePositive++;
            else if (!row.IsSpam && !row.Prediction)
                trueNegative++;
            else
                falseNegative++;
        }

        Console.WriteLine("Матрица ошибок (строки — истина, столбцы — предсказание):");
        Console.WriteLine("                       Спам    Не спам");
        Console.WriteLine($"  Спам                 {truePositive,4}   {falseNegative,7}");
        Console.WriteLine($"  Не спам              {falsePositive,4}   {trueNegative,7}");
        Console.WriteLine();

        // Предсказания для новых писем, которых нет в CSV.
        var newEmails = new[]
        {
            new EmailData
            {
                Subject = "Срочно скидка 80 процентов",
                Message = "Только сегодня для наших клиентов",
                SenderKnown = 0,
                HasAttachments = 1
            },
            new EmailData
            {
                Subject = "Отчет по проекту",
                Message = "Отправляю файл на проверку",
                SenderKnown = 1,
                HasAttachments = 1
            },
            new EmailData
            {
                Subject = "Вы выиграли приз",
                Message = "Перейдите по ссылке и укажите карту",
                SenderKnown = 0,
                HasAttachments = 0
            }
        };

        var predictor = mlContext.Model.CreatePredictionEngine<EmailData, SpamPrediction>(model);

        Console.WriteLine("Предсказания для новых писем:");
        foreach (var email in newEmails)
        {
            var result = predictor.Predict(email);
            string verdict = result.Prediction ? "СПАМ" : "НЕ СПАМ";
            Console.WriteLine($"  Тема: {email.Subject}");
            Console.WriteLine($"  Класс: {verdict}; вероятность спама: {result.Probability:P2}; score: {result.Score:F3}");
            Console.WriteLine();
        }
    }
}
