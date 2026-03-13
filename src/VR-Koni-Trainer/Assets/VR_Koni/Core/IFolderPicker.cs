
using System.Threading.Tasks;

namespace VR_Koni.Core
{


    public interface IFolderPicker
    {
        Task<string> OpenSaveFolderDialogAsync();
    }
}
