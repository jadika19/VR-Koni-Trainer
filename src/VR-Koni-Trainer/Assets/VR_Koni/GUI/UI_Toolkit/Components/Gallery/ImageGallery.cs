using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace VR_Koni.GUI.UI_Toolkit.Components.Gallery
{   
    [UxmlElement]
    public partial class ImageGallery : VisualElement
    {
        private ScrollView scrollView;
        private Image fullscreenImage;
        private VisualElement fullscreenContainer;
        
        private int imageHeight = 90;
        private int imageWidth = 160;
        private int galleryWidth = 1920;
        private string folderPath = "no path";
        private bool showTitle = true;
        
        public ImageGallery()
        {   
            AddVisualElements();
        }
        
        private void AddVisualElements()
        {
           scrollView = new ScrollView
            {
                name = "gallery-scroll-view",
                mode = ScrollViewMode.Horizontal, 
                style = 
                { 
                    width = galleryWidth
                }
                
            };
            
            Add(scrollView);
        }
        
        private void LoadImagesFromFolder(string path)
        {
            if (!Directory.Exists(path)) return;
            
            string[] imageFiles = Directory.GetFiles(path, "*.*")
                                           .Where(f => f.EndsWith(".png") || f.EndsWith(".jpg") ||
                                                       f.EndsWith(".jpeg"))
                                           .ToArray();

            foreach (var file in imageFiles)
            {
                byte[] imageData = File.ReadAllBytes(file);
                    
                Texture2D texture = new Texture2D(2, 2);
                String fileName = Path.GetFileNameWithoutExtension(file);
                    
                    
                if (texture.LoadImage(imageData))
                {   
                    AddGalleryImage(texture, fileName);;
                }
            }
        }

        private void AddGalleryImage(Texture2D texture, string title)
        {   
            VisualElement galleryImageContainer = new VisualElement
            {   
               style =
                {   
                    marginRight = 10,
                }
            };
                        
            Image imageIcon = new UnityEngine.UIElements.Image
            {
                name = "image-icon",
                image = texture,
                
                style =
                {
                    width = imageWidth,
                    height = imageHeight,
                }
            };
            galleryImageContainer.Add(imageIcon);
            
            Label imageTitle = new Label
            {
                name = "image-title",
                text = title,
                style =
                {
                    unityTextAlign = TextAnchor.MiddleCenter,
                    width = imageWidth,
                    height = 30
                }
            };
            galleryImageContainer.Add(imageTitle);
            imageTitle.style.display = showTitle ? DisplayStyle.Flex : DisplayStyle.None;

            
            
            galleryImageContainer.RegisterCallback<ClickEvent>( evt => 
            {   
                SetFullscreenImage(texture);
            });
            scrollView.Add(galleryImageContainer);
        }
        
        private void SetFullscreenImage(Texture2D texture)
        {
            if (fullscreenContainer == null)
            {   
                fullscreenContainer = new VisualElement
                {
                    name = "fullscreen-container",
                    style =
                    {
                        position = Position.Absolute,
                        top = 0,
                        left = 0,
                        width = Length.Percent(100),
                        height = Length.Percent(100),
                        display = DisplayStyle.Flex 
                    }
                };
                
                
                fullscreenImage = new Image
                {
                    name = "fullscreen-image",
                    image = texture,
                    scaleMode = ScaleMode.ScaleToFit,
                    style =
                    {
                        width = Length.Percent(100),
                        height = Length.Percent(100) 
                    }
                };
                
                fullscreenContainer.Add(fullscreenImage);
                VisualElement root = GetRoot(this);
                root.Add(fullscreenContainer);
                
                
                fullscreenContainer.RegisterCallback<ClickEvent>(evt =>
                {
                    fullscreenContainer.style.display = DisplayStyle.None;
                });
            }
            else
            {   
                fullscreenImage.image = texture;
                fullscreenContainer.style.display = DisplayStyle.Flex;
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
        
        [UxmlAttribute] 
        public string FolderPath { 
            get => folderPath;
            set
            {
                if (folderPath == value) return;
                
                folderPath = value;
                    
                if (scrollView != null)
                {
                    scrollView.Clear();
                    LoadImagesFromFolder(folderPath);
                }
                else
                {
                    Debug.LogWarning("ScrollView is not initialized.");
                }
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
                
                if (scrollView == null) return;
                    
                foreach (VisualElement galleryImageContainer in scrollView.Children())
                {   
                    Image image = galleryImageContainer.Q<UnityEngine.UIElements.Image>("image-icon");
                            
                    if (image != null)
                    {
                        image.style.height = imageHeight;
                    }
                }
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
                    
                if (scrollView == null) return;
                
                foreach (VisualElement galleryImageContainer in scrollView.Children())
                {   
                    Image image = galleryImageContainer.Q<UnityEngine.UIElements.Image>("image-icon");
                    if (image != null)
                    {
                        image.style.width = imageWidth;
                    }
                            
                    Label imageTitle = galleryImageContainer.Q<Label>("image-title");
                    if (imageTitle != null)
                    {
                        imageTitle.style.width = imageWidth;
                    }
                }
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
                    
                if (scrollView == null) return;
                
                scrollView.style.width = galleryWidth;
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

                if (scrollView == null) return;

                foreach (VisualElement galleryImageContainer in scrollView.Children())
                {
                    Label imageTitle = galleryImageContainer.Q<Label>("image-title");
                    if (imageTitle != null)
                    {
                        imageTitle.style.display = showTitle ? DisplayStyle.Flex : DisplayStyle.None;
                    }
                }
            }
        }
    }
}
    
