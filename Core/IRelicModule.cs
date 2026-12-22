namespace RelicArchive.Core
{
    /// <summary>
    /// 分层模块化接口：每个玩法子系统（物品、供应、机器、交易、展示柜、NPC/任务）
    /// 实现此接口并在 ModEntry 中注册，实现高内聚低耦合的生命周期管理。
    /// </summary>
    public interface IRelicModule
    {
        string ModuleName { get; }

        /// <summary>在 ModHook.OnModItemDirectoryInit 期间注册本模块负责的物品与配方。</summary>
        void RegisterItems(ModItemDirectory directory);

        /// <summary>模组启用时调用（主菜单阶段）：订阅 ModHook 与安装模块级 Harmony 补丁。</summary>
        void OnEnable();

        /// <summary>模组禁用时调用：成对退订所有静态事件与补丁。</summary>
        void OnDisable();

        /// <summary>存档读取完成或新游戏开始后调用（此时 PlayerStore.Instance 已就绪）。</summary>
        void OnGameReady();
    }
}
