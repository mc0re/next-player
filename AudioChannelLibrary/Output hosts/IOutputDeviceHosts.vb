Imports System.ComponentModel


''' <summary>
''' The device hosts of the application: one per output device; every sound plays through its device's mixer.
''' </summary>
''' <remarks>Registered in the <c>InterfaceMapper</c>; without it nothing can play.</remarks>
Public Interface IOutputDeviceHosts
    Inherits INotifyPropertyChanged

    ''' <summary>
    ''' Whether the show runs: from the first start to the reset of the playlist. While it runs the hosts stay open
    ''' between sounds; afterwards a host closes when its last sound has ended.
    ''' </summary>
    Property IsShowRunning As Boolean


    ''' <summary>
    ''' Whether the shared devices of the environment (not ASIO) stay open, playing silence, between shows too.
    ''' </summary>
    Property KeepsSharedDevicesOpen As Boolean


    ''' <summary>
    ''' Whether a sound is converted to its device's sample rate now (notifying).
    ''' </summary>
    ReadOnly Property IsResampling As Boolean


    ''' <summary>
    ''' The open host of the output's device, opened now if needed; the caller holds it until it detaches the input
    ''' it attaches, or calls <see cref="Release"/>.
    ''' </summary>
    ''' <param name="isShowSound">
    ''' A sound of the show (a file), not a test tone or the voice feedback: it opens every device of the environment
    ''' when the show has not started yet, and waits a little for the devices the show start is still opening.
    ''' </param>
    ''' <exception cref="InvalidOperationException">The device cannot be opened.</exception>
    ''' <remarks>Waits for the device to open: never on the UI thread or an audio thread.</remarks>
    Function Acquire(physical As AudioPhysicalChannel, Optional isShowSound As Boolean = False) As OutputDeviceHost


    ''' <summary>
    ''' Give back a hold of <see cref="Acquire"/> that no input took over.
    ''' </summary>
    Sub Release(host As OutputDeviceHost)


    ''' <summary>
    ''' The environment or the devices changed: open what the environment needs now (all its devices while the show
    ''' runs, its shared ones while they are kept open) and close the idle hosts it no longer uses.
    ''' </summary>
    ''' <param name="isDevicesChanged">
    ''' Devices came or went: the devices that failed are tried again, and the hosts kept open between shows are opened
    ''' anew (a default device may be another one now)
    ''' </param>
    ''' <remarks>Any thread; does not wait for the devices.</remarks>
    Sub Refresh(isDevicesChanged As Boolean)


    ''' <summary>
    ''' Close every host and wait for the devices to close.
    ''' </summary>
    ''' <remarks>When the application exits.</remarks>
    Sub CloseAll()

End Interface
