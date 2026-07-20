using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VR_Koni.UI.ControllerGuide
{
    public class WorldSpaceControllerGuide : ControllerGuideBase
    {
        [Header("UI References")]
        [SerializeField] private RawImage backgroundImage;
        [SerializeField] private RectTransform labelContainer;
        [SerializeField] private TextMeshProUGUI labelPrefab;

        private readonly List<GameObject> spawnedLabels = new List<GameObject>();

        protected override void UpdateGuide()
        {
            if (backgroundImage == null || labelContainer == null || labelPrefab == null)
            {
                Debug.LogWarning("WorldSpaceControllerGuide: Missing required UI references.", this);
                return;
            }

            ControllerLayoutData layout = GetCurrentLayout();
            if (layout == null && layouts != null && layouts.Count > 0)
            {
                layout = layouts[0]; // Final fallback to first available layout
            }

            if (layout == null)
            {
                backgroundImage.enabled = false;
                ClearLabels();
                return;
            }

            backgroundImage.texture = layout.CleanTexture;
            backgroundImage.enabled = layout.CleanTexture != null;

            ClearLabels();

            if (layout.CleanTexture != null)
            {
                DrawLeaderLines(layout);
            }

            DrawButtonLabels(layout);
        }

        private void DrawLeaderLines(ControllerLayoutData layout)
        {
            foreach (ControllerLayoutData.LeaderLine line in layout.LeaderLines)
            {
                float thickness = line.Thickness <= 0f ? 2f : line.Thickness;
                float pixelLength = line.Length * labelContainer.rect.width;

                GameObject lineGo = new GameObject("LeaderLine_" + line.Name, typeof(Image));
                lineGo.transform.SetParent(labelContainer, false);
                Image lineImage = lineGo.GetComponent<Image>();
                lineImage.color = Color.black;

                RectTransform lineRect = lineImage.rectTransform;
                lineRect.anchorMin = line.StartPosition;
                lineRect.anchorMax = line.StartPosition;
                lineRect.pivot = new Vector2(0f, 0.5f);
                lineRect.sizeDelta = new Vector2(pixelLength, thickness);
                lineRect.anchoredPosition = Vector2.zero;
                lineRect.localEulerAngles = new Vector3(0f, 0f, line.Rotation);

                spawnedLabels.Add(lineGo);
            }
        }

        private void DrawButtonLabels(ControllerLayoutData layout)
        {
            foreach (KeyValuePair<ControllerButton, List<string>> buttonActions in CollectActionsByButton(layout))
            {
                if (!layout.TryGetAnchor(buttonActions.Key, out ControllerLayoutData.ButtonAnchor anchor))
                {
                    continue;
                }

                string buttonDisplayName = GetButtonDisplayName(buttonActions.Key);

                // Use <mspace> to force the bullet area to be exactly 1.2em wide, matching the indent
                string actionsText = string.Join("\n", buttonActions.Value.Select(action =>
                    $"<indent=1.2em><space=-1.2em><mspace=1.2em>•</mspace><b>{action}</b></indent>"));

                TextMeshProUGUI labelInstance = Instantiate(labelPrefab, labelContainer);
                labelInstance.text = $"{actionsText}\n<indent=1.2em><size=80%>({buttonDisplayName})</size></indent>";
                labelInstance.fontSize = labelFontSize;

                RectTransform rectTransform = labelInstance.rectTransform;
                rectTransform.anchorMin = anchor.NormalizedPosition;
                rectTransform.anchorMax = anchor.NormalizedPosition;
                rectTransform.anchoredPosition = Vector2.zero;

                spawnedLabels.Add(labelInstance.gameObject);
            }
        }

        private void ClearLabels()
        {
            foreach (GameObject label in spawnedLabels)
            {
                if (label != null)
                {
                    Destroy(label);
                }
            }

            spawnedLabels.Clear();
        }
    }
}
