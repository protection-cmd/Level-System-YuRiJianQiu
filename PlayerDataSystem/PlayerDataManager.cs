using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Exiled.API.Features;
using MEC;

namespace YuRiLS.PlayerDataSystem
{
    public class PlayerDataManager
    {
        private static PlayerDataManager _instance;
        public static PlayerDataManager Instance => _instance ??= new PlayerDataManager();

        private Dictionary<string, PlayerData> _playerData = new Dictionary<string, PlayerData>();
        private Dictionary<string, DateTime> _playerSessionStartTimes = new Dictionary<string, DateTime>();
        private CoroutineHandle _timeUpdateCoroutine;

        private string _dataFilePath;
        private bool _isInitialized = false;

        public bool IsInitialized => _isInitialized;

        public void Initialize()
        {
            if (_isInitialized) return;

            try
            {
                // 获取玩家数据文件路径
                _dataFilePath = Plugin.Instance.Config.PlayerDataFilePath;

                Log.Info($"玩家数据文件路径: {_dataFilePath}");

                // 确保目录存在
                string dataDir = Path.GetDirectoryName(_dataFilePath);
                if (!Directory.Exists(dataDir))
                {
                    Directory.CreateDirectory(dataDir);
                    Log.Debug($"创建数据目录: {dataDir}");
                }

                // 检查文件是否存在，如果不存在则创建空文件
                if (!File.Exists(_dataFilePath))
                {
                    // 创建空字典的JSON文件
                    var options = new JsonSerializerOptions
                    {
                        WriteIndented = true,
                        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                    };

                    string emptyJson = JsonSerializer.Serialize(new Dictionary<string, PlayerData>(), options);
                    File.WriteAllText(_dataFilePath, emptyJson);
                    Log.Info("创建空的玩家数据文件");
                }

                // 加载现有数据
                LoadData();

                // 启动时间更新协程（每分钟更新一次）
                _timeUpdateCoroutine = Timing.RunCoroutine(TimeUpdateCoroutine());

                _isInitialized = true;
                Log.Info("玩家数据系统初始化完成");
            }
            catch (Exception ex)
            {
                Log.Error($"初始化玩家数据系统时出错: {ex}");
            }
        }

        // 时间更新协程，每分钟更新一次在线玩家的游戏时间
        private IEnumerator<float> TimeUpdateCoroutine()
        {
            while (true)
            {
                yield return Timing.WaitForSeconds(60f); // 每分钟更新一次

                try
                {
                    UpdateAllOnlinePlayersTime();

                    // 每5分钟自动保存一次
                    if (DateTime.Now.Minute % 5 == 0) // 每分钟的第0秒检查
                    {
                        SaveData();
                        if (Plugin.Instance.Config.Debug)
                        {
                            Log.Debug("自动保存玩家数据");
                        }
                    }
                }
                catch (Exception ex)
                {
                    Log.Error($"时间更新协程出错: {ex.Message}");
                }
            }
        }

        // 更新所有在线玩家的游戏时间
        private void UpdateAllOnlinePlayersTime()
        {
            foreach (var player in Player.List)
            {
                if (player == null || !player.IsConnected) continue;

                UpdatePlayerOnlineTime(player.UserId);
            }
        }

        // 更新单个玩家的在线时间
        private void UpdatePlayerOnlineTime(string userId)
        {
            if (!_playerSessionStartTimes.TryGetValue(userId, out var sessionStartTime))
                return;

            var sessionDuration = DateTime.Now - sessionStartTime;
            UpdatePlayerData(userId, data =>
            {
                data.TotalPlayTime += (int)sessionDuration.TotalMinutes;
            });

            // 重置会话开始时间为当前时间
            _playerSessionStartTimes[userId] = DateTime.Now;
        }

        public void LoadData()
        {
            try
            {
                if (!File.Exists(_dataFilePath))
                {
                    _playerData = new Dictionary<string, PlayerData>();
                    Log.Info("未找到玩家数据文件，将创建新文件");
                    return;
                }

                string jsonContent = File.ReadAllText(_dataFilePath);
                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    ReadCommentHandling = JsonCommentHandling.Skip
                };

                var loadedData = JsonSerializer.Deserialize<Dictionary<string, PlayerData>>(jsonContent, options);
                _playerData = loadedData ?? new Dictionary<string, PlayerData>();

                // 重新计算所有玩家的等级
                foreach (var data in _playerData.Values)
                {
                    data.CalculateLevel();
                }

                Log.Info($"成功加载 {_playerData.Count} 个玩家数据");

                if (Plugin.Instance.Config.Debug)
                {
                    foreach (var kvp in _playerData.Take(5)) // 只显示前5个
                    {
                        Log.Debug($"玩家: {kvp.Key}, 等级: {kvp.Value.Level}, 经验: {kvp.Value.Experience}");
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Error($"加载玩家数据时出错: {ex}");
                _playerData = new Dictionary<string, PlayerData>();
                SaveData();
            }
        }

        public void SaveData()
        {
            try
            {
                // 确保目录存在
                string dataDir = Path.GetDirectoryName(_dataFilePath);
                if (!Directory.Exists(dataDir))
                {
                    Directory.CreateDirectory(dataDir);
                    Log.Debug($"创建数据目录: {dataDir}");
                }

                var options = new JsonSerializerOptions
                {
                    WriteIndented = true,
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                };

                string jsonContent = JsonSerializer.Serialize(_playerData, options);
                File.WriteAllText(_dataFilePath, jsonContent);

                if (Plugin.Instance.Config.Debug)
                {
                    Log.Debug($"玩家数据已保存，共 {_playerData.Count} 条记录");
                }
            }
            catch (Exception ex)
            {
                Log.Error($"保存玩家数据时出错: {ex}");
            }
        }

        public PlayerData GetOrCreatePlayerData(string userId, string steamId, string nickname)
        {
            if (string.IsNullOrEmpty(userId))
            {
                Log.Error("GetOrCreatePlayerData: userId 为空");
                return null;
            }

            // 记录玩家会话开始时间
            _playerSessionStartTimes[userId] = DateTime.Now;

            // 尝试使用完整的userId查找
            if (_playerData.TryGetValue(userId, out var existingData))
            {
                // 更新最后看到时间和昵称
                existingData.LastSeenDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                existingData.Nickname = nickname;
                return existingData;
            }

            // 尝试使用SteamID查找
            var steamOnly = ExtractSteamId(userId);
            var dataEntry = _playerData.Values.FirstOrDefault(d => d.SteamId == steamOnly);
            if (dataEntry != null)
            {
                // 找到数据，但是用旧的键存储的，迁移到新键
                _playerData.Remove(dataEntry.UserId);
                dataEntry.UserId = userId;
                dataEntry.SteamId = steamOnly;
                dataEntry.Nickname = nickname;
                dataEntry.LastSeenDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                _playerData[userId] = dataEntry;
                return dataEntry;
            }

            // 创建新数据
            var newData = new PlayerData
            {
                SteamId = steamOnly,
                UserId = userId,
                Nickname = nickname,
                Experience = 0,
                CurrencyA = 0,
                CurrencyB = 0,
                FirstJoinDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                LastSeenDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                Level = 1,
                TotalPlayTime = 0
            };

            newData.CalculateLevel();
            _playerData[userId] = newData;

            // 延迟保存
            ScheduleSave();

            Log.Info($"为新玩家创建数据: {nickname} ({steamOnly})");
            return newData;
        }

        public PlayerData GetPlayerData(string userId)
        {
            if (_playerData.TryGetValue(userId, out var data))
                return data;

            // 尝试通过SteamID查找
            var steamOnly = ExtractSteamId(userId);
            return _playerData.Values.FirstOrDefault(d => d.SteamId == steamOnly);
        }

        public void UpdatePlayerData(string userId, Action<PlayerData> updateAction)
        {
            var data = GetPlayerData(userId);
            if (data != null)
            {
                updateAction?.Invoke(data);
                data.CalculateLevel(); // 重新计算等级
                ScheduleSave();
            }
        }

        public void AddExperience(string userId, long experience)
        {
            UpdatePlayerData(userId, data =>
            {
                data.Experience += experience;
            });
        }

        public void AddCurrencyA(string userId, int amount)
        {
            UpdatePlayerData(userId, data =>
            {
                data.CurrencyA += amount;
                if (data.CurrencyA < 0) data.CurrencyA = 0;
            });
        }

        public void AddCurrencyB(string userId, int amount)
        {
            UpdatePlayerData(userId, data =>
            {
                data.CurrencyB += amount;
                if (data.CurrencyB < 0) data.CurrencyB = 0;
            });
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

        private void ScheduleSave()
        {
            // 延迟5秒保存，避免频繁保存
            Timing.CallDelayed(5f, () => SaveData());
        }

        public List<PlayerData> GetAllPlayerData()
        {
            return _playerData.Values.ToList();
        }

        // 新增：回合结束处理方法
        public void OnRoundEnded()
        {
            try
            {
                // 回合结束时增加所有在线玩家的回合数
                foreach (var player in Player.List)
                {
                    UpdatePlayerData(player.UserId, data =>
                    {
                        data.Stats.RoundsPlayed++;
                    });
                }

                // 自动保存数据
                SaveData();

                Log.Debug("回合结束，玩家数据已更新");
            }
            catch (Exception ex)
            {
                Log.Error($"回合结束时更新玩家数据出错: {ex.Message}");
            }
        }

        public void Cleanup()
        {
            // 停止时间更新协程
            if (_timeUpdateCoroutine.IsRunning)
            {
                Timing.KillCoroutines(_timeUpdateCoroutine);
            }

            // 更新并保存所有在线玩家的时间
            foreach (var userId in _playerSessionStartTimes.Keys.ToList())
            {
                UpdatePlayerOnlineTime(userId);
            }

            _playerSessionStartTimes.Clear();

            // 保存数据
            SaveData();
        }

        // 玩家离开时调用
        public void OnPlayerLeft(string userId)
        {
            // 更新玩家的在线时间
            UpdatePlayerOnlineTime(userId);

            // 移除会话记录
            _playerSessionStartTimes.Remove(userId);

            // 更新最后在线时间
            UpdatePlayerData(userId, data =>
            {
                data.LastSeenDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            });
        }
    }
}