namespace SolidBackup.Audio.Devices;

/// <summary>The microphone access the operating system gives; the values match macOS's AVAuthorizationStatus.</summary>
public enum MicrophonePermission
{
    NotDetermined = 0,
    Restricted = 1,
    Denied = 2,
    Authorized = 3,
    Unknown = -1,
}
