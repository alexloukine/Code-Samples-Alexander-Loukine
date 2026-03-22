using System;
using System.Collections.Generic;
using NaughtyAttributes;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class EloManager : MonoBehaviour
{
    public static EloManager Instance;
    
    [BoxGroup("UI Elements")] public TextMeshProUGUI totalEloText;
    [BoxGroup("UI Elements")] public Slider rankProgressSlider;
    [BoxGroup("UI Elements")] public Image rankIcon;
    [BoxGroup("UI Elements")] public TextMeshProUGUI rankNameText;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        EloSaveManager.Instance.LoadEloFromServer();
    }
    

    public void UpdateUI(int _totalElo)
    {
        Rank playerRank = EloSaveManager.Instance.GetRankByElo(_totalElo);

        if (totalEloText != null)
        {
            totalEloText.text = $"Total Elo: {_totalElo}";
        }

        if (playerRank != null)
        {
            if (rankIcon != null)
            {
                rankIcon.sprite = playerRank.icon;
            }

            if (rankNameText != null)
            {
                rankNameText.text = playerRank.rankName;
            }

            if (rankProgressSlider != null)
            {
                int previousRankXp = GetPreviousRankXp(playerRank);
                int nextRankXp = previousRankXp + EloSaveManager.Instance.allRanks.ranks[EloSaveManager.Instance.GetRankIndexByElo(_totalElo) + 1].xpFromPreviousRank;

                rankProgressSlider.minValue = previousRankXp;
                rankProgressSlider.maxValue = nextRankXp;
                rankProgressSlider.value = _totalElo;
            }
        }
        else
        {
            Debug.LogWarning("Player does not have a rank.");
        }
    }

    private int GetPreviousRankXp(Rank rank)
    {
        int cumulativeXp = 0;

        foreach (Rank r in EloSaveManager.Instance.allRanks.ranks)
        {
            if (r == rank)
            {
                break;
            }

            cumulativeXp += r.xpFromPreviousRank;
        }

        return cumulativeXp;
    }

    #region Elo Code

    public static int CalculateEloToAdd(int _kills, int _deaths, bool _win)
    {
        int _winElo = _win ? 20 : -20;
        int _performanceElo = _kills - _deaths;

        return _winElo + _performanceElo;
    }
    
    public static int CalculateEloToAddAdvanced(int _kills, int _deaths, int _myTeamElo, int _enemyTeamElo, bool _win)
    {
        int _eloDifferenceBenifit = Mathf.RoundToInt((_enemyTeamElo - _myTeamElo) / 10f);
        _eloDifferenceBenifit = Mathf.Clamp(_eloDifferenceBenifit, -20, 20);

        int _winElo = _win ? 20 : -20;
        int _performanceElo = _kills - _deaths;

        return _winElo + _performanceElo + _eloDifferenceBenifit;
    }
    

    #endregion
}
