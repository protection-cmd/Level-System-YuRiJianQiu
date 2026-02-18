using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace YuRiLS.PlayerDataSystem
{
    public class PlayerData
    {
        [JsonPropertyName("steamId")]
        public string SteamId { get; set; }

        [JsonPropertyName("userId")]
        public string UserId { get; set; }

        [JsonPropertyName("nickname")]
        public string Nickname { get; set; }

        [JsonPropertyName("experience")]
        public long Experience { get; set; } = 0;

        [JsonPropertyName("level")]
        public int Level { get; set; } = 1;

        [JsonPropertyName("currencyA")]
        public int CurrencyA { get; set; } = 0; // 迷途

        [JsonPropertyName("currencyB")]
        public int CurrencyB { get; set; } = 0; // 迷星

        [JsonPropertyName("firstJoinDate")]
        public string FirstJoinDate { get; set; }

        [JsonPropertyName("lastSeenDate")]
        public string LastSeenDate { get; set; }

        [JsonPropertyName("totalPlayTime")]
        public int TotalPlayTime { get; set; } = 0; // 分钟

        [JsonPropertyName("achievements")]
        public List<string> Achievements { get; set; } = new List<string>();

        [JsonPropertyName("stats")]
        public PlayerStats Stats { get; set; } = new PlayerStats();

        // 计算等级（每100经验为一级）
        public void CalculateLevel()
        {
            if (Experience < 0) Experience = 0;
            Level = 1 + (int)(Experience / 100);
        }
    }

    public class PlayerStats
    {
        [JsonPropertyName("totalKills")]
        public int TotalKills { get; set; } = 0;

        [JsonPropertyName("totalDeaths")]
        public int TotalDeaths { get; set; } = 0;

        [JsonPropertyName("totalDamage")]
        public int TotalDamage { get; set; } = 0;

        [JsonPropertyName("roundsPlayed")]
        public int RoundsPlayed { get; set; } = 0;

        [JsonPropertyName("mvpCount")]
        public int MvpCount { get; set; } = 0;

        [JsonPropertyName("scpKills")]
        public int ScpKills { get; set; } = 0;

        [JsonPropertyName("humanKills")]
        public int HumanKills { get; set; } = 0;

        [JsonPropertyName("escapes")]
        public int Escapes { get; set; } = 0;
    }
}