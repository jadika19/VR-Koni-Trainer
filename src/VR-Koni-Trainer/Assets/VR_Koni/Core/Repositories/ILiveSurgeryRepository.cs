using VR_Koni.Domain;

namespace VR_Koni.Core.Repositories
{
    public interface ILiveSurgeryRepository
    {
        void Insert(Surgery surgery);
        void Update(Surgery surgery);
        void Delete(int id);
    }
}
