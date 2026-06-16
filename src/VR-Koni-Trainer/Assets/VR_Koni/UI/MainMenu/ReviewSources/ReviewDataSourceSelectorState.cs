using System;
using System.Collections.Generic;
using VR_Koni.Domain;

namespace VR_Koni.UI.MainMenu.ReviewSources
{
    public class ReviewDataSourceSelectorState
    {
        public IReadOnlyList<ReviewDataSource> AvailableSources { get; private set; } = new List<ReviewDataSource>();
        public ReviewDataSource ActiveSource { get; private set; }
        
        public event Action OnChanged;

        public void Update(IReadOnlyList<ReviewDataSource> sources, ReviewDataSource active)
        {
            AvailableSources = sources;
            ActiveSource = active;
            OnChanged?.Invoke();
        }
    }
}
