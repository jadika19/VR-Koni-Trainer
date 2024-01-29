using TMPro;
using UnityEngine;
using UserData;

namespace VR_Koni
{
    public class AxisLabel : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;

        public void SetValues(string labelText)
        {
            label.text = labelText;
        }
    }
}
