using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

/// <summary>
/// This script is only used to store the original texture at the beginning of the game and restore it with an
/// backup at the end of the game
/// </summary>
public class Kubus : MonoBehaviour
{
    private Texture2D mTexture;
    
    // backup texture data
    private Color[] originalPixels;
    
    
    // Start is called before the first frame update
    void Start()
    {
        Renderer rend = GetComponent<Renderer>();
        if (rend != null && rend.sharedMaterial != null)
        {
            Texture tex = rend.sharedMaterial.mainTexture;
    
            // Check if the main texture is a Texture2D
            if (tex is Texture2D)
            {
                mTexture = (Texture2D)tex;
        
                // Backup Texture
                BackupTexure(mTexture);
            }
            else
            {
                Debug.LogWarning("Main texture is not a Texture2D");
            }
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private void OnDisable()
    {
        // restore Texture
        RestoreTexture(mTexture);
    }
    
    private void OnCollisionEnter2D(Collision2D other)
    {
        //Debug.Log(":::Collision with: " + other.collider.name);
        //throw new NotImplementedException();
    }
    
    private void BackupTexure(Texture2D tex)
    {
        originalPixels = tex.GetPixels();
    }

    private void RestoreTexture(Texture2D tex)
    {
        if (originalPixels != null && originalPixels.Length == tex.width * tex.height)
        {
            tex.SetPixels(originalPixels);
            tex.Apply();
        } 
    }
}
