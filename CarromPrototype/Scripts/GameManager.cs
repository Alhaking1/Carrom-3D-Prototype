using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("Game Settings")]
    public int whiteStonesCount = 9;
    public int blackStonesCount = 9;
    public bool isPlayerOneTurn = true; // True for White/Player 1, False for Black/Player 2

    public enum PowderLevel { None, Light, Full }

    [Header("Powder Settings")]
    public PowderLevel currentPowder = PowderLevel.Light;

    [Header("UI References")]
    public Text turnText;
    public Text whiteCountText;
    public Text blackCountText;
    public Text powderText;

    [Header("References")]
    public StrikerController strikerController;
    public PowderSystem powderSystem;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        UpdateUI();
        ApplyPowderSettings();
    }

    private void Update()
    {
        // Toggle powder level with 'P' key for testing
        if (Input.GetKeyDown(KeyCode.P))
        {
            CyclePowderLevel();
        }
    }

    public void CyclePowderLevel()
    {
        if (currentPowder == PowderLevel.None) currentPowder = PowderLevel.Light;
        else if (currentPowder == PowderLevel.Light) currentPowder = PowderLevel.Full;
        else currentPowder = PowderLevel.None;

        ApplyPowderSettings();
        UpdateUI();
    }

    private void ApplyPowderSettings()
    {
        if (powderSystem != null)
        {
            powderSystem.SetPowderLevel(currentPowder);
        }
    }

    public void StoneSunk(string stoneType)
    {
        if (stoneType == "White")
        {
            whiteStonesCount = Mathf.Max(0, whiteStonesCount - 1);
        }
        else if (stoneType == "Black")
        {
            blackStonesCount = Mathf.Max(0, blackStonesCount - 1);
        }
        else if (stoneType == "Queen")
        {
            Debug.Log("Queen sunk! Needs cover.");
        }

        UpdateUI();
        CheckWinCondition();
    }

    public void SwitchTurn()
    {
        isPlayerOneTurn = !isPlayerOneTurn;
        UpdateUI();
        if (strikerController != null)
        {
            strikerController.ResetStriker();
        }
    }

    private void UpdateUI()
    {
        if (turnText != null) turnText.text = "Turn: " + (isPlayerOneTurn ? "White (Player 1)" : "Black (Player 2)");
        if (whiteCountText != null) whiteCountText.text = "White Stones: " + whiteStonesCount;
        if (blackCountText != null) blackCountText.text = "Black Indices: " + blackStonesCount; // wait, let's keep blackStonesCount
        if (blackCountText != null) blackCountText.text = "Black Stones: " + blackCountText;
        if (powderText != null) powderText.text = "Powder: " + currentPowder.ToString();
    }

    private void CheckWinCondition()
    {
        if (whiteStonesCount == 0 && blackStonesCount == 0)
        {
            Debug.Log("Game Over! All stones cleared.");
            if (turnText != null) turnText.text = "Game Over!";
        }
    }
}
