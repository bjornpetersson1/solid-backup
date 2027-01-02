using SolidBackup.Audio.Devices;

namespace SolidBackup.Audio.Windows;

/// <summary>What an output is, as Windows describes it; the values match <c>EndpointFormFactor</c>.</summary>
public enum EndpointForm
{
    RemoteNetworkDevice = 0,
    Speakers = 1,
    LineLevel = 2,
    Headphones = 3,
    Microphone = 4,
    Headset = 5,
    Handset = 6,
    UnknownDigitalPassthrough = 7,
    Spdif = 8,
    DigitalAudioDisplay = 9,
    Unknown = 10,
}

/// <summary>An output device in Windows: its form, and the bus it is connected to (e.g. <c>HDAUDIO</c> or <c>USB</c>).</summary>
public readonly record struct WindowsEndpoint(EndpointForm Form, string Bus)
{
    // USB, and every kind of Bluetooth (BTHENUM, BTHHFENUM, BTHLEDEVICE, …).
    private static readonly string[] ExternalBuses = ["USB", "BTH"];

    /// <summary>An output Windows does not describe.</summary>
    public static WindowsEndpoint Unread { get; } = new(EndpointForm.Unknown, string.Empty);

    /// <summary>
    /// The one route of all the outputs with the same name: the built-in speakers if any of them is, and null if any
    /// cannot be read or there is none, as it is not known which of them plays.
    /// </summary>
    public static OutputRoute? Route(IReadOnlyList<WindowsEndpoint> sameName)
    {
        OutputRoute?[] routes = [.. sameName.Select(endpoint => endpoint.Route())];
        return routes.FirstOrDefault(route => route is { IsBuiltInSpeakers: true })
            ?? (routes.Contains(null) ? null : routes.FirstOrDefault());
    }

    /// <summary>
    /// The route, or null when Windows does not say what the output is. A bus that is not known to be external counts
    /// as the computer's own audio, so an output is never taken for safe by mistake.
    /// </summary>
    public OutputRoute? Route()
    {
        string bus = Bus;
        if (ExternalBuses.Any(external => bus.StartsWith(external, StringComparison.OrdinalIgnoreCase)))
        {
            return new OutputRoute(Bus, null);
        }

        return Form switch
        {
            EndpointForm.Unknown => null,
            EndpointForm.Headphones or EndpointForm.Headset or EndpointForm.Handset => new OutputRoute(OutputRoute.BuiltInTransport, OutputRoute.HeadphonesSource),
            EndpointForm.DigitalAudioDisplay or EndpointForm.Spdif or EndpointForm.UnknownDigitalPassthrough or EndpointForm.RemoteNetworkDevice
                => new OutputRoute(Bus, null),
            _ => new OutputRoute(OutputRoute.BuiltInTransport, OutputRoute.InternalSpeakersSource),
        };
    }
}
