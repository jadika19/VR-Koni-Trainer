using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.Localization;
using VR_Koni.Core.Services;

namespace VR_Koni.UI.Common.Scripts.Components.InfoHover
{
    [UxmlElement]
    public partial class InfoHover : VisualElement
    {
        private Label info;
        private Label infoBox;
        private int hideToken;
        private const int HIDE_DELAY_MS = 3000;

        private bool useTabletDelay;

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

        public void SetPlatformService(IPlatformService platformService)
        {
            useTabletDelay = platformService != null &&
                             platformService.Scenario == RuntimeScenario.TabletOnly;
        }
        
        public bool UseTabletDelay => useTabletDelay;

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
            root?.UnregisterCallback<PointerDownEvent>(HandleRootPointerDown, TrickleDown.TrickleDown);
            root = null;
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
            info.RemoveFromClassList("hidden");
            
            info.RegisterCallback<PointerEnterEvent>(_ =>
            {
                if (UseTabletDelay) return;
                hideToken++;
                ShowInfo();
            });

            info.RegisterCallback<PointerDownEvent>(evt =>
            {
                hideToken++;
                ShowInfo();
                evt.StopPropagation();
            });
            
            info.RegisterCallback<PointerLeaveEvent>(_ =>
            {
                if (UseTabletDelay) return; // Tablet: nicht auf Leave hin verstecken
                HideInfo();
            });

            info.RegisterCallback<FocusInEvent>(_ =>
            {
                if (UseTabletDelay) return;
                hideToken++;
                ShowInfo();
            });

            info.RegisterCallback<FocusOutEvent>(_ =>
            {
                if (UseTabletDelay) return;
                HideInfo();
            });
            
            infoBox.RegisterCallback<PointerEnterEvent>(_ =>
            {
                if (UseTabletDelay) return;
                hideToken++;
            });

            infoBox.RegisterCallback<PointerLeaveEvent>(_ =>
            {
                if (UseTabletDelay) return;
                HideInfo();
            });

            VisualElement top = this;
            for (int i = 0; i < hierarchydepth; i++)
            {
                if (top.parent == null) break;
                top = top.parent;
            }
            top.Add(infoBox);
            Add(info);

            root?.UnregisterCallback<PointerDownEvent>(HandleRootPointerDown, TrickleDown.TrickleDown);
            root?.RegisterCallback<PointerDownEvent>(HandleRootPointerDown, TrickleDown.TrickleDown);
        }

        private void ShowInfo()
        {
            Vector2 worldPos = info.worldBound.position;
            Vector2 localPs = infoBox.parent.WorldToLocal(worldPos);
            
            infoBox.style.position = Position.Absolute;
            infoBox.style.display = DisplayStyle.Flex;
            infoBox.BringToFront();
            
            const float OFFSET = 8f;
            
            PositionInfoBox(localPs, OFFSET);
            
            if (UseTabletDelay)
            {
                ScheduleAutoHide();
            }
        }

        private void ScheduleAutoHide()
        {
            int token = hideToken;
            schedule.Execute(() =>
            {
                if (token == hideToken)
                    HideInfo();
            }).ExecuteLater(HIDE_DELAY_MS);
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

            float preferredX = localPs.x;
            float parentWidth = infoBox.parent.resolvedStyle.width;
            float boxWidth = infoBox.resolvedStyle.width;
            if (parentWidth > 0f && boxWidth > 0f)
            {
                preferredX = Mathf.Clamp(preferredX, 0f, Mathf.Max(0f, parentWidth - boxWidth - 4f));
            }

            infoBox.style.left = preferredX;
            infoBox.style.top = preferredY;
        }

        private void HideInfo()
        {
            hideToken++;
            infoBox.style.display = DisplayStyle.None;
            info.RemoveFromClassList("hidden");
        }

        private void HandleRootPointerDown(PointerDownEvent evt)
        {
            if (!IsInfoVisible())
                return;

            if (evt.target is VisualElement target &&
                (IsElementOrDescendant(target, infoBox) || IsElementOrDescendant(target, info)))
                return;

            HideInfo();
        }

        private bool IsInfoVisible()
        {
            return infoBox != null && infoBox.style.display == DisplayStyle.Flex;
        }

        private static bool IsElementOrDescendant(VisualElement target, VisualElement parent)
        {
            while (target != null)
            {
                if (target == parent)
                    return true;

                target = target.parent;
            }

            return false;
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
