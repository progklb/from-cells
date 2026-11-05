namespace LongMemory
{
    /// <summary>The shared services a stage is allowed to use.</summary>
    public sealed class GameContext
    {
        public GameSession Session;
        public CameraRig Rig;
        public Hud Hud;
        public ClimateVisuals Visuals;
        public UnityEngine.RectTransform UiRoot;
    }
}
