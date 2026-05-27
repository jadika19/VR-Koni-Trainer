using System;
using System.Collections.Generic;
using System.Linq;
using VR_Koni.Core.Services;
using VR_Koni.Domain;

namespace VR_Koni.Infrastructure.Services
{
    public class ReviewDataSourceService : IReviewDataSourceService
    {
        private readonly List<ReviewDataSource> _sources = new();
        private ReviewDataSource _current;

        public ReviewDataSource CurrentReviewSource => _current;
        public IReadOnlyList<ReviewDataSource> AvailableReviewSources => _sources;
        public bool IsCurrentReviewSourceReadOnly => 
            _current?.SourceType == ReviewDataSourceType.Downloaded;

        public event Action<ReviewDataSource> OnCurrentReviewSourceChanged;

        public void RegisterReviewSource(ReviewDataSource source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (_sources.Any(s => s.FilePath == source.FilePath)) return;
            _sources.Add(source);
        }

        public void SetCurrentReviewSource(ReviewDataSource source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (!_sources.Contains(source)) throw new ArgumentException("Source must be registered before selecting.");
            if (_current == source) return;
            _current = source;
            OnCurrentReviewSourceChanged?.Invoke(source);
        }
    }
}
