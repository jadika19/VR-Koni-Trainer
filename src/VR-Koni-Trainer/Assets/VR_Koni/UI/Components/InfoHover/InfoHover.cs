using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.Localization;

namespace VR_Koni.UI.Common.Scripts.Components.InfoHover
{
    [UxmlElement]
    public partial class InfoHover : VisualElement
    {
        private Label info;
        private Label infoBox;
        private int hideToken;
        private const int HIDE_DELAY_MS = 3000;

        private static bool defaultUseTabletDelay = false;
        
        private bool? useTabletDelayOverride;

        [UxmlAttribute]
        private string table { get; set; }
        [UxmlAttribute]
        private string tableentry {get;set;}
        [UxmlAttribute] 
        private int hierarchydepth {get;set;}
        private bool built;
        private VisualElement root;
        
        public InfoHover()
        {
            RegisterCallback<AttachToPanelEvent>(OnAttach);
            RegisterCallback<DetachFromPanelEvent>(OnDetach);
        }
        
        public static void SetDefaultUseTabletDelay(bool enabled)
        {
            defaultUseTabletDelay = enabled;
        }
        
        public bool UseTabletDelay
        {
            get => useTabletDelayOverride ?? defaultUseTabletDelay;
            set => useTabletDelayOverride = value;
        }

        private void OnAttach(AttachToPanelEvent evt)
        {
            if (built)
            {
                return;
            }
            built = true;
            root = GetRoot(this);
            AddVisualElements();
            ApplyLocalization();
        }
        
        private void OnDetach(DetachFromPanelEvent evt)
        {
        }

        private void AddVisualElements()
        {
            infoBox?.parent?.Remove(infoBox);
            if (info?.parent != null)
                Remove(info);

            infoBox = new Label
            {
                text = "Cant find table entry",
            };
            infoBox.AddToClassList("info-box");

            info = new Label
            {
                text = "i",
                focusable = true,
                tabIndex = 0,
            };
            info.AddToClassList("info-button");
            
            info.RegisterCallback<PointerEnterEvent>(_ =>
            {
                hideToken++;
                ShowInfo();
            });
            
            info.RegisterCallback<PointerLeaveEvent>(_ =>
            {
                HandleHideOnLeave();
            });

            info.RegisterCallback<FocusInEvent>(_ =>
            {
                hideToken++;
                ShowInfo();
            });

            info.RegisterCallback<FocusOutEvent>(_ =>
            {
                HandleHideOnLeave();
            });
            
            infoBox.RegisterCallback<PointerEnterEvent>(_ =>
            {
                hideToken++;
            });

            infoBox.RegisterCallback<PointerLeaveEvent>(_ =>
            {
                HandleHideOnLeave();
            });

            VisualElement top = this;
            for (int i = 0; i < hierarchydepth; i++)
            {
                if (top.parent == null) break;
                top = top.parent;
            }
            top.Add(infoBox);
            Add(info);
        }
        
        private void HandleHideOnLeave()
        {
            if (UseTabletDelay)
            {
                int token = ++hideToken;
                schedule.Execute(() =>
                {
                    if (token == hideToken)
                        HideInfo();
                }).ExecuteLater(HIDE_DELAY_MS);
            }
            else
            {
                HideInfo();
            }
        }

        private void ShowInfo()
        {
            Vector2 worldPos = info.worldBound.position;
            Vector2 localPs = infoBox.parent.WorldToLocal(worldPos);
            
            infoBox.style.position = Position.Absolute;
            infoBox.style.display = DisplayStyle.Flex;
            infoBox.BringToFront();
            
            const float OFFSET = 8f;
            
            float boxHeight = infoBox.resolvedStyle.height;
            if (boxHeight <= 0f)
            {
                schedule.Execute(() => PositionInfoBox(localPs, OFFSET)).ExecuteLater(1);
                return;
            }

            PositionInfoBox(localPs, OFFSET);
        }

        private void PositionInfoBox(Vector2 localPs, float offset)
        {
            float iconHeight = info.worldBound.height;
            float preferredY = localPs.y + iconHeight + offset;
            
            float parentHeight = infoBox.parent.resolvedStyle.height;
            float boxHeight = infoBox.resolvedStyle.height;
            if (parentHeight > 0f && boxHeight > 0f)
            {
                preferredY = Mathf.Clamp(preferredY, 0f, Mathf.Max(0f, parentHeight - boxHeight - 4f));
            }

            infoBox.style.left = localPs.x;
            infoBox.style.top = preferredY;
        }

        private void HideInfo()
        {
            infoBox.style.display = DisplayStyle.None;
        }
        
        [UxmlAttribute]
        public string Table
        {
            get => table;
            set
            {
                table = value;
                ApplyLocalization();
            }
        }
        
        [UxmlAttribute]
        public string TableEntry
        {
            get => tableentry;
            set
            {
                tableentry = value;
                ApplyLocalization();
            }
        }

        public int HierarchyDepth
        {
            get => hierarchydepth;
            set
            {
                hierarchydepth = value;
                AddVisualElements();
            }
        }
        
        private void ApplyLocalization()
        {
            if (infoBox == null)
                return;

            if (!string.IsNullOrEmpty(Table) && !string.IsNullOrEmpty(TableEntry)) 
            {
                infoBox.SetBinding("text", new LocalizedString(Table, TableEntry));
            }
        }

        private VisualElement GetRoot(VisualElement element)
        {
            while (element.parent != null)
            {
                element = element.parent;
            }
            return element;
        }
    }
}
