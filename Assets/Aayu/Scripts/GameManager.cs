using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

/// <summary>
/// Central controller for the Knock-the-Clown game.
/// - Runs a 30 second countdown
/// - Tracks score
/// - Holds references to all ClownTarget instances
/// - If every clown is knocked down, forces all of them back up immediately
/// - Directly updates score/timer TMP text, no events needed
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Game Settings")]
    [SerializeField] private float gameDuration = 30f;
    [SerializeField] private List<ClownTarget> clowns = new List<ClownTarget>();

    [Header("Ball Spawning")]
    [SerializeField] private GameObject ballPrefab;
    [SerializeField] private List<Transform> ballSpawnPoints = new List<Transform>(); // your 5 spawn points
    [SerializeField] private float ballSpawnInterval = 5f; // seconds between each ball spawn
    [SerializeField] private float spawnCheckRadius = 0.15f; // how close counts as "occupied" - match your ball size

    [Header("UI (drag your TMP text objects here)")]
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private TextMeshProUGUI timerText;

    [Header("Environment Audio")]
    [SerializeField] private AudioSource environmentAudioSource; // drag an AudioSource with your ambient clip assigned
    [SerializeField] private bool loopEnvironmentAudio = true;

    private float timeRemaining;
    private int score;
    private bool gameActive;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        if (clowns.Count == 0)
        {
            clowns.AddRange(FindObjectsByType<ClownTarget>(FindObjectsSortMode.None));
        }

        StartGame();
    }

    public void StartGame()
    {
        score = 0;
        timeRemaining = gameDuration;
        gameActive = true;

        UpdateScoreText();
        UpdateTimerText();

        foreach (var clown in clowns)
        {
            clown.ForceStandUp();
        }

        // Start the timed ball spawn cycle (one ball every ballSpawnInterval seconds)
        StartCoroutine(BallSpawnRoutine());

        PlayEnvironmentAudio();

        StartCoroutine(TimerRoutine());
    }

    private void PlayEnvironmentAudio()
    {
        if (environmentAudioSource == null) return;

        environmentAudioSource.loop = loopEnvironmentAudio;

        if (!environmentAudioSource.isPlaying)
        {
            environmentAudioSource.Play();
        }
    }

    private IEnumerator TimerRoutine()
    {
        while (timeRemaining > 0f && gameActive)
        {
            timeRemaining -= Time.deltaTime;
            if (timeRemaining < 0f) timeRemaining = 0f;

            UpdateTimerText();
            yield return null;
        }

        if (gameActive)
        {
            EndGame();
        }
    }

    private void EndGame()
    {
        gameActive = false;

        foreach (var clown in clowns)
        {
            clown.StopAllCoroutines();
        }

        if (timerText != null) timerText.text = "Time's Up!";
        if (scoreText != null) scoreText.text = "Final Score: " + score;
    }

    /// <summary>
    /// Spawns one ball every ballSpawnInterval seconds, cycling through the
    /// spawn points in order (1, 2, 3, 4, 5, 1, 2, ...) for as long as the
    /// round is active.
    /// </summary>
    private IEnumerator BallSpawnRoutine()
    {
        int pointIndex = 0;

        while (gameActive)
        {
            if (ballSpawnPoints.Count > 0 && ballPrefab != null)
            {
                Transform point = ballSpawnPoints[pointIndex];

                // Only spawn if nothing's already sitting there - avoids
                // spawning inside an existing ball and stacking them
                if (!IsPointOccupied(point))
                {
                    Instantiate(ballPrefab, point.position, point.rotation);
                }

                pointIndex = (pointIndex + 1) % ballSpawnPoints.Count;
            }

            yield return new WaitForSeconds(ballSpawnInterval);
        }
    }

    /// <summary>
    /// Checks whether a ball is already sitting at (or very near) this spawn
    /// point, so we don't spawn a new one on top of it.
    /// </summary>
    private bool IsPointOccupied(Transform point)
    {
        Collider[] nearby = Physics.OverlapSphere(point.position, spawnCheckRadius);

        foreach (var col in nearby)
        {
            if (col.GetComponentInParent<ClownBall>() != null)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Called by ClownTarget whenever it gets knocked down or stands back up.
    /// This is where the "all down -> everyone stands up again" rule lives.
    /// </summary>
    public void RegisterClownStateChange()
    {
        if (!gameActive) return;

        bool anyStanding = false;
        foreach (var clown in clowns)
        {
            if (clown.CurrentState == ClownTarget.State.Standing)
            {
                anyStanding = true;
                break;
            }
        }

        if (!anyStanding)
        {
            StartCoroutine(RespawnAllAfterDelay(0.5f));
        }
    }

    private IEnumerator RespawnAllAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        if (!gameActive) yield break;

        foreach (var clown in clowns)
        {
            clown.StopAllCoroutines();
            clown.ForceStandUp();
        }
    }

    public void AddScore(int amount)
    {
        if (!gameActive) return;

        score += amount;
        UpdateScoreText();
    }

    private void UpdateScoreText()
    {
        if (scoreText != null) scoreText.text = "Score: " + score;
    }

    private void UpdateTimerText()
    {
        if (timerText != null) timerText.text = "Time: " + Mathf.CeilToInt(timeRemaining);
    }

    public bool IsGameActive => gameActive;
    public float TimeRemaining => timeRemaining;
    public int Score => score;
}