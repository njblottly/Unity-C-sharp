using UnityEngine;

public class GrassWorld : MonoBehaviour
{
    public GameObject block;   // the grass cube prefab
    public int size = 32;      // how wide the world is

    void Start()
    {
        for (int x = 0; x < size; x++)
        {
            for (int z = 0; z < size; z++)
            {
                float noise = Mathf.PerlinNoise(x * 0.1f, z * 0.1f);
                int height = Mathf.RoundToInt(noise * 5);
                for (int y = 0; y <= height; y++)
                {
                    Instantiate(block, new Vector3(x, y, z), Quaternion.identity, transform);
                }
            }
        }
    }
}