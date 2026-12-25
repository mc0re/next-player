Imports System.Collections.Concurrent
Imports System.ComponentModel
Imports System.Reflection
Imports System.Xml.Serialization


''' <summary>
''' What a property of a player action means to the playlist: whether it is saved, and whether the playlist reports
''' its change.
''' </summary>
''' <remarks>Immutable, cached per action type and property name; used on any thread.</remarks>
Friend NotInheritable Class ActionPropertyInfo

#Region " Fields "

    Private Shared ReadOnly sCache As New ConcurrentDictionary(Of Tuple(Of Type, String), ActionPropertyInfo)()

#End Region


#Region " Properties "

    ''' <summary>
    ''' The descriptor the playlist reports: the base class's one when the base class has the property.
    ''' </summary>
    Public ReadOnly Property Descriptor As PropertyDescriptor


    ''' <summary>
    ''' Whether the property is written to the playlist file.
    ''' </summary>
    Public ReadOnly Property IsSaved As Boolean


    ''' <summary>
    ''' Whether the playlist reports a change: the property is saved, or changes the structure, the triggers or the
    ''' commands.
    ''' </summary>
    Public ReadOnly Property IsReported As Boolean

#End Region


#Region " Init and clean-up "

    Private Sub New(actionType As Type, name As String)
        Dim pi = actionType.GetProperty(name)
        Descriptor = If(TypeDescriptor.GetProperties(GetType(PlayerAction)).Find(name, False),
                        TypeDescriptor.GetProperties(actionType).Find(name, False))

        If pi Is Nothing OrElse Descriptor Is Nothing Then
            ' Unknown: may be saved
            IsSaved = True
            IsReported = True
            Return
        End If

        IsSaved = IsSavedProperty(pi)
        IsReported = IsSaved OrElse
                     Descriptor.Attributes.OfType(Of AffectsStructureAttribute)().Any() OrElse
                     Descriptor.Attributes.OfType(Of AffectsTriggersAttribute)().Any() OrElse
                     Descriptor.Attributes.OfType(Of AffectsCommandsAttribute)().Any()
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' The information on a property of an action type.
    ''' </summary>
    Public Shared Function [Get](actionType As Type, name As String) As ActionPropertyInfo
        Return sCache.GetOrAdd(Tuple.Create(actionType, name), Function(key) New ActionPropertyInfo(key.Item1, key.Item2))
    End Function


    ''' <summary>
    ''' Whether the property is written to the playlist file: not <c>XmlIgnore</c>, or saved by another property
    ''' (<see cref="SerializedAsAttribute"/>). The one rule for actions and for the playlist itself.
    ''' </summary>
    Public Shared Function IsSavedProperty(pi As PropertyInfo) As Boolean
        Return pi.GetCustomAttribute(Of XmlIgnoreAttribute)() Is Nothing OrElse
               pi.GetCustomAttribute(Of SerializedAsAttribute)() IsNot Nothing
    End Function

#End Region

End Class
