using UnityEngine;
using Enemy_SO_Model;

public class Enermy_howl : MonoBehaviour
{
    private Enermy_movement enermyMovement;
    public Enemy_SO enemyData;
    
    public GameObject enemyPrefab;
    public int spawnCount = 2;
    public float spawnRadius = 3f;
    
    void Start()
    {
        enermyMovement = GetComponent<Enermy_movement>();
    }

    public void SpawnEnemies()
    {
        if (enemyPrefab == null)
        {
            Debug.LogWarning("Enemy prefab not assigned on " + gameObject.name);
            return;
        }

        for (int i = 0; i < spawnCount; i++)
        {
            Vector2 randomOffset = Random.insideUnitCircle * spawnRadius;
            Vector3 spawnPosition = transform.position + new Vector3(randomOffset.x, randomOffset.y, 0);
            GameObject newEnemy = Instantiate(enemyPrefab, spawnPosition, Quaternion.identity);
        }
    }
}
