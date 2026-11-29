using System.Collections.Generic;
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [Header("Prefabs de inimigos possíveis")]
    public GameObject[] enemyPrefabs;

    [Header("Pontos de spawn (filhos vazios nessa sala)")]
    public Transform[] spawnPoints;

    [Header("Quantidade")]
    public int minEnemies = 2;
    public int maxEnemies = 4;

    [Header("Sistema de waves")]
    public int totalWaves = 2;
    private int currentWave = 0;

    private Room room;

    void Awake()
    {
        room = GetComponent<Room>();
    }

    void Start()
    {
        SpawnWave();
    }

    void SpawnWave()
    {
        currentWave++;
        SpawnRandomEnemies();
    }

    public bool HasMoreWaves()
    {
        return currentWave < totalWaves;
    }

    public void SpawnNextWave()
    {
        SpawnWave();
    }

    void SpawnRandomEnemies()
    {
        if (enemyPrefabs == null || enemyPrefabs.Length == 0 ||
            spawnPoints == null || spawnPoints.Length == 0)
        {
            Debug.LogWarning("EnemySpawner: faltam prefabs ou pontos de spawn em " + name);
            return;
        }

        int count = Random.Range(minEnemies, maxEnemies + 1);
        count = Mathf.Min(count, spawnPoints.Length); // não passa do número de pontos disponíveis

        List<Transform> availablePoints = new List<Transform>(spawnPoints);

        for (int i = 0; i < count; i++)
        {
            int pointIndex = Random.Range(0, availablePoints.Count);
            Transform spawnPos = availablePoints[pointIndex];
            availablePoints.RemoveAt(pointIndex); // evita spawnar 2 inimigos no mesmo ponto

            GameObject prefab = enemyPrefabs[Random.Range(0, enemyPrefabs.Length)];
            GameObject enemyInstance = Instantiate(prefab, spawnPos.position, Quaternion.identity, transform);

            RegisterEnemy(enemyInstance);
        }
    }

    // Registra o inimigo na sala, uma única vez, não importa o tipo
    void RegisterEnemy(GameObject enemyInstance)
    {
        bool registrado = false;

        Inimigo inimigoComum = enemyInstance.GetComponent<Inimigo>();
        if (inimigoComum != null)
        {
            inimigoComum.parentRoom = room;
            registrado = true;
        }

        InimigoAtirador atirador = enemyInstance.GetComponent<InimigoAtirador>();
        if (atirador != null)
        {
            atirador.parentRoom = room;
            registrado = true;
        }

        InimigoKamikaze kamikaze = enemyInstance.GetComponent<InimigoKamikaze>();
        if (kamikaze != null)
        {
            kamikaze.parentRoom = room;
            registrado = true;
        }

        if (registrado)
        {
            room.enemies.Add(enemyInstance);
            Debug.Log("Adicionado inimigo. Total agora: " + room.enemies.Count);
        }
        else
        {
            Debug.LogWarning("EnemySpawner: " + enemyInstance.name +
                             " não tem Inimigo, InimigoAtirador nem InimigoKamikaze, então não foi registrado na sala.");
        }
    }
}