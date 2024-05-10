using TMPro;
using UnityEngine;
using VR_Koni.UserData;

namespace VR_Koni.GUI.MainMenu.Statistics
{
    public class StatisticsItem : MonoBehaviour
    {
        [SerializeField] private TMP_Text date;
        [SerializeField] private TMP_Text time;
        [SerializeField] private TMP_Text lletz;
        [SerializeField] private TMP_Text removal;

        public void SetValues(Surgery s)
        {
            date.text = s.Date.ToString("dd.MM.y");
            time.text = s.Date.ToString("HH:mm");
            lletz.text = s.LLETZ.ToString();
            removal.text = "all"; //TODO: implement correctly
        }

        public void DestroyItem()
        {
            Destroy(gameObject);
        }
    }
}
