namespace ArenaAnimals.UI
{
    /// <summary>
    /// 极简 UI 分层：把 90% 画面留给 3D 圆盘与物理乱斗。
    /// </summary>
    public enum EUILayer
    {
        WorldHUD = 0, // 角色头顶血条、3格体力豆、红花/460图标、LoL表情气泡
        HUD = 1,      // 局内极简倒计时、存活数、左下3张肉鸽缩略图标
        Window = 2,   // 大厅、选人、结算全屏界面
        Popup = 3,    // 三选一肉鸽面板、LoL 快捷表情轮盘
        Toast = 4     // 2秒空投全屏顶部警报提示
    }
}
