using Exiled.API.Features;
using LabApi.Features.Wrappers;
using MEC;
using System;
using System.IO;
using System.Text.Json;
using Utf8Json;
using JsonSerializer = System.Text.Json.JsonSerializer;
using Player = Exiled.API.Features.Player;

namespace YuRiLS.PlayerDataSystem
{
    public class MVPRecordProcessor
    {
        private static MVPRecordProcessor _instance;
        public static MVPRecordProcessor Instance => _instance ??= new MVPRecordProcessor();

        private string _mvpRecordFilePath;

        public class MVPRecordData
        {
            public string Steam64 { get; set; }
            public string PlayerName { get; set; }
            public string RoundId { get; set; }
            public DateTime Timestamp { get; set; }
            public int Score { get; set; }
            public int Kills { get; set; }
            public int Damage { get; set; }
        }

        private MVPRecordProcessor()
        {
            // 从LS配置获取MVP记录文件路径
            _mvpRecordFilePath = Plugin.Instance.Config.MVPRecordFilePath;

            Log.Info($"MVP记录文件路径: {_mvpRecordFilePath}");
        }

        // 处理MVP记录
        public void ProcessMVPRecord()
        {
            try
            {
                if (!File.Exists(_mvpRecordFilePath))
                {
                    Log.Debug("没有找到MVP记录文件");
                    return;
                }

                // 读取MVP记录
                string jsonContent = File.ReadAllText(_mvpRecordFilePath);

                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    ReadCommentHandling = JsonCommentHandling.Skip
                };

                var record = JsonSerializer.Deserialize<MVPRecordData>(jsonContent, options);

                if (record == null || string.IsNullOrEmpty(record.Steam64))
                {
                    Log.Error("MVP记录数据无效");
                    ClearRecordFile();
                    return;
                }

                Log.Info($"处理MVP记录: {record.PlayerName} ({record.Steam64}), 得分: {record.Score}");

                // 处理MVP奖励
                ProcessMVPReward(record);

                // 删除记录文件
                ClearRecordFile();
            }
            catch (Exception ex)
            {
                Log.Error($"处理MVP记录时出错: {ex.Message}");
            }
        }

        // 处理MVP奖励
        private void ProcessMVPReward(MVPRecordData record)
        {
            try
            {
                // 查找对应的玩家（可能已离线）
                string userId = $"{record.Steam64}@steam";

                // 更新玩家数据
                PlayerDataManager.Instance.UpdatePlayerData(userId, data =>
                {
                    // 增加MVP奖励经验值
                    data.Experience += Plugin.Instance.Config.MVPRewardExperience;

                    // 记录MVP次数
                    data.Stats.MvpCount++;

                    Log.Info($"为玩家 {record.PlayerName} 增加{Plugin.Instance.Config.MVPRewardExperience}点经验，MVP次数: {data.Stats.MvpCount}");

                    // 添加其他MVP奖励
                    data.CurrencyA += Plugin.Instance.Config.MVPRewardCurrencyA; // 迷途
                    data.CurrencyB += Plugin.Instance.Config.MVPRewardCurrencyB; // 迷星
                });

                // 如果玩家在线，显示MVP奖励提示
                var onlinePlayer = Player.Get(userId);
                if (onlinePlayer != null && onlinePlayer.IsConnected)
                {
                    ShowMVPRewardHint(onlinePlayer, record);
                }
            }
            catch (Exception ex)
            {
                Log.Error($"处理MVP奖励时出错: {ex.Message}");
            }
        }

        // 显示MVP奖励提示
        private void ShowMVPRewardHint(Player player, MVPRecordData record)
        {
            try
            {
                var hintHandler = LSHintHandler.Instance;
                if (hintHandler != null)
                {
                    hintHandler.ShowMVPRewardHint(
                        player,
                        Plugin.Instance.Config.MVPRewardExperience,
                        record.Kills,
                        record.Damage
                    );
                }
            }
            catch (Exception ex)
            {
                Log.Error($"显示MVP奖励提示时出错: {ex.Message}");
            }
        }

        // 清除记录文件
        private void ClearRecordFile()
        {
            try
            {
                if (File.Exists(_mvpRecordFilePath))
                {
                    File.Delete(_mvpRecordFilePath);
                    Log.Debug("MVP记录文件已删除");
                }
            }
            catch (Exception ex)
            {
                Log.Error($"删除MVP记录文件时出错: {ex.Message}");
            }
        }

        // 手动触发MVP记录处理（用于测试）
        public void ForceProcessMVPRecord()
        {
            ProcessMVPRecord();
        }

        // 检查是否有未处理的MVP记录
        public bool HasPendingMVPRecord()
        {
            return File.Exists(_mvpRecordFilePath);
        }
    }
}