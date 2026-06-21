using UnityEngine.UIElements;

namespace VR_Koni.UI.Components.Spinner
{
    [UxmlElement]
    public partial class Spinner : VisualElement
    {
        public Spinner()
        {
            AddToClassList("spinner");
            this.AddManipulator(new SpinnerManipulator());
        }
    }
}
