using System;
using System.Collections.Generic;
using VR_Koni.Domain;

namespace VR_Koni.Core.Services
{
    public interface IReviewDataSourceService
    {
        ReviewDataSource CurrentReviewSource { get; }
        IReadOnlyList<ReviewDataSource> AvailableReviewSources { get; }
        void RegisterReviewSource(ReviewDataSource source);
        void SetCurrentReviewSource(ReviewDataSource source);
        bool IsCurrentReviewSourceReadOnly { get; }
        event Action<ReviewDataSource> OnCurrentReviewSourceChanged;
    }
}
