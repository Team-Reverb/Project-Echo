using NUnit.Framework;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Tilemaps;

using System.Collections.Generic;

public class MaterialReveal : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    private MaterialPropertyBlock propertyBlock;
    public SpriteRenderer renderer;
    public LineRenderer lineRenderer;
    public TilemapRenderer tilemapRenderer;
    public GameObject target;
    public List<GameObject> pulseTargets;
    public float minimumDistance;

    private Material material;
    void Start()
    {
        propertyBlock = new MaterialPropertyBlock();
        

        renderer = gameObject.GetComponent<SpriteRenderer>();
        lineRenderer = gameObject.GetComponent<LineRenderer>();
        tilemapRenderer = gameObject.GetComponent<TilemapRenderer>();

        if (renderer != null)
        {
            renderer.SetPropertyBlock(propertyBlock);
            material = renderer.material;
            material.EnableKeyword("_EMISSION");
        }
        else if (lineRenderer != null )
        {
            lineRenderer = gameObject.GetComponent<LineRenderer>();

            lineRenderer.SetPropertyBlock(propertyBlock);
            material = lineRenderer.material;
            material.EnableKeyword("_EMISSION");
        }
        else if ( tilemapRenderer != null )
        {
            tilemapRenderer = gameObject.GetComponent<TilemapRenderer>();

            tilemapRenderer.SetPropertyBlock(propertyBlock);
            material = tilemapRenderer.material;
            material.EnableKeyword("_EMISSION");
        }


        target = GameObject.FindGameObjectWithTag("Player");
        

        
    }

    // Update is called once per frame
    void Update()
    {

        /*
             GameObject pulse = GameObject.FindGameObjectWithTag("EchoPulse");
             if (pulse != null)
             {
                 target = pulse; 
             }
             if (target == null) return;
        */
        float distance = (gameObject.transform.position - target.transform.position).magnitude;
        float final = distance - minimumDistance;


        if (lineRenderer != null)
        {
            lineRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetFloat("_Distance", final);
            propertyBlock.SetColor("_BaseColor", Color.blue);

            lineRenderer.SetPropertyBlock(propertyBlock);
        }
        else if (lineRenderer != null)
        {
            renderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetFloat("_Distance", final);
            propertyBlock.SetColor("_BaseColor", Color.blue);

            renderer.SetPropertyBlock(propertyBlock);
        }
        else if (tilemapRenderer != null)

        {
            tilemapRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetFloat("_Distance", final);
            propertyBlock.SetColor("_BaseColor", Color.blue);

            tilemapRenderer.SetPropertyBlock(propertyBlock);
        }
    }

            
}
