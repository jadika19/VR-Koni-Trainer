using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UserData;

public class StatisticsItem : MonoBehaviour
{
    [SerializeField] TMP_Text date;
    [SerializeField] TMP_Text time;
    [SerializeField] TMP_Text lletz;
    [SerializeField] TMP_Text removal;
    public void SetValues(Surgery s)
    {
        date.text = s.Date.ToString("dd.MM.y");
        time.text = s.Date.ToString("HH:mm");
        lletz.text = s.LLETZ.ToString();
        removal.text = "all"; //TODO: implement correctly
    }

    public void DestroyItem() {
        Destroy(gameObject);
    }
}
