using CommandSystem;
using Exiled.API.Features;
using Exiled.Permissions.Extensions;
using NorthwoodLib;
using System;
using System.Linq;
using YuRiLS;
using YuRiLS.PlayerDataSystem;

namespace YuRiLS.Commands
{
    [CommandHandler(typeof(RemoteAdminCommandHandler))]
    public class LSPlayerDataCommand : ICommand
    {
        public string Command { get; } = "ls";
        public string[] Aliases { get; } = new[] { "yurils" };
        public string Description { get; } = "管理玩家数据系统（等级、经验、货币等）";

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            // 权限检查 - 使用新的权限节点
            if (!sender.CheckPermission("ls.playerdata"))
            {
                response = "权限不足，需要 ls.playerdata 权限";
                return false;
            }

            if (arguments.Count < 1)
            {
                response = GetUsageText();
                return false;
            }

            string commandType = arguments.At(0).ToUpper();

            // 显示帮助信息
            if (commandType == "HELP" || commandType == "?")
            {
                response = GetUsageText();
                return true;
            }

            try
            {
                PlayerDataManager dataManager = PlayerDataManager.Instance;
                LSHintHandler hintHandler = LSHintHandler.Instance;

                switch (commandType)
                {
                    case "查看":
                    case "VIEW":
                        if (arguments.Count < 2)
                        {
                            response = "使用方法: ls 查看 <玩家ID/昵称>";
                            return false;
                        }
                        return HandleViewPlayerData(arguments.At(1), out response);

                    case "给予":
                    case "GIVE":
                        if (arguments.Count < 4)
                        {
                            response = "使用方法: ls 给予 <玩家ID/昵称> <经验|迷途|迷星> <数量>";
                            return false;
                        }
                        return HandleGiveResource(arguments.At(1), arguments.At(2), arguments.At(3), out response);

                    case "设置":
                    case "SET":
                        if (arguments.Count < 4)
                        {
                            response = "使用方法: ls 设置 <玩家ID/昵称> <等级|经验|迷途|迷星> <值>";
                            return false;
                        }
                        return HandleSetData(arguments.At(1), arguments.At(2), arguments.At(3), out response);

                    case "重置":
                    case "RESET":
                        if (arguments.Count < 2)
                        {
                            response = "使用方法: ls 重置 <玩家ID/昵称>";
                            return false;
                        }
                        return HandleResetData(arguments.At(1), out response);

                    case "保存":
                    case "SAVE":
                        dataManager.SaveData();
                        response = "玩家数据已保存";
                        return true;

                    case "统计":
                    case "STATS":
                        return HandleDataStats(out response);

                    case "更新提示":
                    case "UPDATEHINT":
                        if (arguments.Count < 2)
                        {
                            response = "使用方法: ls 更新提示 <玩家ID/昵称>";
                            return false;
                        }
                        return HandleForceUpdateHint(arguments.At(1), out response);

                    case "重新加载":
                    case "RELOAD":
                        dataManager.LoadData();
                        response = "玩家数据已重新加载";
                        return true;

                    case "备份":
                    case "BACKUP":
                        return HandleDataBackup(out response);

                    case "修复":
                    case "FIX":
                        return HandleDataFix(out response);

                    default:
                        response = GetUsageText();
                        return false;
                }
            }
            catch (Exception ex)
            {
                response = $"执行命令时出错: {ex.Message}";
                Log.Error($"LS命令执行错误: {ex}");
                return false;
            }
        }

        private bool HandleViewPlayerData(string playerIdentifier, out string response)
        {
            var player = GetPlayerByIdentifier(playerIdentifier);
            if (player == null)
            {
                response = "找不到指定的玩家！";
                return false;
            }

            var data = PlayerDataManager.Instance.GetPlayerData(player.UserId);
            if (data == null)
            {
                response = "该玩家没有数据！";
                return false;
            }

            response = $"📊 {player.Nickname} 的玩家数据:\n" +
                      $"════════════════════════════════\n" +
                      $"  🆔 SteamID: {data.SteamId}\n" +
                      $"  ⭐ 等级: {data.Level} (经验: {data.Experience})\n" +
                      $"  💰 迷途: {data.CurrencyA}, 迷星: {data.CurrencyB}\n" +
                      $"  📅 首次加入: {data.FirstJoinDate}\n" +
                      $"  🕒 最后在线: {data.LastSeenDate}\n" +
                      $"  ⏱️ 总游戏时间: {data.TotalPlayTime} 分钟\n" +
                      $"════════════════════════════════\n" +
                      $"📈 数据统计:\n" +
                      $"  🎯 总击杀: {data.Stats.TotalKills}\n" +
                      $"  💀 总死亡: {data.Stats.TotalDeaths}\n" +
                      $"  ⚡ 总伤害: {data.Stats.TotalDamage}\n" +
                      $"  🏆 MVP次数: {data.Stats.MvpCount}\n" +
                      $"  🔄 游戏回合: {data.Stats.RoundsPlayed}\n" +
                      $"  👾 SCP击杀: {data.Stats.ScpKills}\n" +
                      $"  👤 人类击杀: {data.Stats.HumanKills}\n" +
                      $"  🏃 逃脱次数: {data.Stats.Escapes}";
            return true;
        }

        private bool HandleGiveResource(string playerIdentifier, string resourceType, string amountStr, out string response)
        {
            var player = GetPlayerByIdentifier(playerIdentifier);
            if (player == null)
            {
                response = "找不到指定的玩家！";
                return false;
            }

            if (!int.TryParse(amountStr, out int amount))
            {
                response = "数量必须是数字！";
                return false;
            }

            switch (resourceType.ToLower())
            {
                case "经验":
                case "exp":
                case "experience":
                    PlayerDataManager.Instance.AddExperience(player.UserId, amount);
                    response = $"✅ 已给予 {player.Nickname} {amount} 经验";
                    break;

                case "迷途":
                case "currencya":
                case "a":
                    PlayerDataManager.Instance.AddCurrencyA(player.UserId, amount);
                    response = $"✅ 已给予 {player.Nickname} {amount} 迷途";
                    break;

                case "迷星":
                case "currencyb":
                case "b":
                    PlayerDataManager.Instance.AddCurrencyB(player.UserId, amount);
                    response = $"✅ 已给予 {player.Nickname} {amount} 迷星";
                    break;

                default:
                    response = "❌ 未知的资源类型！可用的有: 经验(exp), 迷途(a), 迷星(b)";
                    return false;
            }

            // 更新玩家提示
            LSHintHandler.Instance.UpdateHintForPlayer(player);
            return true;
        }

        private bool HandleSetData(string playerIdentifier, string dataType, string valueStr, out string response)
        {
            var player = GetPlayerByIdentifier(playerIdentifier);
            if (player == null)
            {
                response = "找不到指定的玩家！";
                return false;
            }

            if (!int.TryParse(valueStr, out int value))
            {
                response = "值必须是数字！";
                return false;
            }

            switch (dataType.ToLower())
            {
                case "等级":
                case "level":
                    PlayerDataManager.Instance.UpdatePlayerData(player.UserId, d =>
                    {
                        d.Experience = (value - 1) * 100;
                        d.CalculateLevel();
                    });
                    response = $"✅ 已将 {player.Nickname} 的等级设置为 {value}";
                    break;

                case "经验":
                case "exp":
                case "experience":
                    PlayerDataManager.Instance.UpdatePlayerData(player.UserId, d =>
                    {
                        d.Experience = value;
                        d.CalculateLevel();
                    });
                    response = $"✅ 已将 {player.Nickname} 的经验设置为 {value}";
                    break;

                case "迷途":
                case "currencya":
                case "a":
                    PlayerDataManager.Instance.UpdatePlayerData(player.UserId, d => d.CurrencyA = value);
                    response = $"✅ 已将 {player.Nickname} 的迷途设置为 {value}";
                    break;

                case "迷星":
                case "currencyb":
                case "b":
                    PlayerDataManager.Instance.UpdatePlayerData(player.UserId, d => d.CurrencyB = value);
                    response = $"✅ 已将 {player.Nickname} 的迷星设置为 {value}";
                    break;

                default:
                    response = "❌ 未知的数据类型！可用的有: 等级(level), 经验(exp), 迷途(a), 迷星(b)";
                    return false;
            }

            // 更新玩家提示
            LSHintHandler.Instance.UpdateHintForPlayer(player);
            return true;
        }

        private bool HandleResetData(string playerIdentifier, out string response)
        {
            var player = GetPlayerByIdentifier(playerIdentifier);
            if (player == null)
            {
                response = "找不到指定的玩家！";
                return false;
            }

            PlayerDataManager.Instance.UpdatePlayerData(player.UserId, d =>
            {
                d.Experience = 0;
                d.CurrencyA = 0;
                d.CurrencyB = 0;
                d.CalculateLevel();
                d.Stats = new PlayerStats();
            });

            response = $"✅ 已重置 {player.Nickname} 的数据";

            // 更新玩家提示
            LSHintHandler.Instance.UpdateHintForPlayer(player);
            return true;
        }

        private bool HandleDataStats(out string response)
        {
            var allData = PlayerDataManager.Instance.GetAllPlayerData();
            if (allData.Count == 0)
            {
                response = "📊 暂无玩家数据";
                return true;
            }

            int maxLevel = allData.Max(d => d.Level);
            var topPlayers = allData
                .OrderByDescending(d => d.Level)
                .ThenByDescending(d => d.Experience)
                .Take(5)
                .ToList();

            response = $"📊 玩家数据系统统计:\n" +
                      $"════════════════════════════════\n" +
                      $"👥 总玩家数: {allData.Count}\n" +
                      $"⭐ 最高等级: {maxLevel}\n" +
                      $"📊 平均等级: {allData.Average(d => d.Level):F1}\n" +
                      $"💎 总经验值: {allData.Sum(d => d.Experience)}\n" +
                      $"💰 总迷途: {allData.Sum(d => d.CurrencyA)}\n" +
                      $"✨ 总迷星: {allData.Sum(d => d.CurrencyB)}\n" +
                      $"⏱️ 总游戏时间: {allData.Sum(d => d.TotalPlayTime)} 分钟\n" +
                      $"🎯 总击杀: {allData.Sum(d => d.Stats.TotalKills)}\n" +
                      $"🏆 总MVP次数: {allData.Sum(d => d.Stats.MvpCount)}\n" +
                      $"════════════════════════════════\n" +
                      $"🏆 排行榜 (前5名):\n";

            for (int i = 0; i < topPlayers.Count; i++)
            {
                var player = topPlayers[i];
                response += $"  {i + 1}. {player.Nickname} - 等级: {player.Level} (经验: {player.Experience})\n";
            }

            return true;
        }

        private bool HandleForceUpdateHint(string playerIdentifier, out string response)
        {
            var player = GetPlayerByIdentifier(playerIdentifier);
            if (player == null)
            {
                response = "找不到指定的玩家！";
                return false;
            }

            LSHintHandler.Instance.UpdateHintForPlayer(player);
            response = $"✅ 已更新 {player.Nickname} 的提示显示";
            return true;
        }

        private bool HandleDataBackup(out string response)
        {
            try
            {
                string backupFile = Plugin.Instance.Config.PlayerDataFilePath + ".backup." + DateTime.Now.ToString("yyyyMMdd_HHmmss");
                System.IO.File.Copy(Plugin.Instance.Config.PlayerDataFilePath, backupFile);
                response = $"✅ 数据备份成功: {backupFile}";
                return true;
            }
            catch (Exception ex)
            {
                response = $"❌ 数据备份失败: {ex.Message}";
                return false;
            }
        }

        private bool HandleDataFix(out string response)
        {
            try
            {
                PlayerDataManager.Instance.LoadData();
                PlayerDataManager.Instance.SaveData();
                response = "✅ 数据修复完成";
                return true;
            }
            catch (Exception ex)
            {
                response = $"❌ 数据修复失败: {ex.Message}";
                return false;
            }
        }

        private Player GetPlayerByIdentifier(string identifier)
        {
            // 尝试通过ID查找
            if (int.TryParse(identifier, out int playerId))
            {
                return Player.Get(playerId);
            }

            // 尝试通过昵称查找
            var players = Player.List.Where(p =>
                p.Nickname.Equals(identifier, StringComparison.OrdinalIgnoreCase) ||
                p.Nickname.Contains(identifier, StringComparison.OrdinalIgnoreCase) ||
                p.UserId.Contains(identifier)).ToList();

            if (players.Count == 1) return players[0];
            if (players.Count > 1) return null; // 多个匹配，让用户指定ID

            // 尝试直接通过UserID查找
            return Player.Get(identifier);
        }

        private string GetUsageText()
        {
            return @"🏆 聿日箋秋 LS 玩家数据管理系统

使用方法: ls <子命令> [参数]

📋 子命令列表:

📊 数据查看:
  ls 查看 <玩家ID/昵称>          - 查看玩家详细数据
  ls 统计                          - 查看系统统计数据

🎁 资源管理:
  ls 给予 <玩家ID/昵称> <类型> <数量>
    - 类型: 经验(exp), 迷途(a), 迷星(b)
  ls 设置 <玩家ID/昵称> <类型> <值>
    - 类型: 等级(level), 经验(exp), 迷途(a), 迷星(b)

🛠️ 系统管理:
  ls 重置 <玩家ID/昵称>          - 重置玩家数据
  ls 保存                          - 手动保存数据
  ls 重新加载                      - 重新加载数据文件
  ls 备份                          - 创建数据备份
  ls 修复                          - 修复数据文件

🎮 界面管理:
  ls 更新提示 <玩家ID/昵称>      - 强制更新玩家提示

📖 示例:
  ls 查看 1
  ls 给予 1 经验 100
  ls 给予 1 a 50 (给予50迷途)
  ls 给予 1 b 20 (给予20迷星)
  ls 设置 1 level 10
  ls 统计

🔐 权限要求: ls.playerdata";
        }
    }
}