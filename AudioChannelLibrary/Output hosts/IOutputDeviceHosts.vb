''' <summary>
''' The device hosts of the application: one per output device that plays through a mixer.
''' </summary>
''' <remarks>Registered in the <c>InterfaceMapper</c>; without it every output opens a stream per sound.</remarks>
Public Interface IOutputDeviceHosts

    ''' <summary>
    ''' Whether the show runs: from the first start to the reset of the playlist. While it runs the hosts stay open
    ''' between sounds; afterwards a host closes when its last sound has ended.
    ''' </summary>
    Property IsShowRunning As Boolean


    ''' <summary>
    ''' Whether sounds on this output play through its device's host.
    ''' </summary>
    Function IsHosted(output As AudioOutputInterfaceBase) As Boolean


    ''' <summary>
    ''' The open host of the output's device, opened now if needed; the caller holds it until it detaches the input
    ''' it attaches, or calls <see cref="Release"/>.
    ''' </summary>
    ''' <exception cref="InvalidOperationException">The device cannot be opened.</exception>
    ''' <remarks>Waits for the device to open: never on the UI thread or an audio thread.</remarks>
    Function Acquire(physical As AudioPhysicalChannel) As OutputDeviceHost


    ''' <summary>
    ''' Give back a hold of <see cref="Acquire"/> that no input took over.
    ''' </summary>
    Sub Release(host As OutputDeviceHost)


    ''' <summary>
    ''' Close every host and wait for the devices to close.
    ''' </summary>
    ''' <remarks>When the application exits.</remarks>
    Sub CloseAll()

End Interface
