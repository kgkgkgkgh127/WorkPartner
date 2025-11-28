using Microsoft.ML;
using Microsoft.ML.Data;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Microsoft.ML.Data;
using System.Linq; 

namespace WorkPartner.AI
{
    public class PredictionService
    {
        private readonly MLContext _mlContext;
        private ITransformer _model;
        private PredictionEngine<ModelInput, ModelOutput> _predictionEngine;

        public PredictionService()
        {
            _mlContext = new MLContext(seed: 0);
            LoadModel(); 
        }

        private void LoadModel()
        {
            try
            {
                if (File.Exists(DataManager.UserModelFilePath))
                {
                    Debug.WriteLine("Loading User-Trained Model...");
                    _model = _mlContext.Model.Load(DataManager.UserModelFilePath, out _);
                }
                else if (File.Exists(DataManager.ModelFilePath))
                {
                    Debug.WriteLine("Loading Default Sample Model...");
                    var sampleData = LoadSampleData(DataManager.ModelFilePath);
                    var pipeline = BuildTrainingPipeline();
                    _model = pipeline.Fit(sampleData);
                }
                else
                {
                    Debug.WriteLine("No model file found.");
                    return;
                }

                _predictionEngine = _mlContext.Model.CreatePredictionEngine<ModelInput, ModelOutput>(_model);
                Debug.WriteLine("Prediction engine created successfully.");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error loading model: {ex.Message}");
            }
        }
        private IDataView LoadSampleData(string filePath)
        {
            try
            {
                var dataView = _mlContext.Data.CreateTextLoader<ModelInput>(
                    separatorChar: ',',
                    hasHeader: true,
                    allowQuoting: false)
                    .Load(filePath);
                return dataView;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error loading sample data: {ex.Message}");
                return null;
            }
        }

        private IEstimator<ITransformer> BuildTrainingPipeline()
        {
            try
            {
                var dataProcessPipeline = _mlContext.Transforms.Conversion.MapValueToKey(inputColumnName: nameof(ModelInput.TaskName), outputColumnName: "TaskNameFeaturized")
                    .Append(_mlContext.Transforms.Categorical.OneHotEncoding(inputColumnName: "TaskNameFeaturized", outputColumnName: "TaskNameEncoded"))
                    .Append(_mlContext.Transforms.Concatenate("Features", "TaskNameEncoded", nameof(ModelInput.DayOfWeek), nameof(ModelInput.Hour), nameof(ModelInput.Duration)));

                var trainer = _mlContext.Regression.Trainers.LightGbm(labelColumnName: "Label", featureColumnName: "Features");

                var trainingPipeline = dataProcessPipeline.Append(trainer);

                return trainingPipeline;
            }
            catch (Exception ex)
            {
                Debug.WriteLine("!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!");
                Debug.WriteLine("[PredictionService Error] BuildTrainingPipeline Failed:");
                Debug.WriteLine($"[Error Message] {ex.Message}");
                Debug.WriteLine($"[StackTrace] {ex.StackTrace}");
                if (ex.ToString().Contains("LightGbm"))
                {
                    Debug.WriteLine("[Error Hint] 'LightGbm' 관련 오류입니다. Microsoft.ML.LightGbm NuGet 패키지가 설치되었는지 확인하세요.");
                }
                Debug.WriteLine("!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!");
                throw; 
            }
        }
        public float Predict(ModelInput input)
        {
            if (_predictionEngine == null)
            {
                Debug.WriteLine("Prediction engine is not initialized.");
                return 0f;
            }
            try
            {
                var prediction = _predictionEngine.Predict(input);
                return prediction.Score;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error during prediction: {ex.Message}");
                return 0f;
            }
        }

        public bool TrainModel(List<TimeLogEntry> userLogs)
        {
            try
            {
                var trainingData = userLogs
                    .Where(log => log.FocusScore > 0)
                    .Select(log => new ModelInput
                    {
                        TaskName = log.TaskText,
                        DayOfWeek = (float)log.StartTime.DayOfWeek,
                        Hour = (float)log.StartTime.Hour,
                        Duration = (float)log.Duration.TotalMinutes,
                        FocusScore = (float)log.FocusScore 
                    }).ToList();

                if (trainingData.Count < 10)
                {
                    Debug.WriteLine("[PredictionService Info] Not enough data to train model (less than 10 entries with FocusScore).");
                    return false;
                }

                Debug.WriteLine("[PredictionService Info] Loading data into DataView...");
                var dataView = _mlContext.Data.LoadFromEnumerable(trainingData);

                Debug.WriteLine("[PredictionService Info] Building training pipeline...");
                var pipeline = BuildTrainingPipeline();
                if (pipeline == null) return false;

                Debug.WriteLine("[PredictionService Info] Starting model training...");
                _model = pipeline.Fit(dataView);
                Debug.WriteLine("[PredictionService Info] Model training finished.");

                _mlContext.Model.Save(_model, dataView.Schema, DataManager.UserModelFilePath);
                Debug.WriteLine($"[PredictionService Info] Model saved to {DataManager.UserModelFilePath}");

                _predictionEngine = _mlContext.Model.CreatePredictionEngine<ModelInput, ModelOutput>(_model);
                Debug.WriteLine("[PredictionService Info] Prediction engine updated with new model.");

                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine("!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!");
                Debug.WriteLine($"[PredictionService Error] TrainModel Failed:");
                Debug.WriteLine($"[Error Message] {ex.Message}");
                Debug.WriteLine("---------------------------------------------------");
                Debug.WriteLine($"[Full Exception] {ex.ToString()}");
                Debug.WriteLine("---------------------------------------------------");
                Debug.WriteLine($"[StackTrace] {ex.StackTrace}");
                Debug.WriteLine("!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!");
                return false;
            }
        }
    }
}