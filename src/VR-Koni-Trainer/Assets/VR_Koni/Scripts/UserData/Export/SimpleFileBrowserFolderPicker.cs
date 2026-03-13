using System.Threading.Tasks;
using VR_Koni.Core;

namespace VR_Koni.UserData.Export
{
    public class SimpleFileBrowserFolderPicker : IFolderPicker
    {
        public Task<string> OpenSaveFolderDialogAsync()
            => CustomDialogBox.OpenSaveFolderDialogAsync();
    }
}
