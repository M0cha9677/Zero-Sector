using TMPro;
using UnityEngine;

public class ScoreUI : MonoBehaviour
{
    [SerializeField] private TMP_Text scoreText;

    private ScoreManager scoreManager;


    private void Awake()
    {
        if (scoreText == null)
        {
            scoreText = GetComponent<TMP_Text>();
        }
    }


    private void OnEnable()
    {
        BindScoreManager();
    }


    private void Start()
    {
        BindScoreManager();
    }


    private void Update()
    {
        if (scoreManager != ScoreManager.Instance)
        {
            BindScoreManager();
        }
    }


    private void BindScoreManager()
    {
        UnbindScoreManager();

        scoreManager = ScoreManager.Instance;

        if (scoreManager == null)
        {
            UpdateScore(0);
            return;
        }

        scoreManager.OnScoreChanged += UpdateScore;

        UpdateScore(scoreManager.CurrentScore);
    }


    private void UpdateScore(int score)
    {
        if (scoreText != null)
        {
            scoreText.text = "Score: " + score;
        }
    }


    private void UnbindScoreManager()
    {
        if (scoreManager != null)
        {
            scoreManager.OnScoreChanged -= UpdateScore;
        }

        scoreManager = null;
    }


    private void OnDisable()
    {
        UnbindScoreManager();
    }
}