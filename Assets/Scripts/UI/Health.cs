using UnityEngine;
using UnityEngine.UI;
using Player_Json_Model;
using Player_Model;

public class Health : MonoBehaviour
{
    public Slider healthSlider;
    private PlayerData playerdata;
    void Awake()
    {
        playerdata = GetComponent<PlayerData>();
        if (playerdata == null)
        {
            Debug.LogError("PlayerData component not found on this GameObject!");
        }
    }

    void Start()
    {
        
    }

    void Update()
    {
        
    }
}
