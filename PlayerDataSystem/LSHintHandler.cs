using System;
using System.Collections.Generic;
using System.Linq;
using Exiled.API.Features;
using MEC;
using PlayerRoles;

namespace YuRiLS.PlayerDataSystem
{
    public class LSHintHandler
    {
        private static LSHintHandler _instance;
        public static LSHintHandler Instance => _instance ??= new LSHintHandler();

        private Dictionary<string, CoroutineHandle> _hintCoroutines = new Dictionary<string, CoroutineHandle>();

        private LSHintHandler() { }

        // 统一的hint显示函数
        public void ShowHint(
            Player player,
            string hintText,
            float duration = 5f,
            string hintId = "temp_hint",
            int yCoordinate = 900,
            int fontSize = 25,
            HintServiceMeow.Core.Enum.HintAlignment alignment = HintServiceMeow.Core.Enum.HintAlignment.Center)
        {
            if (player == null || !player.IsConnected) return;

            try
            {
                var display = HintServiceMeow.Core.Utilities.PlayerDisplay.Get(player);
                if (display == null) return;

                // 移除旧的相同ID的提示
                display.RemoveHint(hintId);

                var hint = new HintServiceMeow.Core.Models.Hints.Hint
                {
                    Text = hintText,
                    FontSize = fontSize,
                    Alignment = alignment,
                    YCoordinate = yCoordinate,
                    Id = hintId
                };

                // 添加提示
                display.AddHint(hint);

                // 如果duration大于0，设置自动移除
                if (duration > 0)
                {
                    Timing.CallDelayed(duration, () =>
                    {
                        try
                        {
                            var currentDisplay = HintServiceMeow.Core.Utilities.PlayerDisplay.Get(player);
                            if (currentDisplay != null && player.IsConnected)
                            {
                                currentDisplay.RemoveHint(hintId);
                            }
                        }
                        catch (Exception ex)
                        {
                            Log.Error($"自动移除提示时出错: {ex.Message}");
                        }
                    });
                }
            }
            catch (Exception ex)
            {
                Log.Error($"显示提示时出错: {ex.Message}");
            }
        }

        // 新方法：显示不自动隐藏的hint（用于常驻提示）
        public void ShowPersistentHint(
            Player player,
            string hintText,
            string hintId = "persistent_hint",
            int yCoordinate = 1050,
            int fontSize = 20,
            HintServiceMeow.Core.Enum.HintAlignment alignment = HintServiceMeow.Core.Enum.HintAlignment.Center)
        {
            if (player == null || !player.IsConnected) return;

            try
            {
                var display = HintServiceMeow.Core.Utilities.PlayerDisplay.Get(player);
                if (display == null) return;

                // 移除旧的相同ID的提示
                display.RemoveHint(hintId);

                var hint = new HintServiceMeow.Core.Models.Hints.Hint
                {
                    Text = hintText,
                    FontSize = fontSize,
                    Alignment = alignment,
                    YCoordinate = yCoordinate,
                    Id = hintId
                };

                // 添加提示（不设置自动移除）
                display.AddHint(hint);
            }
            catch (Exception ex)
            {
                Log.Error($"显示常驻提示时出错: {ex.Message}");
            }
        }

        // 更新常驻提示（直接更新文本，不重新创建）
        public void UpdatePersistentHintText(Player player, string hintText)
        {
            if (player == null || !player.IsConnected) return;

            try
            {
                var display = HintServiceMeow.Core.Utilities.PlayerDisplay.Get(player);
                if (display == null) return;

                // 获取现有的hint并更新文本
                var hint = display.GetHint("player_data_display");
                if (hint != null)
                {
                    hint.Text = hintText;
                }
                else
                {
                    // 如果不存在，则创建新的
                    ShowPersistentHint(player, hintText, "player_data_display", 1050, 20);
                }
            }
            catch (Exception ex)
            {
                Log.Error($"更新常驻提示文本时出错: {ex.Message}");
            }
        }

        // 简化版临时提示函数（保持与之前兼容）
        public void ShowTemporaryHint(Player player, string hintText, float duration, string hintId, int yCoordinate, HintServiceMeow.Core.Enum.HintAlignment hintAlignment)
        {
            ShowHint(player, hintText, duration, hintId, yCoordinate, 25, hintAlignment);
        }

        // 新增方法：显示MVP奖励提示
        public void ShowMVPRewardHint(Player player, int experienceReward = 10, int kills = 0, int damage = 0)
        {
            if (player == null || !player.IsConnected) return;

            string hintText = $"<color=#FFD700><size=25>恭喜获得本局MVP！</size></color>\n" +
                             $"<color=#00FF00>+{experienceReward}经验</color> | 击杀: {kills} | 伤害: {damage}";

            ShowTemporaryHint(player, hintText, 8f, "mvp_reward_hint", 850, HintServiceMeow.Core.Enum.HintAlignment.Center);
        }

        // 启动常驻提示显示（每秒更新一次）
        public void StartHintDisplay(Player player)
        {
            if (player == null) return;

            // 停止现有的协程
            if (_hintCoroutines.TryGetValue(player.UserId, out var existingCoroutine))
            {
                if (existingCoroutine.IsRunning)
                    Timing.KillCoroutines(existingCoroutine);
            }

            // 启动新的提示协程（立即显示一次，然后每秒更新）
            var coroutine = Timing.RunCoroutine(HintDisplayCoroutine(player));
            _hintCoroutines[player.UserId] = coroutine;
        }

        public void StopHintDisplay(string userId)
        {
            if (_hintCoroutines.TryGetValue(userId, out var coroutine))
            {
                if (coroutine.IsRunning)
                    Timing.KillCoroutines(coroutine);
                _hintCoroutines.Remove(userId);
            }
        }

        // 每秒更新一次的协程
        private IEnumerator<float> HintDisplayCoroutine(Player player)
        {
            // 创建常驻提示（不自动隐藏）
            UpdateHintForPlayer(player);

            // 每秒更新一次（1秒）
            while (player.IsConnected)
            {
                yield return Timing.WaitForSeconds(1f);
                UpdateHintForPlayer(player);
            }

            // 玩家断开连接，停止协程
            StopHintDisplay(player.UserId);
        }

        public void UpdateHintForPlayer(Player player)
        {
            if (player == null || !player.IsConnected) return;

            try
            {
                var data = PlayerDataManager.Instance.GetPlayerData(player.UserId);
                if (data == null) return;

                // 构建提示文本
                string hintText = CreateHintText(player, data);

                // 直接更新常驻提示的文本（不重新创建hint）
                UpdatePersistentHintText(player, hintText);

                if (Plugin.Instance.Config.Debug && DateTime.Now.Second % 30 == 0) // 每30秒记录一次，避免日志过多
                {
                    Log.Debug($"更新玩家 {player.Nickname} 的提示: {hintText}");
                }
            }
            catch (Exception ex)
            {
                Log.Error($"更新玩家提示时出错: {ex.Message}");
            }
        }

        private string CreateHintText(Player player, PlayerData data)
        {
            string roleName = GetRoleName(player.Role);

            // 计算当前等级的经验进度
            // 等级计算公式：Level = 1 + (int)(Experience / 100)
            // 所以当前等级的基础经验 = (Level - 1) * 100
            long currentLevelBaseExp = (data.Level - 1) * 100;
            long currentLevelExp = data.Experience - currentLevelBaseExp;

            // 确保当前等级经验在0-100之间
            currentLevelExp = Math.Max(0, Math.Min(100, currentLevelExp));

            return $"<b><size=20>" +
                   $"<color=#57ff81>欢迎：{player.Nickname}</color> " +
                   $"<color=#ffffff>|</color> " +
                   $"<color=#57ffcf>当前角色：{roleName}</color> " +
                   $"<color=#ffffff>|</color> " +
                   $"<color=#57eeff>剩余迷途：{data.CurrencyA}</color> " +
                   $"<color=#ffffff>|</color> " +
                   $"<color=#57b3ff>剩余迷星：{data.CurrencyB}</color>" +
                   $"</size></b>\n" +
                   $"<color=#00FFFF>当前等级：{data.Level} ({currentLevelExp}/100)</color>";
        }

        private string GetRoleName(RoleTypeId role)
        {
            return role switch
            {
                RoleTypeId.ClassD => "D级人员",
                RoleTypeId.Scientist => "科学家",
                RoleTypeId.FacilityGuard => "安保人员",
                RoleTypeId.NtfCaptain => "九尾狐指挥官",
                RoleTypeId.NtfSergeant => "九尾狐中士",
                RoleTypeId.NtfPrivate => "九尾狐列兵",
                RoleTypeId.NtfSpecialist => "九尾狐收容专家",
                RoleTypeId.ChaosConscript => "混沌征召兵",
                RoleTypeId.ChaosRifleman => "混沌步枪兵",
                RoleTypeId.ChaosMarauder => "混沌掠夺者",
                RoleTypeId.ChaosRepressor => "混沌镇压者",
                RoleTypeId.Scp049 => "SCP-049",
                RoleTypeId.Scp0492 => "SCP-049-2",
                RoleTypeId.Scp079 => "SCP-079",
                RoleTypeId.Scp096 => "SCP-096",
                RoleTypeId.Scp106 => "SCP-106",
                RoleTypeId.Scp173 => "SCP-173",
                RoleTypeId.Scp939 => "SCP-939",
                RoleTypeId.Tutorial => "教程角色",
                _ => role.ToString()
            };
        }

        // 玩家离开时调用
        public void OnPlayerLeft(string userId)
        {
            // 停止提示协程
            StopHintDisplay(userId);

            // 移除屏幕上的提示
            var player = Player.Get(userId);
            if (player != null)
            {
                var display = HintServiceMeow.Core.Utilities.PlayerDisplay.Get(player);
                if (display != null)
                {
                    display.RemoveHint("player_data_display");
                }
            }
        }

        public void Cleanup()
        {
            // 停止所有提示协程
            foreach (var coroutine in _hintCoroutines.Values)
            {
                if (coroutine.IsRunning)
                    Timing.KillCoroutines(coroutine);
            }

            _hintCoroutines.Clear();
        }
    }
}