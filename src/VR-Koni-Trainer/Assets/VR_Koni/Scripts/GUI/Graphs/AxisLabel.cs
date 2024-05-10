using TMPro;
using UnityEngine;

namespace VR_Koni.GUI.Graphs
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
