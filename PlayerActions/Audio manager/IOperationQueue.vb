''' <summary>
''' Runs operations one at a time, in the order they were posted.
''' </summary>
Public Interface IOperationQueue
    Inherits IDisposable

    ''' <summary>
    ''' Queue an operation behind those posted before.
    ''' </summary>
    ''' <remarks>
    ''' Any thread; never waits for the operation. Ignored once the queue is disposed. The caller catches what
    ''' its operation throws.
    ''' </remarks>
    Sub Post(operation As Action)

End Interface
