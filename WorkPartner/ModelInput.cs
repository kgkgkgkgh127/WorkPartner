using Microsoft.ML.Data;

namespace WorkPartner.AI
{
    public class ModelInput
    {
        [LoadColumn(1)] 
        public float DayOfWeek { get; set; }

        [LoadColumn(2)]
        public float Hour { get; set; }

        [LoadColumn(3)] 
        public float Duration { get; set; }

        [LoadColumn(0)] 
        public string TaskName { get; set; }

        [LoadColumn(4)] 
        [ColumnName("Label")]
        public float FocusScore { get; set; }

    }
}