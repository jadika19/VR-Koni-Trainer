using System.Collections.Generic;
using VR_Koni.Domain;

namespace VR_Koni.Core.Repositories
{
    public interface IReviewSurgeryRepository
    {
        Surgery GetById(int id);
        IReadOnlyList<Surgery> GetByUsername(string username);
        IReadOnlyList<Surgery> GetAllExcludingAdmin();
        IReadOnlyList<string> GetDistinctUsernames();
        IReadOnlyList<Surgery> GetSurgeries(StatisticsQuery query);
    }
}
