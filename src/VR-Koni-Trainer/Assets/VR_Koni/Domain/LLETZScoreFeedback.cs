namespace VR_Koni.Domain
{
    public enum LLETZScoreFeedbackCategory
    {
        Perfect,
        VeryGood,
        Acceptable,
        NotAcceptable
    }

    public static class LLETZScoreFeedback
    {
        public const int MAX_ACCEPTABLE_LLETZ_SCORE = 3;

        private const int PERFECT_LLETZ_SCORE = 0;
        private const int VERY_GOOD_LLETZ_SCORE = 1;

        public static LLETZScoreFeedbackCategory GetCategory(int score)
        {
            if (score == PERFECT_LLETZ_SCORE)
                return LLETZScoreFeedbackCategory.Perfect;

            if (score == VERY_GOOD_LLETZ_SCORE)
                return LLETZScoreFeedbackCategory.VeryGood;

            if (score <= MAX_ACCEPTABLE_LLETZ_SCORE)
                return LLETZScoreFeedbackCategory.Acceptable;

            return LLETZScoreFeedbackCategory.NotAcceptable;
        }
    }
}
