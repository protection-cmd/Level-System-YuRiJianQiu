using Exiled.API.Features;
using Exiled.Events.EventArgs.Player;
using Exiled.Events.EventArgs.Server;
using MEC;
using System;

namespace YuRiLS.PlayerDataSystem
{
    public class PlayerDataEventHandler
    {
        private readonly LSHintHandler _hintHandler;
        private readonly MVPRecordProcessor _mvpProcessor;

        public PlayerDataEventHandler()
        {
            _hintHandler = LSHintHandler.Instance;
            _mvpProcessor = MVPRecordProcessor.Instance;
        }

        public void OnVerified(VerifiedEventArgs ev)
        {
            try
            {
                if (ev.Player == null) return;

                // 初始化数据系统
                if (!PlayerDataManager.Instance.IsInitialized)
                {
                    PlayerDataManager.Instance.Initialize();
                }

                // 获取或创建玩家数据
                var playerData = PlayerDataManager.Instance.GetOrCreatePlayerData(
                    ev.Player.UserId,
                    ExtractSteamId(ev.Player.UserId),
                    ev.Player.Nickname
                );

                if (playerData != null)
                {
                    // 显示欢迎提示
                    _hintHandler.ShowTemporaryHint(
                        ev.Player,
                        $"<color=#57ff81><size=30>欢迎回来，{ev.Player.Nickname}！</size></color>\n<color=#00FFFF>当前等级：{playerData.Level}</color>",
                        5f,
                        "welcome_hint",
                        900,HintServiceMeow.Core.Enum.HintAlignment.Center
                    );

                    // 延迟0.5秒后启动每秒更新提示显示
                    Timing.CallDelayed(0.5f, () => _hintHandler.StartHintDisplay(ev.Player));

                    Log.Debug($"玩家数据已加载: {ev.Player.Nickname}, 等级: {playerData.Level}");
                }
            }
            catch (Exception ex)
            {
                Log.Error($"处理玩家验证事件时出错: {ex.Message}");
            }
        }

        public void OnLeft(LeftEventArgs ev)
        {
            try
            {
                if (ev.Player == null) return;

                // 通知数据管理器玩家离开
                PlayerDataManager.Instance.OnPlayerLeft(ev.Player.UserId);

                // 通知hint处理器玩家离开
                _hintHandler.OnPlayerLeft(ev.Player.UserId);

                Log.Debug($"玩家离开: {ev.Player.Nickname}");
            }
            catch (Exception ex)
            {
                Log.Error($"处理玩家离开事件时出错: {ex.Message}");
            }
        }

        public void OnRoundEnded(RoundEndedEventArgs ev)
        {
            try
            {
                // 先调用数据管理器的回合结束逻辑（增加回合数）
                PlayerDataManager.Instance.OnRoundEnded();

                // 延迟0.5秒后处理MVP记录（给LS插件时间读取MVP文件）
                Timing.CallDelayed(0.5f, () => _mvpProcessor.ProcessMVPRecord());

                Log.Debug("回合结束，MVP记录处理已安排");
            }
            catch (Exception ex)
            {
                Log.Error($"回合结束时处理MVP记录出错: {ex.Message}");
            }
        }

        private string ExtractSteamId(string userId)
        {
            if (string.IsNullOrEmpty(userId))
                return null;

            int atIndex = userId.IndexOf('@');
            if (atIndex > 0)
                return userId.Substring(0, atIndex);

            return userId;
        }

        public void RegisterEvents()
        {
            Exiled.Events.Handlers.Player.Verified += OnVerified;
            Exiled.Events.Handlers.Player.Left += OnLeft;
            Exiled.Events.Handlers.Server.RoundEnded += OnRoundEnded;
        }

        public void UnregisterEvents()
        {
            Exiled.Events.Handlers.Player.Verified -= OnVerified;
            Exiled.Events.Handlers.Player.Left -= OnLeft;
            Exiled.Events.Handlers.Server.RoundEnded -= OnRoundEnded;
        }
    }
}