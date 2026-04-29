using System.Threading.Tasks;
using VR_Koni.Core;
using VR_Koni.Features.Export;

namespace VR_Koni.Infrastructure.Services
{
    public class SimpleFileBrowserFolderPicker : IFolderPicker
    {
        public Task<string> OpenSaveFolderDialogAsync()
            => CustomDialogBox.OpenSaveFolderDialogAsync();
    }
}
