Imports System.ComponentModel
Imports System.Xml.Serialization
Imports Common


''' <summary>
''' A playlist of the recent playlists: its file, when it was last loaded or saved, and whether and when it was pinned.
''' </summary>
''' <remarks>
''' The path, the times and the pin are stored (<see cref="RecentPlaylistFileStore"/>); the other properties are for the
''' view. UI thread, except where the store reads and writes its own copies.
''' </remarks>
Public Class RecentPlaylist
    Implements INotifyPropertyChanged

#Region " INotifyPropertyChanged implementation "

    Public Event PropertyChanged(sender As Object, e As PropertyChangedEventArgs) Implements INotifyPropertyChanged.PropertyChanged


    Private Sub RaisePropertyChanged(propName As String)
        RaiseEvent PropertyChanged(Me, New PropertyChangedEventArgs(propName))
    End Sub


    Private Sub RaisePropertyChanged(Of T)(prop As Expressions.Expression(Of Func(Of T)))
        RaisePropertyChanged(PropertyChangedHelper.GetPropertyName(prop))
    End Sub

#End Region


#Region " Constants "

    ''' <summary>
    ''' The pin time of a pin whose time is unknown (a list written before pin times were kept): before every other pin.
    ''' </summary>
    Public Shared ReadOnly UnknownPinTime As Date = Date.SpecifyKind(Date.MinValue, DateTimeKind.Utc)

#End Region


#Region " Path notifying property "

    Private mPath As String


    ''' <summary>
    ''' The full path of the playlist file.
    ''' </summary>
    <XmlAttribute>
    Public Property Path As String
        Get
            Return mPath
        End Get
        Set(value As String)
            If value = mPath Then Return

            mPath = value
            RaisePropertyChanged(Function() Path)
            RaisePropertyChanged(Function() Name)
            RaisePropertyChanged(Function() Folder)
        End Set
    End Property

#End Region


#Region " LastOpened property "

    Private mLastOpened As Date


    ''' <summary>
    ''' When the playlist was last loaded or saved under this path, in UTC.
    ''' </summary>
    ''' <remarks>A local or unspecified time is taken as UTC (local converted).</remarks>
    <XmlAttribute>
    Public Property LastOpened As Date
        Get
            Return mLastOpened
        End Get
        Set(value As Date)
            mLastOpened = ToUtc(value)
        End Set
    End Property

#End Region


#Region " PinnedAt notifying property "

    Private mPinnedAt As Date?


    ''' <summary>
    ''' When the playlist was pinned, in UTC; Nothing when it is not pinned. Pinned playlists are listed in the order of
    ''' pinning.
    ''' </summary>
    ''' <remarks>A local or unspecified time is taken as UTC (local converted).</remarks>
    <XmlIgnore>
    Public Property PinnedAt As Date?
        Get
            Return mPinnedAt
        End Get
        Set(value As Date?)
            Dim utcValue As Date? = If(value.HasValue, ToUtc(value.Value), value)
            If Nullable.Equals(utcValue, mPinnedAt) Then Return

            mPinnedAt = utcValue
            RaisePropertyChanged(Function() PinnedAt)
            RaisePropertyChanged(Function() IsPinned)
        End Set
    End Property

#End Region


#Region " IsAvailable notifying property "

    Private mIsAvailable As Boolean?


    ''' <summary>
    ''' Whether the file was found at the last look: Nothing when not looked for yet or when the path did not answer in
    ''' time.
    ''' </summary>
    <XmlIgnore>
    Public Property IsAvailable As Boolean?
        Get
            Return mIsAvailable
        End Get
        Set(value As Boolean?)
            If Nullable.Equals(value, mIsAvailable) Then Return

            mIsAvailable = value
            RaisePropertyChanged(Function() IsAvailable)
        End Set
    End Property

#End Region


#Region " IsCurrent notifying property "

    Private mIsCurrent As Boolean


    ''' <summary>
    ''' Whether this is the open playlist (the last loaded or saved one).
    ''' </summary>
    <XmlIgnore>
    Public Property IsCurrent As Boolean
        Get
            Return mIsCurrent
        End Get
        Set(value As Boolean)
            If value = mIsCurrent Then Return

            mIsCurrent = value
            RaisePropertyChanged(Function() IsCurrent)
        End Set
    End Property

#End Region


#Region " Number notifying property "

    Private mNumber As Integer


    ''' <summary>
    ''' The number shown beside the row and spoken to load it: 1 for the first row after the open playlist; 0 for the
    ''' open playlist.
    ''' </summary>
    <XmlIgnore>
    Public Property Number As Integer
        Get
            Return mNumber
        End Get
        Set(value As Integer)
            If value = mNumber Then Return

            mNumber = value
            RaisePropertyChanged(Function() Number)
        End Set
    End Property

#End Region


#Region " Properties "

    ''' <summary>
    ''' Whether the playlist stays at the top and does not count against the limit of the list.
    ''' </summary>
    ''' <remarks>Setting it pins the playlist at <see cref="UnknownPinTime"/> (lists written before pin times were kept).</remarks>
    <XmlAttribute>
    Public Property IsPinned As Boolean
        Get
            Return mPinnedAt.HasValue
        End Get
        Set(value As Boolean)
            If value = IsPinned Then Return

            If value Then
                PinnedAt = UnknownPinTime
            Else
                PinnedAt = Nothing
            End If
        End Set
    End Property


    ''' <summary>
    ''' <see cref="PinnedAt"/> as stored in the file; written only for a pinned playlist.
    ''' </summary>
    <XmlAttribute(NameOf(PinnedAt)), EditorBrowsable(EditorBrowsableState.Never)>
    Public Property StoredPinnedAt As Date
        Get
            Return mPinnedAt.GetValueOrDefault(UnknownPinTime)
        End Get
        Set(value As Date)
            PinnedAt = value
        End Set
    End Property


    ''' <summary>
    ''' The name of the playlist: its file name without the extension.
    ''' </summary>
    <XmlIgnore>
    Public ReadOnly Property Name As String
        Get
            Return If(String.IsNullOrEmpty(mPath), String.Empty, IO.Path.GetFileNameWithoutExtension(mPath))
        End Get
    End Property


    ''' <summary>
    ''' The folder of the playlist file.
    ''' </summary>
    <XmlIgnore>
    Public ReadOnly Property Folder As String
        Get
            Return If(String.IsNullOrEmpty(mPath), String.Empty, IO.Path.GetDirectoryName(mPath))
        End Get
    End Property

#End Region


#Region " API "

    ''' <summary>
    ''' A copy of the stored values (path, time, pin).
    ''' </summary>
    Public Function CloneStored() As RecentPlaylist
        Return New RecentPlaylist() With {
            .Path = Path,
            .LastOpened = LastOpened,
            .PinnedAt = PinnedAt
        }
    End Function


    ''' <summary>
    ''' Whether the file gets <see cref="StoredPinnedAt"/> (the serializer asks): only for a pinned playlist.
    ''' </summary>
    <EditorBrowsable(EditorBrowsableState.Never)>
    Public Function ShouldSerializeStoredPinnedAt() As Boolean
        Return mPinnedAt.HasValue
    End Function


    ''' <summary>
    ''' The time in UTC: a local time converted, an unspecified one taken as UTC.
    ''' </summary>
    Public Shared Function ToUtc(time As Date) As Date
        Return If(time.Kind = DateTimeKind.Local, time.ToUniversalTime(), Date.SpecifyKind(time, DateTimeKind.Utc))
    End Function

#End Region


#Region " ToString "

    Public Overrides Function ToString() As String
        Return Path
    End Function

#End Region

End Class
