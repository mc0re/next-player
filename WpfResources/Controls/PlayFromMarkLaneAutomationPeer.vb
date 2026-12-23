Imports System.Windows.Automation
Imports System.Windows.Automation.Peers
Imports System.Windows.Automation.Provider


''' <summary>
''' Exposes the mark of a <see cref="PlayFromMarkLane"/> to UI Automation as a range value in milliseconds.
''' </summary>
''' <remarks>Without a mark the value is 0. Setting a value outside the played part throws.</remarks>
Public Class PlayFromMarkLaneAutomationPeer
    Inherits FrameworkElementAutomationPeer
    Implements IRangeValueProvider

#Region " Properties "

    Private ReadOnly Property Lane As PlayFromMarkLane
        Get
            Return CType(Owner, PlayFromMarkLane)
        End Get
    End Property

#End Region


#Region " Init and clean-up "

    Public Sub New(owner As PlayFromMarkLane)
        MyBase.New(owner)
    End Sub

#End Region


#Region " Overrides "

    Protected Overrides Function GetAutomationControlTypeCore() As AutomationControlType
        Return AutomationControlType.Slider
    End Function


    Protected Overrides Function GetClassNameCore() As String
        Return NameOf(PlayFromMarkLane)
    End Function


    Public Overrides Function GetPattern(patternInterface As PatternInterface) As Object
        If patternInterface = PatternInterface.RangeValue Then Return Me

        Return MyBase.GetPattern(patternInterface)
    End Function

#End Region


#Region " IRangeValueProvider implementation "

    Public ReadOnly Property Value As Double Implements IRangeValueProvider.Value
        Get
            Return If(Lane.PlayFromPosition, TimeSpan.Zero).TotalMilliseconds
        End Get
    End Property


    Public ReadOnly Property IsReadOnly As Boolean Implements IRangeValueProvider.IsReadOnly
        Get
            Return Not IsEnabled()
        End Get
    End Property


    Public ReadOnly Property Maximum As Double Implements IRangeValueProvider.Maximum
        Get
            Return Lane.Maximum
        End Get
    End Property


    Public ReadOnly Property Minimum As Double Implements IRangeValueProvider.Minimum
        Get
            Return Lane.Minimum
        End Get
    End Property


    Public ReadOnly Property LargeChange As Double Implements IRangeValueProvider.LargeChange
        Get
            Return Lane.LargeChange
        End Get
    End Property


    Public ReadOnly Property SmallChange As Double Implements IRangeValueProvider.SmallChange
        Get
            Return Lane.SmallChange
        End Get
    End Property


    Public Sub SetValue(value As Double) Implements IRangeValueProvider.SetValue
        If Not IsEnabled() Then Throw New ElementNotEnabledException()
        If Not Lane.CanSetMarkAt(value) Then Throw New ArgumentOutOfRangeException(NameOf(value))

        Lane.SetMarkAt(value)
    End Sub

#End Region

End Class
