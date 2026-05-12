using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace VR_Koni.UI.Common.Scripts.Components.Gallery
{   
    [UxmlElement]
    public partial class ImageGallery : VisualElement
    {
        // private Dictionary<string, Texture2D> images = new();
        private List<GalleryImage> images = new();
        
        private VisualElement imageContainer;
        private VisualElement fullscreenContainer;
        
        private int imageHeight = 90;
        private int imageWidth = 160;
        private int galleryWidth = 1920;
        private string folderPath = "no path";
        private bool showTitle = true;
        private Button previousButton;
        private Button nextButton;        
        
        private Image fullscreenImage;
        private int currentImageIndex = -1;

        private class GalleryImage 
        {
            public string Title { get; }
            public Texture2D Texture { get; }
            public int Index { get; }

            public GalleryImage(string title, Texture2D texture) 
            {
                Title = title;
                Texture = texture;
            }
        }
        
        public ImageGallery()
        {   
            RegisterCallback<AttachToPanelEvent>(OnAttach);
            RegisterCallback<DetachFromPanelEvent>(OnDetach);
        }

        
        private void OnAttach(AttachToPanelEvent evt)
        {
            AddVisualElements();
        }
        
        
        private void OnDetach(DetachFromPanelEvent evt)
        {
            if (rootElement != null)
            {
                rootElement.UnregisterCallback<KeyDownEvent>(
                    OnFullscreenKeyDown, 
                    TrickleDown.TrickleDown
                );
            }
        }
        
        
        private void AddVisualElements()
        {
            VisualElement rootElement = GetRoot(this);
            imageContainer = rootElement.Q<VisualElement>("GalleryGridContainer");

            // Clear old images, if any were already added previously so we don't duplicate them
            if (imageContainer == null) return;
            imageContainer.Clear();

            for (int i = 0; i < images.Count; i++)
            {
                AddGalleryImage(images[i], i);
            }
        }
        
        
        private void LoadImagesFromFolder(string path)
        {
            if (!Directory.Exists(path)) return;
            images.Clear();
            
            string[] imageFiles = Directory.GetFiles(path, "*.*")
                                           .Where(f => f.EndsWith(".png") || f.EndsWith(".jpg") ||
                                                       f.EndsWith(".jpeg"))
                                           .ToArray();
            
            foreach (string file in imageFiles)
            {
                byte[] imageData = File.ReadAllBytes(file);
                    
                Texture2D texture = new Texture2D(2, 2);
                string fileName = Path.GetFileNameWithoutExtension(file);
                    
                    
                if (texture.LoadImage(imageData))
                    images.Add(new GalleryImage(fileName, texture));
            }
        }
        
        
        private void AddGalleryImage(GalleryImage galleryImage, int index)
        {   
            VisualElement galleryImageContainer = new VisualElement
            {  
               style =
                {   
                    overflow = Overflow.Hidden,
                    position = Position.Relative,
                    width = imageWidth,
                    height = imageHeight + 10,
                    flexShrink = 0
                }
            };
            galleryImageContainer.AddToClassList("image-container");
            
            Image imageIcon = new Image
            {
                image = galleryImage.Texture,
                style =
                {   
                    position = Position.Absolute,
                    top = 0,
                    left = 0,
                    width = imageWidth,
                    height = imageHeight,
                }
            };
            galleryImageContainer.Add(imageIcon);
            
            Label imageTitle = new Label
            {
                text = galleryImage.Title,
                style =
                {
                    unityTextAlign = TextAnchor.MiddleCenter,
                    width = imageWidth,
                    height = 30
                }
            };
            galleryImageContainer.Add(imageTitle);
            imageTitle.style.display = showTitle ? DisplayStyle.Flex : DisplayStyle.None;
            
            Image fullscreenIcon = new Image()
            {
                style =
                {
                    position = Position.Absolute,
                    top = 0,
                    right = 0,
                }
            };
            fullscreenIcon.AddToClassList("fullscreen-icon");
            galleryImageContainer.Add(fullscreenIcon);
            
            galleryImageContainer.RegisterCallback<ClickEvent>(_ => 
            {   
                // SetFullscreenImage(texture);
                OpenFullscreenAt(index);
            });
            imageContainer.Add(galleryImageContainer);
        }

        private void OpenFullscreenAt(int index)
        {
            if (index < 0 || index >= images.Count) return;
            
            currentImageIndex = index;
            if (fullscreenContainer == null)
            {
                CreateFullscreenContainer();
            }

            fullscreenContainer.style.display = DisplayStyle.Flex;
            fullscreenContainer.Focus();
            UpdateFullscreenImage();
        }

        private VisualElement rootElement;
        
        private void CreateFullscreenContainer()
        {
            fullscreenContainer = new VisualElement
            {
                focusable = true,
                tabIndex = 0,
                style = {
                    position = Position.Absolute,
                    top = 0,
                    left = 0,
                    width = Length.Percent(100),
                    height = Length.Percent(100),
                    display = DisplayStyle.Flex
                }
            };
            fullscreenContainer.AddToClassList("fullscreen-gallery");

            fullscreenImage = new Image
            {
                image = images[currentImageIndex].Texture,
                scaleMode = ScaleMode.ScaleToFit,
                name = "fullscreenImage",
                style =
                {
                    width = Length.Percent(100),
                    height = Length.Percent(100)
                }
            };
            fullscreenContainer.Add(fullscreenImage);

            previousButton = new Button(ShowPreviousImage)
            {
                name = "fullscreenPreviousButton"
            };
            previousButton.AddToClassList("fullscreen-navigation-button");
            previousButton.AddToClassList("fullscreen-navigation-button-left");
            fullscreenContainer.Add(previousButton);

            nextButton = new Button(ShowNextImage)
            {
                name = "fullscreenNextButton"
            };
            nextButton.AddToClassList("fullscreen-navigation-button");
            nextButton.AddToClassList("fullscreen-navigation-button-right");
            fullscreenContainer.Add(nextButton);

            Button fullscreenCloseButton = new Button(OnFullscreenClose)
            {
                name = "fullscreenCloseButton",
                style =
                {
                    position = Position.Absolute,
                    top = 0,
                    right = 0
                }
            };
            fullscreenCloseButton.AddToClassList("fullscreen-close-button");
            fullscreenCloseButton.AddToClassList("button");
            fullscreenContainer.Add(fullscreenCloseButton);

            UIDocument uiDocument = Object.FindFirstObjectByType<UIDocument>();
            if (uiDocument == null)
            {
                Debug.LogError("ImageGallery: No UIDocument found in scene");
                return;
            }
            
            rootElement = uiDocument.rootVisualElement;
            rootElement.Add(fullscreenContainer);

            rootElement.RegisterCallback<KeyDownEvent>(
                OnFullscreenKeyDown,
                TrickleDown.TrickleDown
            );
            //uiDocument.rootVisualElement.Add(fullscreenContainer);
            //fullscreenContainer.RegisterCallback<KeyDownEvent>(OnFullscreenKeyDown);
            
        }
        
        private void ShowPreviousImage()
        {
            if (currentImageIndex <= 0) return;

            currentImageIndex--;
            UpdateFullscreenImage();
        }

        private void ShowNextImage()
        {
            if (currentImageIndex >= images.Count - 1) return;

            currentImageIndex++;
            UpdateFullscreenImage();
        }


        private void UpdateFullscreenImage()
        {
            if (fullscreenImage == null || currentImageIndex < 0 || currentImageIndex >= images.Count) return;
            fullscreenImage.image = images[currentImageIndex].Texture;
            bool hasMultipleImages = images.Count > 1;
            previousButton.style.display = hasMultipleImages ? DisplayStyle.Flex : DisplayStyle.None;
            nextButton.style.display = hasMultipleImages ? DisplayStyle.Flex : DisplayStyle.None;
            
            previousButton.SetEnabled(currentImageIndex > 0);
            nextButton.SetEnabled(currentImageIndex < images.Count - 1);    
        }
        
        private void OnFullscreenKeyDown(KeyDownEvent evt)
        {
            if (fullscreenContainer == null || fullscreenContainer.style.display == DisplayStyle.None)
            {
                return;
            }
            if (evt.keyCode == KeyCode.Escape)
            {
                OnFullscreenClose();
                evt.StopPropagation();
                return;
            }
            
            if (evt.keyCode == KeyCode.LeftArrow)
            {
                ShowPreviousImage();
                evt.StopPropagation();
                return;
            }
            
            if (evt.keyCode == KeyCode.RightArrow)
            {
                ShowNextImage();
                evt.StopPropagation();
            }
        }

        
        private void OnFullscreenClose()
        {
            fullscreenContainer.style.display = DisplayStyle.None;
        }

        
        private VisualElement GetRoot(VisualElement element)
        {
            while (element.parent != null)
            {
                element = element.parent;
            }
            return element;
        }
        
        
        [UxmlAttribute] 
        public string FolderPath { 
            get => folderPath;
            set
            {
                folderPath = value;
                    
                LoadImagesFromFolder(folderPath);
                AddVisualElements();
            }
        }
        
        
        [UxmlAttribute]
        public int ImageHeight
        {
            get => imageHeight;
            set
            {
                if (imageHeight == value) return;
                
                imageHeight = value;
                AddVisualElements();
            }
        }
        
        
        [UxmlAttribute]
        public int ImageWidth
        {
            get => imageWidth;
            set
            {
                if (imageWidth == value) return;
                
                imageWidth = value;
                AddVisualElements();
            }
        }
        
        
        [UxmlAttribute]
        public int GalleryWidth
        {
            get => galleryWidth;
            set
            {
                if (galleryWidth == value) return;
                
                galleryWidth = value;
                AddVisualElements();
            }
        }

        
        [UxmlAttribute]
        public bool ShowTitle
        {
            get => showTitle;
            set
            {
                if (showTitle == value) return;

                showTitle = value;
                AddVisualElements();
            }
        }
    }
}
