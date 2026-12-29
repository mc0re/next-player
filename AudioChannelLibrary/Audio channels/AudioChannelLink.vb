Imports System.ComponentModel
Imports System.Diagnostics.CodeAnalysis
Imports System.Xml.Serialization
Imports Common


<Serializable>
<CLSCompliant(True)>
Public Class AudioChannelLink
    Inherits ChannelLink
    Implements IVolumeController

#Region " Fields "

    ''' <summary>
    ''' Link index (0..), the index of this link in the logical channel.
    ''' </summary>
    Private ReadOnly mLinkIndex As Integer


    ''' <summary>
    ''' The number of links assigned to the logical channel.
    ''' </summary>
    ''' <remarks>The default value is needed to make sure all links are created</remarks>
    Private ReadOnly mLinkCount As Integer

#End Region


#Region " Volume notifying property "

    Private mVolume As Single = 1


    ''' <summary>
    ''' Volume multiplier, 0-1.
    ''' </summary>
    Public Property Volume As Single Implements IVolumeController.Volume
        Get
            Return mVolume
        End Get
        Set(value As Single)
            SetField(mVolume, value, Function() Volume)
        End Set
    End Property

#End Region


#Region " Delay notifying property "

    Private mDelay As Single


    ''' <summary>
    ''' Delay in milliseconds.
    ''' </summary>
    Public Property Delay As Single
        Get
            Return mDelay
        End Get
        Set(value As Single)
            SetField(mDelay, value, Function() Delay)
        End Set
    End Property

#End Region


#Region " ReversedPhase notifying property "

    Private mReversedPhase As Boolean


    ''' <summary>
    ''' Whether the phase should be reversed.
    ''' </summary>
    Public Property ReversedPhase As Boolean
        Get
            Return mReversedPhase
        End Get
        Set(value As Boolean)
            SetField(mReversedPhase, value, Function() ReversedPhase)
        End Set
    End Property

#End Region


#Region " MaxInputs notifying property "

    Private mCollectionIsBeingModified As Boolean

    Private mMaxInputs As Integer


    ''' <summary>
    ''' The maximum number of inputs defined for this link.
    ''' </summary>
    <XmlIgnore>
    Public Property MaxInputs As Integer
        Get
            Return mMaxInputs
        End Get
        Set(value As Integer)
            If mCollectionIsBeingModified OrElse value = mMaxInputs Then Return
            mCollectionIsBeingModified = True

            Try
                SetField(mMaxInputs, value, Function() MaxInputs)

                ' Add missing mappings
                For nch = 1 To value
                    GetOrCreateMapping(nch)
                Next

                ' Remove surplus mappings
                For Each m In mMappingBacking.ToList()
                    If m.NofChannels > value Then
                        mMappingBacking.Remove(m)
                    End If
                Next

                MappingCollection.ResetBindings()
            Finally
                mCollectionIsBeingModified = False
            End Try

            RaisePropertyChanged(Function() MappingCollection)
        End Set
    End Property

#End Region


#Region " MappingCollection notifying property "

    Private ReadOnly mMappingBacking As New List(Of AudioChannelLinkMapping)()


    Private WithEvents mMappingCollection As New BindingList(Of AudioChannelLinkMapping)(mMappingBacking)


    Public Property MappingCollection As BindingList(Of AudioChannelLinkMapping)
        Get
            Return mMappingCollection
        End Get
        Set(value As BindingList(Of AudioChannelLinkMapping))
            SetField(mMappingCollection, value, Function() MappingCollection)
        End Set
    End Property


    Private Sub ConnectionCollectionChangedHandler(sender As Object, e As ListChangedEventArgs) Handles mMappingCollection.ListChanged
        If e.ListChangedType = ListChangedType.Reset Then Return

        MappingCollection.RaiseListChangedEvents = False

        mMappingBacking.Sort(Function(ml, mr) mr.NofChannels - ml.NofChannels)

        MappingCollection.RaiseListChangedEvents = True
        MappingCollection.ResetBindings()

        RaisePropertyChanged(Function() MappingCollection)
    End Sub

#End Region


#Region " Init and clean-up "

    ''' <summary>
    ''' Serialization constructor.
    ''' </summary>
    Public Sub New()
        ' Do nothing
    End Sub


    ''' <summary>
    ''' Initializing constructor.
    ''' Make sure mono and stereo mappings are created.
    ''' </summary>
    ''' <param name="linkIdx">
    ''' Link index (0..), the index of the current link in the logical channel
    ''' </param>
    ''' <param name="linkCount">The number of links to initialize</param>
    Public Sub New(linkIdx As Integer, linkCount As Integer)
        mLinkIndex = linkIdx
        mLinkCount = linkCount
    End Sub

#End Region


#Region " ChannelLink overrides "

    Public Overrides Sub AfterLoad()
        If mCollectionIsBeingModified Then Return

        ' Create default mappings for mono and stereo sources
        MaxInputs = If(MappingCollection.FirstOrDefault()?.NofChannels, 2)
    End Sub

#End Region


#Region " Own functionality "

    ''' <summary>
    ''' Get a mapping configuration for the given amount of source channels.
    ''' If does not exist, create a mapping with all channels set.
    ''' </summary>
    Public Function GetOrCreateMapping(chCount As Integer) As AudioChannelLinkMapping
        Dim res = MappingCollection.FirstOrDefault(Function(m) m.NofChannels = chCount)

        If res Is Nothing Then
            ' Set all mappings to True
            res = CreateMapping(chCount, mMappingBacking.ToArray())
            MappingCollection.Add(res)
        End If

        Return res
    End Function


    ''' <summary>
    ''' Get the mapping for the given amount of source channels; if there is none,
    ''' a new mapping with all channels set, which is not added to the link.
    ''' </summary>
    ''' <remarks>
    ''' For the playback, which runs on the player thread: the mapping list is bound to the settings view,
    ''' so only the UI thread may change it.
    ''' </remarks>
    Public Function GetMappingOrDefault(chCount As Integer) As AudioChannelLinkMapping
        ' A copy: the list may change on the UI thread meanwhile
        Dim mappings = MappingCollection.ToArray()
        Dim res = mappings.FirstOrDefault(Function(m) m.NofChannels = chCount)

        Return If(res, CreateMapping(chCount, mappings))
    End Function

#End Region


#Region " ICloneable implementation "

    ''' <summary>
    ''' A copy with mappings of its own.
    ''' </summary>
    Public Overrides Function Clone() As Object
        Dim copy = CType(MyBase.Clone(), AudioChannelLink)

        ' The shallow copy took this link's list
        copy.mMappingCollection = New BindingList(Of AudioChannelLinkMapping)(copy.mMappingBacking)

        For Each m In mMappingBacking
            copy.mMappingBacking.Add(CType(m.Clone(), AudioChannelLinkMapping))
        Next

        Return copy
    End Function

#End Region


#Region " Utility "

    ''' <summary>
    ''' A new mapping with all channels set.
    ''' </summary>
    ''' <remarks>
    ''' Its panning is the one of the mono mapping, which keeps the link's default (its panning cannot be edited), so a
    ''' link loaded from a file gets the mappings it had before the save; the first mono mapping takes the default.
    ''' </remarks>
    Private Function CreateMapping(chCount As Integer, mappings As IEnumerable(Of AudioChannelLinkMapping)) As AudioChannelLinkMapping
        Dim res As New AudioChannelLinkMapping(chCount, mLinkIndex, mLinkCount)
        Dim mono = mappings.FirstOrDefault(Function(m) m.NofChannels = 1)

        If mono IsNot Nothing Then
            res.Panning = mono.Panning
        End If

        Return res
    End Function

#End Region


#Region " ToString "

    <ExcludeFromCodeCoverage>
    Public Overrides Function ToString() As String
        Return String.Format("{0}->{1}: {2:p}", Logical, Physical, Volume)
    End Function

#End Region

End Class
