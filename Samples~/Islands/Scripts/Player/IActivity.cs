namespace MoodyBlues.Samples.Islands
{
    /// <summary>Camera framing an activity asks for.</summary>
    public struct CameraView
    {
        public float Distance;
        public float Height;
        public float FieldOfView;

        public static CameraView OnFoot => new CameraView { Distance = 6f, Height = 1.5f, FieldOfView = 55f };
    }

    /// <summary>
    /// Something that takes over the controls for a while: the wheel, the cannon, a ladder, the sled,
    /// flying. While one runs, walking and interacting are off.
    /// </summary>
    public interface IActivity
    {
        /// <summary>Key help for the HUD.</summary>
        string Hint { get; }

        CameraView View { get; }

        void Tick(IslanderPlayer player);

        /// <summary>Puts the player back on their feet at once, for sleeping or falling in the water.</summary>
        void Cancel(IslanderPlayer player);
    }
}
