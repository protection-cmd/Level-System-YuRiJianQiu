using Exiled.API.Features;
using MEC;
using System;
using System.Collections.Generic;
using System.IO;
using YuRiLS.PlayerDataSystem;

namespace YuRiLS
{
    public class Plugin : Plugin<Config>
    {
        public const string Package = "YuRiJianQiu-LS";
        public override string Name => "YuRiLS Level System";
        public override string Author => "聿日箋秋-Protection";
        public override Version Version => new Version(1, 1, 0);
        public override Version RequiredExiledVersion => new Version(9, 10, 2);

        public static Plugin Instance;

        // 事件处理器
        private PlayerDataEventHandler playerDataEventHandler;

        // 保存协程句柄
        private CoroutineHandle _autoSaveCoroutine;

        [Obsolete]
        public override void OnEnabled()
        {
            Instance = this;

            // 确保配置目录存在
            EnsureConfigDirectoryExists();

            Log.Info("=========================================");
            Log.Info("     聿日箋秋 LS 等级系统启动中...");
            Log.Info("=========================================");

            try
            {
                // 初始化玩家数据管理器
                PlayerDataManager.Instance.Initialize();
                Log.Info("玩家数据管理器初始化完成");

                // 初始化事件处理器
                playerDataEventHandler = new PlayerDataEventHandler();
                playerDataEventHandler.RegisterEvents();
                Log.Info("事件处理器初始化完成");

                // 启动自动保存协程
                if (Config.AutoSavePlayerData)
                {
                    _autoSaveCoroutine = Timing.RunCoroutine(AutoSaveCoroutine());
                    Log.Info($"自动保存已启用，间隔: {Config.AutoSaveInterval}分钟");
                }

                // 检查MVP记录文件目录是否存在
                string mvpRecordDir = Path.GetDirectoryName(Config.MVPRecordFilePath);
                if (!Directory.Exists(mvpRecordDir))
                {
                    Log.Warn($"MVP记录目录不存在: {mvpRecordDir}");
                    Log.Warn("可能5K插件未运行或配置路径不正确");
                }
                else
                {
                    Log.Info($"MVP记录文件路径: {Config.MVPRecordFilePath}");
                }

                // 输出配置信息
                Log.Info($"玩家数据文件路径: {Config.PlayerDataFilePath}");
                Log.Info($"MVP奖励经验: {Config.MVPRewardExperience}");
                Log.Info($"每分钟经验: {Config.ExperiencePerMinute}");
                Log.Info($"每回合经验: {Config.ExperiencePerRound}");

                Log.Info("=========================================");
                Log.Info("     聿日箋秋 LS 等级系统启动完成!");
                Log.Info("=========================================");

                base.OnEnabled();
            }
            catch (Exception ex)
            {
                Log.Error($"插件启动失败: {ex.Message}");
                Log.Debug($"详细错误: {ex}");
                throw;
            }
        }

        public override void OnDisabled()
        {
            try
            {
                Log.Info("=========================================");
                Log.Info("     聿日箋秋 LS 等级系统关闭中...");
                Log.Info("=========================================");

                // 停止自动保存协程
                if (_autoSaveCoroutine.IsRunning)
                {
                    Timing.KillCoroutines(_autoSaveCoroutine);
                    Log.Info("自动保存协程已停止");
                }

                // 注销事件处理器
                playerDataEventHandler?.UnregisterEvents();
                playerDataEventHandler = null;

                // 清理玩家数据管理器
                PlayerDataManager.Instance?.Cleanup();

                // 清理提示处理器
                LSHintHandler.Instance?.Cleanup();

                Log.Info("=========================================");
                Log.Info("     聿日箋秋 LS 等级系统已关闭!");
                Log.Info("=========================================");

                Instance = null;
                base.OnDisabled();
            }
            catch (Exception ex)
            {
                Log.Error($"插件关闭失败: {ex.Message}");
            }
        }

        [Obsolete]
        public override void OnReloaded()
        {
            Log.Info("=========================================");
            Log.Info("     聿日箋秋 LS 等级系统重载中...");
            Log.Info("=========================================");

            try
            {
                // 停止自动保存协程
                if (_autoSaveCoroutine.IsRunning)
                {
                    Timing.KillCoroutines(_autoSaveCoroutine);
                }

                // 注销事件处理器
                playerDataEventHandler?.UnregisterEvents();

                // 重新加载玩家数据
                PlayerDataManager.Instance?.LoadData();

                // 重新注册事件处理器
                playerDataEventHandler = new PlayerDataEventHandler();
                playerDataEventHandler.RegisterEvents();

                // 重新启动自动保存协程
                if (Config.AutoSavePlayerData)
                {
                    _autoSaveCoroutine = Timing.RunCoroutine(AutoSaveCoroutine());
                }

                // 输出新的配置信息
                Log.Info($"配置已重载");
                Log.Info($"MVP奖励经验: {Config.MVPRewardExperience}");
                Log.Info($"每分钟经验: {Config.ExperiencePerMinute}");
                Log.Info($"每回合经验: {Config.ExperiencePerRound}");

                Log.Info("=========================================");
                Log.Info("     聿日箋秋 LS 等级系统重载完成!");
                Log.Info("=========================================");

                base.OnReloaded();
            }
            catch (Exception ex)
            {
                Log.Error($"插件重载失败: {ex.Message}");
            }
        }

        // 自动保存协程
        private IEnumerator<float> AutoSaveCoroutine()
        {
            while (true)
            {
                yield return Timing.WaitForSeconds(Config.AutoSaveInterval * 60);

                try
                {
                    PlayerDataManager.Instance?.SaveData();

                    if (Config.Debug)
                    {
                        Log.Debug($"自动保存玩家数据完成");
                    }
                }
                catch (Exception ex)
                {
                    Log.Error($"自动保存时出错: {ex.Message}");
                }
            }
        }

        // 确保配置目录存在
        private void EnsureConfigDirectoryExists()
        {
            try
            {
                // 确保插件配置目录存在
                string pluginConfigDir = Path.Combine(Paths.Configs, "YuRiLS");
                if (!Directory.Exists(pluginConfigDir))
                {
                    Directory.CreateDirectory(pluginConfigDir);
                    Log.Info($"创建插件配置目录: {pluginConfigDir}");
                }

                // 确保玩家数据文件目录存在
                string playerDataDir = Path.GetDirectoryName(Config.PlayerDataFilePath);
                if (!Directory.Exists(playerDataDir))
                {
                    Directory.CreateDirectory(playerDataDir);
                    Log.Info($"创建玩家数据目录: {playerDataDir}");
                }
            }
            catch (Exception ex)
            {
                Log.Error($"创建配置目录时出错: {ex.Message}");
            }
        }

        // ============ 经验系统API方法 ============

        // 直接调用发放经验并显示提示
        public void AwardExperience(Player player, long experience, string reason = "")
        {
            try
            {
                if (player == null || !player.IsConnected) return;

                // 添加经验到数据管理器
                PlayerDataManager.Instance.AddExperience(player.UserId, experience);

                // 显示经验提示
                string hintText = $"<color=#00FF00>+{experience} 经验</color>";
                if (!string.IsNullOrEmpty(reason))
                {
                    hintText += $"<size=20><color=yellow>{reason}</color></size>";
                }

                // 调用LSHintHandler显示提示
                Timing.CallDelayed(0.1f, () =>
                {
                    LSHintHandler.Instance.ShowTemporaryHint(player, hintText, 15f, "exp_gain_hint", 950, HintServiceMeow.Core.Enum.HintAlignment.Right);
                });

                if (Config.Debug)
                {
                    Log.Debug($"发放经验: {player.Nickname} +{experience} 经验 ({reason})");
                }
            }
            catch (Exception ex)
            {
                Log.Error($"发放经验时出错: {ex.Message}");
            }
        }

        // 发放货币A（迷途）并显示提示
        public void AwardCurrencyA(Player player, int amount, string reason = "")
        {
            try
            {
                if (player == null || !player.IsConnected) return;

                PlayerDataManager.Instance.AddCurrencyA(player.UserId, amount);

                string hintText = $"<color=#FFA500>+{amount} 迷途</color>";
                if (!string.IsNullOrEmpty(reason))
                {
                    hintText += $"<size=20><color=yellow>{reason}</color></size>";
                }

                Timing.CallDelayed(0.1f, () =>
                {
                    LSHintHandler.Instance.ShowTemporaryHint(player, hintText, 15f, "currency_a_hint", 950, HintServiceMeow.Core.Enum.HintAlignment.Right);
                });

                if (Config.Debug)
                {
                    Log.Debug($"发放迷途: {player.Nickname} +{amount} 迷途 ({reason})");
                }
            }
            catch (Exception ex)
            {
                Log.Error($"发放迷途时出错: {ex.Message}");
            }
        }

        // 发放货币B（迷星）并显示提示
        public void AwardCurrencyB(Player player, int amount, string reason = "")
        {
            try
            {
                if (player == null || !player.IsConnected) return;

                PlayerDataManager.Instance.AddCurrencyB(player.UserId, amount);

                string hintText = $"<color=#00FFFF>+{amount} 迷星</color>";
                if (!string.IsNullOrEmpty(reason))
                {
                    hintText += $"<size=20><color=yellow>{reason}</color></size>";
                }

                Timing.CallDelayed(0.1f, () =>
                {
                    LSHintHandler.Instance.ShowTemporaryHint(player, hintText, 15f, "currency_b_hint", 950, HintServiceMeow.Core.Enum.HintAlignment.Right);
                });

                if (Config.Debug)
                {
                    Log.Debug($"发放迷星: {player.Nickname} +{amount} 迷星 ({reason})");
                }
            }
            catch (Exception ex)
            {
                Log.Error($"发放迷星时出错: {ex.Message}");
            }
        }

        // ============ 其他API方法 ============

        // API方法：获取玩家数据
        public PlayerData GetPlayerData(string userId)
        {
            try
            {
                return PlayerDataManager.Instance?.GetPlayerData(userId);
            }
            catch (Exception ex)
            {
                Log.Error($"获取玩家数据时出错: {ex.Message}");
                return null;
            }
        }

        // API方法：手动保存玩家数据
        public bool SavePlayerData()
        {
            try
            {
                PlayerDataManager.Instance?.SaveData();
                Log.Info("玩家数据已手动保存");
                return true;
            }
            catch (Exception ex)
            {
                Log.Error($"手动保存玩家数据时出错: {ex.Message}");
                return false;
            }
        }

        // API方法：手动加载玩家数据
        public bool LoadPlayerData()
        {
            try
            {
                PlayerDataManager.Instance?.LoadData();
                Log.Info("玩家数据已手动加载");
                return true;
            }
            catch (Exception ex)
            {
                Log.Error($"手动加载玩家数据时出错: {ex.Message}");
                return false;
            }
        }

        // API方法：强制处理MVP记录（用于测试）
        public bool ForceProcessMVPRecord()
        {
            try
            {
                MVPRecordProcessor.Instance?.ForceProcessMVPRecord();
                Log.Info("已强制处理MVP记录");
                return true;
            }
            catch (Exception ex)
            {
                Log.Error($"强制处理MVP记录时出错: {ex.Message}");
                return false;
            }
        }

        // API方法：获取所有玩家数据
        public List<PlayerData> GetAllPlayerData()
        {
            try
            {
                return PlayerDataManager.Instance?.GetAllPlayerData() ?? new List<PlayerData>();
            }
            catch (Exception ex)
            {
                Log.Error($"获取所有玩家数据时出错: {ex.Message}");
                return new List<PlayerData>();
            }
        }
    }
}