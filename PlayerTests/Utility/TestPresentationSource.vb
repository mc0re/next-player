Imports System.Windows
Imports System.Windows.Media


''' <summary>
''' A presentation source without a window, for input event arguments in tests.
''' </summary>
Friend Class TestPresentationSource
    Inherits PresentationSource

    Private mRootVisual As Visual


    Public Overrides Property RootVisual As Visual
        Get
            Return mRootVisual
        End Get
        Set(value As Visual)
            mRootVisual = value
        End Set
    End Property


    Public Overrides ReadOnly Property IsDisposed As Boolean
        Get
            Return False
        End Get
    End Property


    Protected Overrides Function GetCompositionTargetCore() As CompositionTarget
        Return Nothing
    End Function

End Class
