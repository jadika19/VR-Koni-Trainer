using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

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

            var layout = GetCurrentLayout();
            if (layout == null && layouts != null && layouts.Count > 0)
            {
                layout = layouts[0]; // Final fallback to first available layout
            }

            if (layout == null)
            {
                // Deactivate the image if no layout is found/detected
                backgroundImage.enabled = false;
                ClearLabels();
                return;
            }

            // Set background texture
            backgroundImage.texture = layout.cleanTexture;
            backgroundImage.enabled = layout.cleanTexture != null;

            // Clear old labels
            ClearLabels();

            // Spawn new labels
            // 1. Draw all configured leader lines
            if (layout.cleanTexture != null)
            {
                foreach (var line in layout.leaderLines)
                {
                    float thickness = line.thickness <= 0f ? 2f : line.thickness;
                    float containerWidth = labelContainer.rect.width;
                    float pixelLength = line.length * containerWidth;

                    // Create line GameObject with Image component
                    GameObject lineGo = new GameObject("LeaderLine_" + line.name, typeof(Image));
                    lineGo.transform.SetParent(labelContainer, false);
                    Image lineImage = lineGo.GetComponent<Image>();
                    lineImage.color = Color.black;

                    RectTransform lineRect = lineImage.rectTransform;
                    lineRect.anchorMin = line.startPosition;
                    lineRect.anchorMax = line.startPosition;
                    lineRect.pivot = new Vector2(0f, 0.5f);
                    lineRect.sizeDelta = new Vector2(pixelLength, thickness);
                    lineRect.anchoredPosition = Vector2.zero;
                    lineRect.localEulerAngles = new Vector3(0f, 0f, line.rotation);

                    spawnedLabels.Add(lineGo);
                }
            }

            // 2. Draw all active labels at their direct anchor positions
            Dictionary<ControllerButton, List<string>> buttonActions = new Dictionary<ControllerButton, List<string>>();

            foreach (var mapping in GetMappings())
            {
                if (mapping.actionReference == null)
                {
                    continue;
                }

                var action = mapping.actionReference.action;
                var buttons = GetButtonsForAction(action);
                foreach (var buttonType in buttons)
                {
                    int anchorIndex = layout.anchors.FindIndex(a => a.button == buttonType);
                    if (anchorIndex < 0)
                    {
                        continue;
                    }

                    string actionName = mapping.label.GetLocalizedString();
                    if (string.IsNullOrEmpty(actionName)) continue;

                    if (!buttonActions.ContainsKey(buttonType))
                    {
                        buttonActions[buttonType] = new List<string>();
                    }

                    if (!buttonActions[buttonType].Contains(actionName))
                    {
                        buttonActions[buttonType].Add(actionName);
                    }
                }
            }

            // Render grouped labels on WorldSpace Canvas
            foreach (var kvp in buttonActions)
            {
                ControllerButton buttonType = kvp.Key;
                List<string> actions = kvp.Value;

                int anchorIndex = layout.anchors.FindIndex(a => a.button == buttonType);
                var anchor = layout.anchors[anchorIndex];

                string buttonDisplayName = GetButtonDisplayName(buttonType);

                // Stack all action names vertically as bullet points
                string actionsText = "";
                for (int i = 0; i < actions.Count; i++)
                {
                    // Use <mspace> to force the bullet area to be EXACTLY 1.2em wide, matching the indent perfectly!
                    actionsText += $"<indent=1.2em><space=-1.2em><mspace=1.2em>•</mspace><b>{actions[i]}</b></indent>";
                    if (i < actions.Count - 1)
                    {
                        actionsText += "\n";
                    }
                }

                TextMeshProUGUI labelInstance = Instantiate(labelPrefab, labelContainer);
                labelInstance.text = $"{actionsText}\n<indent=1.2em><size=80%>({buttonDisplayName})</size></indent>";
                labelInstance.fontSize = labelFontSize;
                
                RectTransform rectTransform = labelInstance.rectTransform;
                rectTransform.anchorMin = anchor.normalizedPosition;
                rectTransform.anchorMax = anchor.normalizedPosition;
                rectTransform.anchoredPosition = Vector2.zero;
                
                spawnedLabels.Add(labelInstance.gameObject);
            }
        }

        private void ClearLabels()
        {
            foreach (var label in spawnedLabels)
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
