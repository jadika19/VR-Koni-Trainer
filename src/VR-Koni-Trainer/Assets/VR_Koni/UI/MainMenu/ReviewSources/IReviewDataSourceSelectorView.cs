using System;
using VR_Koni.Domain;

namespace VR_Koni.UI.MainMenu.ReviewSources
{
    public interface IReviewDataSourceSelectorView
    {
        event Action<ReviewDataSource> OnSourceSelected;
        void Render(ReviewDataSourceSelectorState state);
    }
}
