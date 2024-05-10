using System.Linq;
using UnityEngine;
using VR_Koni.UserData;

namespace VR_Koni.GUI.MainMenu.Statistics
{
    public class StatisticsAllStatisticsMenu : FadingMenu
    {
        [SerializeField] private Transform contentParent;
        [SerializeField] private GameObject statisticsPrefab;

        public void LoadSurgeries()
        {
            foreach (Transform child in contentParent)
            {
                child.GetComponent<StatisticsItem>().DestroyItem();
            }

            if(DataManager.Instance.CurrentUser == null)
                return;

            foreach (Surgery s in DataManager.Instance.CurrentUser.Surgeries.OrderByDescending(s => s.Date).ToList())
            {
                GameObject statItem = Instantiate(statisticsPrefab, contentParent, true);
                StatisticsItem stuff = statItem.GetComponent<StatisticsItem>();
                stuff.SetValues(s);

                // Debug.Log("Surgery added!!!");

                statItem.transform.SetParent(contentParent);

                statItem.transform.localScale = Vector3.one;
                statItem.transform.localPosition = Vector3.zero;
            }
        }
    }
}
