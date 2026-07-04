using System;
using System.Collections.Generic;
using System.Linq;
using VR_Koni.Core.Repositories;
using VR_Koni.Core.UI;
using VR_Koni.Domain;
using VR_Koni.OperationRoom;

namespace VR_Koni.UI.Operation
{
    // ReSharper disable once ClassNeverInstantiated.Global is instantiated with vContainer
    public class ResultPresenter : PresenterBase<IResultView>
    {
        private readonly GameManager gameManager;
        private readonly IReviewSurgeryRepository surgeryRepository;

        public ResultPresenter(GameManager gameManager, IReviewSurgeryRepository surgeryRepository)
        {
            this.gameManager = gameManager;
            this.surgeryRepository = surgeryRepository;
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
            int successfulToday = GetSuccessfulSurgeriesToday(surgery.Username);
            View.ShowSuccess(
                surgery.LLETZ,
                surgery.MaxDepthInMm,
                surgery.ReferenceDepthMin,
                surgery.ReferenceDepthMax,
                surgery.ContactTimeInSeconds,
                LLETZScoreFeedback.GetCategory(surgery.LLETZ),
                successfulToday);
        }

           private int GetSuccessfulSurgeriesToday(string username)
        {
            if (string.IsNullOrWhiteSpace(username)) return 0;

            DateTime today = DateTime.Today;
            IReadOnlyList<Surgery> surgeries = surgeryRepository.GetByUsername(username);
            int successful = surgeries.Count(s => s.Timestamp.Date == today && string.IsNullOrEmpty(s.GetFailureReasons()));
            return successful;
        }

        private void HandleGameStateChanged(GameManager.GameState state)
        {
            if (state != GameManager.GameState.OperationFailed &&
                state != GameManager.GameState.OperationFailedWithCutout)
                return;

            string description = gameManager.loseCriteria.Count > 0
                ? FailureChecker.GetLoseCriteriaAsString(gameManager.loseCriteria[0])
                : string.Empty;

            View.ShowFailure(description);
        }
    }
}
