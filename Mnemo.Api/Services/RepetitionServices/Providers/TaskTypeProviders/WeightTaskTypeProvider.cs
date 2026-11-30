using Microsoft.Extensions.Options;
using Mnemo.Entities;
using Mnemo.Services.Options;
using Mnemo.Services.RepetitionService.TaskObjects.TaskTypes;

namespace Mnemo.Services.RepetitionService.Providers.TaskTypeProviders
{
    public class WeightTaskTypeProvider : ITaskTypeProvider
    {
        private readonly ILogger<WeightTaskTypeProvider> _logger;
        private readonly IOptions<SchedulerOptions> _sm2;


        private static readonly (TaskType TaskType, double BaseWeigth, double Difficulty)[] TaskDifficulties = new[]
        {
            (TaskType.Flashcard,    0.6d,   0.1d),
            (TaskType.TextInput,    0.95d,  1.5d),
            (TaskType.SingleChoice, 0.3d,   3.0d)
        };


        public WeightTaskTypeProvider(ILogger<WeightTaskTypeProvider> logger, IOptions<SchedulerOptions> sm2)
        {
            _logger = logger;
            _sm2 = sm2;
        }



        public TaskType GetType(double easinessFactor)
        {
            double targetDifficulty = CalcTargetDifficult(easinessFactor, 0.0d, TaskDifficulties.Last().Difficulty);

            double[] weights = TaskDifficulties
                .Select(t => t.BaseWeigth * CalcGaussianSimilarity(targetDifficulty, t.Difficulty, 0.6d))
                .ToArray();


            double sum = weights.Sum();
            double[] probabilities = weights.Select(w => w / sum).ToArray();

            double rand = Random.Shared.NextDouble();
            double cumulative = 0.0;
            TaskType selectedType = TaskDifficulties.Last().TaskType;

            for (int i = 0; i < probabilities.Length; i++)
            {
                cumulative += probabilities[i];
                if (rand < cumulative)
                {
                    selectedType = TaskDifficulties[i].TaskType;
                    break;
                }
            }

            _logger.LogDebug(
                "Provide with EasinessFactor:{EasinessFactor:F1}: TargetDifficult:{TargetDifficult:F1} (MaxDifficult:{MaxDifficulty:F1}) " +
                "resulting SelectedType:{SelectedType, -30} [{Probabilities}] ",
                easinessFactor,
                targetDifficulty,
                TaskDifficulties.Last().Difficulty,
                selectedType.ToString(),
                string.Join("|", probabilities.Select(p => p.ToString("F2")))
            );

            return selectedType;
        }

        public double CalcGaussianSimilarity(double targetDifficulty, double taskDifficulty, double sigma)
        {
            return Math.Exp(-Math.Pow(taskDifficulty - targetDifficulty, 2) / (2 * sigma * sigma));
        }

        public double CalcTargetDifficult(double easinessFactor, double min, double max)
        {
            double normalized = (easinessFactor - _sm2.Value.MinEF) / (_sm2.Value.MaxEF - _sm2.Value.MinEF);
            normalized = Math.Clamp(normalized, 0.0d, 1.0d);

            return (max - min) * normalized;
        }
    }
}
