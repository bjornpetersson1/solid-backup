using System.Runtime.InteropServices;

namespace SolidBackup.Audio.PortAudio;

/// <summary><c>PaWasapiStreamInfo</c>, version 1: the WASAPI options of a stream, which <c>PortAudioSharp2</c> does not wrap.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct WasapiStreamInfo
{
    private const uint ExclusiveFlag = 1;
    private const uint AutoConvertFlag = 64;

    public uint Size;
    public int HostApiType;
    public uint Version;
    public uint Flags;
    public uint ChannelMask;
    public IntPtr HostProcessorOutput;
    public IntPtr HostProcessorInput;
    public int ThreadPriority;
    public int StreamCategory;
    public int StreamOption;

    public static WasapiStreamInfo For(StreamMode mode)
    {
        return new WasapiStreamInfo
        {
            Size = (uint)Marshal.SizeOf<WasapiStreamInfo>(),
            HostApiType = HostDevices.WasapiTypeId,
            Version = 1,
            Flags = mode == StreamMode.WasapiExclusive ? ExclusiveFlag : AutoConvertFlag,
        };
    }
}
