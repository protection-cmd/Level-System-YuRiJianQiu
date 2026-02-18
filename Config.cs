using Exiled.API.Features;
using Exiled.API.Interfaces;
using System.ComponentModel;
using System.IO;

namespace YuRiLS
{
    public class Config : IConfig
    {
        [Description("是否启用YuRiLS插件")]
        public bool IsEnabled { get; set; } = true;

        [Description("是否启用调试模式")]
        public bool Debug { get; set; } = false;

        [Description("玩家数据文件路径")]
        public string PlayerDataFilePath { get; set; } = Path.Combine(
            Paths.Configs,
            "YuRiLS",
            "YuRiJianQIUL.S.json"
        );

        [Description("MVP记录文件路径（从5K插件读取）")]
        public string MVPRecordFilePath { get; set; } = Path.Combine(
            Paths.Configs,
            "SCP5K",
            "MVP_Record.json"
        );

        [Description("MVP奖励经验值")]
        public int MVPRewardExperience { get; set; } = 10;

        [Description("MVP奖励迷途")]
        public int MVPRewardCurrencyA { get; set; } = 5;

        [Description("MVP奖励迷星")]
        public int MVPRewardCurrencyB { get; set; } = 2;

        [Description("每分钟获得的游戏时间经验")]
        public int ExperiencePerMinute { get; set; } = 1;

        [Description("每回合结束基础经验")]
        public int ExperiencePerRound { get; set; } = 5;

        [Description("击杀经验奖励")]
        public int ExperiencePerKill { get; set; } = 2;

        [Description("SCP击杀额外经验奖励")]
        public int ExperiencePerSCPKill { get; set; } = 5;

        [Description("是否启用玩家数据显示")]
        public bool EnablePlayerDataDisplay { get; set; } = true;

        [Description("玩家数据显示刷新间隔（秒）")]
        public float DataDisplayInterval { get; set; } = 1f;

        [Description("是否自动保存玩家数据")]
        public bool AutoSavePlayerData { get; set; } = true;

        [Description("自动保存间隔（分钟）")]
        public int AutoSaveInterval { get; set; } = 5;

        [Description("玩家数据版本")]
        public string DataVersion { get; set; } = "1.0.0";

        [Description("是否启用经验系统")]
        public bool EnableExperienceSystem { get; set; } = true;

        [Description("经验等级计算公式：每100经验为1级")]
        public int ExperiencePerLevel { get; set; } = 100;

        [Description("最大等级（0表示无限制）")]
        public int MaxLevel { get; set; } = 0;

        [Description("是否在玩家加入时显示欢迎信息")]
        public bool ShowWelcomeMessage { get; set; } = true;

        [Description("欢迎信息显示时间（秒）")]
        public float WelcomeMessageDuration { get; set; } = 5f;

        [Description("是否在回合结束时显示个人统计数据")]
        public bool ShowPersonalStats { get; set; } = true;

        [Description("个人统计数据显示时间（秒）")]
        public float PersonalStatsDuration { get; set; } = 15f;

        [Description("是否启用MVP奖励系统")]
        public bool EnableMVPRewardSystem { get; set; } = true;

        [Description("MVP奖励显示时间（秒）")]
        public float MVPRewardDuration { get; set; } = 8f;

        [Description("是否记录玩家游戏时间")]
        public bool TrackPlayTime { get; set; } = true;

        [Description("是否记录玩家统计信息（击杀、死亡等）")]
        public bool TrackPlayerStats { get; set; } = true;

        [Description("是否启用成就系统")]
        public bool EnableAchievements { get; set; } = false;

        [Description("数据备份保留天数")]
        public int DataBackupDays { get; set; } = 7;

        [Description("是否自动清理旧备份")]
        public bool AutoCleanBackups { get; set; } = true;

        [Description("玩家数据加密密钥（留空则不加密）")]
        public string DataEncryptionKey { get; set; } = "";

        [Description("是否启用数据压缩")]
        public bool EnableDataCompression { get; set; } = false;
    }
}