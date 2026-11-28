using System;
using UnityEngine;

public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance { get; private set; }

    [Header("Score")]
    [SerializeField] private int currentScore;

    public int CurrentScore => currentScore;

    public event Action<int> OnScoreChanged;


    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }


    public void AddScore(int amount)
    {
        currentScore += amount;

        OnScoreChanged?.Invoke(currentScore);
    }


    public void ResetScore()
    {
        currentScore = 0;

        OnScoreChanged?.Invoke(currentScore);
    }


    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}