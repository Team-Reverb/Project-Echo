using UnityEditor.Rendering;
using UnityEngine;

public class MaterialReveal : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    private MaterialPropertyBlock propertyBlock;
    public SpriteRenderer renderer;
    public GameObject target;
    public float minimumDistance;

    private Material material;
    void Start()
    {
        propertyBlock = new MaterialPropertyBlock();
        

        renderer = gameObject.GetComponent<SpriteRenderer>();

        renderer.SetPropertyBlock(propertyBlock);
        material = renderer.material;
        material.EnableKeyword("_EMISSION");
    }

    // Update is called once per frame
    void Update()
    {
        
        float distance = (gameObject.transform.position - target.transform.position).magnitude;
        float final = minimumDistance - distance;
       
        renderer.GetPropertyBlock(propertyBlock);
        propertyBlock.SetFloat("_Distance", final);
        propertyBlock.SetColor("_BaseColor", Color.blue);
  
        renderer.SetPropertyBlock(propertyBlock);
    }
}
