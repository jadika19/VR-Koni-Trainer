namespace VR_Koni.Domain
{
    public enum LLETZScoreFeedbackCategory
    {
        Perfect = 0,
        VeryGood = 1,
        Acceptable = 2, // Acceptable between Score 2 and 3, 
        NotAcceptable = 4 
    }

    public static class LLETZScoreFeedback
    {
        public static LLETZScoreFeedbackCategory GetCategory(int score)
        {
            return score switch
            {
                0 => LLETZScoreFeedbackCategory.Perfect,
                1 => LLETZScoreFeedbackCategory.VeryGood,
                2 or 3 => LLETZScoreFeedbackCategory.Acceptable,
                _ => LLETZScoreFeedbackCategory.NotAcceptable
            };
        }
    }
}
