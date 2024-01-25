using System.Linq;
using UnityEngine;
using UserData;

namespace VR_Koni
{
    public class StatisticsAllStatisticsMenu : BaseMenu
    {
        [SerializeField] private Transform contentParent;
        [SerializeField] private GameObject statisticsPrefab;

        public void LoadSurgeries()
        {
            Debug.LogError("Surgeries Loaded");

            foreach (Transform child in contentParent)
            {
                child.GetComponent<StatisticsItem>().DestroyItem();
            }

            foreach (Surgery s in DataManager.Instance.CurrentUser.Surgeries.OrderByDescending(s => s.Date).ToList())
            {
                GameObject statItem = Object.Instantiate(statisticsPrefab, contentParent, true);
                StatisticsItem stuff = statItem.GetComponent<StatisticsItem>();
                stuff.SetValues(s);

                // Debug.Log("Surgery added!!!");

                statItem.transform.SetParent(contentParent);

                statItem.transform.localScale = Vector3.one;
                statItem.transform.position = Vector3.zero;
            }
        }
    }
}
