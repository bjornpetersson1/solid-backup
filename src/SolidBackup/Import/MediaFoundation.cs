using System.Runtime.InteropServices;

namespace SolidBackup.Import;

/// <summary>
/// The few calls of Windows's Media Foundation that read an audio file as PCM (E10-2). Its objects are COM objects,
/// called through their method tables: a method's slot is its place in the interface, after the three of IUnknown.
/// </summary>
internal static unsafe class MediaFoundation
{
    // What a read says besides its sample.
    private const uint EndOfStream = 0x2;
    private const uint FormatChanged = 0x20;

    private const uint Version = 0x00020070;
    private const uint StartupWithoutSockets = 1;
    private const int ReadAccess = 1;
    private const uint AllStreams = 0xFFFFFFFE;
    private const uint FirstAudioStream = 0xFFFFFFFD;

    private static readonly Guid MajorType = new("48eba18e-f8c9-4687-bf11-0a74c9f96a8f");
    private static readonly Guid SubType = new("f7e34c9a-42e8-4714-b74b-cb29d72c35e5");
    private static readonly Guid Channels = new("37e48bf5-645e-4c5b-89de-ada9e29b696a");
    private static readonly Guid SamplesPerSecond = new("5faeeae7-0290-4c31-9e8a-c534f68d9dba");
    private static readonly Guid BytesPerSecond = new("1aab75c8-cfef-451c-ab95-ac034b8e1731");
    private static readonly Guid BlockAlignment = new("322de230-9eeb-43bd-ab7a-ff412251541d");
    private static readonly Guid BitsPerSample = new("f2deb57f-40fa-4764-aa33-ed4f2d1ff669");

    private static readonly Guid Audio = new("73647561-0000-0010-8000-00aa00389b71");
    private static readonly Guid Pcm = new("00000001-0000-0010-8000-00aa00389b71");

    /// <summary>Starts Media Foundation; every start needs a <see cref="Shutdown"/>.</summary>
    /// <exception cref="DllNotFoundException">This Windows has no Media Foundation.</exception>
    public static void Startup()
    {
        Check(MFStartup(Version, StartupWithoutSockets));
    }

    public static void Shutdown()
    {
        _ = MFShutdown();
    }

    /// <summary>
    /// A source reader of the file's first audio stream, which decodes it to 16-bit mono PCM at the rate. To be
    /// released with <see cref="Release"/>.
    /// </summary>
    /// <exception cref="COMException">The file cannot be read, or has no audio Windows can decode.</exception>
    public static nint OpenMonoPcm16(string path, int sampleRate)
    {
        nint file = 0;
        nint reader = 0;
        nint format = 0;
        try
        {
            // Opened as a file rather than by address, so no character in the name is read as part of a URL.
            Check(MFCreateFile(ReadAccess, 0, 0, AnyLength(path), out file));
            Check(MFCreateSourceReaderFromByteStream(file, 0, out reader));
            Check(MFCreateMediaType(out format));
            DescribeMonoPcm16(format, (uint)sampleRate);

            Check(((delegate* unmanaged<nint, uint, int, int>)Method(reader, 4))(reader, AllStreams, 0));
            Check(((delegate* unmanaged<nint, uint, int, int>)Method(reader, 4))(reader, FirstAudioStream, 1));
            Check(((delegate* unmanaged<nint, uint, nint, nint, int>)Method(reader, 7))(reader, FirstAudioStream, 0, format));
            return reader;
        }
        catch
        {
            Release(reader);
            throw;
        }
        finally
        {
            Release(format);
            Release(file);
        }
    }

    /// <summary>Writes the next piece of audio to <paramref name="destination"/>, and says whether there may be more.</summary>
    /// <param name="sampleRate">The rate the reader was opened with.</param>
    /// <exception cref="ImportFailedException">The file's audio changes rate, which the reader does not convert.</exception>
    public static bool ReadInto(nint reader, int sampleRate, Stream destination)
    {
        uint flags;
        nint sample = 0;
        nint buffer = 0;
        try
        {
            Check(((delegate* unmanaged<nint, uint, uint, uint*, uint*, long*, nint*, int>)Method(reader, 9))(
                reader, FirstAudioStream, 0, null, &flags, null, &sample));

            if ((flags & FormatChanged) != 0 && CurrentRate(reader) != sampleRate)
            {
                throw new ImportFailedException("Filen kunde inte konverteras; ljudet byter samplingsfrekvens mitt i.");
            }

            // No sample comes at the end, or where the stream has a hole.
            if (sample != 0)
            {
                Check(((delegate* unmanaged<nint, nint*, int>)Method(sample, 41))(sample, &buffer));
                Write(buffer, destination);
            }

            return (flags & EndOfStream) == 0;
        }
        finally
        {
            Release(buffer);
            Release(sample);
        }
    }

    public static void Release(nint comObject)
    {
        if (comObject != 0)
        {
            Marshal.Release(comObject);
        }
    }

    // Windows refuses a path longer than this unless it is marked as one to take as it is.
    private static string AnyLength(string path)
    {
        const int LongestPath = 259;
        string full = Path.GetFullPath(path);
        if (full.Length <= LongestPath || full.StartsWith(@"\\?\", StringComparison.Ordinal))
        {
            return full;
        }

        return full.StartsWith(@"\\", StringComparison.Ordinal) ? @"\\?\UNC\" + full[2..] : @"\\?\" + full;
    }

    private static void DescribeMonoPcm16(nint format, uint sampleRate)
    {
        const uint BytesPerFrame = 2;
        Set(format, MajorType, Audio);
        Set(format, SubType, Pcm);
        Set(format, Channels, 1);
        Set(format, SamplesPerSecond, sampleRate);
        Set(format, BitsPerSample, 8 * BytesPerFrame);
        Set(format, BlockAlignment, BytesPerFrame);
        Set(format, BytesPerSecond, BytesPerFrame * sampleRate);
    }

    private static uint CurrentRate(nint reader)
    {
        nint format = 0;
        try
        {
            Check(((delegate* unmanaged<nint, uint, nint*, int>)Method(reader, 6))(reader, FirstAudioStream, &format));
            Guid key = SamplesPerSecond;
            uint rate;
            Check(((delegate* unmanaged<nint, Guid*, uint*, int>)Method(format, 7))(format, &key, &rate));
            return rate;
        }
        finally
        {
            Release(format);
        }
    }

    private static void Set(nint attributes, Guid key, uint value)
    {
        Check(((delegate* unmanaged<nint, Guid*, uint, int>)Method(attributes, 21))(attributes, &key, value));
    }

    private static void Set(nint attributes, Guid key, Guid value)
    {
        Check(((delegate* unmanaged<nint, Guid*, Guid*, int>)Method(attributes, 24))(attributes, &key, &value));
    }

    private static void Write(nint buffer, Stream destination)
    {
        byte* bytes;
        int length;
        Check(((delegate* unmanaged<nint, byte**, int*, int*, int>)Method(buffer, 3))(buffer, &bytes, null, &length));
        try
        {
            destination.Write(new ReadOnlySpan<byte>(bytes, length));
        }
        finally
        {
            _ = ((delegate* unmanaged<nint, int>)Method(buffer, 4))(buffer);
        }
    }

    private static void* Method(nint comObject, int slot)
    {
        return (*(void***)comObject)[slot];
    }

    // Always a COMException, where .NET's own translation would give exceptions of many kinds.
    private static void Check(int result)
    {
        if (result < 0)
        {
            throw new COMException(null, result);
        }
    }

    [DllImport("mfplat.dll")]
    private static extern int MFStartup(uint version, uint flags);

    [DllImport("mfplat.dll")]
    private static extern int MFShutdown();

    [DllImport("mfplat.dll")]
    private static extern int MFCreateMediaType(out nint mediaType);

    [DllImport("mfplat.dll", CharSet = CharSet.Unicode)]
    private static extern int MFCreateFile(int access, int openMode, int flags, string path, out nint byteStream);

    [DllImport("mfreadwrite.dll")]
    private static extern int MFCreateSourceReaderFromByteStream(nint byteStream, nint attributes, out nint reader);
}
