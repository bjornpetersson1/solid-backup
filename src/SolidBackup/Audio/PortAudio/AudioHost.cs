namespace SolidBackup.Audio.PortAudio;

/// <summary>The operating system's audio system that PortAudio runs on.</summary>
public enum AudioHost
{
    /// <summary>macOS: the only one PortAudio has there, so every device is used as it is.</summary>
    CoreAudio,

    /// <summary>Windows: the one with low latency. PortAudio lists the same devices under Windows's older ones too.</summary>
    Wasapi,
}
