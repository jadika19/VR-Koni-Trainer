using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UserData;

namespace VR_Koni
{
    public class ResultStatisticsMenu : BaseMenu
    {
        [SerializeField] private TextMeshProUGUI labelLletzScore;
        [SerializeField] private TextMeshProUGUI labelMaxDepth;
        [SerializeField] private TextMeshProUGUI labelNumCutsResult;
        [SerializeField] private TextMeshProUGUI labelContactDuration;
        [SerializeField] private TextMeshProUGUI labelVolume;
        [SerializeField] private TextMeshProUGUI labelDurationSlingTurnedOn;
        [SerializeField] private TextMeshProUGUI labelDateOfOperation;
        //[SerializeField] private Button buttonViewCut;
        [SerializeField] private RotateObject cutObjectPrefab;
        private RotateObject cutObject;
        
        public void ShowValues(Surgery s)
        {
            // Mesh mesh = new Mesh(); // TODO Store mesh in surgery Get from s.mesh 
            
            // SwitchToCutView(mesh);
            labelLletzScore.text = s.LLETZ.ToString();
            labelMaxDepth.text = s.MaxDepth.ToString("F3") + " mm";
            // labelOperationResult.text = gameState.ToString();
            labelNumCutsResult.text = $"{s.NumOfCuts}";
            labelContactDuration.text = s.ContactTime.ToString("F3") + " s";
            labelVolume.text = s.Volume.ToString("F3") + " mm³";
            labelDurationSlingTurnedOn.text = s.OperationTime.ToString("F3") + " s";
            labelDateOfOperation.text = s.Date.ToString(CultureInfo.CurrentCulture);
        }

        private void SwitchToCutView(Mesh mesh)
        {
            cutObject = Instantiate(cutObjectPrefab);
            cutObject.SetMesh(mesh);
        }

        public void DestroyCutObject()
        {
            if (cutObject != null)
            {
                Destroy(cutObject.gameObject);
                cutObject = null;
            }
        }
    }
}
