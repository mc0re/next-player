Imports System.Xml.Serialization


''' <summary>
''' This class holds a list of physical channels and channel links.
''' </summary>
<Serializable>
<CLSCompliant(True)>
Public Class ChannelEnvironmentStorage(Of TPhys As IPhysicalChannel, TLink As IChannelLink)
    Inherits PropertyChangedHelper
    Implements IChannelEnvironmentStorage(Of TPhys, TLink)

#Region " Physical read-only property "

    Private WithEvents mPhysical As IChannelCollection(Of TPhys)


    ''' <summary>
    ''' Has to be read-write for XML serialization.
    ''' </summary>
    <IgnoreForReport>
    Public Property Physical As IChannelCollection(Of TPhys) Implements IChannelEnvironmentStorage(Of TPhys, TLink).Physical
        Get
            If mPhysical Is Nothing Then
                mPhysical = New ChannelCollection(Of TPhys)()
            End If

            Return mPhysical
        End Get
        Set(value As IChannelCollection(Of TPhys))
            mPhysical = value
        End Set
    End Property


    ''' <summary>
    ''' The links of a deleted output go with it.
    ''' </summary>
    Private Sub PhysicalCollectionChangedHandler() Handles mPhysical.CollectionChanged
        RemoveLinks(Function(lnk) Physical.Channel(lnk.Physical) Is Nothing)
        RaisePropertyChanged(NameOf(Physical))
    End Sub

#End Region


#Region " Links read-only property "

    Private WithEvents mLinks As New ChannelLinkCollection(Of TLink)()


    <XmlIgnore>
    <IgnoreForReport>
    Private ReadOnly Property LinksGeneric As IChannelLinkCollectionBase Implements ILinkStorageBase.Links
        Get
            Return mLinks
        End Get
    End Property


    ''' <summary>
    ''' Has to be read-write for XML serialization.
    ''' </summary>
    ''' <returns></returns>
    <XmlElement(NameOf(Links))>
    <IgnoreForReport>
    Public Property Links As ChannelLinkCollection(Of TLink) Implements IChannelEnvironmentStorage(Of TPhys, TLink).Links
        Get
            Return mLinks
        End Get
        Set(value As ChannelLinkCollection(Of TLink))
            SetField(mLinks, value, NameOf(Links))
        End Set
    End Property


    Private Sub LinksCollectionChanged() Handles mLinks.CollectionChanged
        RaisePropertyChanged(NameOf(Links))
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' Make sure defaults are in place: an environment without outputs (a new one) gets a default output and link.
    ''' Removes the links that are not valid.
    ''' The descendants should override this method to get more feasible behaviour.
    ''' </summary>
    ''' <remarks>
    ''' Once per environment, after it is created or loaded: an environment whose outputs or links are deleted later keeps
    ''' none.
    ''' </remarks>
    Public Overridable Sub AfterLoad() Implements IChannelEnvironmentStorage(Of TPhys, TLink).AfterLoad
        If Physical.Count = 0 Then
            Physical.AfterLoad()

            If Links.Count = 0 Then
                Links.CreateNewLink(1, 1)
            End If
        End If

        RemoveInvalidLinks()
    End Sub


    ''' <summary>
    ''' Get a list of links and physical channels for the given logical channel.
    ''' </summary>
    ''' <remarks>Any thread. One link per output: a second link between the same channels is left out.</remarks>
    Public Function GetLinks(logicalNr As Integer) As IReadOnlyCollection(Of LinkResult(Of TLink, TPhys)) Implements IChannelEnvironmentStorage(Of TPhys, TLink).GetLinks
        Dim res As New List(Of LinkResult(Of TLink, TPhys))
        Dim linkList = Links.GetForLogical(logicalNr)

        For Each linkObj In linkList
            Dim ph = Physical.Channel(linkObj.Physical)
            If ph Is Nothing Then Continue For
            If res.Any(Function(r) r.Link.Physical = linkObj.Physical) Then Continue For

            res.Add(New LinkResult(Of TLink, TPhys) With {.Link = linkObj, .Physical = ph})
        Next

        Return res
    End Function


    ''' <summary>
    ''' Delete the links to outputs that do not exist and the second link between the same channels.
    ''' </summary>
    Public Sub RemoveInvalidLinks()
        Dim linked As New HashSet(Of String)()

        RemoveLinks(
            Function(lnk) Physical.Channel(lnk.Physical) Is Nothing OrElse
                          Not linked.Add($"{lnk.Logical}>{lnk.Physical}"))
    End Sub


    ''' <summary>
    ''' Delete the links of the logical channels that are not in the given list.
    ''' </summary>
    Public Sub RemoveLinksOfOtherLogical(logicalNrs As IEnumerable(Of Integer))
        Dim existing As New HashSet(Of Integer)(logicalNrs)

        RemoveLinks(Function(lnk) Not existing.Contains(lnk.Logical))
    End Sub


    Public Shadows Function Clone(Of T As {ChannelEnvironmentStorage(Of TPhys, TLink), New})() As T
        Dim st As New T()

        st.Physical.CopyFrom(Physical)
        st.Links.CopyFrom(Links)

        Return st
    End Function

#End Region


#Region " Utility "

    Private Sub RemoveLinks(isRemoved As Func(Of TLink, Boolean))
        For Each lnk In Links.Where(isRemoved).ToList()
            Links.Remove(lnk)
        Next
    End Sub

#End Region

End Class
