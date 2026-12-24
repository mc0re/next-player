''' <summary>
''' A request to Windows to keep the computer and the display awake.
''' </summary>
''' <remarks>Hold and release on the same thread: the request belongs to the thread that holds it.</remarks>
Public Interface IPowerRequest

    ''' <summary>
    ''' Whether the request is held.
    ''' </summary>
    ReadOnly Property IsHeld As Boolean


    ''' <summary>
    ''' Ask Windows to keep the computer and the display awake; nothing happens while the request is held.
    ''' </summary>
    ''' <remarks>When Windows refuses, <see cref="IsHeld"/> stays False.</remarks>
    Sub Hold()


    ''' <summary>
    ''' Let the computer sleep and the display turn off again; nothing happens while the request is not held.
    ''' </summary>
    Sub Release()

End Interface
