using VR_Koni.Core.UI;
using VR_Koni.Domain;
using VR_Koni.OperationRoom;

namespace VR_Koni.UI.Operation
{
    public class ResultPresenter : PresenterBase<IResultView>
    {
        private readonly GameManager gameManager;

        public ResultPresenter(GameManager gameManager)
        {
            this.gameManager = gameManager;
        }

        protected override void OnBind()
        {
            gameManager.OnOperationCompleted += HandleOperationCompleted;
            gameManager.OnGameStateChanged += HandleGameStateChanged;
        }

        protected override void OnUnbind()
        {
            gameManager.OnOperationCompleted -= HandleOperationCompleted;
            gameManager.OnGameStateChanged -= HandleGameStateChanged;
        }

        private void HandleOperationCompleted(Surgery surgery)
        {
            View.ShowSuccess(
                surgery.LLETZ,
                surgery.MaxDepthInMm,
                surgery.ContactTimeInSeconds,
                LLETZScoreFeedback.GetCategory(surgery.LLETZ));
        }

        private void HandleGameStateChanged(GameManager.GameState state)
        {
            if (state != GameManager.GameState.OperationFailed &&
                state != GameManager.GameState.OperationFailedWithCutout)
                return;

            string description = gameManager.loseCriteria.Count > 0
                                     ? FailureChecker.GetLoseCriteriaAsString(gameManager.loseCriteria[0])
                                     : string.Empty;

            LLETZScoreFeedbackCategory feedbackCategory =
                gameManager.FinalizedSurgery != null
                    ? LLETZScoreFeedback.GetCategory(gameManager.FinalizedSurgery.LLETZ)
                    : LLETZScoreFeedbackCategory.NotAcceptable;

            View.ShowFailure(description, feedbackCategory);
        }
    }
}
